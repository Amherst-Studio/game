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
        readonly Vector2[] last23=new Vector2[Race23.Most];
        readonly bool[] seen23=new bool[Race23.Most];

        void Line23(bool pass,string what,string numbers=""){
            if(!pass)fails23++;
            Debug.Log((pass?"PROBE PASS live ":"PROBE FAIL live ")+what+(numbers.Length>0?"  "+numbers:""));
        }
        void Shot23(string name){
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(folder))ScreenCapture.CaptureScreenshot(folder+"/"+(picture23++).ToString("00")+"-"+name+".png");
        }
        static float Hour23(float real)=>9+real/120;

        // Wheels on the ground, no car further than its speed carries it, and somebody is heard.
        void Watch23(Live23 e){
            for(int i=0;i<Race23.Most;i++){
                var c=e.cars[i];
                if(c==null||c.loose){seen23[i]=false;continue;}
                for(int w=0;w<4;w++){
                    var at=c.wheels[w].position;
                    gap23=Mathf.Max(gap23,Mathf.Abs(at.y-c.axles.x-data.Height(new Vector2(at.x,-at.z))));
                }
                if(seen23[i])jump23=Mathf.Max(jump23,Vector2.Distance(c.map,last23[i])-Mathf.Abs(c.speed)*Time.deltaTime);
                last23[i]=c.map;seen23[i]=true;
                if(c.engine.isPlaying&&c.engine.volume>.05f)heard23++;
            }
        }
        IEnumerator Watched23(Live23 e,Pad16Host pad,float seconds){
            for(float t=0;t<seconds;t+=Time.deltaTime){pad.Drive21(0,0,false,false,0);yield return null;Watch23(e);}
        }
        IEnumerator Meet23At(Live23 e,Pad16Host pad,float real,float seconds){
            Valley.RequestHour(Hour23(real),true);
            yield return null;yield return null;
            System.Array.Clear(seen23,0,seen23.Length);
            yield return Watched23(e,pad,seconds);
        }

        IEnumerator Probe23(Live23 e){
            fails23=picture23=0;
            float began=Time.realtimeSinceStartup;
            while((Pad16.Host==null||!Pad16.On&&Time.realtimeSinceStartup-began<60||town==null||town.Tile(player)==null)&&Time.realtimeSinceStartup-began<120)yield return null;
            if(Pad16.Host==null){Line23(false,"pad");Application.Quit();yield break;}
            var pad=Pad16.Host;pad.Probe21();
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
                yield return null;Watch23(e);
                int there=0;foreach(var c in e.cars)if(c!=null&&(c.map-e.Point(610)).sqrMagnitude<22*22)there++;
                if(there>=2)break;
            }
            Shot23("hairpin");

            yield return Meet23At(e,pad,289,8);
            Line23(e.phase==Meet23.Phase.Cool,"cool-down",e.phase.ToString());
            yield return Meet23At(e,pad,2,70);
            var box=Circuit23.Paddock+WorldData.Direction(Circuit23.ArchBearing+Mathf.PI*.5f)*11;
            SetPlace21(box,WorldData.Heading(Circuit23.Bays[0]*.5f+Circuit23.Bays[1]*.5f-box));
            yield return Meet23At(e,pad,8,4);
            Line23(e.Standing(0)&&e.Standing(1),"Danny and Bah in the paddock",e.cars[0].map+" "+e.cars[1].map);
            Shot23("paddock");

            // taking part
            SetPlace21(e.StartSpot,WorldData.Heading(e.Way(e.L-15)));
            yield return Meet23At(e,pad,20,2);
            Line23(e.Now==Live23.State.Card,"card at the grid",e.Now+" "+Busy21());
            Line23(e.Hud.CardOnScreen,"card on screen");
            for(int i=0;i<3;i++){pad.Drive21(0,0,true,false,0);yield return null;}
            float wait=0;
            while(wait<6&&e.Now!=Live23.State.Count){wait+=Time.deltaTime;pad.Drive21(0,0,false,false,0);yield return null;}
            Line23(e.Now==Live23.State.Count&&e.race!=null,"countdown",e.Now.ToString());
            yield return Watched23(e,pad,1.5f);
            Shot23("grid");
            var held=player;float moved=0;
            while(e.Now==Live23.State.Count){pad.Drive21(1,0,false,false,0);moved=Mathf.Max(moved,(player-held).magnitude);yield return null;Watch23(e);}
            Line23(moved<1,"held on the countdown",moved.ToString("0.00")+" m");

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
                yield return null;
                Watch23(e);
            }
            Line23(e.Now==Live23.State.Results,"race finished",e.Now+" "+e.Ended+" time "+e.Clock.ToString("0.0"));
            yield return Watched23(e,pad,2);
            Shot23("results");
            int after=0;foreach(int p in e.Points)after+=p;
            Line23(e.Place>=1&&e.Place<=6&&after-points==28&&StreetCash-cash==e.Paid,"results",
                "place "+e.Place+" paid "+e.Paid+" points "+(after-points));
            var stored=U4Save.Get(Live23.SaveKey);
            Line23(stored==e.Pack(),"saved",stored??"nothing");

            for(int i=0;i<3;i++){pad.Drive21(0,0,true,false,0);yield return null;}
            yield return Watched23(e,pad,3);
            Line23(e.Now==Live23.State.Idle&&!Rally21.Held,"left the results",e.Now.ToString());

            Line23(gap23<.04f,"cars on the ground",(gap23*100).ToString("0.0")+" cm");
            Line23(jump23<.4f,"no jump",jump23.ToString("0.00")+" m in a frame");
            double cost=e.CostFrames>0?e.CostSum/e.CostFrames:0;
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
