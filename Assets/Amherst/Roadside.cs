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
            public readonly List<Matrix4x4>[] plants={
                new List<Matrix4x4>(100),new List<Matrix4x4>(12),new List<Matrix4x4>(1)
            };
            public WorldData.Tile tile;
            public Vector2Int cell;
            public Bounds bounds;
            public bool empty;
            public void Reset(Vector2Int key,WorldData.Tile source){
                cell=key;tile=source;empty=true;
                foreach(var group in plants)group.Clear();
            }
            public void Add(int type,Matrix4x4 pose,Vector3 ext){
                plants[type].Add(pose);
                float w=Mathf.Abs(pose.m00)+Mathf.Abs(pose.m02);
                float r=Mathf.Max(.65f,Mathf.Max(ext.x,ext.z)*w*1.6f);
                float h=Mathf.Max(.3f,ext.y*pose.m11);
                var b=new Bounds(new Vector3(pose.m03,pose.m13+h,pose.m23),new Vector3(r,h,r)*2.2f);
                if(empty){bounds=b;empty=false;}else bounds.Encapsulate(b);
            }
        }
        sealed class Scatter {
            public Material mat;
            public Mesh mesh;
            public Vector3 ext;
            public readonly Matrix4x4[] batch=new Matrix4x4[511];
            public readonly List<Matrix4x4> shown=new List<Matrix4x4>();
            public void Collect(List<Matrix4x4> group,Vector3 eye){
                for(int i=0;i<group.Count;i++){
                    var p=group[i];
                    float dx=eye.x-p.m03,dz=eye.z-p.m23,d2=dx*dx+dz*dz;
                    if(d2>=29*29)continue;
                    if(d2>18*18)p.m11*=Mathf.SmoothStep(0,1,(29-Mathf.Sqrt(d2))/11);
                    shown.Add(p);
                }
            }
            public void Render(Camera cam,bool shadow){
                var args=new RenderParams(mat){camera=cam,shadowCastingMode=shadow?ShadowCastingMode.On:ShadowCastingMode.Off,receiveShadows=true};
                for(int i=0;i<shown.Count;i+=511){
                    int count=Mathf.Min(511,shown.Count-i);
                    shown.CopyTo(i,batch,0,count);Graphics.RenderMeshInstanced(args,mesh,0,batch,count);
                }
            }
        }
        readonly Scatter[] wild=new Scatter[3];
        readonly Patch[] patches=new Patch[121];
        readonly Patch[] ordered=new Patch[121];
        static int Slot(int n)=>(n%11+11)%11;
        Vector2Int grassCell=new Vector2Int(int.MaxValue,0);
        bool pendingGrass;
        void Plants(){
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
        void RenderPlants(Camera cam){
            Vector2 eye=new Vector2(cam.transform.position.x,-cam.transform.position.z);
            var at=Vector2Int.FloorToInt(eye/6);
            if(grassCell!=at||pendingGrass){
                grassCell=at;
                int index=0;pendingGrass=false;
                for(int j=at.y-5;j<=at.y+5;j++)for(int i=at.x-5;i<=at.x+5;i++){
                    var center=new Vector2(i+.5f,j+.5f)*6;
                    var tile=Tile(center);
                    int slot=Slot(j)*11+Slot(i);
                    var patch=ordered[index++]=patches[slot]??(patches[slot]=new Patch());
                    var key=new Vector2Int(i,j);
                    if(tile==null){pendingGrass=true;patch.Reset(key,null);continue;}
                    // 3515's two low rear stairs, south pad and public walk.
                    // Each is inside the same source tile as its grass patch.
                    bool grove=(i==22&&j>=-68&&j<=-67)||(i==23&&j==-66)||
                        (i==24&&j>=-67&&j<=-66);
                    // Village Park 3528 owns the stair triangles east of
                    // the tile seam even where the feet land to its west.
                    bool court=i>=23&&i<=29&&j>=-80&&j<=-73;
                    if(i==23&&j==-78&&!active.ContainsKey(new Vector2Int(1,-4))){
                        pendingGrass=true;patch.Reset(key,null);continue;
                    }
                    if(patch.cell==key&&patch.tile==tile)continue;
                    patch.Reset(key,tile);
                    var road=Data.Nearest(tile,center);
                    bool curb=road.distance-road.width<6.7f;
                    var random=new System.Random(i*4062187+j*875931);
                    float R()=>(float)random.NextDouble();
                    for(int k=0;k<24;k++){
                        var p=new Vector2(i+R(),j+R())*6;
                        var c=tile.At(p);
                        if(c.a==2||c.g<120||c.g<=c.r||c.g<=c.b*1.7f||RiverOpening(p)||MownField(p)||OverSchoolWalk(p))continue;
                        bool shore=(p-new Vector2(-177,-2884)).sqrMagnitude<2300;
                        bool border=shore||c.a==9||c.a==10||c.a==13;
                        if(!border){
                            var neighbor=tile.At(p+new Vector2(2,-2));
                            border=neighbor.g<=neighbor.r;
                        }
                        int type=k==0&&R()>.81f&&(shore||Valley.Off("grass9"))?2:k<4||border&&k%3==0?1:0;
                        // Near lawns have real tufts now (YardCover); the dark sprigs stay only at the shore.
                        bool sprig=type!=2&&!shore&&!Valley.Off("tufts");
                        float scale=type==2?1+R()*1.7f:type==0?2.2f+R()*1.6f:.54f+R()*.48f;
                        if(c.a==5)scale*=.44f;
                        float rot=360*R();
                        int count=type==0?5:1;
                        bool clear=true;
                        if(curb){
                            var near=Data.Nearest(tile,p);
                            clear=near.distance-near.width>(type==2?1.22f:.76f);
                        }
                        // A blade can cross a walk after random jitter. The field includes
                        // a one-texel border, so the 17 cm offset is valid across seams.
                        var field=tile.walkField;
                        // Bracken is knee high and wide: it stays off the ways in.
                        if(type==2&&clear&&!noYardTrim){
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
                            // Test only the two low rear steps, shared walk
                            // and parking. Preserve the draws and grass in
                            // the gaps, islands and under elevated decks.
                            if(court){
                                float x=position.x,z=position.y;
                                bool foot=x>140&&x<141.3f&&z> -466&&z< -464||
                                    x>146&&x<147&&z> -474&&z< -473;
                                bool path=x>153&&x<155&&z> -435&&z< -432||
                                    x>166&&x<169&&z> -476&&z< -471;
                                bool bay=x>172&&x<178&&z> -449&&z< -439;
                                if((foot||path||bay)&&WalkLift(position)>.001f)continue;
                            }
                            if(grove){
                                float x=position.x,z=position.y;
                                bool pad=x>138&&x<140&&z> -392&&z< -389;
                                bool link=x>147&&x<150&&z> -401.24f&&z< -391.6f;
                                bool step=x>135.8f&&x<136.4f&&z> -400.2f&&z< -399.5f;
                                if((pad||link||step)&&WalkLift(position)>.001f)continue;
                                // Leave a short mown approach at the right foot
                                // of 3828. Test the first riser 24 cm inwards.
                                if(x>132&&x<132.42f&&z> -404.2f&&z< -403.5f&&
                                   WalkLift(position+new Vector2(.24f,-.04f))>.001f)continue;
                            }
                            if(!sprig)patch.Add(type,Matrix4x4.TRS(Data.World(position,-.012f),Quaternion.Euler(0,rot+q*73,0),
                                new Vector3(scale*1.2f,scale*(border?1.12f:.78f),scale)),wild[type].ext);
                        }
                    }
                }
            }
            foreach(var scatter in wild)scatter.shown.Clear();
            var position3=cam.transform.position;
            foreach(var patch in ordered){
                if(patch.empty||!GeometryUtility.TestPlanesAABB(planes,patch.bounds))continue;
                for(int k=0;k<wild.Length;k++)wild[k].Collect(patch.plants[k],position3);
            }
            for(int i=0;i<wild.Length;i++)wild[i].Render(cam,i==2);
        }
    }
}
