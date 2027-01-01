using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using N = System.Numerics.Vector3;
using Level = Amherst.BoltwoodSupport.Level;
using SitePose = Amherst.BoltwoodSupport.Pose;

namespace Amherst {
    // The retaining walls start north of the ramp. Test the segment, since
    // both endpoints of a long step can be clear of the same wall.
    internal static class BoltwoodApproach {
        // The apron and ramp meet at grade. A parked car can straddle their
        // seam, unlike a car on the lower floor directly below the plaza.
        internal static bool AcrossMouth(BoltwoodSupport.Level a,BoltwoodSupport.Level b)=>
            (a==BoltwoodSupport.Level.Upper&&b==BoltwoodSupport.Level.Ramp)||
            (b==BoltwoodSupport.Level.Upper&&a==BoltwoodSupport.Level.Ramp);

        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        // Project actual travel to the mouth, including a car backing in.
        // Once between the walls, use the car's current position instead.
        internal static bool TooTall(BoltwoodContact edge,float x,float south,float eastSpeed,float southSpeed,
                                      float cabinTop,float clearance){
            if(!(cabinTop>clearance&&southSpeed>.2f&&south>=edge.North-14&&south<edge.Toe))return false;
            if(south<edge.North)x+=(edge.North-south)*eastSpeed/southSpeed;
            return x>edge.Left&&x<edge.Right;
        }

        internal static bool Clear(float x0,float s0,float x1,float s1,bool outside,
                                   float left,float right,float north,float toe){
            if(!Finite(x0)||!Finite(s0)||!Finite(x1)||!Finite(s1))return false;
            if(s0<north&&s1<north||s0>=toe&&s1>=toe||
               x0<left&&x1<left||x0>right&&x1>right)return true;

            // Clip the step to the length of the walls. A straight segment
            // cannot cross either wall if both clipped ends are on one side.
            double East(float x,float s){
                if(s>=north&&s<=toe)return x;
                double line=s<north?north:toe;
                return x0+((double)x1-x0)*(line-s0)/((double)s1-s0);
            }
            double a=East(x0,s0),b=East(x1,s1);
            if(a<left&&b<left||a>right&&b>right)return true;
            if(a<=left||a>=right||b<=left||b>=right)return false;
            // An ordinary plaza step must enter at the north lip. Do not
            // jump the entire opening or enter from the deck over the toe.
            return !outside||(s0<north&&s1<toe);
        }
    }

