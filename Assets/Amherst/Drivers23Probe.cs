#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;
using Debug=UnityEngine.Debug;

// -drivers23Probe (with -amherstTest -detail). PROBE PASS / PROBE FAIL lines:
//   fit    every body in every car and seat, against the car's own shell and glass
//   count  moving cars without a driver within 50 m (must be 0), pose drift, cost
// and pictures (AMHERST_OUTPUT) of one car at 10, 25, 50 and 80 m, by day and night.
namespace Amherst
{
    public sealed partial class Neighborhood {
        internal bool Driver191Submitted(Vector3 at)=>fleet.Driver191Submitted(at);
        sealed partial class StreetFleet {
            internal bool Driver191Submitted(Vector3 at){
                for(int i=0;i<paint165Count;i++)if((paint165Bodies[i]-at).sqrMagnitude<=1)return true;
                return false;
            }
        }
    }

    internal sealed class Drivers23Host : MonoBehaviour
    {
        bool begun;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot23(){
            if(!Valley.Has("-drivers23Probe"))return;
            var go=new GameObject("Drivers23Probe");
            DontDestroyOnLoad(go);
            go.AddComponent<Drivers23Host>();
        }
        void Update(){
            var game=Homecoming.Game;
            if(begun||game==null||!game.Side15Alive||Valley.Frame<60)return;
            begun=true;
            game.StartCoroutine(game.Drivers23Probe());
        }
    }

    public sealed partial class Homecoming
    {
        static void Drivers23Line(bool pass,string what)=>Debug.Log((pass?"PROBE PASS drivers23 ":"PROBE FAIL drivers23 ")+what);

        // Triangles of one car in a grid across the two axes a ray does not run along.
        sealed class Grid23 {
            readonly Dictionary<long,List<int>> cells=new Dictionary<long,List<int>>();
            readonly List<Vector3> points=new List<Vector3>();
            readonly int axis,a,b;const float Cell23=.1f;
            public Grid23(int along,params Mesh[] meshes){
                axis=along;a=(along+1)%3;b=(along+2)%3;
                foreach(var mesh in meshes){
                    var v=mesh.vertices;var t=mesh.triangles;
                    for(int k=0;k+2<t.Length;k+=3){
                        int at=points.Count;
                        Vector3 p=v[t[k]],q=v[t[k+1]],r=v[t[k+2]];
                        points.Add(p);points.Add(q);points.Add(r);
                        var lo=Vector3.Min(p,Vector3.Min(q,r));var hi=Vector3.Max(p,Vector3.Max(q,r));
                        for(int i=Mathf.FloorToInt(lo[a]/Cell23);i<=Mathf.FloorToInt(hi[a]/Cell23);i++)
                            for(int j=Mathf.FloorToInt(lo[b]/Cell23);j<=Mathf.FloorToInt(hi[b]/Cell23);j++){
                                long key=i*100000L+j;
                                if(!cells.TryGetValue(key,out var list))cells[key]=list=new List<int>();
                                list.Add(at);
                            }
                    }
                }
            }
            // Distance to the first triangle from p towards +axis or -axis; -1: nothing there.
            public float Hit(Vector3 p,float sign){
                if(!cells.TryGetValue(Mathf.FloorToInt(p[a]/Cell23)*100000L+Mathf.FloorToInt(p[b]/Cell23),out var list))return -1;
                float best=-1;
                var way=Vector3.zero;way[axis]=sign;
                foreach(int at in list){
                    Vector3 v0=points[at],e1=points[at+1]-v0,e2=points[at+2]-v0,h=Vector3.Cross(way,e2);
                    float det=Vector3.Dot(e1,h);
                    if(Mathf.Abs(det)<1e-9f)continue;
                    var s=p-v0;float u=Vector3.Dot(s,h)/det;
                    if(u<0||u>1)continue;
                    var q=Vector3.Cross(s,e1);float w=Vector3.Dot(way,q)/det;
                    if(w<0||u+w>1)continue;
                    float d=Vector3.Dot(e2,q)/det;
                    if(d>=0&&(best<0||d<best))best=d;
                }
                return best;
            }
        }

