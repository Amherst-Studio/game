#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// -amherstTest -detail -rally21Probe: a simple driver takes every stage in every car on loan through a virtual pad,
// the same way a player's hands reach the game, and checks the event's rules. -rally21Quick: one car per stage.
namespace Amherst
{
    public sealed partial class Pad16Host
    {
        // The virtual pad of the pad probe, without the pad probe.
        internal void Probe21(){
            pad16Probe=true;pad16ProbeStarted=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            pad16Virtual=InputSystem.AddDevice<Gamepad>();
            pad16UsingPad=true;
        }
        // Triggers 0..1 and steering -1..1 as the game is to hear them: the dead zones and curve are undone here.
        internal void Drive21(float gas,float turn,bool context,bool north,int cross){
            if(pad16Virtual==null)return;
            float stick=Mathf.Abs(turn)<.001f?0:Mathf.Sign(turn)*(pad16Dead+(1-pad16Dead)*Mathf.Pow(Mathf.Min(1,Mathf.Abs(turn)),1/pad16Curve));
            var state=new GamepadState{leftStick=new Vector2(stick,0),
                rightTrigger=gas>0?.06f+.94f*Mathf.Min(1,gas):0,leftTrigger=gas<0?.06f+.94f*Mathf.Min(1,-gas):0};
            if(context)state=state.WithButton(GamepadButton.LeftStick);
            if(north)state=state.WithButton(GamepadButton.North);
            if(cross<0)state=state.WithButton(GamepadButton.DpadLeft);
            if(cross>0)state=state.WithButton(GamepadButton.DpadRight);
            InputSystem.QueueStateEvent(pad16Virtual,state);
        }
    }

    public sealed partial class Homecoming
    {
        // What the probe reads and presses besides the pad.
        internal float Slide21=>motoring&&chassis!=null?Drive10Slide():0;
        internal Vector3 Velocity21=>motoring&&chassis!=null?chassis.linearVelocity:Vector3.zero;
        internal Transform Body21At=>chassis!=null?chassis.transform:null;
        internal void Keys21(params Key[] keys){castHeld.Clear();foreach(var k in keys)castHeld.Add(k);}
        internal void Cabin21(bool on){hood=on;gaze=pitch=0;}
        // Thrown into a slide: degrees to the right of the nose, and how fast it turns.
        internal void Throw21(float speed,float slip,float turning){
            if(chassis==null)return;
            chassis.linearVelocity=chassis.rotation*Quaternion.Euler(0,slip,0)*Vector3.forward*speed;chassis.angularVelocity=Vector3.up*turning;
        }
        internal Drive10Surface Under21=>drive10Wheels[2].surface;
        // What solid thing reaches into the lane at this distance, or null.
        internal string InLane21(Rally21Stage s,float along){
            if(solid8==null)return null;
            for(float a=-s.half+.4f;a<=s.half-.39f;a+=Mathf.Max(.5f,(s.half-.4f)*.5f)){
                var p=s.Beside(along,a);float ground=data.Height(p);
                int n=solid8.Query(p,.35f,solid8Found);
                for(int i=0;i<n;i++){
                    var f=solid8Found[i];var d=p-f.c;          // Query only looks through the buckets
                    if(f.circle?d.magnitude>f.r+.35f:Mathf.Abs(Vector2.Dot(d,f.axis))>f.hx+.35f||Mathf.Abs(d.x*f.axis.y-d.y*f.axis.x)>f.hz+.35f)continue;
                    if(f.y1>ground+.25f&&f.y0<ground+1.6f)return f.source+" "+f.element+" "+(f.y1-ground).ToString("0.0")+" m high at "+a.ToString("0.0")+" m";}
            }
            return null;
        }
        // What was struck last, and how: for the probe's list of hits.
        internal string Struck21(int stage,float along){
            var at=new Vector2(crash8Point.x,-crash8Point.z);string what=crash8Last?crash8Last.name:"gone";
            if(crash8Last)for(int k=0;k<4;k++)foreach(var slot in solid8Pool[k])
                if(slot.t==crash8Last.transform&&slot.shape!=null)what=slot.shape.source+" "+(slot.shape.y1-slot.shape.y0).ToString("0.0")+" m";
            var s=Rally21.Stages[stage];var side=s.Beside(along,1)-s.Point(along);
            return what+" n"+crash8Normal.ToString("0.0")+" at "+Vector2.Dot(at-s.Point(along),side).ToString("0.0")+" m across, car "+Vector2.Dot(player-s.Point(along),side).ToString("0.0")+" of "+s.half.ToString("0.0");
        }
        internal void Clean21Set(bool on)=>cleanFrame=on;
        internal void Map21Open()=>OpenMap();
        // Lowest wheel over the drawn ground, and how far the drawn wheels stand off their arches, in metres.
        internal Vector2 Stance21(){
            float gap=-9,arch=0;
            for(int i=0;i<4;i++){
                tires[i].GetWorldPose(out var hub,out _);
                gap=Mathf.Max(gap,hub.y-tires[i].radius-data.World(new Vector2(hub.x,-hub.z)).y);
                float off=chassis.transform.InverseTransformPoint(hub).y-(street13Other?town.Axles18(street13Type).x:tires[i].radius);
                if(Mathf.Abs(off)>Mathf.Abs(arch))arch=off;
            }
            return new Vector2(gap,arch);
        }
    }

