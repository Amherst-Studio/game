using System.Collections;
using UnityEngine;
namespace Amherst
{
    public sealed partial class Neighborhood
    {
        internal void VerifyLiveFields(){
            var live=new System.Collections.Generic.HashSet<byte[]>();
            byte[] scratch=new byte[Aprons.Bytes];
            int checkedBytes=0,painted=0;
            void Compare(byte[] resident,byte[] file,Vector2Int key){
                if(resident==null&&file==null)return;
                if(resident==null||file==null||!live.Add(resident)||fieldPool.Contains(resident))
                    throw new System.Exception("Missing or multiply loaned surface at "+key);
                for(int i=0;i<file.Length;i++)if(resident[i]!=file[i])
                    throw new System.Exception("Stale surface at "+key+" byte "+i);
                checkedBytes+=file.Length;
            }
            foreach(var entry in active){
                var t=entry.Value.tile;
                Compare(t.walkField,Data.walks.Read(entry.Key,scratch),entry.Key);
                Compare(t.aprons,Data.aprons.Read(entry.Key,scratch),entry.Key);
                if(t.walkField!=null)painted++;
                int expected=(Data.controls.Get(entry.Key)?.length??0)/13*3;
                if((entry.Value.striping?.vertexCount??0)!=expected)
                    throw new System.Exception("Road marking upload count at "+entry.Key);
            }
            if(painted==0||active.Count!=49||fieldPool.Count>12)throw new System.Exception("Incomplete live field test");
            Debug.Log($"AMHERST live fields passed {active.Count} blocks, {painted} walks and curbs, {checkedBytes} bytes");
        }
    }
    public sealed partial class Homecoming
    {
        void VerifyStripes(){
            var loan=new Neighborhood.StripeStaging();
            var grid=new Vector3[49*49];
            int vertices=0;
            // Switch from a dense intersection to a quiet road, an empty
            // tile, an over-cap tile and then the library a second time.
            foreach(var cell in new Vector2Int[]{new(-10,-17),new(-10,-16),new(-1,7),new(4,-8),
                    new(-64,41),new(-9,-17),new(-10,-17)}){
                var o=WorldData.Origin(cell);
                for(int j=0;j<49;j++)for(int i=0;i<49;i++)
                    grid[49*j+i]=data.World(o+new Vector2(3*i,3*j));
                var a=Neighborhood.DecodePaint(data.controls.Paint(cell),cell,data);
                var b=Neighborhood.DecodePaint(data.controls.Paint(cell,loan.raw),cell,data,loan,grid);
                if(a==null){Require(b==null,"empty stripe page");continue;}
                Require(b!=null&&a.count==b.count,"stripe count");
                Require(ReferenceEquals(b,loan.cached)==(a.count<=Neighborhood.StripeStaging.Limit),"stripe cap");
                for(int i=0;i<a.count;i++){
                    if(!a.p[i].Equals(b.p[i])||!a.normals[i].Equals(b.normals[i])||
                       !a.uv[i].Equals(b.uv[i])||!a.grit[i].Equals(b.grit[i])||
                       !a.tangents[i].Equals(b.tangents[i])||a.faces[i]!=b.faces[i])
                        throw new System.Exception("Road marking mismatch at "+cell+" vertex "+i);
                }
                vertices+=a.count;
            }
            Require(loan.hits==4&&loan.reads==6,"stripe loan coverage");
            Debug.Log($"AMHERST stripe reuse passed {vertices} vertices, {loan.hits} reuses and one oversized bypass");
        }
        void FindBranch(string address){
            OpenMap();typing=true;
            foreach(char c in address)Listen(c);
            Require(results.Count>0&&results[0].name==BranchName,"library address "+address);
            FindStreet(results[0]);pin=previewPin;
            Debug.Log($"AMHERST {address} from Cherry Lane via {pin.area} {tripLength:F1}m");
            Require(selection==PinId&&tripLength>1500&&tripLength<6500&&pin.area==libraries[0].street,"library preview");
        }
        // Run after the live tests so the comparison never warms the drive.
        // Force size changes, empty material slots and one over-cap landmark.
        void VerifyMeshReuse(){
            var packet=new Neighborhood.MeshStaging();
            int total=0,reused=0,bypass=0;
            Vector3[] originalWalk=null;
            System.Collections.Generic.List<Vector3> published=null;
            foreach(var cell in new Vector2Int[]{new(-10,-17),new(-8,-17),new(4,-8),new(-3,11),new(-1,7),new(-10,-17)}){
                var gold=data.Read(cell).surfaces;
                var trial=data.Read(cell,null,packet).surfaces;
                int n=gold.vertexCount;
                Require(n==trial.vertexCount&&gold.groupCount==trial.groupCount,"mesh ranges "+cell);
                if(n>Neighborhood.MeshStaging.Limit){
                    Require(packet.requests==0&&!ReferenceEquals(trial.vertices,packet.positions),"oversize mesh retained");
                    ++bypass;
                }else Require(ReferenceEquals(trial.vertices,packet.positions),"tile missed staging");
                for(int i=0;i<n;i++){
                    if(!gold.vertices[i].Equals(trial.vertices[i])||!gold.normals[i].Equals(trial.normals[i])||
                       !gold.uv[i].Equals(trial.uv[i]))throw new System.Exception("tile vertex mismatch "+cell+" "+i);
                }
                int used=0;
                for(int j=0;j<gold.groups.Length;j++){
                    var a=gold.groups[j];var b=trial.groups[j];
                    Require(a.Count==b.Count,"stale material "+cell+" "+j);
                    for(int i=0;i<a.Count;i++)if(a[i]!=b[i]||b[i]>=n)throw new System.Exception("tile indices "+cell);
                    used+=b.Count;
                }
                Require(used==n,"incomplete mesh "+cell);
                if(published==null){
                    published=trial.walks;
                    originalWalk=published.ToArray();
                }
                reused+=packet.reused;total+=n;
                packet.Reset();
                for(int i=0;i<originalWalk.Length;i++)if(!published[i].Equals(originalWalk[i]))
                    throw new System.Exception("published walk changed");
            }
            Require(reused==4&&bypass==1,"expected four reuses and one oversized bypass");
            Debug.Log($"AMHERST mesh reuse passed {total} vertices, {reused} reuses, {bypass} bypass, {originalWalk.Length} live walk vertices");
        }
        IEnumerator BranchVisit(){
            clearDay=true;LightingPreset();
            yield return Settle();
            town.VerifyLiveFields();
            FindBranch(BranchName);page=0;
            FindBranch("8 Montague Rd");Jump(selection);
            yield return Settle(28);
            town.VerifyLiveFields();
            var f=libraries[0];
            Require(street.name==f.street&&!town.Blocked(player,.93f)&&Vector2.Distance(player,f.lane)<5,"library stop "+street.name+" "+player);
            Require(Vector2.Dot(WorldData.Direction(heading+gaze),(f.door-player).normalized)>.999f,"library view");
            yield return Shot("arrive");
            Vector2 Lot(float u,float v)=>new Vector2(-1320.66f+.999798f*u+.020096f*v,-2314.66f-.020096f*u+.999798f*v);
            Require(town.Blocked(Lot(0,0),.25f)&&town.Blocked(Lot(2,-12),.25f),"library walls");
            float Ground(float u,float v){
                var p=Lot(u,v);Require(!town.Blocked(p,.31f),"library path "+p);
                return data.Height(p)+town.WalkLift(p);
            }
            float step=Ground(-.32f,8.18f),rise=0;
            for(int i=5;i>=-1;i--){
                float top=Ground(-.32f,6.323f+i*.306f);
                Debug.Log($"AMHERST stair {i} height {top:F3} rise {top-step:F3}");
                Require(Mathf.Abs(top-(-41.67f+1.039f-(i+1)*.126f))<.006f,"tread "+i);
                rise=Mathf.Max(rise,Mathf.Abs(top-step));step=top;
            }
            Require(rise<.20f,"first riser "+rise);
            Ground(-.32f,4.67f);
            for(int i=0;i<40;i++)Ground(9.02f,7.9f-i*.25f);
            for(int i=0;i<66;i++)Ground(10.817f,-2-i*.25f);
            for(int i=0;i<40;i++)Ground(10.48f-i*.25f,-19.1f);
            for(int i=0;i<12;i++)Ground(.77f,-19.125f+i*.25f);
            VerifyStripes();VerifyMeshReuse();
            Debug.Log($"AMHERST branch passed, max step {rise:F3}m");
        }
    }
}