    // One immutable plan for both readers and the player. The plaza remains
    // the global height field, including directly above the lower aisles.
    internal sealed class BoltwoodGarage {
        internal static readonly Vector2Int Cell=new Vector2Int(-3,10);
        internal readonly BoltwoodSupport support=new BoltwoodSupport(true);
        internal readonly BoltwoodContact contact;
        internal readonly float[][] walls,columns;
        internal readonly List<float[]> rooms=new List<float[]>(),stalls=new List<float[]>();
        internal readonly float floor,ceiling;
        internal static BoltwoodGarage Load(string root,WorldData data){
            string file=Path.Combine(root,"boltwood.json");
            if(!File.Exists(file))return null;
            try{return new BoltwoodGarage(JObject.Parse(File.ReadAllText(file)),data);}
            catch(Exception ex){Debug.LogError("Boltwood plan rejected: "+ex.Message);return null;}
        }
        BoltwoodGarage(JObject plan,WorldData data){
            walls=plan["walls"].ToObject<float[][]>();
            columns=plan["supports"].ToObject<float[][]>();
            foreach(var pair in (JObject)plan["rooms"])rooms.Add(pair.Value.ToObject<float[]>());
            foreach(var bay in plan["stalls"])stalls.Add(bay[0].ToObject<float[]>());
            foreach(var bay in plan["accessible"])stalls.Add(bay.ToObject<float[]>());
            foreach(var rows in new IEnumerable<float[]>[]{walls,columns,rooms,stalls})
                foreach(var b in rows)if(b.Length!=4||!(b[0]<b[2]&&b[1]<b[3]&&b[0]>-350&&b[2]<-275&&b[1]>1470&&b[3]<1533))
                    throw new InvalidDataException("Invalid plan rectangle");
            var profile=plan["ramp"]["profile"].ToObject<float[][]>();
            contact=BoltwoodContact.Build(support,profile,walls,(x,s)=>data.Height(new Vector2(x,s)));
            floor=profile[1][2];
            ceiling=floor+(float)plan["design_headroom"]["metres"];
            if(ceiling!=floor+2.1336f||floor!=(float)plan["lower_height"])throw new InvalidDataException("Unexpected clearance");
        }
        internal bool Opening(Vector2 p,float margin=0)=>p.x>contact.Left-margin&&p.x<contact.Right+margin
            &&p.y>=contact.North-margin&&p.y<contact.Toe+margin;
        static bool In(float[] b,Vector2 p,float r)=>p.x>b[0]-r&&p.x<b[2]+r&&p.y>b[1]-r&&p.y<b[3]+r;
        internal bool Blocked(Vector2 p,float r,bool below){
            if(p.x< -351||p.x> -274||p.y<1464||p.y>1535)return false;
            if(p.y>=contact.North-r&&p.y<1471.14f&&
                (Mathf.Abs(p.x-contact.Left+.1524f)<.1524f+r||Mathf.Abs(p.x-contact.Right-.1524f)<.1524f+r))return true;
            if(!below){
                return Opening(p,r+.305f)&&(p.y>=contact.Toe-r||p.x<=contact.Left+r||p.x>=contact.Right-r);
            }
            foreach(var b in walls)if(In(b,p,r))return true;
            foreach(var b in columns)if(In(b,p,r))return true;
            foreach(var b in rooms)if(In(b,p,r))return true;
            return false;
        }
        internal bool Sample(Vector2 p,bool below,out SitePose pose){
            pose=default;
            if(Opening(p)){
                if(p.y<1471.14f){
                    pose=new SitePose(Level.Upper,p.x,p.y,contact.Approach(p.x,p.y,0));
                    return true;
                }
                return support.TrySample(Level.Ramp,p.x,p.y,0,out pose);
            }
            return below&&support.TrySample(Level.Lower,p.x,p.y,0,out pose);
        }
        internal static Vector3 Unity(N p)=>new Vector3(p.X,p.Y,p.Z);
        static N Numeric(Vector3 p)=>new N(p.x,p.y,p.z);
        bool Cut(Vector3 a,Vector3 b,Vector3 c,List<N> kept){
            if(Math.Min(a.x,Math.Min(b.x,c.x))>=contact.Right||Math.Max(a.x,Math.Max(b.x,c.x))<=contact.Left||
               Math.Min(a.z,Math.Min(b.z,c.z))>=-contact.North||Math.Max(a.z,Math.Max(b.z,c.z))<=-contact.Toe)return false;
            kept.Clear();
            contact.RetainUpper(Numeric(a),Numeric(b),Numeric(c),kept);
            return true;
        }
        // Barycentric weights on the source face preserve the existing UV
        // mapping, including asphalt seams and atlas coordinates.
        static Vector3 Weights(Vector3 a,Vector3 b,Vector3 c,Vector3 p){
            var ab=b-a;var ac=c-a;var n=Vector3.Cross(ab,ac);
            if(n.sqrMagnitude<1e-16f)return Vector3.right;
            float v=Vector3.Dot(Vector3.Cross(p-a,ac),n)/n.sqrMagnitude;
            float w=Vector3.Dot(Vector3.Cross(ab,p-a),n)/n.sqrMagnitude;
            return new Vector3(1-v-w,v,w);
        }
        // Reader thread, before Solid8 and BlockUpload consume the private
        // triangle vertices. Rebuild only this tile's affected faces.
        internal void CutOverlay(Neighborhood.SurfaceBuffers src){
            var kept=new List<N>();
            int count=src.vertexCount;
            var extra=new List<(Vector3 p,Vector3 n,Vector2 uv)>();
            var removed=new HashSet<int>();
            for(int k=0;k<src.groupCount;k++){
                var ids=src.groups[k];
                int write=0,end=ids.Count;
                var appended=new List<int>();
                for(int j=0;j<end;j+=3){
                    int i=ids[j],r=ids[j+1],s=ids[j+2];
                    var a=src.vertices[i];var b=src.vertices[r];var c=src.vertices[s];
                    if(!Cut(a,b,c,kept)){
                        ids[write++]=i;ids[write++]=r;ids[write++]=s;continue;
                    }
                    removed.Add(i);removed.Add(r);removed.Add(s);
                    // Store in the decoder's 0,2,1 order for subsequent readers.
                    for(int t=0;t<kept.Count;t+=3){
                        int first=count+extra.Count;
                        appended.Add(first);appended.Add(first+2);appended.Add(first+1);
                        for(int v=0;v<3;v++){
                            var p=Unity(kept[t+(v==0?0:3-v)]);
                            var w=Weights(a,b,c,p);
                            extra.Add((p,src.normals[i],src.uv[i]*w.x+src.uv[r]*w.y+src.uv[s]*w.z));
                        }
                    }
                }
                ids.RemoveRange(write,end-write);ids.AddRange(appended);
            }
            if(removed.Count==0)return;
            int total=count-removed.Count+extra.Count;
            var map=new int[count+extra.Count];
            var points=new Vector3[total];var normals=new Vector3[total];var uv=new Vector2[total];
            int at=0;
            for(int i=0;i<count;i++)if(!removed.Contains(i)){
                map[i]=at;points[at]=src.vertices[i];normals[at]=src.normals[i];uv[at++]=src.uv[i];
            }
            foreach(var e in extra){map[count++]=at;points[at]=e.p;normals[at]=e.n;uv[at++]=e.uv;}
            for(int k=0;k<src.groupCount;k++){
                var ids=src.groups[k];
                for(int j=0;j<ids.Count;j++)ids[j]=map[ids[j]];
            }
            src.vertices=points;src.normals=normals;src.uv=uv;src.vertexCount=total;
            var walks=src.walks;
            if(walks==null)return;
            src.walks=new List<Vector3>(walks.Count);
            for(int j=0;j<walks.Count;j+=3){
                if(Cut(walks[j],walks[j+1],walks[j+2],kept)){
                    foreach(var p in kept)src.walks.Add(Unity(p));
                }else for(int v=0;v<3;v++)src.walks.Add(walks[j+v]);
            }
        }
        internal Neighborhood.PaintData CutPaint(Neighborhood.PaintData src){
            if(src==null)return null;
            var kept=new List<N>();
            var output=new List<(Vector3 p,Vector2 uv,Vector3 normal)>(src.count);
            for(int j=0;j<src.count;j+=3){
                if(Cut(src.p[j],src.p[j+1],src.p[j+2],kept)){
                    foreach(var p in kept)output.Add((Unity(p),src.uv[j],src.normals[j]));
                }else for(int v=j;v<j+3;v++)output.Add((src.p[v],src.uv[v],src.normals[v]));
            }
            if(output.Count==0)return null;
            var paint=new Neighborhood.PaintData(output.Count){count=output.Count};
            for(int j=0;j<output.Count;j++){
                var e=output[j];paint.p[j]=e.p;paint.uv[j]=e.uv;paint.normals[j]=e.normal;
            }
            return paint;
        }
        internal void CutFaces(List<Neighborhood.StreetPoint> points,List<int> ids){
            var kept=new List<N>();
            int write=0,end=ids.Count;
            for(int j=0;j<end;j+=3){
                int i=ids[j],r=ids[j+1],s=ids[j+2];
                var a=points[i];var b=points[r];var c=points[s];
                if(!Cut(a.p,b.p,c.p,kept)){
                    ids[write++]=i;ids[write++]=r;ids[write++]=s;continue;
                }
                foreach(var v in kept){
                    var p=Unity(v);var w=Weights(a.p,b.p,c.p,p);
                    ids.Add(points.Count);
                    points.Add(new Neighborhood.StreetPoint{p=p,uv=a.uv*w.x+b.uv*w.y+c.uv*w.z,
                        normal=(a.normal*w.x+b.normal*w.y+c.normal*w.z).normalized,
                        tangent=a.tangent*w.x+b.tangent*w.y+c.tangent*w.z});
                }
            }
            ids.RemoveRange(write,end-write);
        }
    }