    public static class Rally21Probe
    {
        static int fails,picture;
        // -rally21Fast: the driver uses most of what the car has, to see whether three stars can be reached.
        static float push=.72f;
        static void Shot(string name){
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(folder))ScreenCapture.CaptureScreenshot(folder+"/"+(picture++).ToString("00")+"-"+name.Replace(' ','-')+".png");
        }
        // One run in numbers: slides with the throttle down, hits, jumps, wheels at rest.
        static class Seen
        {
            static readonly int[] slides=new int[91];static int all,hits,jumps,airHits;static float worst,air,fall,top,since,hitAt;static int impacts;
            public static float Along;public static string Where;
            public static void Begin(Homecoming g){System.Array.Clear(slides,0,91);all=hits=jumps=airHits=0;worst=air=fall=top=0;since=9;impacts=g.Impacts21;Where="";}
            public static void Landed(float a,float f){jumps++;air=Mathf.Max(air,a);fall=Mathf.Max(fall,f);since=0;}
            public static void Frame(Homecoming g,int stage,float along,float gas){
                since+=Time.deltaTime;top=Mathf.Max(top,g.Speed21);
                if(g.Impacts21!=impacts){
                    impacts=g.Impacts21;
                    if(g.Dv21>1){hits++;worst=Mathf.Max(worst,g.Dv21);if(since<.5f)airHits++;if(Where.Length<900)Where+=" "+along.ToString("0")+"m/"+g.Dv21.ToString("0.0")+" "+g.Struck21(stage,along)+" at "+(g.Speed21*3.6f).ToString("0")+";";}
                }
                if(gas>.3f&&g.Speed21>8){slides[Mathf.Min(90,(int)Mathf.Abs(g.Slide21))]++;all++;}
            }
            static int Part(float share){int n=0;for(int i=0;i<91;i++){n+=slides[i];if(n>=share*all)return i;}return 90;}
            static float Over(int from,int to){int n=0;for(int i=from;i<=to;i++)n+=slides[i];return all>0?100f*n/all:0;}
            public static string Text=>"slip on throttle median "+Part(.5f)+" p90 "+Part(.9f)+" max "+Part(1)+" deg, 15-25 deg "+Over(15,25).ToString("0")+" %, over 40 "+Over(41,90).ToString("0")+" %; top "+(top*3.6f).ToString("0")
                +" km/h; hits "+hits+" worst "+worst.ToString("0.0")+" m/s"+Where+"; jumps "+jumps+" air "+air.ToString("0.00")+" s fall "+fall.ToString("0.0")+", hits on landing "+airHits;
            public static int LandingHits=>airHits;
        }
        static void Line(bool pass,string what,string numbers=""){
            if(!pass)fails++;
            Debug.Log((pass?"PROBE PASS rally ":"PROBE FAIL rally ")+what+(numbers.Length>0?"  "+numbers:""));
        }

        public static IEnumerator Run(Homecoming g,Rally21Event e){
            fails=picture=0;
            float began=Time.realtimeSinceStartup;
            while((Pad16.Host==null||!Pad16.On&&Time.realtimeSinceStartup-began<60||g.Town21==null||g.Town21.Tile(g.Player21)==null)&&Time.realtimeSinceStartup-began<120)yield return null;
            if(Pad16.Host==null){Line(false,"pad");Application.Quit();yield break;}
            var pad=Pad16.Host;pad.Probe21();
            yield return new WaitForSeconds(3);

            Rules(e);
            Line(Rally21.Stages.Length==4,"four stages",Rally21.Stages.Length.ToString());

            // The second start of a pair: what -rally21Keep left in the progress file of the test folder is there again.
            if(Valley.Has("-rally21Kept")){
                foreach(var s in Rally21.Stages){
                    var r=e.Records[s.index];
                    Line(r.seen&&r.best>0&&(r.stars>0||r.best>s.bronze)&&e.Ghosts[s.index].BestCount>r.best*Rally21Ghost.Rate*.9f,"kept over a restart "+s.name,
                        Rally21Hud.Time(r.best)+" stars "+r.stars+" ghost samples "+e.Ghosts[s.index].BestCount);
                }
                Application.Quit();yield break;
            }

            // a wanted level keeps the card away
            var first=Rally21.Stages[0];
            bool quick=Valley.Has("-rally21Quick");
            push=Valley.Has("-rally21Fast")?.93f:Valley.Has("-rally21Brisk")?.84f:.72f;
            Rally21.Landed+=Seen.Landed;
            g.Pad16Board();
            Line(e.Icons()==Rally21.Stages.Length,"all stage starts on the map",e.Icons().ToString());
            g.StreetSetStars(1);
            yield return Stand(g,pad,0);
            Line(e.Icons()>0,"icon after the player has been near",e.Icons().ToString());
            Line(e.Now==Rally21Event.State.Idle,"no card while wanted",e.Now.ToString());
            g.StreetSetStars(0);
            yield return Wait(pad,1.5f);
            Line(e.Now==Rally21Event.State.Card&&e.Stage==0,"card at the arch",e.Now+" stage "+e.Stage);

            yield return Faults(g,pad,e);
            if(!Valley.Has("-rally21NoHands")){yield return Lanes(g,pad);yield return Keys(g,pad);yield return Slides(g,pad);}
            if(Valley.Has("-rally21Shots"))yield return Looks(g,pad,e);

            for(int s=0;s<Rally21.Stages.Length&&!Valley.Has("-rally21NoRuns");s++){
                int runs=quick?1:3;
                for(int k=0;k<runs;k++){
                    int car=quick?Rally21.Stages[s].body-Rally21.Pippin+1:k+1;
                    yield return Stage(g,pad,e,s,car,k==1);
                }
            }

            double mean=e.CostSum/Mathf.Max(1,e.CostFrames);
            Line(mean<.5,"frame cost","mean "+mean.ToString("0.000")+" ms, worst in a run "+e.CostMost.ToString("0.00")+" ms, "+e.CostFrames+" frames");
            Line(fails==0,"probe",fails+" failed, own cars "+Rally21.CarsReady+", drive part "+Rally21.WheelsOwned);
            pad.Drive21(0,0,false,false,0);Rally21.Landed-=Seen.Landed;
            Application.Quit();
        }

