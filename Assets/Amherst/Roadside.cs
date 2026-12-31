using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Shore plants stand still inside a 48 m disc around Zoom138Shore.
        // Each 6 m seed square fits inside one 144 m tile, so renderers are created once per tile
        // under block.root via Solid18 and culled/faded on the GPU by LODGroup.
        struct ShorePlant300 {
            public int type;
            public Matrix4x4 pose;
        }
        sealed class Scatter {
            public Material mat;
            public Mesh mesh;
            public Vector3 ext;
        }
        readonly Scatter[] wild=new Scatter[3];
        static readonly LOD[] roadsideLod300=new LOD[1];
        static readonly Renderer[] roadsideRenderers300=new Renderer[1];
        void Plants(){
            if(Valley.Headless)return;
            var paths=new[]{"Tuft","WildGrass","Bracken"};
            for(int i=0;i<paths.Length;i++){
                var scatter=wild[i]=new Scatter{mat=Lit(Resources.Load<Texture2D>(paths[i]),.15f)};
                foreach(var part in ImportMesh.Read(paths[i])){
                    scatter.mesh=part.mesh;
                    var v=part.mesh.vertices;var center=part.mesh.bounds.center;center.y=part.mesh.bounds.min.y;
                    for(int k=0;k<v.Length;k++)v[k]-=center;
                    part.mesh.vertices=v;part.mesh.RecalculateBounds();part.mesh.UploadMeshData(true);scatter.ext=part.mesh.bounds.extents;
                }
            }
        }
        static readonly Vector2 Zoom138Shore=new Vector2(-177,-2884);
        // Match the original 18 m to 29 m distance fade using a non-animated CrossFade LODGroup.
        static void RoadsideReach300(GameObject go,Renderer renderer,float fadeFrom,float far){
            var group=go.AddComponent<LODGroup>();
            var scale=go.transform.lossyScale;
            float maxScale=Mathf.Max(1e-4f,Mathf.Max(Mathf.Abs(scale.x),Mathf.Max(Mathf.Abs(scale.y),Mathf.Abs(scale.z))));
            group.fadeMode=LODFadeMode.CrossFade;
            group.localReferencePoint=Vector3.zero;
            group.size=1f/maxScale;
            float end=Solid18.Share(far);
            float startFade=Solid18.Share(fadeFrom);
            roadsideRenderers300[0]=renderer;
            roadsideLod300[0]=new LOD(end,roadsideRenderers300){
                fadeTransitionWidth=end<1f?Mathf.Clamp01((startFade-end)/(1f-end)):0f
            };
            group.SetLODs(roadsideLod300);
            roadsideRenderers300[0]=null;
            roadsideLod300[0]=default;
        }
        void StandRoadside300(Block block){
            if(!Solid18.New||wild[0]==null)return;
            var tile=block.tile;
            var cell=tile.cell;
            var origin=Origin(cell);
            // Skip every tile outside the 53 m seed radius around the shore.
            float cx=Mathf.Clamp(Zoom138Shore.x,origin.x,origin.x+Size);
            float cy=Mathf.Clamp(Zoom138Shore.y,origin.y,origin.y+Size);
            if((cx-Zoom138Shore.x)*(cx-Zoom138Shore.x)+(cy-Zoom138Shore.y)*(cy-Zoom138Shore.y)>53f*53f)return;
            var list=new List<ShorePlant300>(256);
            int i0=cell.x*24,j0=cell.y*24;
            var field=tile.walkField;
            var walks=block.walks;
            for(int j=j0;j<j0+24;j++)for(int i=i0;i<i0+24;i++){
                var center=new Vector2(i+.5f,j+.5f)*6;
                // A corner of the seed square can be 4.25 m closer than its center.
                if((center-Zoom138Shore).sqrMagnitude>53*53)continue;
                var road=Data.Nearest(tile,center);
                bool curb=road.distance-road.width<6.7f;
                var random=new System.Random(i*4062187+j*875931);
                float R()=>(float)random.NextDouble();
                for(int k=0;k<24;k++){
                    var p=new Vector2(i+R(),j+R())*6;
                    var c=tile.At(p);
                    if(c.a==2||c.g<120||c.g<=c.r||c.g<=c.b*1.7f||RiverOpening(p)||MownField(p)||OverSchoolWalk(p))continue;
                    bool shore=(p-Zoom138Shore).sqrMagnitude<2300;
                    bool border=shore||c.a==9||c.a==10||c.a==13;
                    if(!border){
                        var neighbor=tile.At(p+new Vector2(2,-2));
                        border=neighbor.g<=neighbor.r;
                    }
                    int type=k==0&&R()>.81f&&shore?2:k<4||border&&k%3==0?1:0;
                    // Grass18 covers the lawns; the dark sprigs stay only at the shore.
                    bool sprig=type!=2&&!shore;
                    float scale=type==2?1+R()*1.7f:type==0?2.2f+R()*1.6f:.54f+R()*.48f;
                    if(c.a==5)scale*=.44f;
                    float rot=360*R();
                    int count=type==0?5:1;
                    bool clear=true;
                    if(curb){
                        var near=Data.Nearest(tile,p);
                        clear=near.distance-near.width>(type==2?1.22f:.76f);
                    }
                    // Bracken is knee high and wide: it stays off the ways in.
                    if(type==2&&clear){
                        float reach=Mathf.Max(wild[2].ext.x,wild[2].ext.z)*scale*1.2f;
                        clear=!WayBlocked(tile,p,reach);
                        if(clear&&walks!=null)for(int t=0;t+2<walks.Count&&clear;t+=3)
                            if(Mathf.Abs(walks[t].x-p.x)<14&&Mathf.Abs(-walks[t].z-p.y)<14)clear=!WalkNear(walks,t,p,reach+.4f);
                    }
                    // Consume the same random sequence on every visit to a patch.
                    for(int q=0;q<count;q++){
                        var position=p+new Vector2(R()-.5f,R()-.5f)*.34f;
                        if(sprig||!clear)continue;
                        if(Groundwork.Paved(tile.ground,position-origin,.15f))continue;
                        if(field!=null){
                            int px=1+Mathf.FloorToInt((position.x-tile.cell.x*Size)*2);
                            int py=1+Mathf.FloorToInt((position.y-tile.cell.y*Size)*2);
                            int k4=4*(py*290+px);
                            if((field[k4+1]&1)!=0||field[k4+2]>=65||field[k4+3]>=65)continue;
                        }
                        var pose=Matrix4x4.TRS(Data.World(position,-.012f),Quaternion.Euler(0,rot+q*73,0),
                            new Vector3(scale*1.2f,scale*(border?1.12f:.78f),scale));
                        list.Add(new ShorePlant300{type=type,pose=pose});
                    }
                }
            }
            if(list.Count==0)return;
            var items=list.ToArray();
            block.roadside300=Solid18.Load(block.root.transform,"Shore plants",items.Length,(home,index)=>{
                ref readonly var item=ref items[index];
                var kind=wild[item.type];
                var renderer=Solid18.Stand(home,"Shore plant",kind.mesh,kind.mat,item.pose,
                    item.type==2?ShadowCastingMode.On:ShadowCastingMode.Off);
                RoadsideReach300(renderer.gameObject,renderer,18f,29f);
                return renderer.gameObject;
            });
        }
    }
}