    public sealed partial class Neighborhood {
        // The regular streaming job cooks the cut grid and the driving surface
        // together. The west tile owns the whole garage, including the short
        // extension beneath its eastern neighbour.
        void BoltwoodPrepare(ReadBuffers packet){
            var garage=Data.boltwood;
            var grid=new List<StreetPoint>(packet.grid);
            var ids=new List<int>(gridIndices);
            garage.CutFaces(grid,ids);
            var points=new List<Vector3>(grid.Count+garage.contact.Vertices.Length);
            foreach(var pt in grid)points.Add(pt.p);
            foreach(int i in garage.contact.Indices)ids.Add(points.Count+i);
            foreach(var pt in garage.contact.Vertices)points.Add(BoltwoodGarage.Unity(pt));
            packet.boltwoodPoints=points;packet.boltwoodIds=ids;
            if(!Valley.Headless)foreach(var faces in packet.cut.faces)garage.CutFaces(packet.cut.points,faces);
        }
        Mesh BoltwoodGround(Block block){
            var packet=block.tile.scratch;
            var mesh=new Mesh{name="Boltwood terrain and parking"};
            mesh.SetVertices(packet.boltwoodPoints);mesh.SetTriangles(packet.boltwoodIds,0);
            packet.boltwoodPoints=null;packet.boltwoodIds=null;
            var garage=Data.boltwood;
            var root=block.root.transform;
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();
            foreach(var pt in garage.contact.Vertices){
                vertices.Add(BoltwoodGarage.Unity(pt));uv.Add(new Vector2(pt.X,-pt.Z)/144);
            }
            faces.AddRange(garage.contact.Indices);
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
                int i=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                float x=(b-a).magnitude/144,y=(d-a).magnitude/144;
                uv.Add(Vector2.zero);uv.Add(new Vector2(x,0));uv.Add(new Vector2(x,y));uv.Add(new Vector2(0,y));
                faces.Add(i);faces.Add(i+1);faces.Add(i+2);faces.Add(i);faces.Add(i+2);faces.Add(i+3);
            }
            void Box(float x,float s,float xmax,float end,float low,float high){
                var a=new Vector3(x,low,-s);var b=new Vector3(xmax,low,-s);
                var c=new Vector3(xmax,low,-end);var d=new Vector3(x,low,-end);
                var up=Vector3.up*(high-low);
                Face(a,b,b+up,a+up);Face(b,c,c+up,b+up);Face(c,d,d+up,c+up);Face(d,a,a+up,d+up);
                Face(a+up,b+up,c+up,d+up);Face(d,c,b,a);
                var collider=root.gameObject.AddComponent<BoxCollider>();
                collider.center=(a+c+up)*.5f;collider.size=new Vector3(xmax-x,high-low,end-s);
            }
            float bottom=garage.floor,roof=garage.ceiling;
            void Pier(float[] b)=>Box(b[0],b[1],b[2],b[3],bottom,roof);
            for(int i=0;i<5;i++)Pier(garage.walls[i]);
            foreach(var b in garage.columns)Pier(b);
            foreach(var b in garage.rooms)Pier(b);
            Box(garage.walls[0][0],garage.contact.Toe,garage.walls[1][2],garage.walls[2][3],roof,roof+.1f);
            // Raised edges keep the plaza traffic above the opening. Follow
            // the local grade in short sections along the retaining walls.
            for(int i=5;i<7;i++){
                var b=garage.walls[i];
                for(float s=garage.contact.North;s<b[3];s+=3){
                    float end=Mathf.Min(s+3,b[3]);
                    float top=Data.Height(new Vector2((b[0]+b[2])*.5f,(s+end)*.5f))+.9f;
                    Box(b[0],s,b[2],end,bottom,top);
                }
            }
            float lip=garage.contact.Toe;
            Box(garage.contact.Left,lip,garage.contact.Right,lip+.3f,roof,Data.Height(new Vector2(-309.4f,lip))+.9f);
            if(Valley.Headless)return mesh;
            InteriorVolume.Parking(root,garage);
            var shell=block.boltwoodShell=new Mesh{name="Boltwood concrete",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            shell.SetVertices(vertices);shell.SetUVs(0,uv);shell.SetTriangles(faces,0);
            shell.RecalculateNormals();shell.RecalculateTangents();
            shell.SetMipMetrics();
            Make(root,"Boltwood garage",shell,groundLooks[2]).GetComponent<MeshRenderer>().AisleLight(true);
            // Reuse the road paint for the two sides of each marked bay.
            vertices.Clear();uv.Clear();faces.Clear();
            foreach(var bay in garage.stalls){
                var a=new Vector3(bay[0],bottom+.008f,-bay[1]);
                var b=new Vector3(bay[2],bottom+.008f,-bay[3]);
                if(b.x-a.x>a.z-b.z){
                    var far=new Vector3(b.x,a.y,a.z);var near=new Vector3(a.x,b.y,b.z);
                    var line=Vector3.back*.075f;
                    Face(a,far,far+line,a+line);Face(near-line,b-line,b,near);
                    continue;
                }
                var edge=Vector3.right*.075f;
                Face(a,a+edge,new Vector3(a.x,b.y,b.z)+edge,new Vector3(a.x,b.y,b.z));
                Face(new Vector3(b.x,a.y,a.z)-edge,new Vector3(b.x,a.y,a.z),b,b-edge);
            }
            var paint=block.boltwoodPaint=new Mesh{name="Boltwood stalls",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            for(int i=0;i<uv.Count;i++)uv[i]=PaintUV(0);
            paint.SetVertices(vertices);paint.SetUVs(0,uv);paint.SetTriangles(faces,0);
            paint.RecalculateNormals();
            var stalls=Make(root,"Boltwood stalls",paint,stripeFinish).GetComponent<MeshRenderer>();
            stalls.AisleLight(true);
            stalls.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach(float s in new[]{1503.144f,1521.432f})
                for(int i=0;i<6;i++){
                    var lamp=new GameObject("Boltwood aisle light").AddComponent<Light>();
                    lamp.transform.SetParent(root,false);
                    lamp.transform.localPosition=new Vector3(-341+11*i,roof-.16f,-s);
                    lamp.type=LightType.Spot;lamp.transform.localRotation=Quaternion.Euler(90,0,0);
                    lamp.spotAngle=153;lamp.innerSpotAngle=125;lamp.range=10;lamp.intensity=4;
                    lamp.shadows=LightShadows.None;
                    lamp.GetUniversalAdditionalLightData().renderingLayers=LitMesh.Aisle;
                }
            return mesh;
        }
    }

