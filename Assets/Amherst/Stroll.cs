using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        // Hold the same material objects used by the live scenery. The
        // survey's first vertex can belong to a different tile than the
        // rest of its face. Activation follows the ground under each part.
        sealed class StrollPart {
            internal Vector2Int cell;
            internal int x,z,layer,grid;
            internal GameObject close;
            internal readonly Mesh[] far=new Mesh[9];
        }
        readonly List<StrollPart> stroll=new List<StrollPart>(35);
        readonly List<Mesh> strollMeshes=new List<Mesh>(355);
        readonly Mesh[] strollEnds=new Mesh[2],driveEnds=new Mesh[2];
        int strollMask=-1;

        // No collision data is changed. Keep the exact near triangles for
        // the 39 overhanging faces in SWL1, not also in the original draw.
        // Run on the worker before Collect so all submesh bounds are fresh.
        static void TransferWalkEnds(Vector2Int key,SurfaceBuffers b){
            if(key.y!=-8||(key.x!=4&&key.x!=5))return;
            int expected=key.x==4?5:34;
            float edge=key.x*144;
            Span<int> removed=stackalloc int[34];
            int count=0;
            var walk=b.groups[30];
            for(int j=0;j<walk.Count;j+=3){
                int i=walk[j];
                float a=b.vertices[i].x,c=b.vertices[i+1].x,d=b.vertices[i+2].x;
                if(a>edge||c>edge||d>edge||(a==edge&&c==edge&&d==edge))continue;
                if(count>=expected||(count>0&&i<=removed[count-1]))
                    throw new InvalidDataException("Stroll walk sides");
                removed[count++]=i;
            }
            if(count!=expected)throw new InvalidDataException("Stroll owner changed");
            for(int layer=0;layer<b.groupCount;layer++){
                var list=b.groups[layer];
                int to=0,skip=0;
                for(int j=0;j<list.Count;j+=3){
                    int i=list[j];
                    while(skip<count&&removed[skip]<i)skip++;
                    if(skip<count&&removed[skip]==i)continue;
                    for(int k=0;k<3;k++)list[to++]=list[j+k]-3*skip;
                }
                if(to<list.Count)list.RemoveRange(to,list.Count-to);
            }
            for(int j=0;j<count;j++){
                int start=removed[j]+3,dest=start-3*(j+1);
                int n=(j+1==count?b.vertexCount:removed[j+1])-start;
                if(n==0)continue;
                Array.Copy(b.vertices,start,b.vertices,dest,n);
                Array.Copy(b.normals,start,b.normals,dest,n);
                Array.Copy(b.uv,start,b.uv,dest,n);
            }
            b.vertexCount-=3*count;
        }

        // Sidewalks come as loose triangles, each with its own normal, so in low sun every triangle had its own shade.
        // Corners that meet on top share one normal, weighted by area as Unity's RecalculateNormals does for shared
        // corners. Curb sides and steps keep their edges.
        static void SmoothWalks(SurfaceBuffers b){
            const float Flat=.94f;
            if(b.groupCount<=30||b.groups[30].Count==0)return;
            var walk=b.groups[30];
            var sums=new Dictionary<Vector3Int,Vector3>(walk.Count/3);
            Vector3Int Key(Vector3 p)=>Vector3Int.RoundToInt(p*200);
            for(int j=0;j<walk.Count;j+=3){
                var n=b.normals[walk[j]];
                if(n.y<Flat)continue;
                Vector3 p=b.vertices[walk[j]],q=b.vertices[walk[j+1]],r=b.vertices[walk[j+2]];
                n*=Vector3.Cross(q-p,r-p).magnitude;
                for(int k=0;k<3;k++){
                    var key=Key(b.vertices[walk[j+k]]);
                    sums.TryGetValue(key,out var sum);sums[key]=sum+n;
                }
            }
            for(int j=0;j<walk.Count;j++){
                int i=walk[j];
                if(b.normals[i].y<Flat)continue;
                var sum=sums[Key(b.vertices[i])];float size=sum.magnitude;
                if(size>0)b.normals[i]=sum/size;     // also below the cutoff of Vector3.normalized
            }
        }

        // Runs are in local face space after the porch packet split.
        // Remove only these render indices. Contact positions, normals
        // and all other material assignments stay in source order.
        static void TakeStrollRun(List<int> list,int first,int count){
            int p=list.IndexOf(first*3);
            if(p<0||p%3!=0||p+count*3>list.Count)
                throw new InvalidDataException("Missing Stroll transfer");
            for(int i=0;i<count;i++){
                int j=p+i*3,v=(first+i)*3;
                if(list[j]!=v||list[j+1]!=v+2||list[j+2]!=v+1)
                    throw new InvalidDataException("Stale Stroll indices");
            }
            list.RemoveRange(p,count*3);
        }

        static void TransferStones(int packet,SurfaceBuffers b){
            int expected=packet switch{0=>269,1=>239,2=>300,3=>136,4=>824,7=>306,8=>104,9=>886,_=>0};
            int n=b.groupCount>19?b.groups[19].Count:0;
            if(n!=expected*3)throw new InvalidDataException("Stroll curb packet "+packet);
            if(n>0)b.groups[19].Clear();

            if(packet==2)TakeStrollRun(b.groups[0],4828,92);
            if(packet==7)TakeStrollRun(b.groups[8],2738,158);
            if(packet==9){
                TakeStrollRun(b.groups[0],19832,92);
                TakeStrollRun(b.groups[0],15684,92);
                TakeStrollRun(b.groups[0],11583,92);
                TakeStrollRun(b.groups[0],3164,92);
            }
        }

        Mesh StrollMesh(BinaryReader r,int tag){
            // Use one UV stream per mesh. Even tiny grid fragments need
            // a unit normal, below the cutoff of Vector3.normalized.
            var data=System.Runtime.InteropServices.MemoryMarshal.Cast<byte,float>(HearthSection(r).AsSpan());
            int n=data.Length/6;
            if(n==0||data.Length%18!=0||n>=65536)throw new InvalidDataException("Stroll surface");
            var b=new SurfaceBuffers{vertexCount=n,vertices=new Vector3[n],uv=new Vector2[n],
                normals=new Vector3[n],order=new int[n]};
            for(int i=0;i<n;i+=3){
                var swatch=Vector2.zero;
                if(tag==0){
                    // Identical RGB atlas lookup to DecodeSurface.
                    int a=(n+i)*3;
                    int color=Component((data[a]+data[a+3]+data[a+6])/3)
                        +32*Component((data[a+1]+data[a+4]+data[a+7])/3)
                        +1024*Component((data[a+2]+data[a+5]+data[a+8])/3);
                    swatch=new Vector2(((color&255)+.5f)/256,((color>>8)+.5f)/128);
                }
                for(int j=i;j<i+3;j++){
                    int p=3*j,k=p+3*n;
                    if(tag==0?data[k]<0||data[k]>1:data[k]!=tag)throw new InvalidDataException("Stroll material");
                    b.vertices[j]=new Vector3(data[p],data[p+1],-data[p+2]);
                    b.uv[j]=tag==0?swatch:new Vector2(data[k+1],data[k+2]);
                    b.order[j]=FlipIndex(i,j);
                }
                var normal=Vector3.Cross(b.vertices[i+2]-b.vertices[i],b.vertices[i+1]-b.vertices[i]);
                float size=normal.magnitude;
                if(!(size>0))throw new InvalidDataException("Stroll winding");
                b.normals[i]=b.normals[i+1]=b.normals[i+2]=normal/size;
            }
            var mesh=UploadSurface(b,-3);
            strollMeshes.Add(mesh);
            return mesh;
        }
        void LoadStroll(bool stone){
            string name=stone?"StrollStone":"StrollWalk";
            var asset=Resources.Load<TextAsset>(name);
            if(!asset)throw new InvalidDataException("Missing "+name);
            try{
                using var r=new BinaryReader(new MemoryStream(asset.bytes));
                int tag=stone?-14:-28,layer=stone?19:30;
                if(r.ReadInt32()!=(stone?0x31545353:0x314c5753))throw new InvalidDataException(name);
                int count=r.ReadInt32(),transferred=0;
                if(count!=(stone?6:10))throw new InvalidDataException("Stroll section count");
                var seen=new HashSet<(int,int,int)>();
                for(int i=0;i<count;i++){
                    int cx=r.ReadInt32(),cz=r.ReadInt32(),hx=r.ReadInt32(),hz=r.ReadInt32();
                    var cell=new Vector2Int(hx>>1,hz>>1);
                    bool crossing=cell.x!=cx;
                    if(cz!=-8||hz< -16||hz> -15||hx<7||hx>10||cx<3||cx>5||
                       (stone&&crossing)||!seen.Add((cx,hx,hz)))
                        throw new InvalidDataException("Unexpected "+name+" location");
                    var row=new StrollPart{cell=cell,layer=layer,x=72*hx+36,z=72*hz+36};
                    if(stone)row.close=Make(transform,"Cherry stone",StrollMesh(r,tag),fronts[layer]);
                    for(int g=0;g<9;g++)row.far[g]=StrollMesh(r,tag);
                    if(crossing){
                        var near=StrollMesh(r,tag);
                        transferred+=near.vertexCount/3;
                        row.close=Make(transform,"Cherry public walk end",near,fronts[layer]);
                    }
                    stroll.Add(row);
                }
                if(stone){
                    strollEnds[0]=StrollMesh(r,tag);
                    strollEnds[1]=StrollMesh(r,tag);
                }else if(transferred!=39)throw new InvalidDataException("Stroll walk transfer");
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Trailing "+name);
            }finally{Resources.UnloadAsset(asset);}
            if(stone)LoadStrollExtras();
        }
        void LoadStrollExtras(){
            var asset=Resources.Load<TextAsset>("StrollExtras");
            if(!asset)throw new InvalidDataException("Missing StrollExtras");
            try{
                using var r=new BinaryReader(new MemoryStream(asset.bytes));
                if(r.ReadInt32()!=0x31525853||r.ReadInt32()!=5)
                    throw new InvalidDataException("Expected SXR1");
                int inlets=0,drive=0,seen=0;
                for(int i=0;i<5;i++){
                    int cx=r.ReadInt32(),cz=r.ReadInt32(),hx=r.ReadInt32(),hz=r.ReadInt32(),tag=r.ReadInt32();
                    int slot=(tag,hx,hz) switch{
                        (0,9,-15)=>1,(0,9,-16)=>2,(-2,9,-15)=>4,(-2,10,-15)=>8,(-2,10,-16)=>16,_=>0
                    };
                    if(slot==0||(seen&slot)!=0||cx!=(hx>>1)||cz!=-8)
                        throw new InvalidDataException("Stroll extras owner");
                    seen|=slot;
                    var row=new StrollPart{cell=new Vector2Int(cx,cz),layer=tag==0?0:8,x=hx*72+36,z=hz*72+36};
                    var near=StrollMesh(r,tag);
                    if(tag==0)inlets+=near.vertexCount/3;
                    else drive+=near.vertexCount/3;
                    row.close=Make(transform,tag==0?"Cherry inlet":"Drive 1083",near,fronts[row.layer]);
                    for(int g=0;g<9;g++)row.far[g]=StrollMesh(r,tag);
                    stroll.Add(row);
                }
                driveEnds[0]=StrollMesh(r,-2);
                driveEnds[1]=StrollMesh(r,-2);
                if(inlets!=460||drive!=158||r.BaseStream.Position!=r.BaseStream.Length)
                    throw new InvalidDataException("Incomplete Stroll transfers");
            }finally{Resources.UnloadAsset(asset);}
        }
        void UpdateStroll(){
            if(testHideDistance&&strollSolid18!=null)SeeStroll18();
            int mask=0;
            for(int x=3;x<=5;x++)if(active.ContainsKey(new Vector2Int(x,-8)))mask|=1<<(x-3);
            if(mask==strollMask)return;
            strollMask=mask;
            foreach(var item in stroll)if(item.close!=null)
                item.close.SetActive((mask&(1<<(item.cell.x-3)))!=0);
        }
        // The far fronts as ordinary renderers (issue 118): one for each part and one for each of the four ends. They stand
        // for the whole game, like the near ones; only what they show follows the loaded cells and the horizon's grid. The
        // old way draws until all are made. The switch is read once, at the first draw.
        Solid18.Part strollSolid18;
        bool strollAsked18;
        MeshRenderer[] strollFar18;
        Mesh[] strollShown18;
        void StandStroll18(){
            strollAsked18=true;
            if(!Solid18.New)return;
            int n=stroll.Count+4;
            strollFar18=new MeshRenderer[n];strollShown18=new Mesh[n];
            strollSolid18=Solid18.Load(transform,"Cherry far fronts",n,(home,i)=>{
                int end=i-stroll.Count;
                var paint=fronts[end<0?stroll[i].layer:end==0?19:end==2?22:8];
                var r=strollFar18[i]=Solid18.Stand(home,"Cherry far front",null,paint,Matrix4x4.identity,UnityEngine.Rendering.ShadowCastingMode.Off);
                r.receiveShadows=false;r.enabled=false;
                return r.gameObject;
            });
        }
        // Touches a renderer only when its mesh changes.
        void SeeStroll18(){
            for(int i=0;i<stroll.Count;i++){
                var item=stroll[i];
                bool show=!testHideDistance&&(strollMask&(1<<(item.cell.x-3)))==0&&Distance(previous,item.cell)<=FarCells;
                PutStroll18(i,show?item.far[item.grid]:null);
            }
            int mixed=strollMask&6,side=testHideDistance?-1:mixed==2?0:mixed==4?1:-1,at=stroll.Count;
            PutStroll18(at,side<0?null:strollEnds[side]);
            PutStroll18(at+1,side<0?null:driveEnds[side]);
            PutStroll18(at+2,side<0?null:bendEnds[side]);
            PutStroll18(at+3,side<0?null:garageEnds[side]);
        }
        void PutStroll18(int i,Mesh mesh){
            var r=strollFar18[i];
            if(r==null||strollShown18[i]==mesh)return;
            strollShown18[i]=mesh;
            if(mesh!=null)r.GetComponent<MeshFilter>().sharedMesh=mesh;
            r.enabled=mesh!=null;
        }
        void DrawStroll(RenderParams args){
            if(!strollAsked18)StandStroll18();
            if(strollSolid18!=null&&strollSolid18.Done){SeeStroll18();return;}
            foreach(var item in stroll){
                if((strollMask&(1<<(item.cell.x-3)))!=0||Distance(previous,item.cell)>FarCells)continue;
                var part=item.far[item.grid];
                if(!GeometryUtility.TestPlanesAABB(planes,part.bounds))continue;
                args.material=fronts[item.layer];
                Graphics.RenderMesh(args,part,0,Matrix4x4.identity);
            }
            int mixed=strollMask&6;
            if(mixed!=2&&mixed!=4)return;
            int side=mixed==2?0:1;
            var end=strollEnds[side];
            if(GeometryUtility.TestPlanesAABB(planes,end.bounds)){
                args.material=fronts[19];
                Graphics.RenderMesh(args,end,0,Matrix4x4.identity);
            }
            var lip=driveEnds[side];
            if(GeometryUtility.TestPlanesAABB(planes,lip.bounds)){
                args.material=fronts[8];
                Graphics.RenderMesh(args,lip,0,Matrix4x4.identity);
            }
            var path=bendEnds[side];
            if(GeometryUtility.TestPlanesAABB(planes,path.bounds)){
                args.material=fronts[22];
                Graphics.RenderMesh(args,path,0,Matrix4x4.identity);
            }
            var garage=garageEnds[side];
            if(GeometryUtility.TestPlanesAABB(planes,garage.bounds)){
                args.material=fronts[8];
                Graphics.RenderMesh(args,garage,0,Matrix4x4.identity);
            }
        }
    }
}
