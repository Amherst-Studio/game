#if AMHERST_TESTS
using System.Collections;
using System.Globalization;
using System.Text;
using UnityEngine;

// -amherstTest -detail -dirt29Probe: one driver with fixed rules (full throttle unless the bend ahead asks for the
// brake) takes the circuit beside Bay Road in a car on loan for a flying start and three laps, then 0 to 60 mph and the
// braking from it on one straight road with gravel, mud and asphalt under the wheels, then the player's own car there.
// Nothing in the driver looks at grip, power or a pace table, so it is the same driver before and after a change.
// -dirt29Car 1..3 (Pippin, Vetta, Quabbin), -dirt29Short: no laps. -dirt29Map: the race and stage screens, for pictures.
namespace Amherst
{
    internal static class Dirt29
    {
        public static Rally21Soil Soil;
        public static float Drive,Brake,Side,Roll,Earth;   // N along the way the car goes, summed over physics steps
        public static void Wheel(Vector3 velocity,Vector3 forward,Vector3 right,float fx,float fy,float resist){
            var way=velocity.sqrMagnitude>1?velocity.normalized:forward;
            float along=Vector3.Dot(forward,way);
            if(fx>0)Drive+=fx*along;else Brake-=fx*along;
            Side-=fy*Vector3.Dot(right,way);
            Roll+=resist*along;
        }
        public static void Plough(Vector3 velocity,Vector3 force){if(velocity.sqrMagnitude>1)Earth-=Vector3.Dot(force,velocity.normalized);}
        public static void Zero()=>Drive=Brake=Side=Roll=Earth=0;
    }

    public sealed partial class Homecoming
    {
        static string N29(float v,string f="0.0")=>v.ToString(f,CultureInfo.InvariantCulture);
        float steps29;
        void Say29(string text)=>Debug.Log("PROBE dirt "+text);

        // The driver. line: a point every 2 m. Returns the throttle (negative: brake).
        float Drive29(Pad16Host pad,System.Func<float,Vector2> point,float along){
            float v=Mathf.Abs(speed);
            var aim=point(along+5+v*.4f)-player;
            float angle=Mathf.DeltaAngle(heading*Mathf.Rad2Deg,WorldData.Heading(aim)*Mathf.Rad2Deg)*Mathf.Deg2Rad;
            float want=60;
            for(float d=0;d<=120;d+=4){
                Vector2 a=point(along+d-8),b=point(along+d),c=point(along+d+8);
                float bend=Mathf.Abs(Vector2.SignedAngle(b-a,c-b))*Mathf.Deg2Rad/8;
                want=Mathf.Min(want,Mathf.Sqrt(6/Mathf.Max(1e-4f,bend)+2*5*d));
            }
            float gas=v<want?Mathf.Clamp((want-v)*.6f,.3f,1):v>want+1.5f&&v>4?-Mathf.Clamp((v-want)*.25f,.3f,1):0;
            if(gas>0&&Mathf.Abs(Slide21)>30)gas=Mathf.Min(gas,.4f);
            pad.Drive21(gas,Mathf.Clamp(angle*2.4f,-1,1),false,false,0);
            return gas;
        }

        IEnumerator Probe29(Live23 e){
            float began=Time.realtimeSinceStartup;
            while((Pad16.Host==null||!Pad16.On&&Time.realtimeSinceStartup-began<60||town==null||town.Tile(player)==null)&&Time.realtimeSinceStartup-began<120)yield return null;
            if(Pad16.Host==null){Say29("no pad");Application.Quit();yield break;}
            var pad=Pad16.Host;pad.Probe21();
            Valley.RequestHour(8,true);Valley.RequestWeather(0,true);
            yield return new WaitForSeconds(3);
            Pad16Board();
            int car=2;
            var args=System.Environment.GetCommandLineArgs();
            for(int i=0;i+1<args.Length;i++)if(args[i]=="-dirt29Car")int.TryParse(args[i+1],out car);
            if(Valley.Has("-dirt29Map")){yield return Map29(e,pad);Say29("probe done");Application.Quit();yield break;}
            SetPlace21(e.Beside(-60,0),WorldData.Heading(e.Way(-60)));
            yield return Wait29(pad,3);
            bool lent=Lend21(Rally21.Pippin+car-1,e.Beside(-60,0),WorldData.Heading(e.Way(-60)));
            yield return Wait29(pad,2);
            Say29("car "+Rally21.Cars[car-1].name+" lent "+lent+" weather "+Valley.Weather+" wet "+N29(Valley.Wet,"0.00"));
            if(!Valley.Has("-dirt29Short"))yield return Laps29(e,pad);
            yield return Straight29(pad,Rally21.Cars[car-1].name);
            Say29("probe done");
            Application.Quit();
        }
        IEnumerator Wait29(Pad16Host pad,float seconds){for(float t=0;t<seconds;t+=Time.deltaTime){pad.Drive21(0,0,false,false,0);yield return null;}}