    public sealed partial class Homecoming {
        // The player's car and walker can be on opposite levels. Track the active
        // renderers while below so dismounts and pooled parts lose just the aisle bit.
        readonly List<Renderer> boltwoodParts=new();
        HashSet<Renderer> boltwoodLit=new(),boltwoodNext=new();
        void BoltwoodReceivers(){
            void Include(Transform root){
                if(!root||!root.gameObject.activeInHierarchy)return;
                root.GetComponentsInChildren(false,boltwoodParts);
                foreach(var part in boltwoodParts){
                    boltwoodNext.Add(part);
                    part.AisleLight(true);
                }
                boltwoodParts.Clear();
            }
            if(BoltwoodCarBelow&&CarInterior==BoltwoodLayer)Include(car);
            if(walking&&boltwoodPose.Surface is Level.Ramp or Level.Lower)Include(walker);
            foreach(var guest in coop16Guests){
                if(guest==null)continue;
                if(guest.shell&&BoltwoodAisle(guest.shell.position))Include(guest.shell);
                if(guest.rig!=null&&BoltwoodAisle(guest.at))Include(guest.rig.body);
            }
            foreach(var part in boltwoodLit)if(part&&!boltwoodNext.Contains(part))part.AisleLight(false);
            boltwoodLit.Clear();
            (boltwoodLit,boltwoodNext)=(boltwoodNext,boltwoodLit);
        }