        // A panel seam can split the rays. One neighbor along the car must back up both hits.
        // Never step across or up: that would carry a point from outside an intact panel back in.
        static bool Drivers232Seam(Vector3 p,Grid23 upward,Grid23 sideways){
            for(int sign=-1;sign<=1;sign+=2){
                var q=p;
                q.z+=sign*.015f;
                if(upward.Hit(q,1)>=0&&sideways.Hit(q,q.x<0?-1:1)>=0)return true;
            }
            return false;
        }

        // A roof at y = 2 and a panel on either side at x = 1 and -1, 2.2 high. The panels are parted from z = open to z = shut.
        static Grid23[] Drivers232Shell(float open,float shut,float roofEnd=1){
            var v=new List<Vector3>();var t=new List<int>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
                int n=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            void Side(float x,float from,float to){
                if(to>from)Quad(new Vector3(x,0,from),new Vector3(x,2.2f,from),new Vector3(x,2.2f,to),new Vector3(x,0,to));
            }
            Quad(new Vector3(-1.2f,2,-1),new Vector3(1.2f,2,-1),new Vector3(1.2f,2,roofEnd),new Vector3(-1.2f,2,roofEnd));
            for(int sign=-1;sign<=1;sign+=2){Side(sign,-1,open);Side(sign,shut,1);}
            var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(t,0);
            var grids=new[]{new Grid23(1,mesh),new Grid23(0,mesh)};
            Destroy(mesh);
            return grids;
        }
        // The point misses the shell. Does the seam rule take it back in?
        static bool Drivers232Taken(Grid23[] shell,Vector3 p,ref int missed){
            if(shell[0].Hit(p,1)<0||shell[1].Hit(p,p.x<0?-1:1)<0)missed++;
            return Drivers232Seam(p,shell[0],shell[1]);
        }
        static void Drivers232Controls(){
            var whole=Drivers232Shell(1,1);
            int tried=0,missed=0,hidden=0;
            foreach(int sign in new[]{-1,1})foreach(float z in new[]{-.5f,0,.37f}){
                foreach(float through in new[]{.005f,.01f,.02f}){
                    tried++;if(Drivers232Taken(whole,new Vector3(sign*(1+through),1,z),ref missed))hidden++;
                }
                tried++;if(Drivers232Taken(whole,new Vector3(sign*.5f,2.01f,z),ref missed))hidden++;
            }
            Drivers23Line(missed==tried&&hidden==0,$"negative control intact shell: {tried} points through doors and roof, missed {missed}, hidden by the seam rule {hidden}");
            var seam=Drivers232Shell(-.002f,.002f);
            int inside=0,outside=0,hole=0,split=0;
            bool found=Drivers232Taken(seam,new Vector3(.95f,1,0),ref inside)&&Drivers232Taken(seam,new Vector3(-.95f,1,0),ref inside);
            bool beyond=Drivers232Taken(seam,new Vector3(1.01f,1,0),ref outside);
            // Wider than the step: a real hole. Then a roof and a panel that no single neighbor meets together.
            bool wide=Drivers232Taken(Drivers232Shell(-.02f,.02f),new Vector3(.95f,1,0),ref hole);
            bool mixed=Drivers232Taken(Drivers232Shell(-1,.001f,0),new Vector3(.5f,1,.0005f),ref split);
            Drivers23Line(found&&inside==2,$"positive control 4 mm seam: points 5 cm inside either door recovered {found}, raw misses {inside}");
            Drivers23Line(!beyond&&!wide&&!mixed&&outside==1&&hole==1&&split==1,
                $"negative control at gaps: 1 cm outside a seam {beyond}, 4 cm hole {wide}, hits from different neighbors {mixed} (all must be False)");
        }