        IEnumerator Laps29(Live23 e,Pad16Host pad){
            float L=e.L;
            // the sharpest bend: the middle of the hairpin, and where the road is nearly straight again after it
            float sharp=0,hairpin=0,most=0;
            for(float a=0;a<L;a+=2){float b=Mathf.Abs(e.track.bend[(int)(a/2)%e.track.bend.Length]);if(b>sharp){sharp=b;hairpin=a;}}
            float exit=hairpin;while(Mathf.Abs(e.track.bend[(int)(e.Wrap(exit)/2)%e.track.bend.Length])>.012f&&exit<hairpin+200)exit+=2;
            // the longest straight
            float run=0,strait=0,end=0;
            for(float a=0;a<L*2;a+=2){
                if(Mathf.Abs(e.track.bend[(int)(e.Wrap(a)/2)%e.track.bend.Length])<.006f){run+=2;if(run>strait&&run<L){strait=run;end=a;}}else run=0;
            }
            Say29("lap "+N29(L,"0")+" m, hairpin at "+N29(hairpin,"0")+" radius "+N29(1/sharp)+" m, exit at "+N29(exit,"0")+", longest straight "+N29(strait,"0")+" m to "+N29(e.Wrap(end),"0"));
            float along=-60,across=0,clock=0,lapStart=0,off=0,worstOff=0,top=0,exitSum=0,exitAt30=0,spinSum=0,slideSum=0,n=0;
            int lap=0,hits=Impacts21,exits=0;bool passed=false,passed30=false;
            float sum=0,best=1e9f,next=0;
            var trace=new StringBuilder();
            int weather=Valley.Weather;
            Dirt29.Zero();int samples=0;float mark=0;
            while(clock<400&&lap<4){
                float last=along;
                along=e.Project(player,along,30,out across);
                float v=Mathf.Abs(speed);
                float gas=Drive29(pad,a=>e.Point(a),along);
                yield return new WaitForFixedUpdate();
                clock+=Time.fixedDeltaTime;
                if(along>=next){
                    if(lap>0){float time=clock-lapStart;sum+=time;best=Mathf.Min(best,time);Say29("lap "+lap+" "+N29(time,"0.00")+" s");}
                    lapStart=clock;lap++;next+=L;passed=passed30=false;
                }
                if(lap<1||lap>3)continue;
                off+=Mathf.Abs(across)>Circuit23.Half+.5f?Time.fixedDeltaTime:0;worstOff=Mathf.Max(worstOff,Mathf.Abs(across));
                top=Mathf.Max(top,v);slideSum+=Mathf.Abs(Slide21);n++;
                float round=e.Wrap(along),past=e.Apart(round-exit);
                if(!passed&&past>=0&&past<30){exitSum+=v;exits++;passed=true;}
                if(passed&&!passed30&&past>=40&&past<80){exitAt30+=v;passed30=true;}
                // one lap in numbers, every 25 m
                if(lap==2){
                    samples++;
                    if(along-(next-L)>=mark){
                        mark+=25;float k=1f/samples;
                        trace.Append("\n  "+N29(mark-25,"0")+" m: "+N29(v*3.6f,"0")+" km/h gear "+gear+" rpm "+N29(rpm,"0")+" boost "+N29(boostDrive21,"0.00")+" gas "+N29(gas,"0.00")+
                            " slide "+N29(Slide21,"0")+" deg "+(Under21)+" | N drive "+N29(Dirt29.Drive*k,"0")+" brake "+N29(Dirt29.Brake*k,"0")+" corner "+N29(Dirt29.Side*k,"0")+
                            " rolling "+N29(Dirt29.Roll*k,"0")+" earth "+N29(Dirt29.Earth*k,"0")+" air "+N29(tune18.Drag*v*v,"0"));
                        Dirt29.Zero();samples=0;
                    }
                }else{Dirt29.Zero();samples=0;}
            }
            Say29("trace of the second lap"+trace);
            int laps=Mathf.Clamp(lap-1,0,3);
            Say29("RESULT laps "+laps+", mean lap "+N29(sum/Mathf.Max(1,laps),"0.00")+" s, best "+N29(best,"0.00")+" s, average "+N29(laps*L/Mathf.Max(1,sum)*3.6f)+
                " km/h, top "+N29(top*3.6f)+" km/h, hairpin exit "+N29(exitSum/Mathf.Max(1,exits)*3.6f)+" km/h, 40 m on "+N29(exitAt30/Mathf.Max(1,exits)*3.6f)+
                " km/h, mean slide "+N29(slideSum/Mathf.Max(1,n))+" deg, off road "+N29(off)+" s, widest "+N29(worstOff)+" m, hits "+(Impacts21-hits));
            pad.Drive21(0,0,false,false,0);
        }