        static void Rules(Rally21Event e){
            foreach(var s in Rally21.Stages){
                var notes=e.Notes[s.index];
                bool order=true,words=true;int corners=0,crests=0,jumps=0,mud=0,linked=0;
                for(int i=0;i<notes.Length;i++){
                    if(i>0&&notes[i].at<notes[i-1].at)order=false;
                    if(string.IsNullOrEmpty(notes[i].call)||notes[i].covers<1)words=false;
                    if(notes[i].icon<=Rally21Icon.Square){corners++;if(notes[i].grade<1||notes[i].grade>6)words=false;}
                    if(notes[i].icon==Rally21Icon.Crest||notes[i].crest)crests++;
                    if(notes[i].icon==Rally21Icon.Jump)jumps++;
                    if(notes[i].icon==Rally21Icon.Mud)mud++;
                    if(notes[i].linked)linked++;
                }
                Line(corners>0&&order&&words,"notes "+s.name,notes.Length+" notes, "+corners+" corners, "+crests+" crests, "+jumps+" jumps, "+mud+" mud, "+linked+" linked");
            }
            Line(Rally21Event.RemarkCount>=60,"remarks",Rally21Event.RemarkCount.ToString());
            Line(Rally21Event.Prizes(1)==0&&Rally21Event.Prizes(2)==1&&Rally21Event.Prizes(3)==5&&Rally21Event.Prizes(4)==7,"prizes on two, three and four stages");
            for(int s=0;s<4;s++){
                int full=Rally21Event.Full(s,3,0),again=Rally21Event.Worth(s,3,0,full);
                Line(Rally21Event.Full(s,3,0)>Rally21Event.Full(s,0,0)&&again<full,"stars pay more, repeats less "+s,Rally21Event.Full(s,0,0)+" "+full+" "+again);
            }
            var r=e.Records[1];var was=(r.seen,r.best,r.split1,r.split2,r.stars,r.paid);
            r.seen=true;r.best=101.25f;r.split1=30;r.split2=60;r.stars=2;r.paid=55;
            string text=e.Pack();r.best=0;r.stars=0;
            Line(e.Unpack(text)&&Mathf.Approximately(r.best,101.25f)&&r.stars==2&&r.paid==55,"save text",Rally21.SaveKey);
            (r.seen,r.best,r.split1,r.split2,r.stars,r.paid)=was;
        }

        static IEnumerator Wait(Pad16Host pad,float seconds){
            // (a clean picture stops the game clock, so a wait then counts real time)
            for(float t=0;t<seconds;t+=Time.timeScale>0?Time.deltaTime:Time.unscaledDeltaTime){pad.Drive21(0,0,false,false,0);yield return null;}
        }
        static IEnumerator Press(Pad16Host pad,bool context,bool north,int cross){
            for(int i=0;i<3;i++){pad.Drive21(0,0,context,north,cross);yield return null;}
            yield return Wait(pad,.15f);
        }
        // Stopped at a stage's arch.
        static IEnumerator Stand(Homecoming g,Pad16Host pad,int s){
            var stage=Rally21.Stages[s];
            g.PutBack21(s,stage.start-3,0);
            float t=0;
            while(t<30&&g.Town21.Tile(stage.Point(stage.start))==null){t+=Time.deltaTime;yield return null;}
            yield return Wait(pad,2);
        }

        static float Gas;
        // Hands on the wheel for one frame: aim at the line ahead, hold the pace a sensible driver would.
        static void Steer(Homecoming g,Pad16Host pad,Rally21Stage s,float along,float across,bool context){
            float v=g.Speed21;
            var aim=s.Beside(along+6+Mathf.Abs(v)*.45f,across)-g.Player21;
            float angle=Mathf.DeltaAngle(g.Heading21*Mathf.Rad2Deg,WorldData.Heading(aim)*Mathf.Rad2Deg)*Mathf.Deg2Rad;
            float want=push>.8f?36:22;
            for(float d=0;d<=60;d+=6){
                float there=Mathf.Max(5,s.Pace(Mathf.Max(s.start+20,along+d))*push);
                want=Mathf.Min(want,Mathf.Sqrt(there*there+2*4*d));
            }
            float gas=v<want?Mathf.Clamp((want-v)*.4f,.25f,1):v>want+2&&v>4?-.6f:0;
            if(gas>0&&Mathf.Abs(g.Slide21)>28)gas=Mathf.Min(gas,.35f);       // deep in a slide: less gas
            Gas=gas;
            pad.Drive21(gas,Mathf.Clamp(angle*2.4f,-1,1),context,false,0);
        }