        // A stand-in seat on an empty cache, before its donor was fitted: a correction has to reach that very seat.
        void Drivers339Cold(Figure23[] people){
            var fits=(Vector2[])fit23.Clone();var known=(bool[])fitted23.Clone();
            for(int type=0;type<Types23;type++){
                int donor=Cars18.Have21(type);
                if(donor==type)continue;
                for(int s=0;s<3;s++){
                    var seat=(Seat23)s;
                    int tried=0,moved=0,settled=0,leaked=0;
                    for(int body=0;body<folk9Bodies;body++){
                        System.Array.Clear(fit23,0,fit23.Length);System.Array.Clear(fitted23,0,fitted23.Length);
                        if(!Drivers23Seat(type,seat,body,out var before,out _))continue;
                        tried++;
                        int slot=(type*3+s)*Police28Bodies+body,other=(donor*3+s)*Police28Bodies+body;
                        fitting23=slot;fit23[slot].x=.035f;
                        Drivers23Seat(type,seat,body,out var after,out _);
                        if(Mathf.Abs(after.z-before.z-.035f)<.0001f)moved++;
                        fitting23=-1;fit23[slot]=default;
                        var g=people[body];
                        g.root.gameObject.SetActive(true);
                        Drivers23Pose(g,type,seat);
                        g.root.gameObject.SetActive(false);
                        if(fitted23[slot])settled++;
                        if(fitted23[other]||fit23[other]!=default)leaked++;
                    }
                    if(tried==0)continue;
                    Drivers23Line(moved==tried&&settled==tried&&leaked==0,
                        $"cold fit stand-in {type}->{donor} {seat}: bodies {tried}, correction applied {moved}, settled {settled}, written to the donor {leaked}");
                }
            }
            fits.CopyTo(fit23,0);known.CopyTo(fitted23,0);
        }

