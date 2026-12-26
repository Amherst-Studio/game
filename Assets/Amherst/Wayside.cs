using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        // Keep one compact directory and shared model kit. Build transforms
        // only for requested blocks, on the same worker as their terrain.
        readonly Dictionary<Vector2Int,(int start,int posts,int wires)> waysideIndex=new();
        byte[] waysideData;
        int firstPole;
        Material streetLens;
        internal readonly struct WaysidePart {
            public readonly Matrix4x4 pose;
            public readonly int kind;
            public WaysidePart(int slot,Matrix4x4 m){kind=slot;pose=m;}
        }
        void LoadWayside(){
            var file=Resources.Load<TextAsset>("Wayside");
            using(var r=new BinaryReader(new MemoryStream(file.bytes))){
                if(r.ReadUInt32()!=0x31594157||r.ReadInt32()!=10)throw new InvalidDataException("Expected WAY1");
                firstPole=models.Count;
                for(int i=0;i<10;i++){
                    int n=r.ReadInt32();
                    if(n<=0||n%72!=0||n>200000)throw new InvalidDataException("Invalid fixture geometry");
                    models.Add(ToMesh(r.ReadBytes(n)));
                    visible[firstPole+i]=new List<Matrix4x4>(24);
                }
                int size=r.ReadInt32();
                waysideData=r.ReadBytes(checked((int)(r.BaseStream.Length-r.BaseStream.Position)));
                int at=0;
                for(int i=0;i<size;i++){
                    var cell=new Vector2Int(BitConverter.ToInt16(waysideData,at),BitConverter.ToInt16(waysideData,at+2));
                    int n=BitConverter.ToUInt16(waysideData,at+4),w=BitConverter.ToUInt16(waysideData,at+6);
                    waysideIndex.Add(cell,(at+8,n,w));at+=8+n*16+w*24;
                }
                if(at!=waysideData.Length)throw new InvalidDataException("Incomplete roadside records");
            }
            Resources.UnloadAsset(file);
            AddStreetLamps();
            ReadClearances();
            streetLens=Valley.NewMaterial("LitEmissive");
            streetLens.SetTexture("_BaseMap",Texture2D.whiteTexture);
            streetLens.SetFloat("_Metallic",.03f);streetLens.SetFloat("_Smoothness",.46f);
            streetLens.SetColor("_BaseColor",new Color(.66f,.625f,.526f));
            streetLens.SetTexture("_EmissionMap",Texture2D.whiteTexture);
        }
        // Extra cobra heads: a plain wooden pole on a residential street gets the arm and lamp the other poles
        // already have, unless one is within 45 m. Houses must stand near, so none go in woods or fields.
        void AddStreetLamps(){
            if(Valley.Off("nighthomes")||fabric==null)return;
            var lit=new List<Vector2>();
            var plain=new List<(int at,Vector2 p)>();
            foreach(var page in waysideIndex.Values)for(int k=0;k<page.posts;k++){
                int at=page.start+k*16;
                var p=new Vector2(BitConverter.ToSingle(waysideData,at),BitConverter.ToSingle(waysideData,at+4));
                if((waysideData[at+12]&3)!=0)lit.Add(p);else plain.Add((at,p));
            }
            // A fixed order: the same poles every run.
            plain.Sort((a,b)=>a.p.x!=b.p.x?a.p.x.CompareTo(b.p.x):a.p.y.CompareTo(b.p.y));
            int added=0;
            foreach(var pole in plain){
                var p=pole.p;
                bool near=false;
                foreach(var other in lit)if((other-p).sqrMagnitude<45*45){near=true;break;}
                if(near)continue;
                int homes=0;
                foreach(var b in fabric.buildings){
                    float x=(b.lo.x+b.hi.x)*.5f-p.x,z=(b.lo.y+b.hi.y)*.5f-p.y;
                    if(x*x+z*z<60*60&&++homes>=4)break;
                }
                if(homes<4)continue;
                if(!RoadSide(p,out var road))continue;
                // The arm reaches along the pole's own +x: turn it to the road side.
                float yaw=BitConverter.ToSingle(waysideData,pole.at+8)*Mathf.Rad2Deg;
                var arm=Quaternion.Euler(0,yaw,0)*Vector3.right;
                if(arm.x*(road.x-p.x)-arm.z*(road.y-p.y)<0){
                    var turned=BitConverter.GetBytes((yaw+180)*Mathf.Deg2Rad);
                    Array.Copy(turned,0,waysideData,pole.at+8,4);
                }
                waysideData[pole.at+12]|=2;
                lit.Add(p);added++;
            }
            Debug.Log($"AMHERST night homes: street lamps added to {added} of {plain.Count} plain poles");
        }
        // The nearest point of any road within 14 m of a map point.
        bool RoadSide(Vector2 p,out Vector2 on){
            float best=14*14;on=p;
            foreach(var road in Data.roads){
                var line=road.points;
                for(int i=1;i<line.Length;i++){
                    Vector2 a=line[i-1],b=line[i];
                    if(Mathf.Min(a.x,b.x)>p.x+14||Mathf.Max(a.x,b.x)<p.x-14||Mathf.Min(a.y,b.y)>p.y+14||Mathf.Max(a.y,b.y)<p.y-14)continue;
                    var ab=b-a;
                    var at=a+ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(ab.sqrMagnitude,.001f));
                    if((at-p).sqrMagnitude<best){best=(at-p).sqrMagnitude;on=at;}
                }
            }
            return best<14*14;
        }
        void LampSky(bool day){
            // The lens has no probe or shadow refresh. Surroundings still use
            // the sun, sky, weather and reflected environment.
            LitGlow.Set(streetLens,day?Color.black:new Color(4400,2980,1570));
        }
        static Vector3 Connection(Vector3 p,Vector3 across,int i)=>
            p+across*(i==3?0:(i-1)*.911f)+Vector3.up*(i==3?6.572f:10.045f);
        WaysidePart[] ProjectWayside(Vector2Int key){
            if(!waysideIndex.TryGetValue(key,out var page))return null;
            int at=page.start,n=page.posts+page.wires*4;
            for(int k=0;k<page.posts;k++){
                int flags=waysideData[at+k*16+12];
                if((flags&3)!=0)n++;
                if((flags&4)!=0)n++;
            }
            var output=new WaysidePart[n];
            int count=0;
            float F(int pos)=>BitConverter.ToSingle(waysideData,pos);
            for(int j=0;j<page.posts;j++,at+=16){
                var p=Data.World(new Vector2(F(at),F(at+4)));
                var q=Quaternion.Euler(0,F(at+8)*Mathf.Rad2Deg,0);
                var m=Matrix4x4.TRS(p,q,Vector3.one);
                int flags=waysideData[at+12],model=flags&3;
                output[count++]=new WaysidePart(model,m);
                if((flags&4)!=0)output[count++]=new WaysidePart(6,m);
                if(model!=0){
                    var lens=p+q*new Vector3(model==1?2.31f:2.08f,(model==1?7.523f:7.21f)+.369f,0);
                    output[count++]=new WaysidePart(7,Matrix4x4.TRS(lens,q,Vector3.one));
                }
            }
            for(int j=0;j<page.wires;j++,at+=24){
                var p=Data.World(new Vector2(F(at),F(at+4)));
                var q=Data.World(new Vector2(F(at+12),F(at+16)));
                var a=new Vector3(Mathf.Cos(F(at+8)),0,-Mathf.Sin(F(at+8)));
                var b=new Vector3(Mathf.Cos(F(at+20)),0,-Mathf.Sin(F(at+20)));
                for(int k=0;k<4;k++){
                    var u=Connection(p,a,k);
                    var d=Connection(q,b,k)-u;
                    var axis=new Vector3(-d.z,0,d.x);
                    var length=axis.magnitude;
                    if(length<10||length>69)throw new InvalidDataException("Invalid roadside span "+key);
                    // Shear accounts for the different heights at the ends.
                    // The x component of each shared wire runs from 0 to 1.
                    var m=Matrix4x4.identity;
                    m.SetColumn(0,d);m.SetColumn(1,Vector3.up*(length/40));
                    m.SetColumn(2,axis/length);m.SetColumn(3,new Vector4(u.x,u.y,u.z,1));
                    output[count++]=new WaysidePart(k==3?9:8,m);
                }
            }
            return output;
        }
        void PlaceWayside(Block b){
            TrimRightOfWay(b);
            StandSignals18(b);
            var parts=b.tile.roadside;
            if(parts==null)return;
            waysideSolid18.Set(b.tile.cell,Solid18.New?StandWayside18(b,parts):null);
            foreach(ref readonly var part in parts.AsSpan()){
                if(part.kind>2)continue;
                var p=new Vector2(part.pose.m03,-part.pose.m23);
                float radius=part.kind==2?.2825f:.177f;
                b.tile.houses.Add(new WorldData.Footprint{center=p,half=Vector2.one*radius,cos=1,sin=0,poly=Array.Empty<Vector2>()});
            }
        }
        // Poles, lamps and wires as ordinary renderers (issue 118), under the block's root so that they go with it. The
        // switch is read here, when the block loads. Same meshes, materials and shadows as RenderWayside.
        readonly Solid18.Cells waysideSolid18=new Solid18.Cells();
        Solid18.Part StandWayside18(Block b,WaysidePart[] parts)=>
            Solid18.Load(b.root.transform,"Roadside",parts.Length,(home,i)=>{
                ref readonly var part=ref parts[i];
                int k=part.kind;
                var shadows=k>=7?ShadowCastingMode.Off:ShadowCastingMode.On;
                var near=Solid18.Stand(home,"Roadside "+k,models[firstPole+k],k==7?streetLens:walls,part.pose,shadows);
                if(k<3){
                    // The simpler pole beyond 153 m.
                    var far=Solid18.Stand(near.transform,"Far",models[firstPole+k+3],walls,part.pose,shadows);
                    Solid18.Reach(near.gameObject,Vector3.zero,153,near,float.PositiveInfinity,far);
                }
                return near.gameObject;
            });
        void GatherWayside(Block b,Vector3 eye){
            if(b.tile.roadside==null)return;
            int stands=waysideSolid18[b.tile.cell]?.Made??0;
            if(stands==b.tile.roadside.Length)return;
            foreach(ref readonly var part in b.tile.roadside.AsSpan(stands)){
                int k=part.kind;
                ref readonly var pose=ref part.pose;
                if(!InView(localBoxes[firstPole+k],pose))continue;
                if(k<3){
                    float x=pose.m03-eye.x,z=pose.m23-eye.z;
                    if(x*x+z*z>153*153)k+=3;
                }
                visible[firstPole+k].Add(pose);
            }
        }
        void RenderWayside(int id,int count){
            int k=id-firstPole;
            var parameters=new RenderParams(k==7?streetLens:walls){
                shadowCastingMode=k>=7?ShadowCastingMode.Off:ShadowCastingMode.On,receiveShadows=true};
            Graphics.RenderMeshInstanced(parameters,models[id],0,buffer,count);
        }
        internal void VerifyWayside(){
            int count=0,wires=0,lights=0,live=0;
            float lowest=float.PositiveInfinity;
            foreach(var item in waysideIndex){
                int posts=0,cables=0;
                foreach(var part in ProjectWayside(item.Key)){
                    var m=part.pose;
                    var p=new Vector2(m.m03,-m.m23);
                    if(part.kind<=2){
                        if(WorldData.Cell(p)!=item.Key||Mathf.Abs(Data.Height(p)-m.m13)>.001f)
                            throw new InvalidDataException("Roadside contact "+item.Key);
                        posts++;
                    }else if(part.kind==7)lights++;
                    else if(part.kind>7){
                        cables++;
                        for(int j=0;j<=64;j++){
                            float t=j/64f;
                            var q=m.MultiplyPoint3x4(new Vector3(t,-(part.kind==9?.023f:.016f)*160*t*(1-t),0));
                            float clearance=q.y-Data.Height(new Vector2(q.x,-q.z));
                            if(clearance<4.8f)throw new InvalidDataException("Low wire "+item.Key);
                            lowest=Mathf.Min(lowest,clearance);
                        }
                    }
                }
                if(posts!=item.Value.posts||cables!=4*item.Value.wires)
                    throw new InvalidDataException("Incorrect roadside counts "+item.Key);
                count+=posts;wires+=cables;
            }
            foreach(var block in active.Values){
                if(block.tile.roadside==null)continue;
                foreach(var part in block.tile.roadside){
                    if(part.kind>2)continue;
                    live++;
                    var p=new Vector2(part.pose.m03,-part.pose.m23);
                    if(!Blocked(p,.08f))throw new InvalidDataException("Missing pole collision "+p);
                }
            }
            if(live==0||count==0||wires==0||lights==0)throw new InvalidDataException("Empty fixture test");
            Debug.Log($"AMHERST wayside passed {count} posts {lights} lenses {wires} wires, minimum height {lowest:F3}m, {live} live posts");
        }
    }
}
