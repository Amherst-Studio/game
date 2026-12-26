using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // Honor display sync: while playing, the smallest sync interval the PC holds; after a rest, about 30.
        // No change to pixel count, simulation clocks, or draw distance.
        bool paceDisplay;
        int driveSync=1,restSync=1,lastSync;
        double lastActivity,nextRateCheck;
        Vector2 lastPacedPosition;

        internal struct Pace17Cap { internal int sync,way;internal float load,shown,held,since,patience,calm;internal bool rose; }
        Pace17Cap pace17Cap;
        float pace17Hz,pace17Wait=3,pace17Work;
        int pace17Fastest=1,pace17Slowest=2,pace17Frame=-1;
        double pace17Last;
        bool pace17Resting,pace17Card;
        readonly FrameTiming[] pace17Timing=new FrameTiming[1];

        // The longest interval vSync offers that still shows about 30 frames a second or more.
        internal static int Pace17Slowest(float hz)=>Mathf.Clamp(Mathf.FloorToInt((hz+.5f)/30),1,4);
        // A Mac plays at about 60 where it can: never faster, for its battery. Its card reports more time than a frame
        // takes (18 to 20 ms at a steady 60), so there only pictures that really come late count. Late ones come after
        // 17, 25 or 33 ms by turns, which makes the car jerk back and forth: an even 40 a second looks far better.
        // -nopace19 holds a Mac at 60, for comparison.
        static readonly bool pace19Off=Valley.Has("-nopace19");
        static bool Pace17Mac=>Application.platform==RuntimePlatform.OSXPlayer||Application.platform==RuntimePlatform.OSXEditor;
        internal static void Pace17Range(float hz,bool mac,out int fastest,out int slowest){
            int even=Mathf.Clamp(Mathf.RoundToInt(hz/60),1,4);
            fastest=mac?even:1;slowest=mac&&pace19Off?even:Mathf.Max(even,Pace17Slowest(hz));
        }
        internal static float Pace17CardTime(float told,bool mac)=>mac?0:told;
        internal static int Pace17Fit(float hz,float busy,float share,int fastest,int slowest){
            for(int i=fastest;i<slowest;i++)if(busy<=share*i*1000/hz)return i;
            return slowest;
        }
        // busy: ms of work in a frame, 0 unknown. shown: ms from the frame before, which also tells of a card
        // that is late when it reports no time of its own.
        internal static void Pace17Step(ref Pace17Cap c,float hz,float busy,float shown,int fastest,int slowest,float dt){
            c.sync=Mathf.Clamp(c.sync,fastest,slowest);
            float frame=1000/hz,most=4*slowest*frame,part=1-Mathf.Exp(-2*dt);
            if(busy>0)c.load=c.load>0?Mathf.Lerp(c.load,Mathf.Min(busy,most),part):Mathf.Min(busy,most);
            c.shown=c.shown>0?Mathf.Lerp(c.shown,Mathf.Min(shown,most),part):Mathf.Min(shown,c.sync*frame);
            c.since+=dt;
            // Never a time for the work: keep the pace it started with.
            if(c.load<=0){c.way=0;return;}
            int way=0,to=c.sync;
            // While driving on a Mac below 60 a late picture stays twice as long: one in fifteen is already too many.
            bool missed=c.shown>(c.calm>0&&c.sync>fastest?1.06f:1.15f)*c.sync*frame;
            if(c.sync<slowest&&(missed||c.load>.85f*c.sync*frame)){
                way=1;to=Mathf.Max(c.sync+1,Pace17Fit(hz,c.load,.8f,fastest,slowest));
            }else if(!missed){
                // A little stricter than the way down, so that a PC on the edge stays where it is.
                int fit=Pace17Fit(hz,c.load,.78f,fastest,slowest);
                if(c.calm>0)fit=Mathf.Max(fit,c.sync-1);      // back to 40 soon, to 60 late
                if(fit<c.sync){way=-1;to=fit;}
            }
            if(way!=c.way){c.way=way;c.held=0;}
            if(way==0)return;
            c.held+=dt;
            // calm: seconds without late pictures before full pace. Below 40 only after a longer slow stretch.
            if(c.held<(way>0?(c.calm>0&&c.sync>fastest?4:3):Mathf.Max(3,c.patience,c.calm>0?(to==fastest?c.calm:8):0)))return;
            if(way>0){
                // A faster pace that had to be given up again is tried less and less often.
                c.patience=c.rose&&c.since<15?Mathf.Min(120,Mathf.Max(3,c.patience)*2):3;
                c.rose=false;
            }else{c.rose=true;c.since=0;}
            c.sync=to;c.way=0;c.held=c.shown=0;
        }
        // Processor time without the wait for the screen, and the card's time where the platform gives a
        // believable one (some give .01 ms, which means unknown). 0: nothing known.
        internal static float Pace17Busy(float main,float wait,float render,float gpu,out bool card){
            card=false;
            float busy=Mathf.Max(main-wait,render);
            if(!(main>0&&busy>0&&busy<10000))return 0;
            card=gpu>=.2f&&gpu<1000;
            return card?Mathf.Max(busy,gpu):busy;
        }
        float Pace17Measure(){
            if(pace17Frame==Time.frameCount)return pace17Work;
            pace17Frame=Time.frameCount;pace17Work=0;pace17Card=false;
            FrameTimingManager.CaptureFrameTimings();
            if(FrameTimingManager.GetLatestTimings(1,pace17Timing)>0){
                var t=pace17Timing[0];
                pace17Work=Pace17Busy((float)t.cpuMainThreadFrameTime,(float)t.cpuMainThreadPresentWaitTime,
                    (float)t.cpuRenderThreadFrameTime,Pace17CardTime((float)t.gpuFrameTime,Pace17Mac),out pace17Card);
            }
            return pace17Work;
        }
        void Pace17Screen(double now){
            if(now<nextRateCheck)return;
            nextRateCheck=now+2;
            float hz=(float)Screen.currentResolution.refreshRateRatio.value;
            if(hz<24||!float.IsFinite(hz))hz=60;
            int even=Mathf.Clamp(Mathf.RoundToInt(hz/60),1,4);
            Pace17Range(hz,Pace17Mac,out pace17Fastest,out pace17Slowest);
            restSync=Mathf.Clamp(Mathf.FloorToInt((hz+.5f)/30),even,4);
            if(hz!=pace17Hz){
                pace17Hz=hz;pace17Cap=new Pace17Cap{sync=even};pace19Foot=pace17Cap;pace19Walked=true;
                // A drive starts at 40 where the screen can show it evenly, and tries 60 after two quiet minutes.
                if(Pace17Mac&&!pace19Off)pace17Cap=new Pace17Cap{sync=hz>100?even+1:even,calm=120};
                if(walking)(pace17Cap,pace19Foot)=(pace19Foot,pace17Cap);
                pace19Walked=walking;driveSync=pace17Cap.sync;
            }
        }
        // On a Mac driving and walking keep a pace each: driving through town needs more than walking there, and a
        // pace that changes on the road is itself a jerk. So driving goes back to 60 only after a long quiet time.
        Pace17Cap pace19Foot;bool pace19Walked;float pace19Debt;
        void Pace19Switch(){
            if(!Pace17Mac||pace19Off||walking==pace19Walked)return;
            (pace17Cap,pace19Foot)=(pace19Foot,pace17Cap);pace19Walked=walking;
            pace17Cap.way=0;pace17Cap.held=pace17Cap.shown=0;pace17Wait=.5f;
        }
        // A picture stays on the screen for whole refreshes, but the clock is read when the processor gets to it, some
        // ms early or late. Moving the world by that time makes it jump. So the world moves by whole refreshes, and
        // the difference is carried until it is a real refresh. Over time both clocks agree.
        float Pace19Even(float elapsed){
            if(pace19Off||!paceDisplay||pace17Hz<24||elapsed<=0||elapsed>.1f){pace19Debt=0;return elapsed;}
            float one=1/pace17Hz,beat=Mathf.Max(1,lastSync)*one;
            pace19Debt+=elapsed-beat;
            if(Mathf.Abs(pace19Debt)<.75f*one)return beat;
            float even=Mathf.Max(one,beat+Mathf.Round(pace19Debt/one)*one);
            pace19Debt-=even-beat;return even;
        }
        static bool Pace17Pad(){
            var p=Gamepad.current;
            return p!=null&&(p.leftStick.ReadValue().sqrMagnitude>.06f||p.rightStick.ReadValue().sqrMagnitude>.06f||
                p.leftTrigger.ReadValue()>.1f||p.rightTrigger.ReadValue()>.1f||
                p.buttonSouth.isPressed||p.buttonEast.isPressed||p.buttonWest.isPressed||p.buttonNorth.isPressed||
                p.leftShoulder.isPressed||p.rightShoulder.isPressed||p.startButton.isPressed||p.selectButton.isPressed||
                p.leftStickButton.isPressed||p.rightStickButton.isPressed||p.dpad.up.isPressed||p.dpad.down.isPressed||
                p.dpad.left.isPressed||p.dpad.right.isPressed);
        }
        void PaceDisplay(double now){
            Pace17Screen(now);Pace19Switch();
            if((lastPacedPosition-player).sqrMagnitude>.000001f||Mathf.Abs(speed)>.08f||cruise||
               (!testing&&((Keys!=null&&Keys.anyKey.isPressed)||Mouse.current?.leftButton.isPressed==true||
                           Mouse.current?.rightButton.isPressed==true||Pace17Pad())))lastActivity=now;
            lastPacedPosition=player;
            float dt=Mathf.Min((float)(now-pace17Last),.25f);pace17Last=now;
            pace17Resting=!(page==0&&now-lastActivity<6);
            float busy=Pace17Measure();
            if(Pace17Mac&&busy<=0)busy=.1f;                 // unknown work: late pictures still count
            // Resting frames say nothing about the pace of play: play resumes at the interval it had.
            if(pace17Resting){pace17Cap.way=0;pace17Cap.held=pace17Cap.shown=0;pace17Wait=.5f;}
            else if(pace17Wait>0)pace17Wait-=dt;
            else{
                Pace17Step(ref pace17Cap,pace17Hz,busy,dt*1000,pace17Fastest,pace17Slowest,dt);
                if(pace17Cap.sync!=driveSync)pace17Wait=.5f;
            }
            driveSync=pace17Cap.sync;
            int desired=pace17Resting?restSync:driveSync;
            if(lastSync==desired)return;
            lastSync=QualitySettings.vSyncCount=desired;
            if(testing)Debug.Log($"AMHERST pace sync={desired} at {player}");
        }
    }
}
