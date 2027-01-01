using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Level = Amherst.BoltwoodSupport.Level;
using Pose = Amherst.BoltwoodSupport.Pose;

namespace Amherst {
    // OSM ways 1503488784 / 1503488785 (© OpenStreetMap contributors).
    // The survey measures the hill, not the interiors. Carry the elevation
    // at each service road's last surface node through its own gallery.
    internal sealed class ServiceTunnels {
        internal static readonly Vector2Int Cell=new Vector2Int(-12,64);
        internal const float Half=2.85f, Clear=3.35f;
        internal readonly Bore east,south;

        internal sealed class Bore {
            internal readonly int road;
            internal readonly Level level;
            internal readonly float start,lip,left,right,end,floor;
            readonly float first,center,slope;
            readonly float[] edge=new float[5];
            internal bool East=>level==Level.EastTunnel;
            internal float Along(Vector2 p)=>East?p.x:p.y;
            internal float Across(Vector2 p)=>East?p.y:p.x;
            internal Vector2 Map(float u,float v)=>East?new Vector2(u,v):new Vector2(v,u);
            internal float Center(float u)=>center+(u-first)*slope;
            internal Vector2 Axis(float u)=>Map(u,Center(u));
            internal Vector3 Point(float u,float v,float y){
                var p=Map(u,v);
                return new Vector3(p.x,y,-p.y);
            }
            internal bool Opening(Vector2 p)=>Along(p)>=start&&Along(p)<lip&&Across(p)>=left&&Across(p)<right;
            internal bool Inside(Vector2 p,float margin=0){
                float u=Along(p),v=Across(p);
                if(u<start||u>end-margin)return false;
                if(u<lip-margin)return v>=left+margin&&v<=right-margin;
                return Mathf.Abs(v-Center(u))<=Half-margin;
            }
            // Same diagonal as the approach mesh. Keep the complete survey
            // edge, including its crossfall, at the join to the ordinary road.
            internal float Height(Vector2 p){
                float t=Mathf.Clamp01((Along(p)-start)/3);
                if(t>=1)return floor;
                float v=Mathf.Clamp((Across(p)-left)/3,0,4);
                int k=Math.Min(3,(int)v);v-=k;
                return t+v<=1?edge[k]*(1-t-v)+edge[k+1]*v+floor*t:edge[k+1]*(1-t)+floor*t;
            }
            internal Pose At(Vector2 p)=>new Pose(level,p.x,p.y,Height(p));
            internal Bore(WorldData data,int id,Level which,float from,float mouth,float side){
                road=id;level=which;start=from;lip=mouth;left=side;right=side+12;
                var points=data.roads[id].points;
                first=Along(points[0]);end=Along(points[1]);center=Across(points[0]);
                if(!(first>start&&first<lip&&end>lip+28&&end<lip+50)||
                   Mathf.Abs(center-left-6)>1||Mathf.Abs(Across(points[1])-center)>2.5f||
                   WorldData.Cell(points[1])!=Cell)throw new InvalidDataException("Changed service tunnel "+id);
                slope=(Across(points[1])-center)/(end-first);
                floor=data.Height(points[0]);
                for(int i=0;i<5;i++)edge[i]=data.Height(Map(start,left+i*3));
            }
        }
        internal ServiceTunnels(WorldData data){
            // Road IDs refer to the unfiltered route table. Both cutouts
            // follow complete 3 m quads within one 144 m streaming tile.
            if(Array.IndexOf(data.spans.buried,5354)<0||Array.IndexOf(data.spans.buried,5355)<0)
                throw new InvalidDataException("Recheck buried service route indices");
            east=new Bore(data,5354,Level.EastTunnel,-1683,-1668,9324);
            south=new Bore(data,5355,Level.SouthTunnel,9291,9303,-1662);
            if(east.floor-south.floor<Clear+.35f)throw new InvalidDataException("Insufficient tunnel separation");
        }
        internal Bore For(Level level)=>level==Level.EastTunnel?east:level==Level.SouthTunnel?south:null;
        internal Bore Mouth(Vector2 p)=>east.Opening(p)?east:south.Opening(p)?south:null;

