#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Amherst
{
    internal sealed class Danny27Host:MonoBehaviour
    {
        const int ReadyFrames=60;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(!Valley.Has("-danny27Probe"))return;
            var host=new GameObject("Danny27Probe");
            DontDestroyOnLoad(host);host.AddComponent<Danny27Host>();
        }
        void Update(){
            var game=Homecoming.Game;
            if(!game||!game.Side15Alive||Valley.Frame<ReadyFrames)return;
            enabled=false;
            game.StartCoroutine(game.Danny27Probe());
        }
    }

    public sealed partial class Homecoming
    {
        const float Danny27Height=1.93f,Danny27Tolerance=.01f,Danny27Grip=.03f,Danny27Budget=.1f;
        const int Danny27Warm=16,Danny27Samples=128,Danny27Trials=5,Danny27Settle=20,Danny27BuildWait=900;
        const float Danny27Step=1f/30,Danny27Noon=12,Danny27Night=22,Danny27Gather=11.55f;
        const float Danny27FaceRange=.8f,Danny27Range=3.2f,Danny27Eye=.98f,Danny27Turn=75;
        const float Danny27Wait=260,Danny27PinMin=380,Danny27PinMax=650;
        const float Danny27BayAngle=2,Danny27Clear=5,Danny27WalkPhase=.18f,Danny27FaceAhead=.12f,Danny27FaceUp=.065f,Danny27Kerb=3,Danny27OutsideDrop=.15f;
        const int Danny27Pictures=16;
        const float Danny27FaceFov=29,Danny27BodyFov=38,Danny27CarFov=44,Danny27PassengerFov=52;
        static readonly Vector2 Danny27Street=new Vector2(-380,1560);
        static readonly Vector3 Danny27Outside=new Vector3(-2.1f,1.53f,1.48f);
        string danny27Folder;
        int danny27Fails,danny27Shots;

        sealed partial class Live23
        {
            public CastRig Danny27Standing(){
                var p=people[FirstDriver];
                return Built&&p!=null&&p.danny&&p.shown&&Standing(Danny27Race)?p.rig:null;
            }
        }

        bool Danny27Check(bool ok,string what){
            if(!ok)danny27Fails++;
            Debug.Log((ok?"PROBE PASS danny27 ":"PROBE FAIL danny27 ")+what);
            return ok;
        }
        // Measure deformed vertices, excluding the middle LOD. Bounds include a stride.
        static void Danny27Span(CastRig rig,Vector3 up,Vector3 origin,out float low,out float high){
            low=float.MaxValue;high=float.MinValue;
            var mesh=new Mesh();
            try{
                foreach(var skin in rig.body.GetComponentsInChildren<SkinnedMeshRenderer>()){
                    if(skin==rig.person.mid)continue;
                    skin.BakeMesh(mesh,true);          // the imported renderer is scaled by 100
                    foreach(var v in mesh.vertices){
                        float d=Vector3.Dot(skin.transform.TransformPoint(v)-origin,up);
                        low=Mathf.Min(low,d);high=Mathf.Max(high,d);
                    }
                }
            }finally{Destroy(mesh);}
        }
        IEnumerator Danny27Shot(string name,Vector3 eye,Vector3 aim,float fov){
            if(Application.isBatchMode)yield break;
            HoldCamera(eye,aim,fov);CutHistory();
            for(int i=0;i<Danny27Settle;i++)yield return null;
            yield return new WaitForEndOfFrame();
            var frame=CaptureView();
            try{File.WriteAllBytes(Path.Combine(danny27Folder,"danny27-"+name+".png"),frame.EncodeToPNG());danny27Shots++;}
            finally{Destroy(frame);ReleaseCamera();}
        }
        IEnumerator Danny27Light(bool night){
            clearDay=!night;weather=0;rain=0;LightingPreset();
            Valley.RequestHour(night?Danny27Night:Danny27Noon,true);
            yield return Still14(Danny27Settle);
        }

        IEnumerator Danny27Paddock(){
            // Hold the actual gathering while changing the sunlight. At noon the race is on the grid.
            Valley.RequestHour(Danny27Gather,true);
            SetPlace21(Circuit23.View,Circuit23.ArchBearing);
            CastRig rig=null;
            for(int i=0;i<Danny27BuildWait&&rig==null;i++){
                yield return null;
                rig=live23?.Danny27Standing();
            }
            if(!Danny27Check(rig!=null,"Danny beside his rally car"))yield break;
            down23=true;
            var body=rig.body;
            var byCar=body.position;
            var forward=body.forward;var right=body.right;
            for(int pass=0;pass<2;pass++){
                string tag=pass==0?"noon-":"night-";
                yield return Danny27Light(pass!=0);
                body.position=byCar;
                rig.idle.Apply(0);
                var bay=byCar+Vector3.up*Danny27Eye;
                yield return Danny27Shot(tag+"paddock",bay-right*Danny27Clear+forward*Danny27BayAngle+Vector3.up,bay,Danny27BodyFov);
                // Step away from the cars and the driver facing Danny for unobstructed turnarounds.
                var spot=byCar-right*Danny27Clear;
                body.position=GroundPoint(new Vector2(spot.x,-spot.z));
                var centre=body.position+Vector3.up*Danny27Eye;
                Danny27Span(rig,Vector3.up,body.position,out float foot,out float crown);
                float height=crown-foot;
                Danny27Check(Mathf.Abs(height-Danny27Height)<=Danny27Tolerance,$"standing {height:F4} m");
                yield return Danny27Shot(tag+"front",centre+forward*Danny27Range,centre,Danny27BodyFov);
                yield return Danny27Shot(tag+"side",centre+right*Danny27Range,centre,Danny27BodyFov);
                yield return Danny27Shot(tag+"back",centre-forward*Danny27Range,centre,Danny27BodyFov);
                var face=rig.head.position+forward*Danny27FaceAhead+Vector3.up*Danny27FaceUp;
                yield return Danny27Shot(tag+"face",face+forward*Danny27FaceRange,face,Danny27FaceFov);
                rig.walk.Apply(Danny27WalkPhase);
                yield return Danny27Shot(tag+"walking",centre+(forward+right).normalized*Danny27Range,centre,Danny27BodyFov);
            }
            body.position=byCar;
            down23=false;
        }

        // Exclude loading and construction. Exercise the same visibility, animation and IK calls as a frame.
        double Danny27Cost(int driver){
            friend14.drives.driver=driver;
            for(int i=0;i<Danny27Warm;i++)Driver14(Danny27Step);
            var watch=Stopwatch.StartNew();
            for(int i=0;i<Danny27Samples;i++)Driver14(Danny27Step);
            watch.Stop();
            return watch.Elapsed.TotalMilliseconds/Danny27Samples;
        }
        void Danny27Measure(){
            int want=friend14.drives.driver;
            var deltas=new double[Danny27Trials];
            try{
                int old=(traveler+1)%CandidoRoster;
                for(int i=0;i<Danny27Trials;i++){
                    var baseline=Danny27Cost(old);
                    Danny27Check(driverId14==old,"explicit driver override");
                    double now=Danny27Cost(want);
                    deltas[i]=now-baseline;
                }
            }finally{friend14.drives.driver=want;Driver14(0);}
            Array.Sort(deltas);
            double delta=deltas[Danny27Trials/2];
            Danny27Check(delta<Danny27Budget,$"median additional Driver14 CPU {delta:F4} ms");
            var pose=CarPose14(rideCar14);
            float gap=float.MaxValue,ankle=0;
            gripWorst14=gripTurn14=sillWorst14=0;
            // Driver14 reads the rack before it poses the hands.
            float rack=rideCar14.steer79.wheel79;
            foreach(float turn in new[]{-Danny27Turn,0,Danny27Turn}){
                rideCar14.steer79.wheel79=turn*.36f*Mathf.Deg2Rad;Driver14(0);Grip14();
                Danny27Span(driver14,pose.rotation*Vector3.up,pose.GetPosition(),out _,out float high);
                gap=Mathf.Min(gap,Danny27Roof-high);
                for(int s=-1;s<=1;s+=2){
                    var leg=s<0?driver14.left:driver14.right;
                    ankle=Mathf.Max(ankle,Vector3.Distance(leg.ankle.position,pose.MultiplyPoint3x4(Danny27Foot(s))));
                }
            }
            rideCar14.steer79.wheel79=rack;Driver14(0);
            Danny27Check(driverId14==Danny14&&driverSeat14.localScale==Vector3.one,"full-size Highlander driver");
            Danny27Check(gap>=0,$"minimum headroom {gap:F4} m");
            Danny27Check(gripTurn14>=Danny27Turn&&gripWorst14<=Danny27Grip,$"right hand at {gripTurn14:F1} degrees, worst rim gap {gripWorst14:F4} m");
            Danny27Check(sillWorst14<=Danny27Grip,$"left wrist on the window sill, off by {sillWorst14:F4} m");
            Danny27Check(ankle<=Danny27Grip,$"worst pedal target error {ankle:F4} m");
        }
        IEnumerator Danny27Ride(){
            yield return Danny27Light(false);
            yield return Stand14("Danny",Danny27Street,false);
            Pin14(Danny27PinMin,Danny27PinMax);
            yield return Ask14(0);
            yield return Wait14(()=>ride14.state==Ride14.Waiting||ride14.state==Ride14.Failed,Danny27Wait);
            Lower14();
            if(!Danny27Check(ride14.state==Ride14.Waiting&&rideCar14!=null,"Highlander arrived"))yield break;
            var c=rideCar14;
            player=lastPose=c.lane+Right14(c.forward)*Danny27Kerb;floor=c.deck;
            var pose=CarPose14(c);
            var outside=pose.MultiplyPoint3x4(Danny27Outside);
            HoldCamera(outside,pose.MultiplyPoint3x4(body14.driverSeat),Danny27CarFov);
            yield return Still14(Danny27Settle);
            if(!Danny27Check(driver14!=null&&driverId14==Danny14&&driverSeat14.gameObject.activeInHierarchy,"driver visible"))yield break;
            Danny27Measure();
            for(int pass=0;pass<2;pass++){
                string tag=pass==0?"noon-":"night-";
                HoldCamera(outside,driver14.head.position,Danny27CarFov);
                yield return Danny27Light(pass!=0);
                yield return Danny27Shot(tag+"outside",outside,driver14.head.position-Vector3.up*Danny27OutsideDrop,Danny27CarFov);
                yield return Danny27Shot(tag+"passenger",pose.MultiplyPoint3x4(body14.frontEye),driver14.head.position,Danny27PassengerFov);
            }
        }
        IEnumerator Danny27Run(){
            mute=true;Time.captureDeltaTime=Danny27Step;
            if(!Danny27Check(Danny27Prefab()&&danny27Model.GetComponent<People20Rig>(),"prefab and rig"))yield break;
            var library=Resources.Load<People20Library>("People20/library");
            Danny27Check(library&&!Array.Exists(library.people,p=>p.prefab==danny27Model||p.name=="Danny"),"excluded from crowd");
            danny27Folder=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR")??TestFolder;
            Directory.CreateDirectory(danny27Folder);
            if(Danny27Check(live14&&testing,"phone and test driver ready"))yield return Danny27Ride();
            ReleaseCamera();
            Leave14();ride14.Clear();
            yield return Danny27Paddock();
            if(!Application.isBatchMode)Danny27Check(danny27Shots==Danny27Pictures,$"{danny27Shots} pictures");
            else Debug.Log("DANNY27 pictures require a window");
        }
        internal IEnumerator Danny27Probe(){
            yield return ShotGuard(Danny27Run());
            Debug.Log($"DANNY27 done, {danny27Fails} failures");
            Application.Quit(danny27Fails==0?0:1);
        }
    }
}
#endif