        // Missed gate, off the track, put back, and leaving the car.
        static IEnumerator Faults(Homecoming g,Pad16Host pad,Rally21Event e){
            if(e.Now!=Rally21Event.State.Card){Line(false,"faults: no card");yield break;}
            var s=Rally21.Stages[0];
            pad.Drive21(0,0,true,false,0);yield return null;
            for(int f=0;f<5&&e.Fade==0;f++){pad.Drive21(0,0,false,false,0);yield return null;}
            Line(e.Fade>0&&e.Now==Rally21Event.State.Card,"start fade in progress");
            g.StreetSetStars(1);
            yield return Wait(pad,.5f);
            Line(g.Up21(3)&&e.Now==Rally21Event.State.Idle&&e.Stage<0,"invalidated start cancels the fade");
            g.StreetSetStars(0);
            yield return Wait(pad,.5f);
            yield return Press(pad,true,false,0);
            float t=0;
            while(t<12&&e.Now!=Rally21Event.State.Run){t+=Time.deltaTime;pad.Drive21(0,0,false,false,0);yield return null;}
            Line(e.Now==Rally21Event.State.Run,"context button starts",e.Now.ToString());
            if(e.Now!=Rally21Event.State.Run)yield break;

            float wide=Mathf.Max(s.half,3)+6,at=s.splits[0]-12;
            g.PutBack21(0,at,6,wide);e.Along=at;
            t=0;
            while(t<10&&!e.Missed){t+=Time.deltaTime;Steer(g,pad,s,e.Along,wide,false);yield return null;}
            Line(e.Missed&&e.Gate==0,"missed gate seen",e.MissedGates.ToString());
            t=0;
            while(t<8&&e.PutBacks==0){t+=Time.deltaTime;pad.Drive21(0,0,true,false,0);yield return null;}
            Line(e.PutBacks==1&&Mathf.Approximately(e.Penalties,Rally21Event.Penalty)&&Mathf.Abs(e.Along-(s.splits[0]-Rally21Event.Back))<3,
                "held button puts back 30 m before, plus 10 s",e.PutBacks+" "+e.Penalties+" s at "+e.Along.ToString("0")+" gate "+s.splits[0].ToString("0"));
            yield return Wait(pad,1);

            g.PutBack21(0,e.Along,0,Rally21Event.OffBy+8);
            yield return Wait(pad,Rally21Event.OffFor+1);
            Line(e.Offer&&e.OffTrack==1,"25 m off for 5 s offers it",e.OffTrack+" "+e.Across.ToString("0")+" m");

            yield return Wait(pad,1);
            yield return Press(pad,false,true,0);
            yield return Wait(pad,1.5f);
            Line(g.Walking21&&Rally21.Running<0&&!Rally21.Held&&e.Ended.Length>0,"leaving the car ends it",e.Ended);
            yield return Wait(pad,2);
            g.Pad16Board();
        }

        // Nothing solid may reach into a lane; and how steep the ground of each stage is.
        static IEnumerator Lanes(Homecoming g,Pad16Host pad){
            foreach(var s in Rally21.Stages){
                string found="";int count=0;
                float tilt=0,tiltAt=0,grade=0,gradeAt=0,kink=0,kinkAt=0;
                for(float a=2;a<s.length-2;a+=2){
                    if((int)a%80==2){g.PutBack21(s.index,a,0);yield return Wait(pad,1.2f);}
                    var hit=g.InLane21(s,a);
                    if(hit!=null&&count++<12)found+=" | "+a.ToString("0")+": "+hit;
                    float left=g.GroundHeight(s.Beside(a,-s.half)),right=g.GroundHeight(s.Beside(a,s.half)),h=g.GroundHeight(s.Point(a)),back=g.GroundHeight(s.Point(a-2)),on=g.GroundHeight(s.Point(a+2));
                    float t=Mathf.Abs(left-right)/(2*s.half),r=Mathf.Abs(on-back)/4,k=Mathf.Abs(on-2*h+back)/2;
                    if(a<s.start||a>s.finish)continue;
                    if(t>tilt){tilt=t;tiltAt=a;}if(r>grade){grade=r;gradeAt=a;}if(k>kink){kink=k;kinkAt=a;}
                }
                Line(count==0,"lane clear "+s.name,count+found);
                Debug.Log("PROBE NUMBERS ground "+s.name+": steepest across "+(tilt*100).ToString("0")+" % at "+tiltAt+", along "+(grade*100).ToString("0")+" % at "+gradeAt+", sharpest break "+(kink*100).ToString("0")+" % at "+kinkAt);
            }
            var power=Rally21.Stages[3];string profile="";
            for(float a=1552;a<=1632;a+=4)profile+=" "+a+":"+g.GroundHeight(power.Beside(a,-3)).ToString("0.0")+"/"+g.GroundHeight(power.Point(a)).ToString("0.0")+"/"+g.GroundHeight(power.Beside(a,3)).ToString("0.0");
            Debug.Log("PROBE NUMBERS ground Power left/middle/right"+profile);
        }