        // Paving fans never span a survey quad. Test each triangle inside
        // its own quad, leaving both the original hill and its UVs above.
        internal void Cut(GroundCut cut){
            foreach(var ids in cut.faces){
                int w=0;
                for(int i=0;i<ids.Count;i+=3){
                    Vector3 p=(cut.points[ids[i]].p+cut.points[ids[i+1]].p+cut.points[ids[i+2]].p)/3;
                    if(Mouth(new Vector2(p.x,-p.z))!=null)continue;
                    ids[w++]=ids[i];ids[w++]=ids[i+1];ids[w++]=ids[i+2];
                }
                ids.RemoveRange(w,ids.Count-w);
            }
        }
    }

    public sealed partial class Neighborhood {
        // Emit the collision faces from the same panels as the visible
        // lining. Trim and light fittings never obstruct the driving space.
        sealed class TunnelPanels {
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> faces=new List<int>();
            internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal){
                int i=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                float w=Vector3.Distance(a,b),h=Vector3.Distance(a,d);
                uv.Add(Vector2.zero);uv.Add(new Vector2(w,0));uv.Add(new Vector2(w,h));uv.Add(new Vector2(0,h));
                void Tri(int x,int y,int z){
                    Vector3 cross=Vector3.Cross(vertices[y]-vertices[x],vertices[z]-vertices[x]);
                    if(cross.sqrMagnitude<1e-10f)return;
                    faces.Add(x);
                    if(Vector3.Dot(cross,normal)>0){faces.Add(y);faces.Add(z);}
                    else{faces.Add(z);faces.Add(y);}
                }
                Tri(i,i+1,i+3);Tri(i+3,i+1,i+2);
            }
            // Road paint uses a single palette texel per pigment. The
            // metre-based UVs of concrete would sample every swatch.
            internal void Pigment(int kind){
                var sample=PaintUV(kind);
                for(int i=0;i<uv.Count;i++)uv[i]=sample;
            }
            internal Mesh Build(string name){
                var m=new Mesh{name=name,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                m.SetVertices(vertices);m.SetUVs(0,uv);m.SetTriangles(faces,0);
                m.RecalculateNormals();m.RecalculateTangents();
                return m;
            }
        }

