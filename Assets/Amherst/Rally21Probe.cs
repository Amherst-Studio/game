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

    public static class Rally21Probe
    {
        static int fails;
        static void Line(bool pass,string what,string numbers=""){
            if(!pass)fails++;
            Debug.Log((pass?"PROBE PASS rally ":"PROBE FAIL rally ")+what+(numbers.Length>0?"  "+numbers:""));
        }

        public static IEnumerator Run(Homecoming g,Rally21Event e){
            fails=0;
            float began=Time.realtimeSinceStartup;
            while((Pad16.Host==null||!Pad16.On&&Time.realtimeSinceStartup-began<60||g.Town21==null||g.Town21.Tile(g.Player21)==null)&&Time.realtimeSinceStartup-began<120)yield return null;
            if(Pad16.Host==null){Line(false,"pad");Application.Quit();yield break;}
            var pad=Pad16.Host;pad.Probe21();
            yield return new WaitForSeconds(3);

            Rules(e);
            Line(Rally21.Stages.Length==4,"four stages",Rally21.Stages.Length.ToString());

            // a wanted level keeps the card away
            var first=Rally21.Stages[0];
            bool quick=Valley.Has("-rally21Quick");
            g.Pad16Board();
            Line(e.Icons()==0,"no icon before the player has been near",e.Icons().ToString());
            g.StreetSetStars(1);
            yield return Stand(g,pad,0);
            Line(e.Icons()>0,"icon after the player has been near",e.Icons().ToString());
            Line(e.Now==Rally21Event.State.Idle,"no card while wanted",e.Now.ToString());
            g.StreetSetStars(0);
            yield return Wait(pad,1.5f);
            Line(e.Now==Rally21Event.State.Card&&e.Stage==0,"card at the arch",e.Now+" stage "+e.Stage);

            yield return Faults(g,pad,e);

            for(int s=0;s<Rally21.Stages.Length;s++){
                int runs=quick?1:3;
                for(int k=0;k<runs;k++){
                    int car=quick?Rally21.Stages[s].body-Rally21.Pippin+1:k+1;
                    yield return Stage(g,pad,e,s,car,k==1);
                }
            }

            double mean=e.CostSum/Mathf.Max(1,e.CostFrames);
            Line(mean<.5,"frame cost","mean "+mean.ToString("0.000")+" ms, worst in a run "+e.CostMost.ToString("0.00")+" ms, "+e.CostFrames+" frames");
            Line(fails==0,"probe",fails+" failed, own cars "+Rally21.CarsReady+", drive part "+Rally21.WheelsOwned);
            pad.Drive21(0,0,false,false,0);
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
            var r=e.Records[1];
            r.seen=true;r.best=101.25f;r.split1=30;r.split2=60;r.stars=2;r.paid=55;
            string text=e.Pack();r.best=0;r.stars=0;
            Line(e.Unpack(text)&&Mathf.Approximately(r.best,101.25f)&&r.stars==2&&r.paid==55,"save text",Rally21.SaveKey);
            r.seen=false;r.best=r.split1=r.split2=0;r.stars=r.paid=0;
        }

        static IEnumerator Wait(Pad16Host pad,float seconds){
            for(float t=0;t<seconds;t+=Time.deltaTime){pad.Drive21(0,0,false,false,0);yield return null;}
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

        // Hands on the wheel for one frame: aim at the line ahead, hold the pace a sensible driver would.
        static void Steer(Homecoming g,Pad16Host pad,Rally21Stage s,float along,float across,bool context){
            float v=g.Speed21;
            var aim=s.Beside(along+6+Mathf.Abs(v)*.45f,across)-g.Player21;
            float angle=Mathf.DeltaAngle(g.Heading21*Mathf.Rad2Deg,WorldData.Heading(aim)*Mathf.Rad2Deg)*Mathf.Deg2Rad;
            float want=22;
            for(float d=0;d<=60;d+=6){
                float there=Mathf.Max(5,s.Pace(Mathf.Max(s.start+20,along+d))*.72f);
                want=Mathf.Min(want,Mathf.Sqrt(there*there+2*4*d));
            }
            float gas=v<want?Mathf.Clamp((want-v)*.4f,.25f,1):v>want+2&&v>4?-.6f:0;
            pad.Drive21(gas,Mathf.Clamp(angle*2.4f,-1,1),context,false,0);
        }

        // Missed gate, off the track, put back, and leaving the car.
        static IEnumerator Faults(Homecoming g,Pad16Host pad,Rally21Event e){
            if(e.Now!=Rally21Event.State.Card){Line(false,"faults: no card");yield break;}
            var s=Rally21.Stages[0];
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
            while(t<limit&&e.Now==Rally21Event.State.Run){
                t+=Time.deltaTime;
                Steer(g,pad,s,e.Along,0,e.Offer);
                yield return null;
            }
            bool done=e.Now==Rally21Event.State.Results&&e.Ended.Length==0;
            var record=e.Records[index];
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
                Line(e.Money>0&&g.StreetCash==cash+e.Money,name+" paid","$"+e.Money);
                if(versus)Line(e.Place>=1&&e.Place<=4&&e.RivalSplit[0,0]<e.RivalSplit[0,1]&&e.RivalSplit[0,1]<e.RivalTime[0],name+" rivals",
                    "place "+e.Place+" against "+Rally21Hud.Time(e.RivalTime[0])+" "+Rally21Hud.Time(e.RivalTime[1])+" "+Rally21Hud.Time(e.RivalTime[2]));
                yield return Wait(pad,1.5f);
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