        // Fleet and peer draws carry a world pose rather than a support level.
        internal static bool BoltwoodAisle(Vector3 at){
            var world=Game?.data;
            var garage=world?.boltwood;
            if(garage==null||at.y>=garage.ceiling)return false;
            var p=new Vector2(at.x,-at.z);
            if(!garage.Sample(p,true,out var pose))return false;
            // The cut ramp has no upper surface. Else use the nearer of the two decks.
            return pose.Surface==Level.Ramp||pose.Surface==Level.Lower&&
                Mathf.Abs(at.y-pose.Height)<Mathf.Abs(at.y-world.Height(p));
        }

        const int BoltwoodLayer=-2;
        SitePose boltwoodPose,boltwoodSafe;
        float boltwoodBearing;
        bool BoltwoodBelow=>boltwoodPose.Surface==Level.Lower||boltwoodPose.Surface==Level.Ramp||
            boltwoodPose.Surface==Level.EastTunnel||boltwoodPose.Surface==Level.SouthTunnel;
        bool BoltwoodCarBelow=>walking?boltwoodParked:BoltwoodBelow;
        bool BoltwoodAt(Vector2 p,out SitePose pose)=>
            InteriorAt(p,BoltwoodBelow?InteriorLayer(boltwoodPose.Surface):0,out pose);
        void BoltwoodPlace(Vector2 p,int layer){
            boltwoodPose=boltwoodSafe=default;
            InteriorAt(p,layer,out boltwoodPose);
            boltwoodParked=BoltwoodBelow;
        }
        // Keep a level per actor. The mouth is the only road connection.
        bool BoltwoodStep(Vector2 p,out SitePose next){
            next=default;
            if(data.tunnels!=null){
                var bore=data.tunnels.For(boltwoodPose.Surface);
                if(bore!=null)return TunnelStep(p,bore,false,out next);
                if(WorldData.Cell(p)==ServiceTunnels.Cell&&data.tunnels.Mouth(p) is ServiceTunnels.Bore entering)
                    return TunnelStep(p,entering,true,out next);
            }
            var g=data.boltwood;
            if(g==null)return true;
            var edge=g.contact;
            bool outside=boltwoodPose.Surface==Level.Invalid;
            float x=outside?player.x:boltwoodPose.East;
            float south=outside?player.y:boltwoodPose.South;
            if(!BoltwoodApproach.Clear(x,south,p.x,p.y,outside,edge.Left,edge.Right,edge.North,edge.Toe))return false;
            if(outside&&!g.Opening(p))return true;
            var from=outside?new SitePose(Level.Upper,x,south,data.Height(player)):boltwoodPose;
            float upper=g.contact.Approach(p.x,p.y,data.Height(p));
            if(!g.support.TryMove(from,p.x,p.y,upper,out next))return false;
            if(next.Surface==Level.Upper){
                if(g.Opening(p)&&p.y>=1471.14f)return false;
                if(!g.Opening(p))next=default;
            }
            return true;
        }
        bool BoltwoodFootBlocked(Vector2 p,float margin){
            var g=data.boltwood;
            if(!BoltwoodStep(p,out var next))return true;
            if(data.tunnels?.For(next.Surface) is ServiceTunnels.Bore bore)return !bore.Inside(p,margin);
            return g!=null&&g.Blocked(p,margin,next.Surface==Level.Ramp||next.Surface==Level.Lower);
        }
        bool BoltwoodDoorBlocked(Vector2 p){
            if(BoltwoodFootBlocked(p,.32f))return true;
            return !BoltwoodAt(p,out _)&&town.Blocked(p,.3f);
        }
        bool boltwoodHeightWarned;
        const string BoltwoodHeight="    /    7 ft clearance    /    Vehicle too tall";
        const string BoltwoodWarning="Boltwood parking"+BoltwoodHeight;
        bool BoltwoodWarningActive=>!walking&&boltwoodHeightWarned&&Time.unscaledTime<toastUntil&&toast==BoltwoodWarning;
        void BoltwoodHeadroom(){
            var g=data.boltwood;
            if(g==null||drive10OnPad||crash8CabinBox==null)return;
            var edge=g.contact;
            if(player.y<edge.North-16||player.y>=edge.Toe||player.x<edge.Left-14||player.x>edge.Right+14){
                boltwoodHeightWarned=false;
                return;
            }
            var velocity=chassis.linearVelocity;
            float top=crash8CabinBox.center.y+crash8CabinBox.size.y*.5f;
            if(top<=g.ceiling-g.floor||velocity.z>.5f)boltwoodHeightWarned=false;
            if(!BoltwoodApproach.TooTall(edge,player.x,player.y,velocity.x,-velocity.z,top,g.ceiling-g.floor))return;
            // A slow approach can take longer than the initial four seconds.
            // Extend only our own warning. Let arrival and other messages finish.
            if(boltwoodHeightWarned&&Time.unscaledTime<toastUntil){
                if(toast==BoltwoodWarning)toastUntil=Math.Max(toastUntil,Time.unscaledTime+1);
                return;
            }
            boltwoodHeightWarned=true;
            Tell(BoltwoodWarning,4);
        }
        void BoltwoodRemember(float y){
            BoltwoodHeadroom();
            if(!BoltwoodBelow){boltwoodSafe=default;return;}
            if(Mathf.Abs(y-boltwoodPose.Height)>.35f||Vector3.Dot(chassis.rotation*Vector3.up,Vector3.up)<.95f)return;
            foreach(var tire in tires)if(!tire.isGrounded)return;
            var dir=WorldData.Direction(heading);
            var tunnel=data.tunnels?.For(boltwoodPose.Surface);
            for(int i=-1;i<=1;i++){
                var p=player+dir*(i*1.25f);
                if(tunnel!=null?!tunnel.Inside(p,1.36f):data.boltwood.Blocked(p,1.36f,true))return;
            }
            boltwoodSafe=boltwoodPose;boltwoodBearing=heading;
        }
        bool BoltwoodRecover(){
            if(!BoltwoodBelow)return false;
            if(walking){
                if(m10HasSafe)Move10Restore("garage");
                return true;
            }
            var g=data.boltwood;
            SitePose safe;
            if(data.tunnels?.For(boltwoodPose.Surface) is ServiceTunnels.Bore bore){
                safe=boltwoodSafe.Surface==bore.level?boltwoodSafe:bore.At(bore.Axis(bore.start+4));
                if(boltwoodSafe.Surface!=bore.level)boltwoodBearing=WorldData.Heading(bore.Axis(bore.end)-bore.Axis(bore.start));
            }else if(!g.support.TryRecover(boltwoodSafe,0,out safe)){
                ParkPhysics();speed=0;
                Tell("No clear parking position yet");return true;
            }
            ParkPhysics();player=lastPose=new Vector2(safe.East,safe.South);
            boltwoodPose=safe;heading=yaw=boltwoodBearing;speed=0;cruise=false;
            Pose(1);return true;
        }
        Vector3 BoltwoodPosition(Vector2 p,Overpasses.Deck road,float lift){
            if(CarSite(p,out var pose))
                return new Vector3(p.x,pose.Height+lift,-p.y);
            return data.spans.Position(p,road,lift);
        }
        Quaternion BoltwoodRotation(Vector2 p,float bearing,Overpasses.Deck road){
            if(!CarSite(p,out _))return data.spans.Rotation(p,bearing,road);
            var f=WorldData.Direction(bearing);var r=new Vector2(-f.y,f.x);
            Vector3 Axis(Vector2 v)=>BoltwoodPosition(p+v,null,0)-BoltwoodPosition(p-v,null,0);
            var forward=Axis(f);
            return Quaternion.LookRotation(forward,Vector3.Cross(forward,Axis(r)));
        }
        // Use the surveyed lift lobby's south landing. Keep the car on
        // its own level when the player returns to the plaza on foot.
        void BoltwoodLift(){
            var g=data.boltwood;
            if(g==null||!walking||Move10Busy||aboard14||rooms19Room!=null)return;
            // Leave 0.61 m to the angled south wall for the 0.32 m landing check.
            var plaza=new Vector2(-314.90f,1514.5f);
            var lobby=new Vector2(-312.9f,1513.4f);
            var landing=BoltwoodBelow?lobby:plaza;
            if((player-landing).sqrMagnitude>1.6f*1.6f)return;
                Tell(BoltwoodBelow?"{Use}   Lift to plaza":"{Use}   Lift to parking",.4f);
            if(!I1Tap(Cmd.Interact))return;
            bool down=!BoltwoodBelow;
            landing=down?lobby:plaza;
            if((down?g.Blocked(landing,.32f,true):town.Blocked(landing,.32f))||
                down==boltwoodParked&&InParkedCar(landing)){Tell("Lift landing blocked");return;}
            player=lastPose=landing;floor=null;
            g.Sample(player,down,out boltwoodPose);
            if(Move10On)Move10Begin();
            Pose(1);
        }
    }
}