        // An open, flat field: can a slide of 20 degrees be held on the throttle, as a player would with the stick?
        static IEnumerator Slides(Homecoming g,Pad16Host pad){
            var farm=Rally21.Stages[0];Vector2 field=default;float best=float.PositiveInfinity;
            // Both turns start on the same four patches. Check the wheel tracks before scoring the field.
            for(float x=farm.low.x;x<farm.high.x;x+=10)for(float y=farm.low.y;y<farm.high.y;y+=10){
                var p=new Vector2(x,y);float bad=0,h=g.GroundHeight(p);
                if(g.GroundKind(p,true)!=Valley.Ground.Dirt)continue;
                float spread=0;
                // A center check alone allows nearly two centimeters of cross-slope.
                for(int axle=-1;axle<=1;axle+=2){
                    var q=p+Vector2.right*(axle>0?1.655f:-1.435f);
                    float left=g.GroundHeight(q-Vector2.up*.78f),right=g.GroundHeight(q+Vector2.up*.78f);
                    if(Mathf.Abs(left-right)>.004f){spread=float.PositiveInfinity;break;}
                    spread=Mathf.Max(spread,Mathf.Max(Mathf.Abs(left-h),Mathf.Abs(right-h)));
                }
                if(spread>.01f)continue;
                for(int k=-4;k<=4;k++)for(int r=10;r<=80;r+=10){
                    var q=p+WorldData.Direction(Mathf.PI/2+k*Mathf.PI/8)*r;
                    float height=g.GroundHeight(q);
                    bad+=Mathf.Abs(height-h)*.3f+(g.GroundKind(q,true)!=Valley.Ground.Dirt?3:0);
                    if(k>0)bad+=Mathf.Abs(height-g.GroundHeight(new Vector2(q.x,2*p.y-q.y)));
                }
                if(bad<best){best=bad;field=p;}
            }
            if(float.IsInfinity(best)){Line(false,"level slide start","none found");yield break;}
            float grade=(g.GroundHeight(field+Vector2.right*1.655f)-g.GroundHeight(field-Vector2.right*1.435f))/3.09f;
            float bank=(g.GroundHeight(field+Vector2.up*.78f)-g.GroundHeight(field-Vector2.up*.78f))/1.56f;
            Debug.Log($"PROBE NUMBERS slide start {field} grade {100*grade:F2}% bank {100*bank:F2}%");
            for(int car=0;car<3;car++)for(int half=0;half<2;half++){
                if(half==0){
                    g.PutBack21(0,farm.start+60,0);yield return Wait(pad,1);
                    if(!g.Lend21(Rally21.Pippin+car,farm.Point(farm.start+60),farm.Bearing(farm.start+60)))yield break;
                    yield return Wait(pad,1);
                }
                float way=half==0?1:-1,bestHold=0,bestGas=0,bestMean=0,bestSpeed=0,below=0,above=0;Drive10Surface soil=default;
                foreach(float gas in new[]{.35f,.5f,.7f,1f}){
                    g.SetPlace21(field,Mathf.PI/2);yield return Wait(pad,1.2f);
                    pad.Drive21(.3f,0,false,false,0);yield return null;yield return null;
                    g.Throw21(16,20*way,-.5f*way);
                    float t=0,held=0,low=0,high=0,sum=0,speed=0,last=20*way;int n=0;
                    while(t<6){
                        yield return null;float dt=Time.deltaTime;t+=dt;
                        float b=g.Slide21,rate=(b-last)/Mathf.Max(.001f,dt);last=b;
                        pad.Drive21(gas,Mathf.Clamp((b-20*way)*.06f+rate*.012f,-1,1),false,false,0);
                        if(t>1){sum+=b*way;speed+=g.Speed21;n++;if(b*way>15&&b*way<25)held+=dt;else if(b*way<=15)low+=dt;else high+=dt;}
                        soil=g.Under21;
                    }
                    if(held>bestHold||n>0&&bestHold==0){bestHold=held;below=low;above=high;bestGas=gas;bestMean=sum/n;bestSpeed=speed/n;}
                }
                string text=Rally21.Cars[car].name+(way>0?" right":" left")+" on "+soil,numbers="within 15-25 deg for "+bestHold.ToString("0.0")+" of 5 s at gas "+bestGas.ToString("0.00")+", mean "+bestMean.ToString("0")+" deg, "+(bestSpeed*3.6f).ToString("0")+$" km/h, low {below:F2} s, high {above:F2} s";
                if(car==0)Debug.Log("PROBE NUMBERS slide "+text+" "+numbers+" (front-wheel drive: a lift or the brake starts it)");
                else Line(bestHold>3,"slide held on the throttle "+text,numbers);
                if(half==1){g.PutBack21(0,farm.start+60,0);yield return Wait(pad,1);g.GiveBack21(farm.Point(farm.start+60),farm.Bearing(farm.start+60));yield return Wait(pad,1);}
            }
        }

