using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Each six-metre square has a stable seed and fits in one 144 m
        // tile, even across negative coordinates. Reuse overlapping patches
        // during a drive and release their source reference after a jump.
        sealed class Patch {
            readonly List<(Scatter kind,LODGroup plant)> plants=new();
            public WorldData.Tile tile;
            public Vector2Int cell;
            public void Reset(Vector2Int key,WorldData.Tile source){
                cell=key;tile=source;
                foreach(var (kind,plant) in plants)kind.pool.Release(plant);
                plants.Clear();
            }
            public void Add(Scatter kind,Vector3 root,Quaternion turn,Vector3 size){
                var plant=kind.pool.Get();
                var t=plant.transform;
                t.SetPositionAndRotation(root,turn);
                t.localScale=size;
                plant.size=1/size.x; // x is always the widest axis. One world metre, as in Solid18.Reach.
                plant.gameObject.SetActive(true);
                plants.Add((kind,plant));
            }
        }
        sealed class Scatter {
            public Material mat;
            public Mesh mesh;
            public Vector3 ext;
            public UnityEngine.Pool.ObjectPool<LODGroup> pool;
        }
        GameObject roadsidePlants;
        readonly Scatter[] wild=new Scatter[3];
        readonly Patch[] patches=new Patch[121];
        static readonly Vector2 roadsideShore=new(-177,-2884);
        static int Slot(int n)=>(n%11+11)%11;
        Vector2Int grassCell;
        int roadsideLive;
        bool pendingGrass;
        void Plants(){
            if(Valley.Headless)return;
            roadsidePlants=new GameObject("Shore plants");
            roadsidePlants.transform.SetParent(transform,false);
            var paths=new[]{"Tuft","WildGrass","Bracken"};
            for(int i=0;i<paths.Length;i++){
                var scatter=wild[i]=new Scatter{mat=Lit(Resources.Load<Texture2D>(paths[i]),.15f)};
                foreach(var part in ImportMesh.Read(paths[i])){
                    if(scatter.mesh)Destroy(scatter.mesh);
                    scatter.mesh=part.mesh;
                    var v=part.mesh.vertices;var center=part.mesh.bounds.center;center.y=part.mesh.bounds.min.y;
                    for(int k=0;k<v.Length;k++)v[k]-=center;
                    part.mesh.vertices=v;part.mesh.RecalculateBounds();part.mesh.SetMipMetrics();
                    part.mesh.UploadMeshData(true);scatter.ext=part.mesh.bounds.extents;
                }
                var view=Solid18.Stand(roadsidePlants.transform,paths[i],scatter.mesh,scatter.mat,Matrix4x4.identity,
                    i==2?ShadowCastingMode.On:ShadowCastingMode.Off);
                view.gameObject.SetActive(false);
                var group=view.gameObject.AddComponent<LODGroup>();
                group.fadeMode=LODFadeMode.CrossFade;
                group.animateCrossFading=false;
                group.localReferencePoint=Vector3.zero;
                // Unity measures the fade as a fraction of this level's screen-height interval.
                float end=Solid18.Share(29);
                group.SetLODs(new[]{new LOD(end,new Renderer[]{view}){fadeTransitionWidth=(Solid18.Share(18)-end)/(1-end)}});
                // Cap idle copies of each mesh after leaving the shore (up to 80 plants per square).
                scatter.pool=new UnityEngine.Pool.ObjectPool<LODGroup>(()=>Instantiate(group,roadsidePlants.transform),
                    actionOnRelease:p=>p.gameObject.SetActive(false),actionOnDestroy:p=>Destroy(p.gameObject),
                    collectionCheck:false,maxSize:160);
            }
        }
        void RenderPlants(Camera cam){
            Vector2 eye=new Vector2(cam.transform.position.x,-cam.transform.position.z);
            // Only the shore produces plants. The 11x11 window extends at most 36 m on either axis.
            bool nearby=(eye-roadsideShore).sqrMagnitude<100*100;
            var at=nearby?Vector2Int.FloorToInt(eye/6):default;
            // A missing tile waits for a stream change. A jump can attach several tiles synchronously.
            if(grassCell!=at||pendingGrass||nearby&&(roadsideLive!=LiveCount||(StreamEvents&3)!=0)){
                roadsideLive=LiveCount;
                grassCell=at;
                pendingGrass=false;
                // Fill from the centre out. Finish a whole six-metre patch before yielding on a jump.
                double until=Time.realtimeSinceStartupAsDouble+.0005;
                for(int r=0;r<=5;r++)
                for(int j=at.y-r;j<=at.y+r;j++)for(int i=at.x-r;i<=at.x+r;i++){
                    if(Mathf.Abs(j-at.y)!=r&&Mathf.Abs(i-at.x)!=r)continue;
                    var center=new Vector2(i+.5f,j+.5f)*6;
                    // Include the half diagonal of a square in addition to the 48 m shore radius.
                    bool bank=(center-roadsideShore).sqrMagnitude<53*53;
                    var tile=bank?Tile(center):null;
                    int slot=Slot(j)*11+Slot(i);
                    if(tile==null&&patches[slot]==null)continue;
                    var patch=patches[slot]??=new Patch();
                    var key=new Vector2Int(i,j);
                    if(patch.cell==key&&patch.tile==tile)continue;
                    patch.Reset(key,tile);
                    if(tile!=null)PlantBank(patch,tile,center,i,j);
                    if(Time.realtimeSinceStartupAsDouble>=until){pendingGrass=true;return;}
                }
            }
        }
        void PlantBank(Patch patch,WorldData.Tile tile,Vector2 center,int i,int j){
            var road=Data.Nearest(tile,center);
            bool curb=road.distance-road.width<6.7f;
            var random=new System.Random(i*4062187+j*875931);
            float R()=>(float)random.NextDouble();
            for(int k=0;k<24;k++){
                var p=new Vector2(i+R(),j+R())*6;
                var c=tile.At(p);
                if(c.a==2||c.g<120||c.g<=c.r||c.g<=c.b*1.7f||RiverOpening(p)||MownField(p)||OverSchoolWalk(p))continue;
                bool shore=(p-roadsideShore).sqrMagnitude<2300;
                // A rejected sample still determines how many random draws the next one skips.
                bool border=shore||c.a==9||c.a==10||c.a==13;
                if(!border){
                    var neighbor=tile.At(p+new Vector2(2,-2));
                    border=neighbor.g<=neighbor.r;
                }
                int type=k==0&&R()>.81f&&shore?2:k<4||border&&k%3==0?1:0;
                float scale=type==2?1+R()*1.7f:type==0?2.2f+R()*1.6f:.54f+R()*.48f;
                if(c.a==5)scale*=.44f;
                float rot=360*R();
                int count=type==0?5:1;
                bool clear=shore;
                if(clear&&curb){
                    var near=Data.Nearest(tile,p);
                    clear=near.distance-near.width>(type==2?1.22f:.76f);
                }
                // A blade can cross a walk after random jitter. The field includes
                // a one-texel border, so the 17 cm offset is valid across seams.
                var field=tile.walkField;
                // Bracken is knee high and wide: it stays off the ways in.
                if(type==2&&clear){
                    float reach=Mathf.Max(wild[2].ext.x,wild[2].ext.z)*scale*1.2f;
                    var walks=active.TryGetValue(tile.cell,out var block)?block.walks:null;
                    clear=!WayBlocked(tile,p,reach);
                    if(clear&&walks!=null)for(int t=0;t+2<walks.Count&&clear;t+=3)
                        if(Mathf.Abs(walks[t].x-p.x)<14&&Mathf.Abs(-walks[t].z-p.y)<14)clear=!WalkNear(walks,t,p,reach+.4f);
                }
                // Consume the same random sequence on every visit to a patch.
                for(int q=0;q<count;q++){
                    var position=p+new Vector2(R()-.5f,R()-.5f)*.34f;
                    if(!clear)continue;
                    if(Groundwork.Paved(tile.ground,position-Origin(tile.cell),.15f))continue;
                    if(field!=null){
                        int px=1+Mathf.FloorToInt((position.x-tile.cell.x*Size)*2);
                        int py=1+Mathf.FloorToInt((position.y-tile.cell.y*Size)*2);
                        int k4=4*(py*290+px);
                        if((field[k4+1]&1)!=0||field[k4+2]>=65||field[k4+3]>=65)continue;
                    }
                    patch.Add(wild[type],Data.World(position,-.012f),Quaternion.Euler(0,rot+q*73,0),
                        new Vector3(scale*1.2f,scale*1.12f,scale));
                }
            }
        }
    }
}
