#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

// -amherstTest -detail -live23Probe: the clock is put into each phase of a meet beside the circuit, the cars are
// watched on the ground and for jumps, a test driver takes part through a virtual pad at .93 of the pace, and then
// the player drives far off and nothing may be left. Pictures go to AMHERST_OUTPUT.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        int fails23,picture23;
        float gap23,jump23;int heard23;
        readonly float[] since23=new float[Race23.Most];
        readonly Vector2[] last23=new Vector2[Race23.Most];
        readonly bool[] seen23=new bool[Race23.Most];
        readonly double[] when23=new double[Race23.Most],whenReal23=new double[Race23.Most];

        void Line23(bool pass,string what,string numbers=""){
            if(!pass)fails23++;
            Debug.Log((pass?"PROBE PASS live ":"PROBE FAIL live ")+what+(numbers.Length>0?"  "+numbers:""));
        }
        void Shot23(string name){
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(folder))ScreenCapture.CaptureScreenshot(folder+"/"+(picture23++).ToString("00")+"-"+name+".png");
        }
        static float Hour23(float real)=>9+real/120;

        // Measured after everything has been drawn, as the player sees it.
        static readonly WaitForEndOfFrame Drawn23=new WaitForEndOfFrame();
        // Wheels on the ground, no car further than its speed carries it, and somebody is heard.
        void Watch23(Live23 e){
            for(int i=0;i<Race23.Most;i++){
                var c=e.cars[i];
                if(c==null||c.loose||e.Fade>.5f||!c.root.gameObject.activeInHierarchy){seen23[i]=false;continue;}   // behind the black screen they are set down
                for(int w=0;w<4;w++){
                    var at=c.wheels[w].position;
                    float off=Mathf.Abs(at.y-c.axles.x-data.Height(new Vector2(at.x,-at.z)));
                    if(off>.04f&&off>gap23+.02f)Debug.Log("PROBE live wheel off "+off.ToString("0.00")+" m: car "+i+" wheel "+w+" mode "+c.mode+" at "+at+" car "+c.map+" shown "+c.root.gameObject.activeInHierarchy+" frame "+Time.frameCount);
                    gap23=Mathf.Max(gap23,off);
                }
                if(seen23[i]){
                    // The time since it was last looked at; never more than half a second.
                    // Valley.Dt is what the town clock, and so the race, moved on by: the frame pacing hands out whole beats,
                    // which in one frame can be two or three where Time.deltaTime says one.
                    float since=Mathf.Min(.5f,Mathf.Max(Valley.Dt,(float)System.Math.Max(Time.timeAsDouble-when23[i],Time.unscaledTimeAsDouble-whenReal23[i])));
                    // The town clock can be a frame behind: a short frame after a long one still brings the long one's way.
                    float allowed=Mathf.Max(since,since23[i]);since23[i]=since;
                    float far=Vector2.Distance(c.map,last23[i])-Mathf.Abs(c.speed)*allowed;
                    if(far>.4f&&far>jump23+.1f)Debug.Log("PROBE live jump "+far.ToString("0.00")+" m in "+since.ToString("0.000")+" s, before "+allowed.ToString("0.000")+" s (game "+Valley.Dt.ToString("0.000")+" s) at "+c.speed.ToString("0.0")+" m/s: car "+i+" mode "+c.mode+" state "+e.Now+" phase "+e.phase+" frame "+Time.frameCount);
                    jump23=Mathf.Max(jump23,far);
                }
                last23[i]=c.map;seen23[i]=true;when23[i]=Time.timeAsDouble;whenReal23[i]=Time.unscaledTimeAsDouble;
                if(c.engine.isPlaying&&c.engine.volume>.05f)heard23++;
            }
        }
        IEnumerator Watched23(Live23 e,Pad16Host pad,float seconds){
            for(float t=0;t<seconds;t+=Time.deltaTime){pad.Drive21(0,0,false,false,0);yield return Drawn23;Watch23(e);}
        }
        IEnumerator Meet23At(Live23 e,Pad16Host pad,float real,float seconds){
            Valley.RequestHour(Hour23(real),true);
            yield return null;yield return null;
            System.Array.Clear(seen23,0,seen23.Length);
            yield return Watched23(e,pad,seconds);
        }

        void OnFoot23(Vector2 at,float facing){
            if(!walking){ParkPhysics();parked=player;parkedHeading=heading;walking=true;}
            player=at;heading=bodyAngle=facing;
        }
        // The next meet: the player leaves in the middle of the race, and the others drive theirs to the end.
        IEnumerator LeaveEarly23(Live23 e,Pad16Host pad){
            SetPlace21(e.StartSpot,WorldData.Heading(e.Way(e.L-15)));
            yield return Meet23At(e,pad,320,2);
            for(int i=0;i<3;i++){pad.Drive21(0,0,true,false,0);yield return null;}
            for(float t=0;t<20&&e.Now!=Live23.State.Run;t+=Time.deltaTime){pad.Drive21(0,0,false,false,0);yield return Drawn23;Watch23(e);}
            Line23(e.Now==Live23.State.Run,"second race started",e.Now.ToString());
            if(e.Now!=Live23.State.Run)yield break;
            // Off to the side of the start, out of everybody's way.
            yield return Watched23(e,pad,12);
            var race=e.race;int points=0;foreach(int p in e.Points)points+=p;
            var before=new float[Race23.Most-1];
            for(int i=0;i<before.Length;i++)before[i]=race.Cars[i].along;
            float left=race.Time;
            e.Stop("You left the race");
            Line23(e.Now==Live23.State.Idle&&!Rally21.Held,"the player is free after leaving",e.Now.ToString());
            yield return Watched23(e,pad,10);
            int driving=0;
            for(int i=0;i<before.Length;i++)if(race.Cars[i].along>before[i]+60)driving++;
            Line23(e.race==race&&driving>=before.Length-1&&race.Time-left>8&&race.Time-left<13,"the others race on",
                driving+" of "+before.Length+" cars, race clock +"+(race.Time-left).ToString("0.0")+" s in 10 s");
            Shot23("race-goes-on");
            for(float t=0;t<300&&!race.Over;t+=Time.deltaTime){yield return Drawn23;Watch23(e);}
            yield return Watched23(e,pad,2);
            int after=0,home=0;foreach(int p in e.Points)after+=p;
            for(int i=0;i<before.Length;i++)if(race.Cars[i].finish>0)home++;
            Line23(race.Over&&home>=before.Length-1&&after>points,"it ends with a result",home+" cars finished, points +"+(after-points)+", race "+race.Time.ToString("0")+" s");
        }
        // Mean frame time with the race drawn and with all of it switched off, at the same spot.
        IEnumerator Frames23(Live23 e,Pad16Host pad){
            SetPlace21(Circuit23.View,.88f);
            yield return Meet23At(e,pad,100,3);
            int rate=Application.targetFrameRate,sync=QualitySettings.vSyncCount;
            Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;
            // all, without the people and dressing, without the cars, without either; the race stands still after the first
            var ms=new float[4];
            for(int turn=0;turn<4;turn++){
                if(turn>0){down23=true;e.Shown(turn==1,turn==2);}
                for(float t=0;t<1.5f;t+=Time.unscaledDeltaTime)yield return null;
                int n=0;float sum=0;
                while(sum<4){yield return null;sum+=Time.unscaledDeltaTime;n++;}
                ms[turn]=sum/n*1000;
            }
            down23=false;e.Shown(true,true);
            Application.targetFrameRate=rate;QualitySettings.vSyncCount=sync;
            Debug.Log("PROBE live frame time: six cars near "+ms[0].ToString("0.00")+" ms, cars only "+ms[1].ToString("0.00")+
                " ms, dressing only "+ms[2].ToString("0.00")+" ms, none "+ms[3].ToString("0.00")+" ms");
        }
        // The game camera is held for one picture.
        IEnumerator Close23(Live23 e,Pad16Host pad,Vector3 eye,Vector3 aim,float fov,string name){
            HoldCamera(eye,aim,fov);
            yield return Watched23(e,pad,1);
            Shot23(name);
            yield return null;yield return null;
            ReleaseCamera();
        }
        // Stands on the road of the circuit ahead of the leader: nobody may touch.
        IEnumerator Walker23(Live23 e,Pad16Host pad){
            yield return Meet23At(e,pad,95,2);
            var lead=e.cars[e.race.Cars[e.race.Order[0]].driver];
            float at=lead.along+75;
            OnFoot23(e.Beside(at,.8f),WorldData.Heading(-e.Way(at)));
            float least=99;int passed=0;var was=new float[Race23.Most];
            for(int i=0;i<Race23.Most;i++)was[i]=e.Apart(at-e.cars[i].along);
            bool shot=false;
            for(float t=0;t<25;t+=Time.deltaTime){
                yield return Drawn23;Watch23(e);
                for(int i=0;i<Race23.Most;i++){
                    var c=e.cars[i];
                    least=Mathf.Min(least,(c.map-player).magnitude);
                    float ahead=e.Apart(at-c.along);
                    if(was[i]>0&&ahead<=0)passed++;
                    was[i]=ahead;
                    if(!shot&&(c.map-player).magnitude<11){Shot23("walker-on-the-course");shot=true;}
                }
            }
            Line23(least>1.6f&&passed>=3,"cars go round a player on foot","nearest "+least.ToString("0.00")+" m, "+passed+" passed");
            walking=false;
        }
        // Along Bay Road past the race at 12 m/s, six pictures, in the lane a player drives in.
        IEnumerator DriveBy23(Live23 e,Pad16Host pad){
            var road=new System.Collections.Generic.List<Vector2>();float near=1e9f,wide=3;
            foreach(var r in data.roads){
                if(r.name!="Bay Road")continue;
                foreach(var p in r.points){
                    float d=(p-Circuit23.View).magnitude;
                    if(d<near){near=d;road.Clear();road.AddRange(r.points);wide=WorldData.HalfRoad(r,1,0);}
                }
            }
            if(road.Count<2){Line23(false,"drive-by","no Bay Road");yield break;}
            for(int more=0;more<12;more++)foreach(var r in data.roads){
                if(r.name!="Bay Road")continue;
                var a=r.points[0];var b=r.points[r.points.Length-1];
                Vector2 head=road[0],tail=road[road.Count-1];
                if((road[1]-a).sqrMagnitude<1||(road[1]-b).sqrMagnitude<1||(road[road.Count-2]-a).sqrMagnitude<1||(road[road.Count-2]-b).sqrMagnitude<1)continue;
                if((a-tail).sqrMagnitude<4){for(int i=1;i<r.points.Length;i++)road.Add(r.points[i]);}
                else if((b-tail).sqrMagnitude<4){for(int i=r.points.Length-2;i>=0;i--)road.Add(r.points[i]);}
                else if((b-head).sqrMagnitude<4)road.InsertRange(0,new System.ArraySegment<Vector2>(r.points,0,r.points.Length-1));
                else if((a-head).sqrMagnitude<4){for(int i=1;i<r.points.Length;i++)road.Insert(0,r.points[i]);}
            }
            var along=new System.Collections.Generic.List<Vector2>();
            for(int i=1;i<road.Count;i++)for(float t=0,l=Vector2.Distance(road[i-1],road[i]);t<l;t+=2)along.Add(Vector2.Lerp(road[i-1],road[i],t/l));
            int mid=0;for(int i=0;i<along.Count;i++)if((along[i]-Circuit23.View).sqrMagnitude<(along[mid]-Circuit23.View).sqrMagnitude)mid=i;
            int from=Mathf.Max(0,mid-50),to=Mathf.Min(along.Count-1,mid+45);
            // The right-hand lane of the game's road line, half way between its middle and its edge.
            var lane=new System.Collections.Generic.List<Vector2>(along);
            for(int i=from;i<=to;i++){
                var way=(along[Mathf.Min(along.Count-1,i+1)]-along[Mathf.Max(0,i-1)]).normalized;
                lane[i]=along[i]+new Vector2(-way.y,way.x)*(wide*.5f);
            }
            along=lane;
            // The entrance as a driver comes to it.
            var door=Circuit23.GateSign-Circuit23.GateAlong*22-Circuit23.GateIn*3;
            HoldCamera(GroundPoint(door,1.5f),GroundPoint(Circuit23.GateSign,1.3f),45);
            yield return Meet23At(e,pad,128,2);
            Shot23("entrance");
            yield return null;yield return null;ReleaseCamera();
            SetPlace21(along[from],WorldData.Heading(along[Mathf.Min(from+3,to)]-along[from]));
            yield return Meet23At(e,pad,130,1);
            int at=from,shots=0;float gone=0,worst=0;
            for(float t=0;t<25&&at<to-6&&shots<6;t+=Time.deltaTime){
                while(at<to&&(along[at]-player).sqrMagnitude>(along[at+1]-player).sqrMagnitude)at++;
                var aim=along[Mathf.Min(to,at+5)]-player;
                float angle=Mathf.DeltaAngle(heading*Mathf.Rad2Deg,WorldData.Heading(aim)*Mathf.Rad2Deg)*Mathf.Deg2Rad;
                pad.Drive21(speed<12?Mathf.Clamp((12-speed)*.3f,.2f,1):0,Mathf.Clamp(angle*2.4f,-1,1),false,false,0);
                yield return Drawn23;Watch23(e);
                gone+=Mathf.Abs(speed)*Time.deltaTime;worst=Mathf.Max(worst,Mathf.Abs(speed));
                if(gone>shots*20+10)Shot23("drive-by-"+(++shots));
            }
            pad.Drive21(0,0,false,false,0);
            Line23(shots==6,"drive-by",shots+" pictures, fastest "+worst.ToString("0.0")+" m/s");
        }

        IEnumerator Probe23(Live23 e){
            fails23=picture23=0;
            float began=Time.realtimeSinceStartup;
            while((Pad16.Host==null||!Pad16.On&&Time.realtimeSinceStartup-began<60||town==null||town.Tile(player)==null)&&Time.realtimeSinceStartup-began<120)yield return null;
            if(Pad16.Host==null){Line23(false,"pad");Application.Quit();yield break;}
            var pad=Pad16.Host;pad.Probe21();
            dayRate=HoursPerSecond;
            yield return new WaitForSeconds(3);
            Pad16Board();

            string kept=e.Pack();
            Line23(e.Unpack(kept)&&e.Pack()==kept,"save text",kept);

            // beside the road, where a driver passes by
            SetPlace21(Circuit23.View,.88f);
            yield return Watched23(e,pad,4);
            Line23(e.Built,"made within reach",e.Built.ToString());
            Line23(e.line.Length==Circuit23.Points+1,"circuit line");

            yield return Meet23At(e,pad,10,5);
            Line23(e.phase==Meet23.Phase.Gather,"gather",e.phase.ToString());
            yield return Meet23At(e,pad,32,12);
            Shot23("leaving-the-paddock");
            yield return Meet23At(e,pad,48,9);
            Line23(e.phase==Meet23.Phase.Grid&&e.race!=null,"grid",e.phase.ToString());
            Line23(e.Horns>0,"horn before the start",e.Horns.ToString());

            heard23=0;int dust=e.Dusted;
            yield return Meet23At(e,pad,64,1);
            yield return Watched23(e,pad,8);
            Shot23("passing-driver");
            yield return Watched23(e,pad,20);
            Line23(e.phase==Meet23.Phase.Race&&e.race.Time>20,"race runs",e.race.Time.ToString("0.0"));
            Line23(heard23>0,"engines heard",heard23.ToString());
            Line23(e.Dusted>dust,"dust alive",(e.Dusted-dust).ToString());

            // a hairpin from outside the tape, with two cars in it
            yield return Meet23At(e,pad,120,1);
            var spot=e.Beside(610,-16);
            SetPlace21(spot,WorldData.Heading(e.Point(610)-spot));
            for(float t=0;t<70;t+=Time.deltaTime){
                yield return Drawn23;Watch23(e);
                int there=0;foreach(var c in e.cars)if(c!=null&&(c.map-e.Point(610)).sqrMagnitude<22*22)there++;
                if(there>=2)break;
            }
            Shot23("hairpin");

            yield return Meet23At(e,pad,75,2);
            for(int k=0;k<2;k++){
                var car=e.cars[e.race.Cars[e.race.Order[k*2]].driver];
                var spot23=e.Beside(car.along+38,k==0?7:-7);
                HoldCamera(GroundPoint(spot23,1.4f),GroundPoint(car.map,.8f),28);
                for(float t=0;t<4&&(car.map-spot23).magnitude>11;t+=Time.deltaTime){
                    yield return Drawn23;Watch23(e);HoldCamera(GroundPoint(spot23,1.4f),GroundPoint(car.map,.8f),38);
                }
                Shot23("close-racing-"+(k+1));
                yield return null;yield return null;ReleaseCamera();
            }
            yield return Frames23(e,pad);
            System.Array.Clear(seen23,0,seen23.Length);
            yield return Walker23(e,pad);
            yield return DriveBy23(e,pad);

            yield return Meet23At(e,pad,289,8);
            Line23(e.phase==Meet23.Phase.Cool,"cool-down",e.phase.ToString());
            Valley.RequestHour(22,true);
            yield return null;yield return null;
            System.Array.Clear(seen23,0,seen23.Length);
            yield return Watched23(e,pad,100);
            int parked=0;for(int i=0;i<Race23.Most;i++)if((e.cars[i].map-Circuit23.Bays[i]).magnitude<.5f)parked++;
            Line23(parked==Race23.Most,"all cars drove back to the paddock",parked+" of "+Race23.Most);
            var box=Circuit23.Paddock+WorldData.Direction(Circuit23.ArchBearing+Mathf.PI*.5f)*11;
            SetPlace21(box,WorldData.Heading(Circuit23.Bays[0]*.5f+Circuit23.Bays[1]*.5f-box));
            yield return Meet23At(e,pad,8,4);
            Line23(e.Standing(0)&&e.Standing(1),"Danny and Bah in the paddock",e.cars[0].map+" "+e.cars[1].map);
            Shot23("paddock");
            var front=-WorldData.Direction(Circuit23.BayBearing);
            var row=WorldData.Direction(Circuit23.ArchBearing);
            yield return Close23(e,pad,GroundPoint(Circuit23.Bays[0]+front*7-row*3,1.7f),GroundPoint(Circuit23.Bays[1],.9f),50,"close-bays");
            yield return Close23(e,pad,GroundPoint(Circuit23.Bays[3]+front*6+row*1.5f,1.3f),GroundPoint(Circuit23.Bays[3],.8f),50,"close-car-side");
            var stand=Circuit23.Stands[0];var look=WorldData.Direction(stand.z);
            yield return Close23(e,pad,GroundPoint(new Vector2(stand.x,stand.y)+look*9,1.8f),GroundPoint(new Vector2(stand.x,stand.y),1),50,"close-spectators");
            // on foot beside Danny
            var home=Circuit23.Bays[0]+WorldData.Direction(Circuit23.ArchBearing)*1.25f;
            OnFoot23(home+WorldData.Direction(Circuit23.ArchBearing+Mathf.PI*.5f)*2.2f,WorldData.Heading(WorldData.Direction(Circuit23.ArchBearing-Mathf.PI*.5f)));
            int bubbles=e.Bubbles;
            yield return Watched23(e,pad,2);
            Shot23("danny-speaks");
            Line23(e.Bubbles>bubbles,"a driver speaks in the talk system",(e.Bubbles-bubbles)+" bubbles");
            walking=false;

            // taking part
            SetPlace21(e.StartSpot,WorldData.Heading(e.Way(e.L-15)));
            yield return Meet23At(e,pad,20,2);
            e.Longest=0;
            Line23(e.Now==Live23.State.Card,"card at the grid",e.Now+" "+Busy21());
            Line23(e.Hud.CardOnScreen,"card on screen");
            for(int i=0;i<3;i++){pad.Drive21(0,0,true,false,0);yield return null;}
            float wait=0;
            while(wait<6&&e.Now!=Live23.State.Count){wait+=Time.deltaTime;pad.Drive21(0,0,false,false,0);yield return null;}
            Line23(e.Now==Live23.State.Count&&e.race!=null,"countdown",e.Now.ToString());
            yield return Watched23(e,pad,1.5f);
            Shot23("grid");
            var held=player;float moved=0;
            while(e.Now==Live23.State.Count){pad.Drive21(1,0,false,false,0);moved=Mathf.Max(moved,(player-held).magnitude);yield return Drawn23;Watch23(e);}
            Line23(moved<1,"held on the countdown",moved.ToString("0.00")+" m");
            Line23(e.Longest<=12,"no long frame from the card to the go",e.Longest.ToString("0.0")+" ms in the race's own code, limit 12");

            int cash=StreetCash,points=0;foreach(int p in e.Points)points+=p;
            for(float t=0;t<330&&e.Now==Live23.State.Run;t+=Time.deltaTime){
                float v=speed;
                var aim=e.Point(e.Along+6+Mathf.Abs(v)*.45f)-player;
                float angle=Mathf.DeltaAngle(heading*Mathf.Rad2Deg,WorldData.Heading(aim)*Mathf.Rad2Deg)*Mathf.Deg2Rad;
                float want=36;
                for(float d=0;d<=60;d+=6){
                    float there=Mathf.Max(5,e.track.pace[(int)(e.Wrap(e.Along+d)/2)%e.track.pace.Length]*.93f);
                    want=Mathf.Min(want,Mathf.Sqrt(there*there+2*4*d));
                }
                pad.Drive21(v<want?Mathf.Clamp((want-v)*.4f,.25f,1):v>want+2&&v>4?-.6f:0,Mathf.Clamp(angle*2.4f,-1,1),false,false,0);
                yield return Drawn23;
                Watch23(e);
            }
            Line23(e.Now==Live23.State.Results,"race finished",e.Now+" "+e.Ended+" time "+e.Clock.ToString("0.0"));
            yield return Watched23(e,pad,2);
            Shot23("results");
            for(float t=0;t<90&&!e.race.Over;t+=Time.unscaledDeltaTime)yield return Watched23(e,pad,1);
            int after=0;foreach(int p in e.Points)after+=p;
            Line23(e.Place>=1&&e.Place<=6&&after-points==28&&e.Paid>0&&StreetCash-cash>=e.Paid,"results",
                "place "+e.Place+" paid "+e.Paid+" points "+(after-points)+" cash +"+(StreetCash-cash));
            Line23(StreetCash-cash==e.Paid,"no money but the prize",(StreetCash-cash-e.Paid).ToString());
            var stored=U4Save.Get(Live23.SaveKey);
            Line23(stored==e.Pack(),"saved",stored??"nothing");

            e.Longest=0;
            for(int i=0;i<3;i++){pad.Drive21(0,0,true,false,0);yield return null;}
            yield return Watched23(e,pad,3);
            Line23(e.Longest<=12,"no long frame on leaving the results",e.Longest.ToString("0.0")+" ms in the race's own code, limit 12");
            Line23(e.Now==Live23.State.Idle&&!Rally21.Held,"left the results",e.Now.ToString());

            yield return LeaveEarly23(e,pad);

            Line23(gap23<.04f,"cars on the ground",(gap23*100).ToString("0.0")+" cm");
            Line23(jump23<.4f,"no jump",jump23.ToString("0.00")+" m beyond speed x frame time, limit 0.40 m");
            double cost=e.CostFrames>0?e.CostSum/e.CostFrames:0;
            double crowd59=e.crowdTicks59*1000.0/System.Diagnostics.Stopwatch.Frequency;
            double mean59=crowd59/System.Math.Max(1,e.crowdFrames59);
            Line23(e.crowdPoses59>0&&mean59<.3,"crowd and drivers",
                $"mean {mean59:F4} ms/frame, {crowd59/System.Math.Max(1,e.crowdPoses59):F5} ms/person over {e.crowdFrames59} frames");
            Line23(cost<.6,"cost","mean "+cost.ToString("0.000")+" ms, most "+e.CostMost.ToString("0.00")+" ms over "+e.CostFrames+" frames");

            SetPlace21(Circuit23.View+new Vector2(900,-900),0);
            yield return Watched23(e,pad,3);
            Line23(!e.Built&&!GameObject.Find("Race cars")&&!GameObject.Find("Circuit 23"),"nothing left far away");

            Debug.Log("PROBE live done, "+fails23+" failed");
            Application.Quit();
        }
    }
}
#endif