        // The keyboard on gravel and mud: brake from 80 km/h, then steer as well. The course has to turn.
        static IEnumerator Keys(Homecoming g,Pad16Host pad){
            foreach(var soil in new[]{Rally21Soil.Gravel,Rally21Soil.Mud}){
                // the straightest, flattest 70 m of it
                int stage=0;float at=0,best=9;
                foreach(var s in Rally21.Stages)for(float a=s.start+30;a<s.finish-80;a+=10){
                    float bent=0;
                    for(float d=-10;d<=70;d+=5)bent=Mathf.Max(bent,s.Section(a+d).soil!=soil?9:Mathf.Abs(s.Bend(a+d))*30+Mathf.Abs(g.GroundHeight(s.Point(a+d))-g.GroundHeight(s.Point(a+d+5)))*.5f);
                    if(bent<best){best=bent;stage=s.index;at=a;}
                }
                var on=Rally21.Stages[stage];
                for(int car=0;car<3;car++){
                    g.PutBack21(stage,at,0);yield return Wait(pad,2);
                    // their own car stays behind, where nobody drives
                    g.PutBack21(stage,at-25,0,on.half+3);yield return Wait(pad,1);
                    if(!g.Lend21(Rally21.Pippin+car,on.Point(at),on.Bearing(at))){Line(false,"keys: no car");yield break;}
                    yield return Wait(pad,1.5f);
                    for(int way=-1;way<=1;way++){
                        g.PutBack21(stage,at,22.5f);
                        g.Keys21(Key.W);yield return null;yield return null;
                        var v0=g.Velocity21;var p0=g.Player21;float t=0;
                        while(t<.15f){t+=Time.deltaTime;g.Keys21(Key.S);yield return null;}
                        while(way!=0?t<1.35f:t<8&&g.Speed21>.6f){
                            t+=Time.deltaTime;
                            if(way==0)g.Keys21(Key.S);else g.Keys21(Key.S,way<0?Key.A:Key.D);
                            yield return null;
                        }
                        g.Keys21();
                        var v1=g.Velocity21;v0.y=v1.y=0;
                        float turned=Vector3.SignedAngle(v0,v1,Vector3.up),road=(g.Player21-p0).magnitude;
                        string text=Rally21.Cars[car].name+" on "+soil+" at "+on.name+" "+at.ToString("0")+": from "+(v0.magnitude*3.6f).ToString("0")+" km/h";
                        if(way==0)Line(road>20&&road<50,"keys stop "+text,"in "+road.ToString("0.0")+" m");
                        else Line(turned*way>7,"keys brake and steer "+(way<0?"left ":"right ")+text,"course "+turned.ToString("0.0")+" deg at "+(v1.magnitude*3.6f).ToString("0")+" km/h");
                        yield return Wait(pad,.6f);
                    }
                    // The same ground again and again, each time met at another point of the physics step: a car on its
                    // wheels must never be stopped by the edge between two triangles of it.
                    float least=99;int stops=0,dropped=Neighborhood.groundGhosts;
                    for(int pass=0;pass<12;pass++){
                        g.PutBack21(stage,at+pass*.137f,22.5f);float t=0;
                        while(t<.7f){t+=Time.deltaTime;g.Keys21(Key.S);yield return null;}
                        float left=g.Velocity21.magnitude;least=Mathf.Min(least,left);if(left<12)stops++;
                        g.Keys21();yield return null;
                    }
                    Line(stops==0,"twelve times over the same ground "+Rally21.Cars[car].name+" on "+soil,"stopped dead "+stops+", slowest after .7 s "+(least*3.6f).ToString("0")+" km/h, false contacts dropped "+(Neighborhood.groundGhosts-dropped));
                    g.GiveBack21(on.Point(at),on.Bearing(at));
                    yield return Wait(pad,1);
                }
            }
        }

