#if AMHERST_TESTS
using System;
using System.Collections;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst {
    public sealed partial class Neighborhood {
        internal object Intro32Sky=>forest;
        internal int Intro32Reads=>jobs.Count;
        internal long Intro32FreeMB=>intro32Memory.Valid&&intro32Memory.Count>0&&intro32Memory.LastValue>0
            ?(intro32Ram-intro32Memory.LastValue)>>20:-1;
        internal bool Intro32Restored(Vector2 at)=>!Intro32On&&!intro32Pin.HasValue&&!intro32Memory.Valid
            &&Intro32Limit==MaxReads&&Intro32HomeReady(at)&&active.Count==Window&&jobs.Count==0;
        internal bool Intro32Held(object sky,Vector2? keep){
            if(sky!=forest||previous!=intro32PublishedCell)return false;
            if(!keep.HasValue)return true;
            var cell=Cell(keep.Value);
            for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
                if(!active.ContainsKey(cell+new Vector2Int(x,y)))return false;
            return true;
        }
    }

    public sealed partial class Homecoming {
        static readonly Vector2[] intro32Centers={new(-60,1375),new(6975,-12206),new(-1010,110),new(276,1099)};
        static readonly Vector2[] intro32Eyes={new(271.1f,1113.8f),new(6592,-12299.5f),new(-945,150),new(288,1113.3f)};
        static readonly Vector2[] intro32Aims={new(276,1096),new(6655,-12283),new(-1067,113),new(273.2f,1099.2f)};
        static readonly Vector2[] intro32Stands={new(-398,1600),new(6861,-12025),new(-1048,128),new(276,1099)};
        WaitForEndOfFrame intro32Frame;
        bool intro32Pass;
        double intro32Last,intro32Worst,intro32CutWorst,intro32Deadline;
        int intro32Resident,intro32Readers;
        long intro32LowMB;
        static double Intro32Now=>Time.realtimeSinceStartupAsDouble;

        void Intro32Sample(bool cut=false){
            double now=Intro32Now,ms=(now-intro32Last)*1000;
            intro32Last=now;
            Hitch36.Current.Square(ms,cut,lens.transform.position);
            if(cut)intro32CutWorst=Math.Max(intro32CutWorst,ms);
            else intro32Worst=Math.Max(intro32Worst,ms);
            intro32Resident=Math.Max(intro32Resident,town.LiveCount);
            intro32Readers=Math.Max(intro32Readers,town.Intro32Reads);
            long free=town.Intro32FreeMB;
            if(free>=0)intro32LowMB=Math.Min(intro32LowMB,free);
            Require(now<intro32Deadline,"INTRO32 FAIL timeout");
        }

        // Only the paths matter here. No actors, clock changes or lighting overrides.
        void Intro32Cover(int id,float seconds){
            if(id<=1){
                float k=Mathf.SmoothStep(0,1,seconds/7.74f);
                var eye=data.World(new Vector2(-398,1650),30);
                HoldCamera(eye,eye+Quaternion.Euler(-50+24*k,90*k,0)*Vector3.forward,40);
            }else if(id==2){
                var along=new Vector2(102,80).normalized;
                var road=new Vector2(6861,-12025)+along*(3+9*seconds);
                var eye=road+new Vector2(-along.y,along.x)*1.2f;
                HoldCamera(data.World(eye,.9f),data.World(road-along*8,.9f),45);
            }else{
                var eye=new Vector2(-1048,128)+new Vector2(-.62f,.785f)*(1.5f*Mathf.SmoothStep(0,1,seconds/5.16f));
                HoldCamera(data.World(eye,1.5f),data.World(new Vector2(-1067,113),1.5f),28);
            }
        }
        void Intro32Picture(int id,float seconds){
            var start=intro32Eyes[id];var aim=intro32Aims[id];
            float t=Mathf.SmoothStep(0,1,seconds/(id==0?5.16f:id==3?5.04f:7.74f));
            if(id==0&&seconds>=15.48f){
                float k=Mathf.SmoothStep(0,1,(seconds-15.48f)/5.16f);
                var at=new Vector2(-391,1543)+new Vector2(-27,-10).normalized*(.8f*k);
                HoldCamera(data.World(at,1.5f),data.World(new Vector2(-418,1533),1.5f),24);
            }else if(id==0&&seconds>=10.32f){
                float k=Mathf.SmoothStep(0,1,(seconds-10.32f)/5.16f);
                var eye=data.World(new Vector2(-400.5f-1.2f*k,1546),.55f);
                HoldCamera(eye,eye+Quaternion.Euler(0,180*k,0)*Vector3.forward,40);
            }else if(id==0&&seconds>=5.16f){
                // Stay on the common. The planned sunset down Main Street has no sun.
                float k=Mathf.SmoothStep(0,1,(seconds-5.16f)/5.16f);
                var at=Vector2.Lerp(new Vector2(-384,1735),new Vector2(-378,1723.5f),k);
                var tower=Vector2.Lerp(new Vector2(-346,1676),new Vector2(-306,1615),k);
                HoldCamera(data.World(at,1.5f+.7f*k),data.World(tower,1.5f+10.5f*k),36);
            }else if(id==0){
                var bus=aim+new Vector2(0,20)*Mathf.Sin(t*Mathf.PI);
                HoldCamera(data.World(start,.9f),data.World(bus,1.3f),33);
            }else if(id==1){
                var at=Vector2.Lerp(start,new Vector2(6596,-12305),t);
                var eye=new Vector3(at.x,data.lake27.Level+.7f+.8f*t,-at.y);
                HoldCamera(eye,eye+Quaternion.Euler(0,105,0)*Vector3.forward,26);
            }else if(id==2){
                // Clear the roof before traveling south.
                float up=Mathf.SmoothStep(0,1,t*2),south=Mathf.SmoothStep(0,1,2*t-1);
                var at=Vector2.Lerp(Vector2.Lerp(start,new Vector2(-945,165),up),new Vector2(-915,300),south);
                var target=Vector2.Lerp(Vector2.Lerp(aim,new Vector2(-1082,37),up),new Vector2(-1150,50),south);
                HoldCamera(new Vector3(at.x,-29.1f+3+35*up+30*south,-at.y),data.World(target,10+32*up),40+12*t);
            }else{
                var at=Vector2.Lerp(start,new Vector2(284.3f,1114.8f),t);
                HoldCamera(data.World(at,5.1f-2.7f*t),data.World(aim,1.36f),31);
            }
        }

        IEnumerator Intro32Leg(int id,bool skip=false,bool setup=false){
            // A loads under the card with no shot deadline. B, C and D have two, one and one spare bars.
            double length=id==0?0:id==3?5.16:7.74;
            double limit=id==0?double.PositiveInfinity:length+(id==1?5.16:2.58);
            Vector2? pin=setup?null:id==2?new Vector2(6912,-11985):id==3?new Vector2(-1048,128):(Vector2?)null;
            object sky=town.Intro32Sky;
            double start=intro32Last=Intro32Now;
            intro32Worst=intro32CutWorst=0;
            intro32Resident=town.LiveCount;
            intro32Readers=0;
            intro32LowMB=long.MaxValue;
            bool held=true;
            Hitch36.Current.Begin("square-"+"ABCD"[id],intro32Centers[id],0);
            Require(Intro32Load(intro32Centers[id],intro32Eyes[id],intro32Aims[id]-intro32Eyes[id],pin,intro32Stands[id]),"INTRO32 FAIL request");
            int expected=pin.HasValue?40:49;
            int halfway=(Intro32Cells+expected)/2;
            double seconds=-1;
            while(true){
                Intro32Cover(setup?0:id,(float)(intro32Last-start));
                yield return intro32Frame;
                Intro32Sample();
                held&=town.Intro32Held(sky,pin);
                double elapsed=intro32Last-start;
                Require(elapsed<30,"INTRO32 FAIL load timeout");
                if(skip){
                    if(Intro32Cells<halfway)continue;
                    seconds=elapsed;
                    break;
                }
                if(!Intro32Ready)continue;
                if(seconds<0)seconds=elapsed;
                if(setup||elapsed>=length)break;
            }
            int cells=Intro32Cells;
            bool pass=held&&(setup||seconds<=limit);
            if(skip){
                pass&=!Intro32Ready&&cells<expected;
            }else{
                pass&=cells==expected;
                Require(Intro32Take(),"INTRO32 FAIL cut");
                Intro32Picture(id,0);
                yield return intro32Frame;
                Intro32Sample(true);
                pass&=town.Intro32Sky!=sky&&player==intro32Stands[id];
                double cut=intro32Last;
                double duration=setup?0:id==0?20.64:id==3?5.04:7.74;
                while(!Intro32Full||intro32Last-cut<duration){
                    if(!setup&&intro32Last-cut>=duration)pass=false;
                    Intro32Picture(id,(float)(intro32Last-cut));
                    yield return intro32Frame;
                    Intro32Sample();
                    Require(intro32Last-cut<duration+20,"INTRO32 FAIL fill timeout");
                }
                pass&=town.Queued==0&&town.LiveCount==49&&Intro32Cells==49;
            }
            pass&=intro32Worst<=50&&intro32Resident<=49&&intro32Readers<=6;
            intro32Pass&=pass;
            long freeMB=intro32LowMB==long.MaxValue?-1:intro32LowMB;
            Debug.Log(FormattableString.Invariant($"INTRO32 square={"ABCD"[id]} seconds={seconds:F3} cells={cells} worst={intro32Worst:F2}ms cutWorst={intro32CutWorst:F2}ms resident={intro32Resident} readers={intro32Readers} minFreeMB={freeMB} skip={skip} setup={setup} {(pass?"PASS":"FAIL")}"));
        }

        IEnumerator Intro32Back(Vector2 at,Vector2 carAt,bool foot,float yawBefore){
            double start=intro32Last=Intro32Now;
            intro32Worst=intro32CutWorst=0;
            Hitch36.Current.Begin("return",at,0);
            while(!Intro32End()){
                Intro32Cover(1,(float)(intro32Last-start));
                yield return intro32Frame;
                Intro32Sample();
                Require(intro32Last-start<30,"INTRO32 FAIL return timeout");
                intro32Pass&=cleanFrame;
            }
            ReleaseCamera();
            bool restored=town.Intro32Restored(at)&&player==at&&parked==carAt&&walking==foot&&heading==yawBefore
                &&!shotCamera&&!cleanFrame&&!intro32Moved&&!intro32Stand.HasValue;
            yield return intro32Frame;
            Intro32Sample(true);
            intro32Pass&=restored&&intro32Worst<=50&&intro32Resident<=49;
            Debug.Log(FormattableString.Invariant($"INTRO32 return seconds={intro32Last-start:F3} worst={intro32Worst:F2}ms cutWorst={intro32CutWorst:F2}ms resident={intro32Resident} restored={restored}"));
        }

        IEnumerator Intro32SquareProbe(){
            Require(!coop16ServerOn&&!Valley.Headless&&!Coop16Runs&&data.lake27!=null,"INTRO32 FAIL needs solo graphics and lake data");
            using var hitch=new Hitch36(false);
            intro32Frame=new WaitForEndOfFrame();
            intro32Deadline=Intro32Now+420;
            intro32Pass=true;
            for(int i=0;i<30||!town.Intro32HomeReady(player);i++){
                Require(Intro32Now<intro32Deadline,"INTRO32 FAIL start timeout");
                yield return intro32Frame;
            }
            for(int run=0;run<7;run++){
                var at=player;var carAt=parked;bool foot=walking;float yawBefore=heading;
                if(run<3){
                    for(int id=0;id<4;id++)yield return Intro32Leg(id);
                }else{
                    int id=run-3;
                    if(id>0)yield return Intro32Leg(id-1,setup:true);
                    yield return Intro32Leg(id,skip:true);
                }
                yield return Intro32Back(at,carAt,foot,yawBefore);
            }
            Debug.Log("INTRO32 probe done "+(intro32Pass?"PASS":"FAIL"));
            Application.Quit(intro32Pass?0:3);
        }
    }
}
#endif