        void Drivers23Fit(){
            Drivers232Controls();
            var store=new GameObject("Drivers23 fit").transform;
            var shape=new Mesh();
            var people=new Figure23[folk9Bodies];
            for(int body=0;body<folk9Bodies;body++){
                var go=new GameObject("fit "+body);go.transform.SetParent(store,false);
                people[body]=new Figure23{root=go.transform,body=body,rig=new CastRig(folk9Prefabs[body],go.transform,body)};
                people[body].rig.body.gameObject.SetActive(true);
            }
            Drivers339Cold(people);
            for(int type=0;type<Types23;type++){
                var c=Cars18.Body(type);
                town.Rival18(Cars18.Have21(type),out var panes,out _);
                var shell=town.Street13Shell(type);
                var upward=new Grid23(1,shell,panes);var sideways=new Grid23(0,shell,panes);
                for(int s=0;s<3;s++){
                    var seat=(Seat23)s;
                    if(type==Rally21.Quabbin&&seat==Seat23.Passenger)CheckSeat(seat,true);
                    CheckSeat(seat,false);
                }
                void CheckSeat(Seat23 seat,bool control){
                    bool pushed=false;
                    float clear=9,hand=0,out_=0;int checkedPoints=0,through=0,poses=0,worst=-1;float worstOut=-1;
                    for(int body=0;body<folk9Bodies;body++){
                        if(!Drivers23Seat(type,seat,body,out _,out _))continue;
                        var g=people[body];poses++;
                        g.root.gameObject.SetActive(true);
                        Drivers23Pose(g,type,seat);
                        var skin=g.rig.person.skin;
                        if(control&&body==6){
                            var shoulder=g.rig.right.upper;
                            var rest=shoulder.localPosition;
                            try{
                                shoulder.position+=Vector3.right*.5f;
                                skin.BakeMesh(shape,true);
                                pushed=true;
                            }finally{shoulder.localPosition=rest;}
                        }else skin.BakeMesh(shape,true);
                        var v=shape.vertices;var weights=skin.sharedMesh.boneWeights;var bones=skin.bones;
                        var pose=skin.transform.localToWorldMatrix;
                        float headY=g.rig.head.position.y;
                        int raw=0,recovered=0,seen=0,carried=0,masked=0;
                        var frame=Quaternion.Euler(Mathf.Atan2(c.wheelAxis[1],-c.wheelAxis[2])*Mathf.Rad2Deg,0,0);
                        for(int i=0;i<v.Length;i+=3){
                            var p=pose.MultiplyPoint3x4(v[i]);
                            seen++;
                            float up=upward.Hit(p,1),across=sideways.Hit(p,p.x<0?-1:1);
                            if(up<0||across<0){
                                raw++;
                                if(Drivers232Seam(p,upward,sideways))recovered++;
                            }
                            else if(type==Rally21.Quabbin&&seat==Seat23.Passenger&&!control){
                                // The same rule on the real door: carry the point 1 cm past its last panel.
                                var q=p;float way=p.x<0?-1:1,d=across;
                                for(int layer=0;layer<16&&d>=0;layer++){q.x+=way*(d+.0005f);d=sideways.Hit(q,way);}
                                q.x+=way*.0095f;
                                if(d<0){carried++;if(Drivers232Seam(q,upward,sideways))masked++;}
                            }
                            if(p.y>headY&&up>=0)clear=Mathf.Min(clear,up);
                            if(p.y>headY&&up<0)clear=Mathf.Min(clear,-1);
                            if(seat==Seat23.Driver&&i<weights.Length){
                                string bone=bones[weights[i].boneIndex0].name;
                                if(bone.StartsWith("thigh")||bone.StartsWith("calf")){
                                    var q=Quaternion.Inverse(frame)*(p-c.Wheel);
                                    if(Mathf.Abs(q.z)<.03f&&new Vector2(q.x,q.y).magnitude<c.wheelSize+.02f)through++;
                                }
                            }
                        }
                        int outside=raw-recovered;
                        Debug.Log($"AMHERST drivers23 {(control?"control":"normal")} {c.name} {seat} body {body}: samples {seen}, raw misses {raw}, recovered seams {recovered}, remaining outside {outside}");
                        if(carried>0)Debug.Log($"AMHERST drivers23 real door {c.name} {seat} body {body}: {carried} points moved 1 cm past the last panel, hidden by the seam rule {masked}");
                        checkedPoints+=seen;out_+=outside;
                        float share=outside/(float)Mathf.Max(1,seen);
                        if(share>worstOut){worstOut=share;worst=body;}
                        if(seat==Seat23.Driver)foreach(var side in new[]{g.rig.left,g.rig.right}){
                            var q=Quaternion.Inverse(frame)*(side.digits[2,0].position-c.Wheel);
                            float ring=new Vector2(new Vector2(q.x,q.y).magnitude-c.wheelSize,q.z).magnitude;
                            hand=Mathf.Max(hand,ring);
                        }
                        g.root.gameObject.SetActive(false);
                    }
                    if(poses==0&&!control)return;
                    float part=out_*100/Mathf.Max(1,checkedPoints);
                    bool inside=part<.5f;
                    if(control){
                        Drivers23Line(pushed&&!inside,System.FormattableString.Invariant(
                            $"negative control {c.name} {seat}: body 6 shoulder out 50 cm, outside shell {part:F2} %, expected fit to fail"));
                        return;
                    }
                    Drivers23Line(clear>=.03f&&inside&&through==0&&hand<=.07f,System.FormattableString.Invariant(
                        $"fit {c.name} {seat}: bodies {poses}, head under roof {clear*100:F1} cm, outside shell {part:F2} % (worst body {worst}: {worstOut*100:F2} %), legs through wheel {through}, hand to rim {hand*100:F1} cm"));
                }
            }
            Destroy(shape);Destroy(store.gameObject);
        }