        // Pictures for people: the cars, the starts by day, in rain and in the evening, the card and the map.
        static IEnumerator Around(Homecoming g,Pad16Host pad,string name,Vector3 at,Quaternion turn,float far){
            Vector3[] eyes={new Vector3(-.72f,.34f,.95f),new Vector3(.95f,.3f,-.85f),new Vector3(1.25f,.22f,0)};
            string[] names={" front"," rear"," side"};
            g.Clean21Set(true);
            for(int i=0;i<3;i++){
                g.HoldCamera(at+turn*(eyes[i]*far)+Vector3.up*.2f,at+Vector3.up*.65f,42);
                yield return Wait(pad,1.2f);Shot(name+names[i]);yield return Wait(pad,.2f);
            }
            g.ReleaseCamera();g.Clean21Set(false);
        }
        static IEnumerator Looks(Homecoming g,Pad16Host pad,Rally21Event e){
            foreach(var s in Rally21.Stages){
                Valley.RequestWeather(0,true);Valley.RequestHour(s.index==3?17.6f:s.index==1?15:11,true);
                g.PutBack21(s.index,s.start+70,0);yield return Wait(pad,1);
                yield return Stand(g,pad,s.index);
                yield return Wait(pad,4);Shot(s.name+" card");yield return Wait(pad,.2f);g.Clean21Set(true);
                var arch=g.GroundPoint(s.Point(s.start));var turn=Quaternion.Euler(0,s.Bearing(s.start)*Mathf.Rad2Deg,0);
                g.HoldCamera(arch+turn*new Vector3(-7,3.2f,-20),arch+turn*new Vector3(1,1.6f,4),55);yield return Wait(pad,1.5f);Shot(s.name+" start");yield return Wait(pad,.2f);
                g.HoldCamera(arch+turn*new Vector3(6,2.4f,17),arch+turn*new Vector3(-1,1.8f,-4),55);yield return Wait(pad,1.5f);Shot(s.name+" start back");yield return Wait(pad,.2f);
                var yard=g.GroundPoint(Homecoming.Bay21At(s.index,1));
                g.HoldCamera(yard+(arch-yard).normalized*9+Vector3.up*3,yard+Vector3.up*.7f,60);yield return Wait(pad,1.5f);Shot(s.name+" yard");yield return Wait(pad,.2f);
                g.HoldCamera(arch+turn*new Vector3(0,45,-25),arch+turn*new Vector3(0,0,25),60);yield return Wait(pad,1.5f);Shot(s.name+" above");yield return Wait(pad,.2f);
                g.ReleaseCamera();
                g.Clean21Set(false);
                if(s.index==2){Valley.RequestWeather(2,true);yield return Wait(pad,5);Shot(s.name+" rain");yield return Wait(pad,.2f);}
                if(s.index==3){Valley.RequestHour(19,true);yield return Wait(pad,3);Shot(s.name+" evening");yield return Wait(pad,.2f);}
                // close to the ground: edges, wheel lines, stones; one look per section
                foreach(var part in s.sections){
                    float a=Mathf.Clamp(part.from+30,s.start+20,s.finish-20);
                    if(part.soil==Rally21Soil.None)a=part.from+8;
                    g.PutBack21(s.index,a,0);yield return Wait(pad,2);
                    var p=g.GroundPoint(s.Point(a+7));var way=Quaternion.Euler(0,s.Bearing(a+7)*Mathf.Rad2Deg,0);
                    g.HoldCamera(p+way*new Vector3(3.5f,2.2f,-3),p+way*new Vector3(-1,0,9),58);
                    yield return Wait(pad,1.5f);Shot(s.name+" ground "+a.ToString("0")+" "+part.soil);yield return Wait(pad,.2f);
                    g.ReleaseCamera();
                }
            }
            Valley.RequestWeather(0,true);Valley.RequestHour(14,true);
            foreach(float a in new[]{1560f,1580f,1600f,1625f}){
                var s=Rally21.Stages[3];
                g.PutBack21(3,a,0);yield return Wait(pad,2);
                var p=g.GroundPoint(s.Point(a));var way=Quaternion.Euler(0,s.Bearing(a)*Mathf.Rad2Deg,0);
                g.HoldCamera(p+way*new Vector3(1,3,-9),p+way*new Vector3(0,.5f,9),62);yield return Wait(pad,1.2f);Shot("ravine "+a);yield return Wait(pad,.2f);
                g.ReleaseCamera();
            }
            var farm=Rally21.Stages[0];
            Valley.RequestWeather(0,true);Valley.RequestHour(14.5f,true);
            for(int car=0;car<3;car++){
                g.PutBack21(0,300,0);yield return Wait(pad,2);
                if(!g.Lend21(Rally21.Pippin+car,farm.Point(300),farm.Bearing(300)))break;
                yield return Wait(pad,.4f);pad.Drive21(.3f,0,false,false,0);yield return null;yield return Wait(pad,2.5f);
                var body=g.Body21At;var stand=g.Stance21();
                Debug.Log("PROBE NUMBERS stance "+Rally21.Cars[car].name+" gap "+(stand.x*1000).ToString("0")+" mm, wheels off arches "+(stand.y*1000).ToString("0")+" mm");
                yield return Around(g,pad,Rally21.Cars[car].name,Valley.CarPos,Valley.CarRot,car==2?5.2f:4.4f);
                yield return Wait(pad,1.5f);Shot(Rally21.Cars[car].name+" chase");yield return Wait(pad,.2f);
                g.Cabin21(true);yield return Wait(pad,1);Shot(Rally21.Cars[car].name+" cabin");yield return Wait(pad,.2f);g.Cabin21(false);
                Valley.RequestHour(20.5f,true);yield return Wait(pad,2);
                g.HoldCamera(Valley.CarPos+Valley.CarRot*new Vector3(3,1.5f,5),Valley.CarPos+Vector3.up*.6f,45);yield return Wait(pad,1);Shot(Rally21.Cars[car].name+" night");yield return Wait(pad,.2f);g.ReleaseCamera();
                Valley.RequestHour(14.5f,true);
                g.GiveBack21(farm.Point(300),farm.Bearing(300));yield return Wait(pad,1);
            }
            g.PutBack21(0,farm.start-3,0);yield return Wait(pad,2);
            g.Map21Open();yield return Wait(pad,1.5f);Shot("map");yield return Wait(pad,.3f);g.OpenPage(0);
            yield return Wait(pad,1);
        }