        // The radar in a race and on a stage, from the card to the way home. Pictures and a clip go to AMHERST_OUTPUT.
        int picture29;
        void Shot29(string name){
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(folder))ScreenCapture.CaptureScreenshot(folder+"/"+name+".png");
        }
        IEnumerator Map29(Live23 e,Pad16Host pad){
            Valley.RequestHour(9+48f/120,true);
            SetPlace21(e.StartSpot,WorldData.Heading(e.Way(e.L-15)));
            yield return Wait29(pad,6);
            Say29("card "+e.Now+" "+e.phase);
            Shot29("map-00-before-the-race");
            for(int i=0;i<3;i++){pad.Drive21(0,0,true,false,0);yield return null;}
            for(float t=0;t<8&&e.Now!=Live23.State.Count;t+=Time.deltaTime){pad.Drive21(0,0,false,false,0);yield return null;}
            yield return Wait29(pad,1.5f);
            Say29("countdown "+e.Now);
            Shot29("map-01-countdown");
            yield return null;
            for(float t=0;t<8&&e.Now==Live23.State.Count;t+=Time.deltaTime){pad.Drive21(0,0,false,false,0);yield return null;}
            float clock=0,shot=0;int frame=0,named=0;
            float[] at={60,400,545,600,900,1010,1060};
            Cabin21(true);
            while(e.Now==Live23.State.Run&&e.Along<1120&&clock<150){
                Drive29(pad,a=>e.Point(a),e.Along);
                yield return null;
                clock+=Time.deltaTime;
                if(named<at.Length&&e.Along>=at[named]){Shot29("map-1"+named+"-at-"+(int)at[named]+"m");named++;yield return null;}
                else if(clock>=shot){shot=clock+.1f;if(frame<600)Shot29("clip-"+(frame++).ToString("000"));}
            }
            Cabin21(false);
            Say29("race "+e.Now+" along "+N29(e.Along,"0")+" after "+N29(clock)+" s, "+frame+" clip frames, "+e.Ended);
            e.Stop("You left the race");
            yield return Wait29(pad,1.5f);
            Shot29("map-20-left-the-race");
            yield return Wait29(pad,2);
            // a timed stage
            var s=Rally21.Stages[0];
            Valley.RequestHour(8,true);
            PutBack21(0,s.start+60,0);yield return Wait29(pad,1);
            PutBack21(0,s.start-3,0);yield return Wait29(pad,5);
            Shot29("map-30-stage-card");
            for(int i=0;i<3;i++){pad.Drive21(0,0,true,false,0);yield return null;}
            for(float t=0;t<8&&Rally21.Running<0;t+=Time.deltaTime){pad.Drive21(0,0,false,false,0);yield return null;}
            yield return Wait29(pad,1);
            Shot29("map-31-stage-countdown");
            yield return null;
            for(float t=0;t<8&&Rally21.Held;t+=Time.deltaTime){pad.Drive21(0,0,false,false,0);yield return null;}
            float along=s.start;named=0;clock=0;
            float[] there={200,600,s.finish-60};
            while(Rally21.Running>=0&&clock<200&&named<there.Length){
                along=Rally21.Along(0,player,along,30,out _);
                Drive29(pad,a=>s.Point(a),along);
                yield return null;
                clock+=Time.deltaTime;
                if(along>=there[named]){Shot29("map-4"+named+"-stage-"+(int)there[named]+"m");named++;yield return null;}
            }
            for(float t=0;t<20&&Rally21.Running>=0;t+=Time.deltaTime){along=Rally21.Along(0,player,along,30,out _);Drive29(pad,a=>s.Point(a),along);yield return null;}
            yield return Wait29(pad,2);
            Say29("stage done, running "+Rally21.Running);
            Shot29("map-50-after-the-stage");
            yield return Wait29(pad,1);
        }

