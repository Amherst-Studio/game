using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Amherst
{
    internal sealed partial class FolkWalks
    {
        readonly List<Vector3> vertices=new(8192),steps=new(2048);
        readonly List<int> indices=new(12288);
        readonly HashSet<Vector2Int> candidates=new();
        readonly int[] rows=new int[Side+1];
        Vector2 origin;
        static Vector2 Map(Vector3 v)=>new(v.x,-v.z);

        IEnumerator Collect(Cell cell){
            var key=cell.key;
            origin=WorldData.Origin(key);
            var centre=origin+Vector2.one*72;
            var data=game.TownData;
            var town=game.TownView;
            var tile=town.Tile(centre);
            var district=game.DistrictOf(centre);
            bool shops=Streets&&district==Valley.District.Commercial;
            cell.verges=shops||district==Valley.District.Campus||district==Valley.District.College;
            vertices.Clear();indices.Clear();candidates.Clear();
            StartSurvey(tile);

            // Keep the original seam faces. Unity clips them during the shared bake.
            for(int n=-2;n<9;n++){
                var near=key+new Vector2Int(n%3-1,n/3-1);
                var faces=n==-2?town.PondWalks(key):n==-1?Campus10.Walks(data,key,steps):town.WalkTriangles(near);
                if(faces!=null)for(int i=0;i+2<faces.Count;i+=3){
                    Triangle(faces[i],faces[i+1],faces[i+2],raised:true);
                    if((i&31)==0&&Spent)yield return null;
                }
                if(n<0)continue;
                var houses=town.Houses(near);
                if(houses==null)continue;
                for(int index=0;index<houses.Count;index++){
                    var h=houses[index];
                    var d=h.center-centre;
                    if(Mathf.Max(Mathf.Abs(d.x),Mathf.Abs(d.y))>76+h.half.magnitude)continue;
                    Boundary(cell,h,shops);
                    if(Spent)yield return null;
                }
            }
            if(data.boltwood!=null){
                var ramp=data.boltwood.contact;
                var lo=new Vector2(ramp.Left,ramp.North)-Vector2.one*.65f;
                var hi=new Vector2(ramp.Right,ramp.Toe)+Vector2.one*.65f;
                if(lo.x<origin.x+144&&lo.y<origin.y+144&&hi.x>origin.x&&hi.y>origin.y)
                    Cut(cell.geometry,(lo+hi)*.5f,hi-lo);
            }

            while(!immediate&&!handle.IsCompleted)yield return null;
            handle.Complete();
            int row=0;
            for(int i=0;i<survey.strips.Length;i++){
                var span=survey.strips[i];
                while(row<=span.z)rows[row++]=i;
                for(int x=span.x;x<span.y;){
                    // Split long runs at the terrain's 3 m grid nodes.
                    int end=Mathf.Min(span.y,(x/6+1)*6);
                    var a=origin+new Vector2(x,span.z)*.5f;
                    var b=origin+new Vector2(end,span.z)*.5f;
                    Ground(a,b,b+Vector2.up*.5f,a+Vector2.up*.5f);
                    x=end;
                }
                if((i&15)==0&&Spent)yield return null;
            }
            while(row<=Side)rows[row++]=survey.strips.Length;
            if(cell.verges&&tile.roadIds!=null)foreach(int id in tile.roadIds){
                var road=data.roads[id];
                if(road.type>1)continue;
                for(int i=1;i<road.points.Length;i++){
                    Verge(tile,road,i);
                    if(Spent)yield return null;
                }
            }
            if(vertices.Count==0)yield break;
            cell.mesh=new Mesh{name="Public walks "+key,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            cell.mesh.SetVertices(vertices);
            cell.mesh.SetTriangles(indices,0,true);
            cell.geometry.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Mesh,sourceObject=cell.mesh,
                transform=Matrix4x4.identity,area=Walkable,generateLinks=false});
        }

        // Only source geometry contributes spawn candidates. Test them against
        // the finished NavMesh, after Unity has applied clearance and exclusions.
        void Seed(Vector2 p){
            if(WorldData.Cell(p)==pending.key&&candidates.Add(Vector2Int.FloorToInt((p-origin)/1.5f)))
                pending.spots.Add(p);
        }
        void Triangle(Vector3 a,Vector3 b,Vector3 c,bool raised=false,int edge=-1){
            if(Outside(a,b,c))return;
            if(raised){
                if(!Low(a)||!Low(b)||!Low(c))return;
                Seed(Map((a+b+c)/3));
            }
            float up=Vector3.Cross(b-a,c-a).y;
            if(Mathf.Abs(up)<1e-6f)return;
            int start=vertices.Count;
            // A quad's second triangle reuses the first one's B and D.
            var (i,j,k)=edge<0?(start,start+1,start+2):(edge+1,start,edge+2);
            if(edge<0){vertices.Add(a);vertices.Add(b);vertices.Add(c);}
            else vertices.Add(b);
            indices.Add(i);indices.Add(up>0?j:k);indices.Add(up>0?k:j);
        }
        void Ground(Vector2 a,Vector2 b,Vector2 c,Vector2 d){
            var data=game.TownData;
            var va=data.World(a);var vb=data.World(b);var vc=data.World(c);var vd=data.World(d);
            int first=vertices.Count;
            Triangle(va,vb,vd);
            Triangle(vb,vc,vd,edge:vertices.Count>first?first:-1);
            Seed((a+b+c+d)*.25f);
        }
        static bool Low(float lift)=>lift>=-.3f&&lift<=.7f;
        bool Low(Vector3 v)=>Low(v.y-game.TownData.Height(Map(v)));
        bool Outside(Vector3 a,Vector3 b,Vector3 c)=>
            Mathf.Max(a.x,Mathf.Max(b.x,c.x))<=origin.x||Mathf.Min(a.x,Mathf.Min(b.x,c.x))>=origin.x+144||
            Mathf.Min(a.z,Mathf.Min(b.z,c.z))>=-origin.y||Mathf.Max(a.z,Mathf.Max(b.z,c.z))<=-origin.y-144;
        // Prefer surveyed walks within 8 metres. The row index addresses
        // sparse survey runs only while this source mesh is being assembled.
        bool NearWalk(Vector2 p){
            var local=(p-origin)*2;
            int y=Mathf.FloorToInt(local.y);
            int limit=rows[Mathf.Clamp(y+17,0,Side)];
            for(int i=rows[Mathf.Clamp(y-16,0,Side)];i<limit;i++){
                var s=survey.strips[i];
                if(s.x<=local.x+16&&s.y>local.x-16)return true;
            }
            return false;
        }
        void Verge(WorldData.Tile tile,WorldData.Road road,int i){
            var a=road.points[i-1];var b=road.points[i];
            var dir=(b-a).normalized;
            var normal=new Vector2(-dir.y,dir.x);
            int count=Mathf.CeilToInt(Vector2.Distance(a,b));
            for(int j=0;j<count;j++){
                float t0=j/(float)count,t1=(j+1)/(float)count;
                var p=Vector2.Lerp(a,b,t0);var q=Vector2.Lerp(a,b,t1);
                float u=WorldData.HalfRoad(road,i,t0),v=WorldData.HalfRoad(road,i,t1);
                for(int side=-1;side<=1;side+=2){
                    var n=normal*side;
                    var left=p+n*(u-.35f);var right=q+n*(v-.35f);
                    var mid=(left+right)*.5f;
                    if((mid-origin-Vector2.one*72).sqrMagnitude>105*105||Streets&&NearWalk(mid))continue;
                    // Check other arms, including larger roads at junctions.
                    bool Lane(Vector2 at){
                        var r=game.TownData.Nearest(tile,at);
                        return r.distance<Mathf.Max(r.width-.36f,r.width*.7f);
                    }
                    if(Lane(left)||Lane(right)||Lane(mid+n*.75f)||Lane(mid+n*1.5f))continue;
                    Ground(left,right,right+n*1.5f,left+n*1.5f);
                }
            }
        }

        void Cut(List<NavMeshBuildSource> list,Vector2 p,Vector2 size,float angle=0)=>
            Cut(list,game.TownData.World(p),new Vector3(size.x,64,size.y),angle);
        void Cut(List<NavMeshBuildSource> list,Vector3 p,Vector3 size,float angle=0){
            list.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.ModifierBox,area=Excluded,
                transform=Matrix4x4.TRS(p,Quaternion.Euler(0,angle,0),Vector3.one),size=size,generateLinks=false});
        }
        void Boundary(Cell cell,WorldData.Footprint h,bool shops){
            bool front=shops&&Mathf.Max(h.half.x,h.half.y)>=9&&Mathf.Min(h.half.x,h.half.y)>=3;
            var axis=new Vector2(h.cos,h.sin)*h.half.x;
            var across=new Vector2(-h.sin,h.cos)*h.half.y;
            // Rectangular footprints have no polygon. Preserve recessed entries
            // on surveyed footprints by following each actual wall instead.
            if(h.poly.Length==0){
                Cut(cell.geometry,h.center,h.half*2+Vector2.one*.8f,Mathf.Atan2(h.sin,h.cos)*Mathf.Rad2Deg);
                if(!front)return;
            }
            Vector2 Corner(int i)=>h.poly.Length!=0?h.poly[i]:
                h.center+(i==0||i==3?-axis:axis)+(i<2?-across:across);
            int count=h.poly.Length==0?4:h.poly.Length;
            for(int i=0;i<count;i++){
                var a=Corner(i);var b=Corner((i+1)%count);
                var d=b-a;
                if(h.poly.Length!=0)Cut(cell.geometry,(a+b)*.5f,new Vector2(d.magnitude+.8f,.8f),
                    Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
                if(!front)continue;
                var normal=new Vector2(-d.y,d.x).normalized;
                int n=Mathf.CeilToInt(d.magnitude);
                for(int j=0;j<n;j++)for(int side=-1;side<=1;side+=2){
                    var u=a+d*(j/(float)n);
                    var v=a+d*((j+1)/(float)n);
                    var outwards=normal*side;
                    var mid=(u+v)*.5f+outwards*2.25f;
                    if(!h.Contains(mid,3.4f,true)||h.Contains(mid,1.1f,true)||
                        game.TownView.Paving(mid)==1||game.TownView.Blocked(mid,.3f))continue;
                    Ground(u+outwards*1.1f,v+outwards*1.1f,v+outwards*3.4f,u+outwards*3.4f);
                }
            }
        }

        // StreetFurnish supplies the existing landmark mask, loose props,
        // benches and trees only when a block finishes furnishing.
        internal void Furnish(Cell cell,int around,byte[] solid,List<KerbsideProps.Hit> props,
            List<KerbsideProps.Placed> benches,List<Vector2> trunks){
            cell.furnished=around;
            if(!cell.mesh)return;
            cell.furniture.Clear();
            var start=WorldData.Origin(cell.key);
            if(solid!=null)for(int y=0;y<Side;y++){
                int row=(y+6)*300+6;
                for(int x=0;x<Side;){
                    if(solid[row+x]==0){x++;continue;}
                    int first=x++;
                    while(x<Side&&solid[row+x]!=0)x++;
                    // Merge identical runs in consecutive rows. Preserve
                    // gaps and concavities in the existing solid mask.
                    bool Same(int next)=>(first==0||solid[next+first-1]==0)&&(x==Side||solid[next+x]==0)&&
                        solid.AsSpan(next+first,x-first).IndexOf((byte)0)<0;
                    if(y>0&&Same(row-300))continue;
                    int height=1;
                    while(y+height<Side&&Same(row+300*height))height++;
                    Cut(cell.furniture,start+new Vector2((first+x)*.25f,(y+height*.5f)*.5f),
                        new Vector2((x-first)*.5f,height*.5f));
                }
            }
            void Block(Vector2 p,float r){
                var d=p-start-Vector2.one*72;
                if(Mathf.Abs(d.x)<=72+r&&Mathf.Abs(d.y)<=72+r)
                    Cut(cell.furniture,p,Vector2.one*(2*r));
            }
            foreach(var prop in props)Block(prop.position,prop.radius+.22f);
            foreach(var bench in benches){
                var along=new Vector2(-bench.forward.y,bench.forward.x);
                Block(bench.position+along*.65f,.55f);
                Block(bench.position-along*.65f,.55f);
            }
            foreach(var trunk in trunks)Block(trunk,.55f);
            cell.recut=true;
            changed=stale=true;
        }
    }
}