        static IEnumerator Stage(Homecoming g,Pad16Host pad,Rally21Event e,int index,int car,bool versus){
            var s=Rally21.Stages[index];
            string name=s.name+" in "+Rally21.Cars[car-1].name;
            g.Pad16Board();
            // somewhere else first, so that the card opens afresh
            g.PutBack21(index,s.start+60,0);yield return Wait(pad,1);
            yield return Stand(g,pad,index);
            if(e.Now!=Rally21Event.State.Card||e.Stage!=index){Line(false,name+" card",e.Now+" "+g.Busy21());yield break;}
            bool first=e.First;
            for(int i=0;i<5&&e.Choice!=car;i++)yield return Press(pad,false,false,-1);
            if(e.Versus!=versus)yield return Press(pad,false,false,1);
            Line(e.Choice==car&&e.Versus==versus&&(!first||e.Sky==0),name+" card choices",
                "choice "+e.Choice+" rivals "+e.Versus+" first "+first+", "+((s.finish-s.start)/1000).ToString("0.00")+" km");

            int weather=Valley.Weather,cash=g.StreetCash,drawn=e.Ghosts[index].Drawn;
            yield return Press(pad,true,false,0);
            float t=0;
            while(t<5&&e.Now!=Rally21Event.State.Count){t+=Time.deltaTime;pad.Drive21(0,0,false,false,0);yield return null;}
            if(e.Now!=Rally21Event.State.Count){Line(false,name+" start",e.Now.ToString());yield break;}
            var held=g.Player21;float moved=0;
            while(e.Now==Rally21Event.State.Count){
                pad.Drive21(1,0,false,false,0);
                moved=Mathf.Max(moved,(g.Player21-held).magnitude);
                yield return null;
            }
            Line(moved<1,name+" held on the countdown",moved.ToString("0.00")+" m");

            float limit=(s.finish-s.start)/5+90;t=0;
            bool hudSeen=false;
            Seen.Begin(g);int shots=0;var stand=g.Stance21();
            Line(Mathf.Abs(stand.x)<.05f&&Mathf.Abs(stand.y)<.05f,name+" stands on its wheels","gap "+(stand.x*1000).ToString("0")+" mm, wheels off the arches "+(stand.y*1000).ToString("0")+" mm");
            while(t<limit&&e.Now==Rally21Event.State.Run){
                t+=Time.deltaTime;cash=g.StreetCash;
                Steer(g,pad,s,e.Along,0,e.Offer);
                Seen.Frame(g,s.index,e.Along,Gas);
                float part=(e.Along-s.start)/(s.finish-s.start);
                if(t>3&&!hudSeen){hudSeen=true;bool there=e.Hud.OnScreen(out string how);Line(there,name+" HUD laid out on the screen",how);}
                if(Valley.Has("-rally21Quick")||Valley.Has("-rally21Shots")){
                    if(shots<8&&part>.06f+shots*.12f){Shot(s.name+" "+(int)(part*100)+(shots%4==2?" cabin":""));shots++;}
                    g.Cabin21(part>.27f&&part<.31f);
                }
                yield return null;
            }
            bool done=e.Now==Rally21Event.State.Results&&e.Ended.Length==0;
            var record=e.Records[index];g.Cabin21(false);
            Debug.Log("PROBE NUMBERS "+name+": "+(done?Rally21Hud.Time(e.FinishTime):"not finished")+", gold "+Rally21Hud.Time(s.gold)+" silver "+Rally21Hud.Time(s.silver)+" bronze "+Rally21Hud.Time(s.bronze)+"; "+Seen.Text);
            Line(Seen.LandingHits==0,name+" lands without a crash");
            Line(done,name+" finished",done?"time "+Rally21Hud.Time(e.FinishTime)+" stars "+e.Stars+" (gold "+Rally21Hud.Time(s.gold)+")":
                "at "+e.Along.ToString("0")+" of "+s.finish.ToString("0")+" m "+e.Ended);
            Line(!done||e.GatesPassed>=2,name+" split gates",e.GatesPassed+" at "+Rally21Hud.Time(e.Split[0])+" "+Rally21Hud.Time(e.Split[1]));
            Line(e.OffTrack==0,name+" stayed on the stage","off "+e.OffTrack+", put back "+e.PutBacks+", missed "+e.MissedGates+", damage "+Mathf.RoundToInt(e.Damage*100)+" %");
            Line(e.LeadCount>0&&e.LeadLow>=2.5f,name+" notes ahead of time",
                "lead least "+e.LeadLow.ToString("0.0")+" mean "+(e.LeadSum/Mathf.Max(1,e.LeadCount)).ToString("0.0")+" s over "+e.LeadCount);
            if(!first)Line(e.Ghosts[index].Drawn>drawn,name+" ghost drawn",(e.Ghosts[index].Drawn-drawn)+" frames");
            if(done){
                Line(record.best>0&&record.best<=e.FinishTime+.001f&&record.stars>=e.Stars,name+" best and stars kept",Rally21Hud.Time(record.best));
                if(e.NewBest)Line(Mathf.Abs(e.Ghosts[index].BestCount-Rally21.Clock*Rally21Ghost.Rate)<=2,name+" ghost recorded at 10 Hz",
                    e.Ghosts[index].BestCount+" samples, "+Rally21.Clock.ToString("0.0")+" s");
                Line(e.Money>0&&e.Banked==e.Money&&g.StreetCash>=cash+e.Money,name+" paid","$"+e.Money+" wallet +"+e.Banked);     // a stunt may be paid in the same frame
                if(versus)Line(e.Place>=1&&e.Place<=4&&e.RivalSplit[0,0]<e.RivalSplit[0,1]&&e.RivalSplit[0,1]<e.RivalTime[0],name+" rivals",
                    "place "+e.Place+" against "+Rally21Hud.Time(e.RivalTime[0])+" "+Rally21Hud.Time(e.RivalTime[1])+" "+Rally21Hud.Time(e.RivalTime[2]));
                yield return Wait(pad,1);Shot(s.name+" result");
                yield return Wait(pad,.5f);
                yield return Press(pad,true,false,0);
            }else{
                // brake and get out: the run is over
                yield return Wait(pad,3);
                yield return Press(pad,false,true,0);
                g.Pad16Board();
            }
            yield return Wait(pad,2);
            Line(e.Now!=Rally21Event.State.Run&&Rally21.Running<0&&g.Lent21<0&&Valley.Weather==weather,name+" all given back",
                e.Now+" lent "+g.Lent21+" weather "+Valley.Weather+"/"+weather);
        }
    }
}
#endif