        // Is anybody drawn within reach of this car?
        bool Drivers23In(Matrix4x4 car,Vector3 at){
            var local=car.inverse.MultiplyPoint3x4(at);
            return Mathf.Abs(local.x)<1.05f&&Mathf.Abs(local.z)<3&&local.y>0&&local.y<2.5f;
        }
        static bool Driver191Visible(Renderer r)=>r&&r.enabled&&r.gameObject.activeInHierarchy&&!r.forceRenderingOff;
        bool Drivers23Somebody(Matrix4x4 car){
            foreach(var g in figures23)if(g!=null&&Driver191Visible(g.rig.person.skin)&&Drivers23In(car,g.rig.pelvis.position))return true;
            foreach(var s in stills23)if(s!=null&&Driver191Visible(s.renderer)&&Drivers23In(car,s.root.position))return true;
            return false;
        }
        IEnumerator Drivers23Count(string label,Vector2 at,float hour,float seconds){
            Valley.RequestHour(hour,true);Valley.RequestWeather(0,true);
            Place(at,0);
            yield return Settle(60);
            var end=new WaitForEndOfFrame();
            int frames=0,cars=0,missing=0,most=0;float drift=0;
            for(float until=Time.time+seconds;Time.time<until;){
                yield return end;
                frames++;page=0;
                var eye=lens.transform.position;int now=0;
                for(int i=0;i<town.passing.Count;i++){
                    var c=town.passing[i];
                    if(c.parked||c.own||c.paint>=11004&&c.paint<12000||c.paint>=BodyPaint78(0)&&c.paint<11000)continue;   // friends and the player seat themselves
                    Vector3 p=c.pose.GetColumn(3);
                    if((p-eye).magnitude>Far23-.5f||!town.Driver191Submitted(p))continue;
                    if(rideCar14!=null&&(data.spans.Position(rideCar14.lane,rideCar14.deck,0)-p).sqrMagnitude<4)continue;
                    cars++;now++;
                    if(!Drivers23Somebody(c.pose))missing++;
                }
                most=Mathf.Max(most,now);
                foreach(var g in figures23)if(g!=null&&g.root.gameObject.activeSelf){
                    Drivers23Seat(g.type,g.seat,g.body,out var hips,out _);
                    drift=Mathf.Max(drift,(g.root.InverseTransformPoint(g.rig.pelvis.position)-hips).magnitude);
                }
            }
            Drivers23Line(cars>0&&missing==0,$"count {label}: {frames} frames, {cars} car-frames within 50 m (most {most} at once), without driver {missing}");
            Drivers23Line(drift<.02f,System.FormattableString.Invariant($"pose {label}: hips moved off the seat at most {drift*100:F1} cm"));
            // The tick alone (figures posed already); skinning and drawing are not in this number.
            long sane=System.GC.GetAllocatedBytesForCurrentThread();var probe=new byte[4096];
            bool counts=System.GC.GetAllocatedBytesForCurrentThread()-sane>=probe.Length;
            // This loop is not driving: keep it out of the frame figures.
            var kept=(fits23,turns23,fitWorst23,takeWorst23);
            for(int i=0;i<10;i++)Drivers23Tick(.016f);
            long before=System.GC.GetAllocatedBytesForCurrentThread();
            var watch=Stopwatch.StartNew();
            for(int i=0;i<200;i++)Drivers23Tick(.016f);
            watch.Stop();
            long bytes=System.GC.GetAllocatedBytesForCurrentThread()-before;
            double ms=watch.Elapsed.TotalMilliseconds/200;
            (fits23,turns23,fitWorst23,takeWorst23)=kept;
            Drivers23Line(ms<.3&&(!counts||bytes<200),System.FormattableString.Invariant($"cost {label}: {ms:F3} ms a tick, {(counts?bytes/200.0:-1):F1} bytes a tick (-1: not measurable here)"));
        }

        IEnumerator Driver191Return(int key,Vector3 at,Vector3 side,bool full,bool keepHidden){
            // Find the driver again each time. A pool slot can change cars.
            Renderer Seat(){
                if(full){
                    foreach(var g in figures23)
                        if(g!=null&&g.key==key&&g.seat==Seat23.Driver&&(g.root.position-at).sqrMagnitude<1)return g.rig.person.skin;
                }else foreach(var s in stills23)
                    if(s!=null&&s.seat==0&&s.root.gameObject.activeSelf&&(s.paint165Origin-at).sqrMagnitude<.01f)return s.renderer;
                return null;
            }
            var end=new WaitForEndOfFrame();
            var aim=at+Vector3.up;
            var eye=aim+side*(full?8:35);
            string label="driver191 "+(full?"full":"distant")+(keepHidden?" negative control":" return");
            HoldCamera(eye,aim,60);
            // A new full figure may need several frames to fit the seat.
            for(int i=0;i<60;i++){
                yield return end;
                var initial=Seat();
                if(town.Driver191Submitted(at)&&Driver191Visible(initial)&&initial.isVisible)break;
                if(i==59){Drivers23Line(false,label+" initial driver missing");yield break;}
            }
            HoldCamera(eye,eye+side,60);
            for(int i=0;i<4;i++)yield return end;
            var culled=Seat();
            if(town.Driver191Submitted(at)||!culled||!culled.forceRenderingOff){
                Drivers23Line(false,label+" cull failed");yield break;
            }
            // Inject after the fleet updates the seats but before the camera draws them.
            Renderer injected=null;
            void Hide(ScriptableRenderContext context,Camera camera){
                if(camera!=lens||!town.Driver191Submitted(at))return;
                var r=Seat();
                if(Driver191Visible(r)){injected=r;r.forceRenderingOff=true;}
            }
            if(keepHidden)RenderPipelineManager.beginCameraRendering+=Hide;
            try{
                HoldCamera(eye,aim,60);
                for(int i=0;i<8;i++){
                    yield return end;
                    if(!town.Driver191Submitted(at))continue;
                    var r=Seat();
                    bool visible=Driver191Visible(r);
                    Drivers23Line(keepHidden?injected&&r==injected&&!visible:visible&&r.isVisible,label+" visible="+visible);
                    yield break;
                }
                Drivers23Line(false,label+" car never returned");
            }finally{
                if(keepHidden)RenderPipelineManager.beginCameraRendering-=Hide;
                if(injected)injected.forceRenderingOff=false;
            }
        }

