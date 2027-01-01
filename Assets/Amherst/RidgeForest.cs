using System;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Mathematics;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        // The ridge worker changes the set of pages. A page is immutable
        // after publication. Rendering only needs a pointer swap and never
        // waits for tree placement in the middle of a drive.
        const int ForestRadius=15;
        const float FirstWood=336,FullWood=429,LastWood=1980,ThinWood=1590;
        sealed class Stand {
            public Bounds box;
            public int count,slot21=-1;      // slot21: its place in the arrays of the job (Burst21Trees.cs)
            public Matrix4x4[][] groups;
        }
        sealed class Forest {
            public readonly Dictionary<Vector2Int,Stand> pages=new Dictionary<Vector2Int,Stand>(1024);
            public int count,reused;
        }
        byte[] woodland;
        readonly Mesh[] profiles=new Mesh[8];
        readonly List<Matrix4x4>[] canopyDraw=new List<Matrix4x4>[8];
        Material ridgeLeaves;
        Forest forest=new Forest(),preparedForest;

        // Two bent, intersecting views of each branching structure. Normals
        // follow a continuous crown independent of the direction of travel.
        static Mesh Profile(int family){
            var p=new Vector3[12];var n=new Vector3[12];var tex=new Vector2[12];
            var tris=new int[24];int o=0;
            if(family==3||family==4)family-=3;      // the picture's ochre and red crowns: the trees in town are green
            for(int side=0;side<2;side++){
                int id=family+side*8;
                var axis=side==0?Vector3.right:Vector3.forward;
                var bend=side==0?Vector3.forward:Vector3.left;
                for(int u=0;u<=2;u++){
                    int a=side*6+u*2;
                    for(int k=0;k<2;k++){
                        float q=u-1;
                        p[a+k]=q*.5f*axis+Vector3.up*(k-.09f)+bend*(.091f*(u==1?-1:1)*(k==0?-.5f:1));
                        n[a+k]=(axis*(q*.58f)+Vector3.up*(k==0?.48f:1)+bend*.075f).normalized;
                        tex[a+k]=new Vector2((id%4+.005f+.495f*u)/4,(3-id/4+.005f+.99f*k)/4);
                    }
                    if(u==0)continue;
                    tris[o++]=a-2;tris[o++]=a;tris[o++]=a+1;
                    tris[o++]=a+1;tris[o++]=a-1;tris[o++]=a-2;
                }
            }
            var mesh=new Mesh{name="Upland crown "+family,vertices=p,normals=n,uv=tex,triangles=tris};
            mesh.RecalculateTangents();mesh.UploadMeshData(true);
            return mesh;
        }
        void InitForest(bool render){
            var blob=Resources.Load<TextAsset>("ValleyTrees");
            woodland=blob.bytes;
            Resources.UnloadAsset(blob);
            if(woodland.Length!=8+218*150*288||System.BitConverter.ToUInt32(woodland,0)!=0x314b414f||
               System.BitConverter.ToUInt16(woodland,4)!=218||System.BitConverter.ToUInt16(woodland,6)!=150)
                throw new System.IO.InvalidDataException("Invalid valley woodland atlas");
            if(!render)return;
            ridgeLeaves=new Material(LeafMaterial());
            ridgeLeaves.SetTexture("_BaseMap",Resources.Load<Texture2D>("Woodline"));
            ridgeLeaves.SetFloat("_Smoothness",.072f);
            ridgeLeaves.SetVector("_Flora13Band",new Vector4(0,0,1,1));
            for(int i=0;i<8;i++){
                profiles[i]=Profile(i);
                canopyDraw[i]=new List<Matrix4x4>();    // only the comparison probe populates these
            }
        }
        static uint CrownHash(int id){
            uint a=(uint)id;
            a^=a>>16;a*=0x7feb352d;a^=a>>15;a*=0x846ca68b;
            return a^(a>>16);
        }
        // Woods generates an immutable 288-byte page. Share it between the
        // horizon and near planting workers. Only lake cells enter the cache.
        readonly System.Collections.Concurrent.ConcurrentDictionary<Vector2Int,byte[]> lakeWoods=new();
        byte[] LakeWoodPage(Vector2Int cell){
            if(cell.y>=-59||Data.lake27==null)return null;
            if(lakeWoods.TryGetValue(cell,out var page))return page;
            page=Data.lake27.Woods(cell);
            return page==null?null:lakeWoods.GetOrAdd(cell,page);
        }
        // Nine adjacent 12 m patches describe a stand, including across page
        // boundaries. A missing crown contributes zero. Heights are in 40 cm
        // units and include the atlas's estimates outside the lidar survey.
        // Dither the transitions so neighboring stands mix at their edges.
        int WoodlandProfile(int x,int z,bool pine,byte[] current=null){
            int mass=0,left=Mathf.Max(0,x-1),right=Mathf.Min(218*12-1,x+1);
            for(int j=z-1;j<=z+1&&j<150*12;j++){
                // Floor keeps patch -1 in row 11 of the lake page immediately north of the atlas.
                int pageZ=Mathf.FloorToInt(j/12f),within=(j-pageZ*12)*12;
                for(int i=left;i<=right;i++){
                    int pageX=i/12,at=1+2*(within+i%12);
                    if(pageZ>=0)mass+=woodland[8+288*(218*pageZ+pageX)+at]&127;
                    else{
                        var page=current!=null&&pageX==x/12&&(uint)(z-pageZ*12)<12?
                            current:LakeWoodPage(new Vector2Int(pageX-72,pageZ-59));
                        if(page!=null)mass+=page[at]&127;
                    }
                }
            }
            // Full cover averages about 19 m for conifers and 17 m for
            // broadleaf. Keep open edges brighter and deep crowns darker.
            int shade=mass+(int)(CrownHash(z*2616+x)&63)-32;
            if(pine)return shade<426?6:7;
            return shade<345?5:shade<370?1:shade<395?0:2;
        }
        Stand PlantStand(Vector2Int cell,Span<(int profile,Matrix4x4 pose)> scratch,Span<int> sizes){
            int i=cell.x+72,j=cell.y+59;
            // The lake's cells north of the atlas bring a page of the same kind.
            var page=LakeWoodPage(cell);
            if(page==null&&((uint)i>=218||(uint)j>=150))return null;
            int start=page!=null?0:8+288*(i+218*j),count=0,mark=page!=null?288*(i+218*(150-j)):0;
            var woodland=page??this.woodland;
            var origin=WorldData.Origin(cell);
            bool shore=Data.lakes.Nearby(cell);
            float lo=float.PositiveInfinity,hi=float.NegativeInfinity;
            for(int s=0;s<144;s++){
                int at=start+2*s,h=woodland[at+1];
                if(h==0)continue;
                int q=woodland[at];
                var spot=origin+new Vector2(s%12*12+(q&15)+.5f,s/12*12+(q>>4)+.5f);
                if(shore&&Data.lakes.Distance(spot)>-1.7f)continue;
                if(spot.x> -373&&spot.x< -10&&spot.y< -2810&&spot.y> -3141&&Data.controls.WaterDepth(spot)>-1.2f)continue;
                var p=Data.World(spot);
                var hash=CrownHash(at+mark);
                bool pine=(h&128)!=0;
                int type=WoodlandProfile(i*12+s%12,j*12+s/12,pine,page);
                float az=((hash>>8)&255)*.0245436926f;
                float height=(h&127)*.4f;
                float breadth=(pine?.72f:.94f)*(.88f+.27f*((hash>>16)&255)/255f)*Mathf.Clamp(10+height*.56f,13,25);
                // Sink only the roots to cover the 12 m surface interpolation.
                var scale=float3x3.Scale(breadth,height*1.15f+1.15f,breadth);
                scratch[count++]=(type,new float4x4(math.mul(float3x3.RotateY(az),scale),new float3(p.x,p.y-.78f,p.z)));
                sizes[type]++;
                lo=Mathf.Min(lo,p.y-8);hi=Mathf.Max(hi,p.y+height*1.2f+2);
            }
            if(count==0)return null;
            // Cache in submission order on the worker. Only the fade bands
            // need to touch individual matrices when the camera moves.
            var groups=new Matrix4x4[8][];
            for(int k=0;k<8;k++)if(sizes[k]>0)groups[k]=new Matrix4x4[sizes[k]];
            // Walk backwards so the counters return to zero for the next page.
            for(int k=count-1;k>=0;k--){
                ref readonly var tree=ref scratch[k];
                groups[tree.profile][--sizes[tree.profile]]=tree.pose;
            }
            return new Stand{count=count,groups=groups,box=new Bounds(new Vector3(origin.x+72,(lo+hi)*.5f,-origin.y-72),new Vector3(194,hi-lo,194))};
        }
        Forest PlanForest(Vector2Int cell){
            var next=new Forest();
            var old=forest;
            Span<(int profile,Matrix4x4 pose)> scratch=stackalloc (int,Matrix4x4)[144];
            Span<int> sizes=stackalloc int[8];sizes.Clear();
            for(int j=-ForestRadius;j<=ForestRadius;j++)for(int i=-ForestRadius;i<=ForestRadius;i++){
                if(i*i+j*j>ForestRadius*ForestRadius)continue;
                var key=cell+new Vector2Int(i,j);
                if(!old.pages.TryGetValue(key,out var stand))stand=PlantStand(key,scratch,sizes);
                else next.reused++;
                next.pages.Add(key,stand);
                if(stand!=null)next.count+=stand.count;
            }
            return next;
        }
        // The far forest as the jobs have left it (Forest21Begin in Burst21Trees.cs).
        void Forest21Take(){
            if(overhead41){DrawWoods41();return;}
            if(!forest21Out)return;
            forest21Out=false;forest21Job.Complete();
            var draw=new RenderParams(ridgeLeaves){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false};
            for(int i=0;i<8;i++)
                for(int k=forest21Starts[i],to=forest21Starts[i+1];k<to;k+=slice41)
                    SubmitTrees41(draw,profiles[i],forest21Poses,Mathf.Min(slice41,to-k),k);
        }
        static void SubmitTrees41(in RenderParams draw,Mesh mesh,NativeArray<Matrix4x4> poses,int count,int first){
            Graphics.RenderMeshInstanced(draw,mesh,0,poses,count,first);
        }
        // Each flight owns its publication queue. A canceled read can finish its
        // current tile without waiting on the render thread or feeding a later trip.
        struct FlightTree41 {
            internal Matrix4x4 pose;
            internal int kind;
        }
        struct FlightPage41 {
            internal Vector2Int key;
            internal Bounds bounds;
            internal FlightTree41[] trees;
        }
        sealed class FlightForest41 {
            internal volatile bool stop;
            internal volatile int ready;
            internal FlightPage41[] pages;
            internal volatile Exception error;
            internal volatile int trees;
        }
        FlightForest41 woods41;
        static readonly Color groundTint41=new Color(.75f,.78f,.78f);
        Material ground41;
        MaterialPropertyBlock ridgeTint41;
        bool overhead41;
        const int slice41=511;    // nonuniform scales require both object-to-world and world-to-object
        NativeArray<Matrix4x4> upload41;
        int[] fill41;
        int workers41;

        void StartWoods41(Vector2 from,Vector2 to){
            if(!plants13)return;
            var route=woods41=new FlightForest41();
            fill41=new int[kinds18.Length];
            System.Threading.Interlocked.Increment(ref workers41);
            Task.Run(()=>{
                try{PlanWoods41(route,from,to);}
                catch(Exception e){route.error=e;}
                finally{System.Threading.Interlocked.Decrement(ref workers41);}
            });
            ground41=GroundMaterial44();
            // The ridge sits above the strip outside its central opening.
            ridgeTint41=new MaterialPropertyBlock();
            ridgeTint41.SetColor("_BaseColor",groundTint41);
            upload41=new NativeArray<Matrix4x4>(fill41.Length*slice41,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
        }
        internal void Overhead41(float height){
            if(woods41==null)return;
            if(woods41.error!=null){
                Debug.LogException(woods41.error);StopWoods41();return;
            }
            bool above=height>=25;
            if(above==overhead41)return;
            overhead41=above;
            ridgeRenderer.SetPropertyBlock(above?ridgeTint41:null);
        }
        internal void StopWoods41(){
            if(woods41==null&&!ground41)return;
            if(woods41!=null)woods41.stop=true;
            woods41=null;
            if(overhead41&&ridgeRenderer)ridgeRenderer.SetPropertyBlock(null);
            overhead41=false;ridgeTint41=null;fill41=null;
            if(switch30Floor)switch30Floor.GetComponent<MeshRenderer>().sharedMaterial=slope;
            Destroy(ground41);ground41=null;
            Burst21.Free(ref upload41);
        }

        void PlanWoods41(FlightForest41 route,Vector2 from,Vector2 to){
            // Include a page diagonal beyond the corners at 180 m, plus relief.
            const float reach=420;
            var low=WorldData.Cell(Vector2.Min(from,to)-Vector2.one*reach);
            var high=WorldData.Cell(Vector2.Max(from,to)+Vector2.one*reach);
            var delta=to-from;
            float length=delta.magnitude;
            var axis=length>0?delta/length:Vector2.up;
            var order=new List<(float priority,Vector2Int cell)>();
            for(int y=low.y;y<=high.y;y++)for(int x=low.x;x<=high.x;x++){
                var cell=new Vector2Int(x,y);
                var r=WorldData.Origin(cell)+new Vector2(72,72)-from;
                float along=Mathf.Clamp(Vector2.Dot(axis,r),0,length);
                if((r-axis*along).sqrMagnitude<=reach*reach)order.Add((r.sqrMagnitude,cell));
            }
            order.Sort(static (a,b)=>a.priority.CompareTo(b.priority));
            route.pages=new FlightPage41[order.Count];
            var pixels=new byte[WorldData.Pixels*WorldData.Pixels*4];
            var walks=new byte[Aprons.Bytes];
            var ground=new byte[Aprons.Bytes];
            var stand=new List<Tree>(640);
            var crowns=new List<FlightTree41>(400);
            foreach(var entry in order){
                if(route.stop)return;
                var cell=entry.cell;
                var origin=WorldData.Origin(cell);
                stand.Clear();crowns.Clear();
                // Use the streaming worker's seeds and poses so a page can change
                // hands in one frame. The distant atlas alone includes overhangs.
                var tile=Data.Read(cell,pixels,null,walkPage:walks,groundPage:ground,flight41:true);
                if(route.stop)return;
                bool north=cell.y< -59&&Data.lake27!=null;
                if(north&&!Data.lake27.Strip(cell)){
                    // Outside the surveyed strip only the lake's far wood mask exists.
                    var page=Data.lake27.Woods(cell);
                    if(page!=null)for(int i=0;i<144;i++){
                        int h=page[2*i+1],q=page[2*i];
                        if(h==0)continue;
                        var p=origin+new Vector2(i%12*12+(q&15)+.5f,i/12*12+(q>>4)+.5f);
                        int species=h>=128?15:0;
                        var size=Vector3.one*((h&127)*.4f/Canopy.Heights[species]);
                        stand.Add(new Tree(6+species,Matrix4x4.TRS(Data.World(p,-.13f),Quaternion.identity,size)));
                    }
                }else if(tile.pixels!=null){
                    Data.IndexRoads(tile);
                    tile.bank=ShoreProfile(origin);
                    foreach(var row in tile.instances){
                        int id=(int)row[0];
                        if(id>=44&&id<50)tile.houses.Add(CarFootprint(row,id,new Vector2((float)row[1],(float)row[3]),(float)row[4]));
                    }
                    PlantStandTrees(tile,origin,stand);
                }
                float lo=float.MaxValue,hi=float.MinValue;
                foreach(var tree in stand){
                    if(tree.model13==0||tree.model13>Trees13||tree.brushRange>0)continue;
                    var p=new Vector2(tree.pose.m03,-tree.pose.m23);
                    if(north){
                        if(Data.lake27.Strip(cell)&&Data.lake27.Cover(p)!=0)continue;
                    }else if(!Under18Woods(tile,p))continue;
                    if(Swim21Pondside(p)||RiverOpening(p)||Groundwork.Paved(tile.ground,p-origin,.6f)||
                        Data.rural.TrackRoot(cell,p)||WorldData.Cell(p)!=cell)continue;
                    if(tile.walkField!=null){
                        int i=4*((1+(int)((p.y-origin.y)*2))*Aprons.Side+1+(int)((p.x-origin.x)*2));
                        var w=tile.walkField;
                        if((w[i+1]&1)!=0||w[i+2]>=65||w[i+3]>=65)continue;
                    }
                    if(p.y<Lake27Data.Settled&&Data.lake27!=null){
                        if(Data.lake27.Water(p,out _))continue;
                        var road=Data.Nearest(tile,p);
                        if(road.distance<road.width+1.6f)continue;
                        bool built=false;
                        foreach(var house in tile.houses)if(house.Contains(p,3)){built=true;break;}
                        if(built)continue;
                    }
                    int kind=north?Which18(tree.model13):Woods156Kind(tree);
                    var pose=Pose18(kind,tree.species,false,tree.pose,out float tall);
                    lo=Mathf.Min(lo,pose.m13);hi=Mathf.Max(hi,pose.m13+tall);
                    crowns.Add(new FlightTree41{kind=kind,pose=pose});
                }
                int n=route.ready;
                if(crowns.Count!=0){
                    route.pages[n]=new FlightPage41{key=cell,trees=crowns.ToArray(),
                        bounds=new Bounds(new Vector3(origin.x+72,(hi+lo)*.5f,-origin.y-72),new Vector3(194,hi-lo+12,194))};
                    route.trees+=crowns.Count;
                }
                route.ready=n+1;
            }
        }

        void DrawWoods41(){
            if(testHideTrees||testHideDistance)return;
            var route=woods41;
            int ready=route.ready;
            // PrepareGrove already expanded the frustum for crowns. Test roots against
            // those planes so the flight and streamed trees agree along the edge.
            Span<Plane> canopy=stackalloc Plane[6];
            planes.AsSpan().CopyTo(canopy);
            for(int i=0;i<canopy.Length;i++)canopy[i].distance=canopyPlanes[i].w;
            Array.Clear(fill41,0,fill41.Length);
            for(int i=0;i<ready;i++){
                ref readonly var page=ref route.pages[i];
                if(page.trees==null||active.ContainsKey(page.key)||!GeometryUtility.TestPlanesAABB(planes,page.bounds))continue;
                foreach(ref readonly var tree in page.trees.AsSpan()){
                    ref readonly var m=ref tree.pose;
                    if(!GeometryUtility.TestPlanesAABB(canopy,new Bounds(m.GetColumn(3),Vector3.zero))||
                       stand18.ContainsKey(new Vector2(m.m03,m.m23)))continue;
                    int k=tree.kind;
                    upload41[k*slice41+fill41[k]++]=m;
                    if(fill41[k]==slice41)FlushWoods41(k);
                }
            }
            for(int k=0;k<fill41.Length;k++)if(fill41[k]!=0)FlushWoods41(k);
        }
        // Use the flight's instanced layout and shadow settings behind the opening card.
        internal void WarmFlight44(Camera lens,Vector2 map,bool woods){
            Switch30Floor(map,map,false);
            var eye=lens.transform;
            var at=eye.position+eye.forward*3;
            var floor=switch30Floor.transform;
            floor.localScale=Vector3.one*.00015f;
            floor.rotation=eye.rotation*Quaternion.Euler(-90,0,0);
            floor.position=at-floor.TransformVector(switch30Floor.GetComponent<MeshFilter>().sharedMesh.bounds.center);
            if(!plants13||!woods)return;
            ground41=GroundMaterial44();
            switch30Floor.GetComponent<MeshRenderer>().sharedMaterial=ground41;
            using var poses=new NativeArray<Matrix4x4>(1,Allocator.Temp);
            var one=poses;
            one[0]=Matrix4x4.TRS(at,Quaternion.identity,Vector3.one*.01f);
            for(int k=0;k<Shrubs18;k++)DrawKind44(k,one,1,0);
        }
        Material GroundMaterial44(){
            var material=new Material(slope);
            material.SetColor("_BaseColor",groundTint41);
            return material;
        }
        void DrawKind44(int k,NativeArray<Matrix4x4> poses,int count,int first){
            var kind=kinds18[k];
            var draw=new RenderParams(kind.trunk){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true,renderingLayerMask=1u<<6};
            SubmitTrees41(draw,kind.wood,poses,count,first);
            draw.material=kind.leaf;
            SubmitTrees41(draw,kind.leaves,poses,count,first);
        }
        void FlushWoods41(int k){
            DrawKind44(k,upload41,fill41[k],k*slice41);
#if AMHERST_TESTS
            if(drawFrame41!=Time.frameCount){drawFrame41=Time.frameCount;submitted41=0;}
            for(int i=0;i<fill41[k];i++){
                var m=upload41[k*slice41+i];
                if(GeometryUtility.TestPlanesAABB(planes,new Bounds(new Vector3(m.m03,m.m13+8,m.m23),Vector3.one)))submitted41++;
            }
#endif
            fill41[k]=0;
        }

        void ReleaseForest(){
            Switch30FloorDrop();
            Destroy(ridgeLeaves);foreach(var item in profiles)Destroy(item);
        }
    }
}