        void AttachTunnels(Block block){
            var root=block.root.transform;
            var asphalt=new TunnelPanels();var concrete=new TunnelPanels();
            var white=new TunnelPanels();var dark=new TunnelPanels();
            var yellow=new TunnelPanels();var fixtures=new TunnelPanels();
            void Panel(ServiceTunnels.Bore b){
                const float half=ServiceTunnels.Half,h=ServiceTunnels.Clear;
                float y=b.floor,u=b.lip,last=b.end;
                Vector3 forward=b.East?Vector3.right:Vector3.back;
                Vector3 right=b.East?Vector3.back:Vector3.right;
                Vector3 At(float s,float offset,float lift)=>b.Point(s,b.Center(s)+offset,y+lift);
                Vector3 Base(float s,float v)=>b.Point(s,v,b.Height(b.Map(s,v)));
                Vector3 Land(float s,float v)=>Data.World(b.Map(s,v));
                // Each approach joins the original grid along all four edges.
                for(float s=b.start;s<u;s+=3){
                    for(float v=b.left;v<b.right;v+=3)
                        asphalt.Quad(Base(s,v),Base(s+3,v),Base(s+3,v+3),Base(s,v+3),Vector3.up);
                    for(int side=-1;side<=1;side+=2){
                        float v=side<0?b.left:b.right;
                        concrete.Quad(Base(s,v),Base(s+3,v),Land(s+3,v),Land(s,v),-side*right);
                    }
                }
                // Headwall follows the surveyed top edge in 3 m sections.
                for(float v=b.left;v<b.right;v+=3)
                    concrete.Quad(b.Point(u,v,y+h),b.Point(u,v+3,y+h),Land(u,v+3),Land(u,v),-forward);
                asphalt.Quad(At(u,-half,0),At(last,-half,0),At(last,half,0),At(u,half,0),Vector3.up);
                concrete.Quad(At(u,-half,h),At(last,-half,h),At(last,half,h),At(u,half,h),Vector3.down);
                concrete.Quad(At(last,-half,0),At(last,half,0),At(last,half,h),At(last,-half,h),-forward);
                for(int side=-1;side<=1;side+=2){
                    float wall=side*half,v=side<0?b.left:b.right;
                    concrete.Quad(At(u,wall,0),At(u,wall,h),b.Point(u,v,y+h),Base(u,v),-forward);
                    concrete.Quad(At(u,wall,0),At(last,wall,0),At(last,wall,h),At(u,wall,h),-right*side);
                    white.Quad(At(u,wall-side*.38f,.012f),At(last,wall-side*.38f,.012f),
                        At(last,wall-side*.49f,.012f),At(u,wall-side*.49f,.012f),Vector3.up);
                    // Delineators on both jambs and wall panel reveals.
                    for(float s=u;s<last-1;s+=4){
                        float w=wall-side*.012f;
                        dark.Quad(At(s,w,0),At(s+.07f,w,0),At(s+.07f,w,h),At(s,w,h),-right*side);
                        white.Quad(At(s+.08f,w,.75f),At(s+.28f,w,.75f),At(s+.28f,w,1.2f),At(s+.08f,w,1.2f),-right*side);
                    }
                    for(int k=0;k<5;k++){
                        float w=wall+side*.04f;
                        var paint=k%2==0?yellow:dark;
                        paint.Quad(At(u-.025f,w,.3f+k*.5f),At(u-.025f,w+side*.4f,.5f+k*.5f),
                            At(u-.025f,w+side*.4f,1+k*.5f),At(u-.025f,w,.8f+k*.5f),-forward);
                    }
                }
                // A narrow cap and recessed joints break up the cast headwall.
                for(int i=0;i<2;i++){
                    float z=h+.08f+i*.26f;
                    dark.Quad(At(u-.012f,-half-.54f,z),At(u-.012f,half+.54f,z),
                        At(u-.012f,half+.54f,z+.04f),At(u-.012f,-half-.54f,z+.04f),-forward);
                }
                fixtures.Quad(At(u-.025f,-.72f,h+.15f),At(u-.025f,.72f,h+.15f),
                    At(u-.025f,.72f,h+.27f),At(u-.025f,-.72f,h+.27f),-forward);
                // Backing out is intentional. The end wall is lit and striped.
                for(int k=-4;k<=3;k++){
                    float w=k*.55f;
                    var paint=(k&1)==0?yellow:dark;
                    paint.Quad(At(last-.02f,w-.25f,.65f),At(last-.02f,w+.30f,.65f),
                        At(last-.02f,w+.8f,1.55f),At(last-.02f,w+.25f,1.55f),-forward);
                }
                int count=Mathf.CeilToInt((last-u)/8);
                for(int k=0;k<count;k++){
                    float s=Mathf.Lerp(u,last,(k+.5f)/count);
                    fixtures.Quad(At(s-.14f,-.75f,h-.03f),At(s+.14f,-.75f,h-.03f),
                        At(s+.14f,.75f,h-.03f),At(s-.14f,.75f,h-.03f),Vector3.down);
                    var light=new GameObject("Service light").AddComponent<Light>().TownLight();
                    light.transform.SetParent(root,false);light.transform.position=At(s,0,h-.24f);
                    light.type=LightType.Spot;light.transform.rotation=Quaternion.LookRotation(Vector3.down,forward);
                    light.range=7;light.spotAngle=144;light.innerSpotAngle=110;
                    light.color=new Color(1,.87f,.67f);light.intensity=9;light.shadows=LightShadows.None;
                }
            }
            Panel(Data.tunnels.east);Panel(Data.tunnels.south);
            void Finish(TunnelPanels panels,string name,Material material,bool solid){
                var mesh=panels.Build(name);
                if(panels==asphalt||panels==concrete)mesh.SetMipMetrics();
                (block.bridgeMeshes??=new List<Mesh>()).Add(mesh);
                var go=Make(root,name,mesh,material);
                if(!solid)return;
                var bounds=mesh.bounds;
                u2Pending.Add(new U2Contact{owner=block,surface=go,mesh=mesh,deck=true,
                    center=new Vector2(bounds.center.x,-bounds.center.z),half=new Vector2(bounds.extents.x,bounds.extents.z)});
            }
            Finish(asphalt,"Service pavement",groundLooks[1],true);
            Finish(concrete,"Service lining",groundLooks[2],true);
            white.Pigment(0);yellow.Pigment(1);
            Finish(yellow,"Service hazard stripes",stripeFinish,false);
            block.tunnelLamp=Solid(new Color(.98f,.96f,.85f));
            block.tunnelLamp.EnableKeyword("_EMISSION");
            block.tunnelLamp.SetColor("_EmissionColor",new Color(2.4f,2.1f,1.7f));
            Finish(fixtures,"Service fixtures",block.tunnelLamp,false);
            Finish(white,"Service markings",stripeFinish,false);
            Finish(dark,"Service joints",black,false);
        }
    }
}