        // The straightest 420 m of road within 2 km of the circuit.
        bool Road29(out Vector2 from,out Vector2 way){
            const float Long=420;
            from=default;way=default;float least=1e9f;string name="";
            foreach(var r in data.roads){
                if((r.points[0]-Circuit23.View).sqrMagnitude>3000*3000)continue;
                for(int i=0;i<r.points.Length;i++){
                    var a=r.points[i];
                    for(int j=i+1;j<r.points.Length;j++){
                        float length=Vector2.Distance(a,r.points[j]);
                        if(length<Long)continue;
                        var d=(r.points[j]-a)/length;float wide=0,hill=0;
                        for(int k=i+1;k<j;k++){var q=r.points[k]-a;wide=Mathf.Max(wide,Mathf.Abs(q.x*d.y-q.y*d.x));}
                        float was=data.Height(a);
                        for(float s=20;s<=Long;s+=20){float h=data.Height(a+d*s);hill=Mathf.Max(hill,Mathf.Abs(h-was));was=h;}
                        float score=wide*4+hill*3;
                        if(score<least){least=score;from=a;way=d;name=r.name+", bend "+N29(wide)+" m, rise "+N29(hill)+" m in 20 m";}
                        break;
                    }
                }
            }
            Say29("straight road: "+name+" at "+from);
            return least<1e9f;
        }
        IEnumerator Straight29(Pad16Host pad,string rallyCar){
            if(!Road29(out var from,out var way)){Say29("no straight road");yield break;}
            float bearing=WorldData.Heading(way);
            SetPlace21(from,bearing);yield return Wait29(pad,4);
            foreach(var soil in new[]{Rally21Soil.Gravel,Rally21Soil.Mud,Rally21Soil.None}){
                Dirt29.Soil=soil;
                yield return Sprint29(pad,from,way,bearing,rallyCar+" on "+(soil==Rally21Soil.None?"asphalt":soil.ToString().ToLowerInvariant()));
            }
            Dirt29.Soil=Rally21Soil.None;
            GiveBack21(from,bearing);yield return Wait29(pad,2);
            yield return Sprint29(pad,from,way,bearing,"own car (street control) on asphalt");
        }
        IEnumerator Sprint29(Pad16Host pad,Vector2 from,Vector2 way,float bearing,string what){
            SetPlace21(from,bearing);yield return Wait29(pad,3);
            float clock=0,sixty=0,braking=0,top=0;Vector2 began29=default;bool stopping=false;float at60=26.8224f;
            while(clock<30){
                float v=Mathf.Abs(speed),along=Vector2.Dot(player-from,way);
                var aim=from+way*(along+8+v*.5f)-player;
                float angle=Mathf.DeltaAngle(heading*Mathf.Rad2Deg,WorldData.Heading(aim)*Mathf.Rad2Deg)*Mathf.Deg2Rad;
                if(!stopping&&(v>=at60||along>260||clock>20)){
                    stopping=true;if(v>=at60)sixty=clock;else top=v;began29=player;
                }
                if(stopping&&v<.6f){braking=Vector2.Distance(player,began29);break;}
                pad.Drive21(stopping?-1:1,Mathf.Clamp(angle*2,-1,1),false,false,0);
                yield return new WaitForFixedUpdate();
                clock+=Time.fixedDeltaTime;
            }
            pad.Drive21(0,0,false,false,0);
            Say29("RESULT "+what+": "+(sixty>0?"0-60 mph "+N29(sixty,"0.00")+" s, braking 60-0 "+N29(braking)+" m":
                "did not reach 60 mph, "+N29(top*3.6f)+" km/h after "+N29(clock)+" s, stop from there "+N29(braking)+" m"));
            yield return Wait29(pad,1);
        }
    }
}
#endif
