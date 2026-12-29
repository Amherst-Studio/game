#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Extend the test list without taking ownership of the other teams' registrations.
        internal void SampleRoad84(Vector2 p,float yaw,float pace,bool brake=false){
            player=p;heading=yaw;speed=pace;handbrakeInput=brake;
        }
        internal bool StopRoad84(Vector2 at,float face){
            // Face along traffic with the passenger door toward the sidewalk.
            var along=WorldData.Direction(face+Mathf.PI*.5f);
            for(int i=0;i<=20;i++){
                var near=at+along*((i%2==0?1:-1)*((i+1)/2));
                if(!LaneNear(near,along,out var p,out float yaw)||(p-at).sqrMagnitude>144||
                    !Events16Clear(p)||ParkedHitsCar(p,WorldData.Direction(yaw),5,2))continue;
                var door=p+WorldData.Direction(yaw+Mathf.PI*.5f)*1.55f-WorldData.Direction(yaw)*.48f;
                bool clear=true;
                for(int j=1;j<=32;j++){
                    var step=Vector2.Lerp(at,door,j/32f);
                    if(!Events16Clear(step)||ParkedAt(step,.3f)){clear=false;break;}
                }
                if(!clear)continue;
                Teleport(p,yaw);
                return true;
            }
            return false;
        }
        internal void BumpRoad84(){crash8Impacts++;crash8LastDv=6;}
        internal IEnumerator PairRoad84(){
            coop16Probing=true;coop16PeerStage=-1;
            if(Valley.Has("-coop16Join"))yield return Coop29Connect();
            yield return Coop16Until(Coop29Connected,70);
            Coop16Check(coop16Waited,"road pair connected","seat "+Coop16Me);
            if(!coop16Waited){Coop16Done();yield break;}
            var h=Events16Host.Live;
            for(int run=0;run<2;run++){
                bool lead=(run==0)==!coop16Client;
                var p=new Vector2(886.7f,5135);
                Coop16Place(p+Vector2.up*6+Vector2.right*(lead?0:4),0);
                yield return Coop16Wait(2);
                h.PrepareRoad84();
                Events16Host.Quest84Of(32).Place(this,out var shoulder,out _);
                Coop16Place(p+Vector2.up*6+Vector2.right*(lead?0:4),WorldData.Heading(shoulder-player));
                int cash=StreetCash;
                yield return Coop16Stage(10+5*run,20);
                if(lead)h.BeginRoad84(this,32);
                yield return Coop16Until(()=>h.Events16KindNow==32,12);
                if(lead)h.EarnRoad84();
                Coop16Check(coop16Waited,"road cow visible","kind "+h.Events16KindNow);
                yield return h.PictureRoad84(this,"cow","pair"+run+"-meet",true);
                yield return Coop16Stage(11+5*run,20);
                if(!lead&&coop29Watching>=0)Coop29Assist(coop29Watching,0,1);
                yield return Coop16Until(()=>h.Events16PhaseNow==1,6);
                Coop16Check(coop16Waited,"road guest starts bet","phase "+h.Events16PhaseNow);
                yield return Coop16Stage(12+5*run,20);
                if(lead)h.HerdRoad84(this,true);
                yield return Coop16Until(()=>h.Events16PhaseNow==2,6);
                Coop16Check(coop16Waited,"road bus turn","phase "+h.Events16PhaseNow);
                yield return h.PictureRoad84(this,"cow","pair"+run+"-bus",false);
                yield return Coop16Stage(13+5*run,20);
                if(lead)h.HerdRoad84(this,false);
                yield return Coop16Until(()=>!h.Events16Active,12);
                Coop16Check(coop16Waited&&StreetCash==cash+100&&h.Done84(32),"road payout","delta "+(StreetCash-cash));
                yield return Coop16Stage(14+5*run,20);
            }
            Coop16Done();
        }
    }

    public sealed partial class Events16Host
    {
        internal void EarnRoad84()=>forced84=false;
        int errorsRoad84;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BootRoad84(){
            if(!Valley.Probe("-road84Probe"))return;
            var runner=new GameObject("Road quest checks").AddComponent<RoadRunner84>();
            DontDestroyOnLoad(runner.gameObject);
        }
        sealed class RoadRunner84:MonoBehaviour
        {
            IEnumerator Start(){
                float end=Time.realtimeSinceStartup+90;
                while(!Live||!Live.events16Ready||!Live.Events16FolkReadyNow){
                    if(Time.realtimeSinceStartup>end){Debug.Log("PROBE FAIL road84 startup 90");Application.Quit(3);yield break;}
                    yield return null;
                }
                if(Valley.Has("-coop16Host")||Valley.Has("-coop16Join")){
                    if(!Valley.Has("-coop16Probe"))yield return Homecoming.Game.PairRoad84();
                    yield break;
                }
                yield return Live.SoloRoad84(Homecoming.Game);
            }
            void Update(){
                if(Time.realtimeSinceStartup<450)return;
                Debug.Log("PROBE FAIL road84 timeout 450");Application.Quit(3);
            }
        }

        void CheckRoad84(bool ok,string label,string values){
            if(!ok)errorsRoad84++;
            Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+"road84 "+label+" "+values);
        }
        internal void PrepareRoad84(){
            events16Probe=true;Events16Clear("fresh");Forget84();
        }
        internal bool BeginRoad84(Homecoming g,int k){
            var q=Quest84Of(k);q.Place(g,out var at,out float yaw);
            return Events16Begin(g,k,at,yaw,true);
        }
        internal IEnumerator PictureRoad84(Homecoming g,string id,string moment,bool meeting,float? cowAngle=null){
            var point=events16Folk[0].at;
            if(!meeting&&id=="cow")point=events16Prop[0].at;
            if(!meeting&&id=="tow2")point=g.DriverRoad84;
            if(!meeting&&id=="stunt"&&events16Folk[0].act84>=12)point=events16Prop[1].at;
            var target=g.TownData.World(point,1.05f);
            if(meeting&&id=="ride"){
                var behind=point-WorldData.Direction(g.Events16Heading)*6;
                g.HoldCamera(g.TownData.World(behind+(g.DriverRoad84-point)*1.4f,3),target,56);
            }else if(cowAngle.HasValue){
                var cow=events16Prop[0];
                var middle=cow.at+WorldData.Direction(cow.face)*.3f;
                target=g.TownData.World(middle,.8f);
                g.HoldCamera(g.TownData.World(middle+WorldData.Direction(cow.face+cowAngle.Value)*3.7f,1.13f),target,36);
            }else if(!meeting){
                var side=WorldData.Direction(g.Events16Heading+Mathf.PI*.5f);
                g.HoldCamera(g.TownData.World(point+side*6,2.1f),target,56);
            }
            yield return null;yield return new WaitForEndOfFrame();
            var uv=Valley.Cam.WorldToViewportPoint(target);
            bool inside=uv.z>0&&uv.x>.025f&&uv.x<.975f&&uv.y>.05f&&uv.y<.95f;
            bool projected=inside&&Valley.Cam.WorldToViewportPoint(target+Vector3.up*.6f).y>uv.y+.01f;
            CheckRoad84(events16LiveOn&&projected&&(meeting?Events16BodiesShown>0:events16Phase>0&&
                (events16GoalLine.Length>0||events16SayLeft>0||events20Asking)),id+" "+moment,
                $"screen={uv.x:F2},{uv.y:F2},{uv.z:F2} bodies={Events16BodiesShown} phase={events16Phase} t={events16Play:F1}");
            var dir=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??Application.temporaryCachePath;
            Directory.CreateDirectory(dir);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,"road84-"+id+"-"+moment+".png"));
            yield return null;
            if(!meeting||id=="ride")g.ReleaseCamera();
        }
        internal void HerdRoad84(Homecoming g,bool first){
            for(int i=0;i<950&&events16Kind==32&&events16Phase<30;i++){
                if(first&&events16Phase>=2)break;
                g.SampleRoad84(events16Prop[0].at+Vector2.up*5,0,0);
                if(!first&&events16Phase==2)Events16Help(g);
                Events16LiveTick(g,.08f);
            }
            if(events16Kind==32)g.Teleport(events16Prop[0].at+Vector2.up*6,0);
        }
        IEnumerator SoloRoad84(Homecoming g){
            int original=g.StreetCash,rep=events16Rep;
            string save=Homecoming.U4Save.Get(Quest84Key);
            float start=Time.realtimeSinceStartup;
            try{
                for(int k=30;k<=34;k++){
                    var q=Quest84Of(k);
                    for(int path=-1;path<(k==30?3:2);path++){
                        PrepareRoad84();g.StreetSetStars(0);
                        q.Place(g,out var at,out float face);
                        if(k==33)Valley.RequestHour(23,true);
                        if(k==34)Valley.RequestHour(15,true);
                        g.Teleport(at,face);
                        q.Place(g,out at,out face);
                        if(k==30){
                            yield return null;
                            bool stopped=g.StopRoad84(at,face);
                            CheckRoad84(stopped,"ride clear door",g.DriverRoad84.ToString());
                            if(!stopped)continue;
                        }else g.Teleport(at+WorldData.Direction(face)*7,face+Mathf.PI);
                        yield return new WaitForSecondsRealtime(.6f);
                        int cash=g.StreetCash;
                        CheckRoad84(BeginRoad84(g,k)&&Foot42(g,at),q.Id+" dry shoulder",$"{at} kind={k}");
                        if(!events16LiveOn)continue;
                        forced84=false;
                        if(path<0)yield return PictureRoad84(g,q.Id,"meet",true);
                        if(!events16Joined)Events16Help(g);
                        CheckRoad84(events16Joined,q.Id+" accepted","phase="+events16Phase);
                        if(path<0){
                            events16Play=241;Events16LiveTick(g,.04f);
                            yield return new WaitForEndOfFrame();
                            ScreenCapture.CaptureScreenshot(Path.Combine(System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??
                                Application.temporaryCachePath,"road84-"+q.Id+"-failed.png"));
                            yield return null;
                            Save84();Forget84();Load84();
                            bool wait=Events20TooSoon(k)&&Wait84(k)>1190;
                            events20LastAt[k]-=1201;
                            CheckRoad84(wait&&!Events20TooSoon(k)&&g.StreetCash==cash,q.Id+" retry","left="+Wait84(k));
                            continue;
                        }
                        if(k is 30 or 31 or 34){
                            for(int j=0;j<240&&events16Phase==1;j++)Events16LiveTick(g,.05f);
                            CheckRoad84(events16Phase==2,q.Id+" boarded","phase="+events16Phase);
                            if(events16Phase!=2)continue;
                        }
                        if(!events16LiveOn)continue;
                        Prize prize=path==0?Prize.Complete:Prize.Keep;
                        if(k==30){
                            // Load the street under the car before sampling each change of heading.
                            for(int turn=0;turn<2&&events16Phase==2;turn++){
                                var pin=g.TownData.Pin(events16Goal,"Turn");
                                float yaw=pin.heading;
                                if(Mathf.Abs(Events16Angle(g.Events16Heading,yaw))<.94f)yaw+=Mathf.PI;
                                g.Teleport(pin.position,yaw);
                                g.SampleRoad84(pin.position,yaw,13);Events16LiveTick(g,.1f);
                                // The next tick publishes the new marker or records the pursuit.
                                Events16LiveTick(g,.1f);
                            }
                        }else if(k==31){
                            Events16LiveTick(g,13);Events16LiveTick(g,4.2f);
                        }else if(k==32)HerdRoad84(g,true);
                        else if(k==33){
                            g.Teleport(events16Prop[1].at,0);g.Events16OnFoot();Events16Help(g);
                            g.Teleport(events20Cars[0].at+Vector2.right*2,0);g.Events16OnFoot();Events16Help(g);
                            g.Teleport(new Vector2(-1454,1100),Mathf.PI);Events16LiveTick(g,.1f);
                        }else{
                            var ramp=events16Prop[0].at;
                            g.Teleport(ramp,Mathf.PI);
                            g.SampleRoad84(ramp,Mathf.PI,28);
                            events20ProbeAir=true;Events16LiveTick(g,.15f);
                            g.SampleRoad84(events16Prop[1].at-Vector2.up*32,Mathf.PI,25);Events16LiveTick(g,.1f);
                        }
                        CheckRoad84(events16Phase==new[]{3,4,2,5,4}[k-30],q.Id+" turn","phase="+events16Phase);
                        if(path==0)yield return PictureRoad84(g,q.Id,"turn",false);
                        if(path==0&&k==32){
                            yield return PictureRoad84(g,q.Id,"front",false,.22f);
                            yield return PictureRoad84(g,q.Id,"side",false,Mathf.PI*.5f);
                            yield return PictureRoad84(g,q.Id,"rear",false,-2.75f);
                        }
                        if(k==30){
                            if(path==0)g.Teleport(events16Goal,0);
                            else if(path==1){
                                g.StreetSetStars(0);Events16LiveTick(g,5);
                                // Losing the patrol only unlocks the payout. The driver must stop.
                                g.SampleRoad84(g.DriverRoad84,g.Events16Heading,0);
                            }
                            else{
                                prize=Prize.Kick;
                                g.SampleRoad84(g.DriverRoad84,0,17,true);Events16LiveTick(g,.1f);
                                g.SampleRoad84(g.DriverRoad84,0,0,true);
                            }
                            Events16LiveTick(g,.05f);
                        }else if(k==31){
                            if(path==1)for(int j=0;j<2;j++){g.BumpRoad84();Events16LiveTick(g,1.4f);}
                            g.Teleport(events16Goal,0);Events16LiveTick(g,.1f);
                        }else if(k==32){
                            if(path==1)for(int j=0;j<12&&events16Phase!=30;j++){
                                g.SampleRoad84(events16Prop[0].at+Vector2.up*5,0,0);
                                Events16Help(g);Events16LiveTick(g,.76f);
                            }
                            HerdRoad84(g,false);
                        }else if(k==33){
                            events16SayLeft=0;Events16LiveTick(g,.1f);Events20Answer(g,path);
                        }
                        else{
                            g.Teleport(events16Prop[1].at-Vector2.up*5+Vector2.right*path*3,Mathf.PI);
                            Events16LiveTick(g,.1f);Events16LiveTick(g,1.3f);
                        }
                        yield return PictureRoad84(g,q.Id,prize.ToString().ToLowerInvariant(),false);
                        if(events16LiveOn)Events16LiveTick(g,5);
                        int delta=g.StreetCash-cash;
                        Save84();Forget84();Load84();
                        Events16Help(g);
                        CheckRoad84(!events16LiveOn&&Done84(k)&&Events20TooSoon(k)&&delta==q.Reward(prize,0)&&g.StreetCash-cash==delta,
                            q.Id+" once "+prize,$"paid={delta} expected={q.Reward(prize,0)} done={Done84(k)}");
                    }
                }
            }finally{
                Events16Clear("fresh");Forget84();Homecoming.U4Save.Set(Quest84Key,save);Load84();
                events16Rep=rep;g.StreetPay(original-g.StreetCash,"road probe");g.StreetSetStars(0);
            }
            Debug.Log($"PROBE {(errorsRoad84==0?"PASS":"FAIL")} road84 total errors={errorsRoad84} seconds={Time.realtimeSinceStartup-start:F1}");
            Application.Quit(errorsRoad84==0?0:3);
        }
    }
}
#endif