        IEnumerator Drivers23Pictures(float hour,string when){
            Valley.RequestHour(hour,true);Valley.RequestWeather(0,true);
            Place(new Vector2(-398,1500),0);
            yield return Settle(120);
            Neighbor pick=null;
            foreach(var car in traffic)if(!car.ride14&&car.crash8==0&&!DriverOut23(car)&&car.duty22==Duty22.None&&
                !(mannersLive22&&car.manners22.Special)&&(pick==null||(car.lane-player).sqrMagnitude<(pick.lane-player).sqrMagnitude))pick=car;
            if(pick==null){Drivers23Line(false,"pictures "+when+": no car");yield break;}
            frozenTraffic=true;
            Drivers23CarPose(pick,out var at,out var turn);
            if(when=="day")for(int pass=0;pass<2;pass++){
                yield return Driver191Return(pick.uid,at,turn*Vector3.left,true,pass==0);
                yield return Driver191Return(pick.uid,at,turn*Vector3.left,false,pass==0);
            }
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??TestFolder;
            System.IO.Directory.CreateDirectory(folder);
            var views=new[]{("side",turn*Vector3.left),("front",turn*Vector3.forward),("behind",turn*Vector3.back)};
            foreach(var (name,way) in views)foreach(float d in new[]{10f,25f,50f,80f}){
                HoldCamera(at+way*d+Vector3.up*(d>30?2.4f:1.5f),at+Vector3.up,60);
                for(int i=0;i<30;i++){page=0;yield return null;}
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot($"{folder}/drivers23-{when}-{name}-{d:F0}m.png");
                yield return null;yield return null;
            }
            // Close by, to see the pose itself.
            HoldCamera(at+turn*new Vector3(-3.2f,1.6f,1.4f),at+Vector3.up*1.05f,45);
            for(int i=0;i<30;i++)yield return null;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot($"{folder}/drivers23-{when}-close.png");
            yield return null;yield return null;
            ReleaseCamera();
            frozenTraffic=false;
        }

        public IEnumerator Drivers23Probe(){
            mute=true;
            for(float until=Time.time+30;built23<folk9Bodies&&Time.time<until;)yield return null;
            Debug.Log($"AMHERST drivers23 probe start, bodies {built23}");
            yield return Drivers23Count("downtown",new Vector2(-398,1500),17.5f,40);
            yield return Drivers23Count("night",new Vector2(-398,1500),22,25);
            yield return Drivers23Pictures(13,"day");
            yield return Drivers23Pictures(22,"night");
            // Measured in the frames above, round the calls the game itself makes; before the fit
            // table below, which poses everything at once.
            Drivers23Line(fits23>0&&fitWorst23<=2&&readWorst23<=2,System.FormattableString.Invariant(
                $"frames: {fits23} fits in {turns23} turns, worst frame fitting {fitWorst23:F2} ms (posing a fitted figure {takeWorst23:F2} ms); shapes read while driving {reads23}, worst {readWorst23:F2} ms; at load {loadReads23} shapes in {loadAll23:F0} ms, worst {loadWorst23:F1} ms"));
            Drivers23Fit();
            Debug.Log("AMHERST drivers23 probe done");
        }
    }
}
#endif
