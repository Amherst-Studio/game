using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Both rooflines remain in place through cell changes. Only small
        // details (joinery, lamp posts, paving) leave the scene at distance.
        readonly GameObject[] collegeLayers=new GameObject[5];
        readonly Mesh[] collegeMeshes=new Mesh[5];
        // The two narrow bridges have no road links. Walkers need a
        // continuous deck across the water mask. Cars stay on shore.
        float[][] pondLinks,pondStations;
        float islandLevel;
        WorldData.Footprint pondIsland;
        void ReadCrossing(Newtonsoft.Json.Linq.JToken data){
            pondLinks=data["links"].ToObject<float[][]>();
            pondStations=data["stations"].ToObject<float[][]>();
            islandLevel=(float)data["level"];
            var plan=data["bank"].ToObject<float[][]>();
            pondIsland=new WorldData.Footprint{center=new Vector2(-946,173),half=new Vector2(12,7),cos=1,
                poly=Array.ConvertAll(plan,t=>new Vector2(t[0],t[1]))};
        }
        public static bool AtFootbridge(Vector2 p)=>p.x> -966&&p.x< -924&&p.y>164&&p.y<181;
        // -1 outside, 0 on walking surface, 1 rail or island edge.
        public int BridgeFloor(Vector2 p,float margin,out float y){
            y=0;
            if(!AtFootbridge(p))return -1;
            bool rail=false;
            foreach(var row in pondLinks){
                var a=new Vector2(row[0],row[1]);
                var d=new Vector2(row[3]-a.x,row[4]-a.y);
                float t=Vector2.Dot(p-a,d)/d.sqrMagnitude;
                if(t<-.032f||t>1.032f)continue;
                float cross=Vector2.Distance(p,a+t*d);
                if(cross>row[6]+.4f)continue;
                if(cross<=row[6]-margin){
                    y=Mathf.Lerp(row[2],row[5],t);
                    return 0;
                }
                rail=true;
            }
            if(pondIsland.Contains(p,0)){
                y=islandLevel-.037f;
                for(int j=1;j<pondStations.Length;j++){
                    var a=new Vector2(pondStations[j-1][0],pondStations[j-1][1]);
                    var b=new Vector2(pondStations[j][0],pondStations[j][1])-a;
                    if((a+Mathf.Clamp01(Vector2.Dot(p-a,b)/b.sqrMagnitude)*b-p).sqrMagnitude<1.16f)y=islandLevel;
                }
                return 0;
            }
            return rail?1:-1;
        }
        float[][] campusTrees;
        void PlantCollege(Block block){
            var cell=block.tile.cell;
            if(cell.x< -8||cell.x> -7||cell.y< -1||cell.y>1)return;
            foreach(var t in campusTrees){
                var p=new Vector2(t[0],t[1]);
                if(WorldData.Cell(p)!=cell)continue;
                int id=(int)t[4];
                block.Add(id+6,Matrix4x4.TRS(new Vector3(t[0],t[6]-.145f,-t[1]),
                    Quaternion.Euler(0,t[5],0),new Vector3(t[3],(t[2]+.145f)/Canopy.Heights[id],t[3])));
            }
        }
        // Survey faces have private vertices. Move all copies of a corner together.
        sealed class View139Corner {
            internal Vector2 point;
            internal readonly List<(Vector2 b,Vector2 c)> fan=new();
            internal Vector2 before,after;
            internal int incoming,outgoing;
            internal bool pinned,discard,walk142Contact;
            internal float walk142Height;
        }

        Dictionary<Vector2,float> View139Outline(SurfaceBuffers b,byte[] raw){
            int count=b.vertexCount;
            var corners=new Dictionary<Vector2,View139Corner>();
            var edges=new HashSet<(Vector2 a,Vector2 b)>();
            var faces=new List<int>();
            Vector2 Map(int i)=>new(b.vertices[i].x,-b.vertices[i].z);
            void Edge(Vector2 a,Vector2 next,Vector2 third,bool pin){
                if(!corners.TryGetValue(a,out var node))corners[a]=node=new View139Corner{point=a};
                node.fan.Add((next,third));
                node.pinned|=pin;
                if(!edges.Remove((next,a)))edges.Add((a,next));
            }
            static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
            foreach(int i in b.groups[6]){
                if(i%3!=0||BitConverter.ToSingle(raw,(count+i)*12)!=-3f||b.normals[i].y<=.01f)continue;
                var a=Map(i);var v=Map(i+2);var c=Map(i+1);
                if(AtFootbridge((a+v+c)/3))continue;
                bool pin=b.normals[i].y<.995f;
                Edge(a,v,c,pin);Edge(v,c,a,pin);Edge(c,a,v,pin);
                faces.Add(i);
            }
            // Keep contacts with risers, foundations, bridge decks and other material seams.
            int f=0;
            for(int i=0;i<count;i+=3){
                if(f<faces.Count&&faces[f]==i){f++;continue;}
                for(int j=0;j<3;j++)if(corners.TryGetValue(Map(i+j),out var contact))contact.walk142Contact=contact.pinned=true;
            }
            foreach(var (a,v) in edges){
                var left=corners[a];var right=corners[v];
                left.after=v;left.outgoing++;
                right.before=a;right.incoming++;
            }
            foreach(var entry in corners){
                var node=entry.Value;
                if(node.pinned||node.incoming!=1||node.outgoing!=1)continue;
                var p=entry.Key;var a=node.before;var c=node.after;
                var chord=c-a;
                float bend=Vector2.Dot((a-p).normalized,(c-p).normalized);
                // Peel only a terminal sliver. Its base becomes the new lawn edge.
                if(node.fan.Count==1&&(bend>.91f&&chord.sqrMagnitude<.16f||Mathf.Abs(Cross(a-p,c-p))<.002f)){
                    node.discard=true;
                    corners[a].pinned=corners[c].pinned=true;
                    edges.Remove((a,p));edges.Remove((p,c));
                    if(!edges.Remove((c,a)))edges.Add((a,c));
                    continue;
                }
                if(chord.sqrMagnitude<.0001f)continue;
                // Keep right-angle landings. Allow tighter bends in a short zigzag.
                bool zigzag=chord.sqrMagnitude<4&&
                    Cross(p-a,c-p)*Cross(a-corners[a].before,p-a)<0&&
                    Cross(p-a,c-p)*Cross(c-p,corners[c].after-c)<0;
                if(bend>(zigzag?-.12f:-.60f))continue;
                var hit=a+chord*Mathf.Clamp01(Vector2.Dot(p-a,chord)/chord.sqrMagnitude);
                var move=hit-p;
                if(move.sqrMagnitude>.1592f)move=move.normalized*.399f;
                var target=p+move;
                // A shared diagonal can be closer than the opposite edge of the walk.
                bool safe=true;
                foreach(var (u,v) in node.fan){
                    float area=Cross(corners[u].point-target,corners[v].point-target);
                    if(area<.00001f){safe=false;break;}
                }
                if(safe)node.point=target;
            }
            foreach(int i in faces){
                if(corners[Map(i)].discard||corners[Map(i+1)].discard||corners[Map(i+2)].discard){
                    b.vertices[i+1]=b.vertices[i+2]=b.vertices[i];
                    continue;
                }
                for(int j=0;j<3;j++){
                    var p=corners[Map(i+j)].point;
                    b.vertices[i+j]=new Vector3(p.x,b.vertices[i+j].y,-p.y);
                }
            }
            // A straight survey edge can dip over a bank between two level landings.
            // Only trim a pocket open to one straight stretch of lawn.
            var cuts=new Dictionary<Vector2,float>();
            var pocket=new List<Vector2>(16);
            foreach(var node in corners.Values)node.walk142Height=Data.Height(node.point);
            foreach(var (p,node) in corners){
                if(node.incoming!=1||node.outgoing!=1||node.walk142Contact)continue;
                float bottom=node.walk142Height,top=bottom;
                if(corners[node.before].walk142Height<=bottom||corners[node.after].walk142Height<=bottom)continue;
                foreach(var (q,_) in node.fan)top=Mathf.Max(top,corners[q].walk142Height);
                if(top-bottom<.38f)continue;
                var along=(node.after-node.before).normalized;
                if(along==Vector2.zero)continue;
                float floor=top-.23f;
                pocket.Clear();
                pocket.Add(p);
                int exits=0;
                bool safe=true;
                for(int i=0;i<pocket.Count&&safe;i++){
                    var a=pocket[i];
                    var n=corners[a];
                    if(n.walk142Contact||n.discard||n.point!=a||cuts.ContainsKey(a)||(a-p).sqrMagnitude>16){safe=false;break;}
                    if(n.incoming!=0||n.outgoing!=0){
                        if(n.incoming!=1||n.outgoing!=1||Mathf.Abs(Cross(along,a-node.before))>.015f){safe=false;break;}
                        if(corners[n.after].walk142Height>=floor)exits++;
                    }
                    foreach(var (u,v) in n.fan){
                        if(!Visit(u)||!Visit(v)){safe=false;break;}
                    }
                    bool Visit(Vector2 q){
                        var other=corners[q];
                        if(other.discard||other.point!=q)return false;
                        if(other.walk142Height<floor){
                            if(!pocket.Contains(q))pocket.Add(q);
                            return pocket.Count<=16;
                        }
                        // Keep the cut close to the rim, away from the far side.
                        var hit=Vector2.Lerp(a,q,(floor-n.walk142Height)/(other.walk142Height-n.walk142Height));
                        return Mathf.Abs(Cross(along,hit-node.before))<.8f;
                    }
                }
                if(safe&&exits==1)foreach(var a in pocket)cuts.Add(a,floor);
            }
            foreach(var (a,end) in edges){
                var u=corners[a].point;var w=corners[end].point;
                bool low=cuts.TryGetValue(u,out float floor);
                bool next=cuts.TryGetValue(w,out float level);
                if(low&&next)continue;
                if(low)u=Walk142Hit(u,w,floor);
                if(next)w=Walk142Hit(w,u,level);
                Walk142Edge(u,w);
            }
            return cuts;
        }

        void Walk142Edge(Vector2 u,Vector2 w){
            if((u-w).sqrMagnitude<.0001f)return;
            Data.groundwork?.View139Edge(u,w);
#if AMHERST_TESTS
            var target=Campus124Library+new Vector2(34,0);
            var mid=(u+w)*.5f;
            var outward=new Vector2(w.y-u.y,u.x-w.x).normalized;
            // Look uphill from the lawn, clear of the plaza railing.
            if(Vector2.Dot(outward,mid-Campus124Library)>0&&(mid-target).sqrMagnitude<(view139Edge-target).sqrMagnitude){
                view139Edge=mid;
                view139Out=outward;
            }
#endif
        }

        // Intersect each shared diagonal from its low end so both faces agree.
        Vector2 Walk142Hit(Vector2 from,Vector2 to,float level){
            float y=Data.Height(from);
            return Vector2.Lerp(from,to,(level-y)/(Data.Height(to)-y));
        }

        int Walk142Clip(ReadOnlySpan<Vector2> face,Span<Vector2> result,Dictionary<Vector2,float> cuts){
            int count=0;
            Vector2 enter=default,leave=default;
            var a=face[2];
            bool low=cuts.TryGetValue(a,out float floor);
            foreach(var b in face){
                bool next=cuts.TryGetValue(b,out float level);
                if(low!=next){
                    if(low)result[count++]=enter=Walk142Hit(a,b,floor);
                    else result[count++]=leave=Walk142Hit(b,a,level);
                }
                if(!next)result[count++]=b;
                a=b;low=next;floor=level;
            }
            if(enter!=leave)Walk142Edge(leave,enter);
            return count;
        }

        // A long survey face can bridge a hollow or disappear into a slope.
        // Split at the same three families of edges as WorldData.Height.
        void View137CollegeWalks(SurfaceBuffers b,byte[] raw){
            var cuts=View139Outline(b,raw);
            Span<Vector2> clipped=stackalloc Vector2[4];
            var concrete=b.groups[6];
            var scored=b.groups[12];
            int keep=0,original=b.vertexCount;
            Span<Vector2> face=stackalloc Vector2[3];
            for(int i=0;i<concrete.Count;i+=3){
                int first=concrete[i];
                // Only the survey's paving marker. Masonry shares the concrete slot.
                if(BitConverter.ToSingle(raw,(original+first)*12)!=-3f||b.normals[first].y<=.01f){
                    for(int j=0;j<3;j++)concrete[keep++]=concrete[i+j];
                    continue;
                }
                for(int j=0;j<3;j++){
                    var v=b.vertices[concrete[i+j]];
                    face[j]=new Vector2(v.x,-v.z);
                }
                var ab=face[1]-face[0];var ac=face[2]-face[0];
                if(ab.x*ac.y-ab.y*ac.x<=.00001f)continue;
                var center=(face[0]+face[1]+face[2])/3;
                if(AtFootbridge(center)){
                    for(int j=0;j<3;j++)concrete[keep++]=concrete[i+j];
                    continue;
                }
#if AMHERST_TESTS
                var target=Campus124Library+new Vector2(34,0);
                if(b.normals[first].y>.95f&&(center-target).sqrMagnitude<(view133Walk-target).sqrMagnitude)view133Walk=center;
                view133Walks++;
#endif
                int size=Walk142Clip(face,clipped,cuts);
                if(size<3)continue;
                View137Split(b,clipped.Slice(0,size),0,ref first);
            }
            concrete.RemoveRange(keep,concrete.Count-keep);
            if(scored.Count!=0)b.groupCount=Math.Max(b.groupCount,13);
        }
        void View137Split(SurfaceBuffers b,ReadOnlySpan<Vector2> poly,int axis,ref int reuse){
            static float Coord(Vector2 p,int axis)=>axis==0?p.x:axis==1?p.y:p.x+p.y;
            for(;axis<3;axis++){
                float lo=Coord(poly[0],axis),hi=lo;
                foreach(var p in poly){
                    float d=Coord(p,axis);
                    lo=Mathf.Min(lo,d);hi=Mathf.Max(hi,d);
                }
                int start=Mathf.FloorToInt((lo+.0003f)/3)+1,end=Mathf.CeilToInt((hi-.0003f)/3)-1;
                if(start>end)continue;
                float cut=3*((start+end)>>1);
                // A convex triangle clipped by three pairs of parallel lines has at most nine corners.
                Span<Vector2> left=stackalloc Vector2[10],right=stackalloc Vector2[10];
                int l=0,r=0;
                var prev=poly[poly.Length-1];
                float before=Coord(prev,axis)-cut;
                foreach(var p in poly){
                    float after=Coord(p,axis)-cut;
                    if(before*after<0){
                        var hit=prev+(p-prev)*(before/(before-after));
                        left[l++]=right[r++]=hit;
                    }
                    if(after<=0)left[l++]=p;
                    if(after>=0)right[r++]=p;
                    prev=p;before=after;
                }
                View137Split(b,left.Slice(0,l),axis,ref reuse);
                View137Split(b,right.Slice(0,r),axis,ref reuse);
                return;
            }
            // Original triangles have three private vertices.
            int first;
            if(poly.Length==3&&reuse>=0){first=reuse;reuse=-1;}
            else{first=b.vertexCount;b.vertexCount+=poly.Length;}
            if(b.vertexCount>b.vertices.Length){
                int size=Math.Max(b.vertexCount,b.vertices.Length*2);
                Array.Resize(ref b.vertices,size);
                Array.Resize(ref b.normals,size);
                Array.Resize(ref b.uv,size);
            }
            Vector3 normal=Vector3.zero;
            for(int j=0;j<poly.Length;j++){
                b.vertices[first+j]=Data.World(poly[j],.022f);
                b.uv[first+j]=poly[j]/3.6f;
                if(j<2)continue;
                var n=Vector3.Cross(b.vertices[first+j-1]-b.vertices[first],b.vertices[first+j]-b.vertices[first]);
                if(n.y<=0)continue;
#if AMHERST_TESTS
                var sample=(b.vertices[first]+b.vertices[first+j-1]+b.vertices[first+j])/3;
                float gap=sample.y-Data.Height(new Vector2(sample.x,-sample.z));
                view137WalkError=Mathf.Max(view137WalkError,Mathf.Abs(gap-.022f));
#endif
                normal+=n;
                b.groups[12].Add(first);b.groups[12].Add(first+j-1);b.groups[12].Add(first+j);
            }
            normal.Normalize();
            for(int j=0;j<poly.Length;j++)b.normals[first+j]=normal;
        }
        void LoadCollege(){
            var garden=Resources.Load<TextAsset>("CollegeTrees");
            var plan=Newtonsoft.Json.Linq.JObject.Parse(garden.text);
            campusTrees=plan["trees"].ToObject<float[][]>();
            ReadCrossing(plan["foot"]);
            Resources.UnloadAsset(garden);
            var asset=Resources.Load<TextAsset>("College");
            string[] names={"W. E. B. Du Bois Library","Old Chapel","Pond walks and masonry details","Bromery Center for the Arts"};
            using(var input=new BinaryReader(new MemoryStream(asset.bytes))){
                for(int i=0;i<names.Length;i++){
                    var raw=input.ReadBytes(input.ReadInt32());
                    var buffers=DecodeSurface(raw,-3);
                    if(i==2)View137CollegeWalks(buffers,raw);
                    collegeLayers[i]=MakeLandmark(transform,names[i],buffers,out collegeMeshes[i],out _);
                }
                if(input.BaseStream.Position!=input.BaseStream.Length)throw new InvalidDataException("College model length");
            }
            Resources.UnloadAsset(asset);
            var garage=DecodeSurface(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Amherst","garage.bin")),-3);
            collegeLayers[4]=MakeLandmark(transform,"Campus Center Parking Garage",garage,out collegeMeshes[4],out _);
            StandDeckCars316();
            LoadCampus10();
        }
        // The roof is a closed exterior set. Submit parked car instances
        // directly so that neither a ground collider nor a second tile is
        // created on the service street below the deck.
        static readonly Vector2 GarageCenter=new Vector2(-1159.7f,-137.6f);
        const float GarageYaw=-.3f;
        readonly Matrix4x4[] deckCars=PlanGarageCars();
        Solid18.Part deckCars316;
        void StandDeckCars316(){
            if(!Solid18.New||fleet==null||collegeLayers[4]==null||deckCars.Length==0)return;
            // Roof cars never move or take damage; stand them under the garage landmark so they retire with it.
            deckCars316=Solid18.Load(collegeLayers[4].transform,"Garage roof cars",deckCars.Length,(home,i)=>
                fleet.StandCar316(home,Cars18.Stand(deckCars[i]),deckCars[i],Cars18.StandPaint((i*7+i/4)%12,deckCars[i])));
        }
        static Matrix4x4[] PlanGarageCars(){
            var rows=new System.Collections.Generic.List<Matrix4x4>();
            var rng=new System.Random(1984);
            float c=Mathf.Cos(GarageYaw),s=Mathf.Sin(GarageYaw);
            for(int side=-1;side<=1;side+=2)for(int i=0;i<23;i++)for(int row=0;row<=1;row++){
                float x=-29.7f+i*2.7f,z=side*(row==0?24.44f:4.1f);
                if(row==0&&side<0&&x>18||row==1&&Mathf.Abs(x)>26||rng.Next(100)>=52)continue;
                float yaw=GarageYaw+(rng.Next(2)==1?Mathf.PI:0)+.032f*((float)rng.NextDouble()-.5f);
                var p=new Vector3(GarageCenter.x+x*c-z*s,-18.195f,-GarageCenter.y-x*s-z*c);
                rows.Add(Matrix4x4.TRS(p,Quaternion.Euler(0,yaw*Mathf.Rad2Deg,0),Vector3.one));
            }
            return rows.ToArray();
        }
        void DrawGarageParking(Vector3 eye){
            bool show=eye.y>=-26&&Mathf.Abs(eye.x-GarageCenter.x)<=550&&Mathf.Abs(eye.z+GarageCenter.y)<=550;
            if(deckCars316!=null&&deckCars316.Alive){
                bool stand=show&&fleet.car10Level<0
                    &&Inside(standPlanes344,GarageCenter.x,-18.2f,-GarageCenter.y,deckCars316.root.activeSelf?49f:43f);
                if(deckCars316.root.activeSelf!=stand)deckCars316.root.SetActive(stand);
                if(!show)return;
                int start=fleet.car10Level>=0?0:deckCars316.Made;
                for(int i=start;i<deckCars.Length;i++)Parked((i*7+i/4)%12,deckCars[i],eye);
                if(stand&&Mathf.Abs(eye.x-GarageCenter.x)<85f&&Mathf.Abs(eye.z+GarageCenter.y)<85f){
                    int made=deckCars316.Made;
                    for(int i=0;i<made;i++)fleet.StandTrim316(Cars18.Stand(deckCars[i]),deckCars[i],deckCars[i].GetPosition(),eye,planes);
                }
                return;
            }
            if(!show)return;
            for(int i=0;i<deckCars.Length;i++)Parked((i*7+i/4)%12,deckCars[i],eye);
        }
        float GarageWalk(Vector2 p){
            if(p.x< -1280||p.x> -1128||p.y< -194||p.y> -130)return 0;
            var delta=p-GarageCenter;
            float u=delta.x*.9553365f-delta.y*.2955202f;
            if(u< -102||u>23.55f)return 0;
            var approach=p.x< -1173?919:2682;
            var pts=Data.roads[approach].points;
            float best=100;
            for(int i=1;i<pts.Length;i++){
                var f=pts[i]-pts[i-1];
                Vector2 d=p-pts[i-1];
                var sep=d-f*Mathf.Clamp01(Vector2.Dot(d,f)/Mathf.Max(.001f,f.sqrMagnitude));
                if(sep.sqrMagnitude<best*best)best=Mathf.Sign(sep.y)*sep.magnitude;
            }
            if(best>0&&u> -38.9f&&u< -23.5f||best<0&&u> -8)return 0;
            if(Mathf.Abs(best)<4.35f||Mathf.Abs(best)>(best>0&&u> -25?4.53f:6.23f))return 0;
            float flat=Mathf.Min(Mathf.Abs(u+37.2f)-1.84f,Mathf.Abs(u+30.3f)-6.6f);
            return best<0&&u> -34?.117f:.028f+.092f*Mathf.Clamp01(flat/1.42f);
        }
        void CollegeRange(Vector2 player){
            float d=(player-new Vector2(-1050,55)).sqrMagnitude;
            for(int i=0;i<collegeLayers.Length;i++){
                // The record models of the library, the chapel and the arts centre take over from the old set.
                if(i!=2&&i!=4&&fabric!=null&&fabric.Covers(i==0?new Vector2(-1089.15f,20.68f):i==1?new Vector2(-1067.56f,113):new Vector2(-893.8f,184.2f))){
                    if(collegeLayers[i].activeSelf)collegeLayers[i].SetActive(false);
                    continue;
                }
                float range=i==0?5250:(i==1||i==3)?2350:i==4?(collegeLayers[i].activeSelf?1170:1100):collegeLayers[i].activeSelf?590:540;
                if(collegeLayers[i].activeSelf!=(d<range*range))collegeLayers[i].SetActive(d<range*range);
            }
        }
    }
}
