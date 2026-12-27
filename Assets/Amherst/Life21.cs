using UnityEngine;
using Stopwatch=System.Diagnostics.Stopwatch;
namespace Amherst
{
    public sealed partial class Homecoming
    {
        enum Life21Pose:byte {None,Speak,Listen,Point,Palms,Arms,Hips,Look,Crouch,Guard,Shove,HandsUp,Winded,Film,Calm,Shake} // max 16
        enum Life21Sound:byte {Horn,Skid,Crash,Shout,Blow,PlayerCrash}
        enum Life21Exit:byte {Walk,Hurry,Flee,Phone}
        enum Life21Stop:byte {None,NoNew,EndNow}
        partial class Folk {
            public byte life21;            // 0 none, 1 crash, 2-3 disputes, 4 onlooker, 5 on the way home
            public bool life21Road;        // traffic brakes for this person
            public float life21First;      // metres of priority for a full skeleton
            public Life21Pose life21Pose; public float life21PoseIn;   // 0..1 over .25 s
            public float life21Swing; public byte life21Blow;          // seconds left of .34; kind 1-3
            public float life21Hurt;       // seconds left of the received-blow clip
            public float life21Yaw,life21Pitch,life21Nod,life21LookFor,life21LookRest; public Vector2 life21LookAt;
            public void Life21Fresh(){
                life21Motion=default;life21Attention=default;life21GuestSwing=life21GuestHit=false;
                Life21ClearBlow(this);
                life21=0;life21Road=false;life21Pose=Life21Pose.None;
                life21First=life21PoseIn=0;
                life21Yaw=life21Pitch=life21Nod=life21LookFor=life21LookRest=0;life21LookAt=default;
            }
        }
        partial class Neighbor { public byte life21; public Mesh life21Dent; }
        static bool Life21On => life21Enabled;
        static bool life21Enabled=!Valley.Off("life21");
        static readonly bool life21RagEnabled=!Valley.Off("rag10"),life21CrashEnabled=!Valley.Off("crash");
        static readonly bool life21Sparks=!Valley.Off("sparks"),life21DentEnabled=!Valley.Off("dents");
        bool Life21RagReady=>rag10Ready&&life21RagEnabled;
        // Coop16Host has a player. Only the dedicated session reserves seat zero.
        bool Life21Dedicated=>coop16!=null?coop16.Dedicated:coop16ServerOn;
        bool Life21Mirroring=>Life21On&&coop16Client&&coop16FolkHeard&&!coop16FolkLocal&&Coop16Now-coop16FolkLast<=3;
        bool Life21Authority=>Life21On&&!coop16Client&&!Life21Dedicated;
        static readonly bool life21ProbeMode=Valley.Has("-life21Probe");
        int life21Serial,life21Roll,life21Misses;
        bool life21Quiet,life21Guest,life21Slow,life21OverBudget;
        float life21Age,life21Gap,life21Sweep,life21Window,life21NoticeTime;
        int life21Frames;
        readonly long[] life21Costs=new long[6]; // director, cars, disputes, heads, crowd, foot physics
        readonly double[] life21Average=new double[6];
        readonly float[] life21Due={0,-1,-1},life21Search=new float[3],life21Retry=new float[3];
        readonly bool[] life21Busy=new bool[4];
        readonly Vector2[] life21Spots=new Vector2[3];
        readonly string[] life21Causes=new string[3];
        int life21History;
        Life21Stop life21Stop;
        string life21Why;

        void Life21Body(Folk f,CastRig rig,float dt){
            long start=Stopwatch.GetTimestamp();
            try{Life21PoseBody(f,rig,dt);}
            catch(System.Exception e){Life21Fault(e);}
            finally{life21Costs[2]+=Stopwatch.GetTimestamp()-start;}
        }
        void Life21Heard(string sound,Vector2 at,float gain)=>townAudio?.At(sound,at,gain);
        static int Life21Bits(Folk f)=>Life21On?((int)f.life21Pose<<2)|(f.life21Swing>0?64:0)|(f.life21Hurt>0?128:0):0;
        void Life21Hear(Folk f,int flags,float dt=0,int slot=-1){
            if(!Life21On)return;
            if(coop16Client&&!life21Guest){Life21Reset("guest");life21Guest=true;}
            var pose=(Life21Pose)((flags>>2)&15);
            if(pose!=f.life21Pose)f.life21PoseIn=0;
            f.life21Pose=pose;
            f.life21=(byte)((flags&252)!=0?4:0);
            f.life21First=f.life21==0?0:pose==Life21Pose.Guard||pose==Life21Pose.Shove?28:12;
            // A snapshot can repeat for many frames. Start each blow on its rising edge.
            bool swing=(flags&64)!=0,hit=(flags&128)!=0;
            if(slot>=0&&(flags&2)!=0&&pose==Life21Pose.Guard&&f.rag==null)
                Life21ProtectFall(slot,f.id);
            if(swing&&!f.life21GuestSwing){f.life21Swing=.34f;f.life21Blow=1;}
            else f.life21Swing=swing?Mathf.Max(0,f.life21Swing-dt):0;
            if(hit&&!f.life21GuestHit)f.life21Hurt=.4f;
            else f.life21Hurt=hit?Mathf.Max(0,f.life21Hurt-dt):0;
            f.life21GuestSwing=swing;f.life21GuestHit=hit;
        }
        void Life21Fault(System.Exception e){
            life21Enabled=false;
            try{Life21Reset("fault");}
            finally{Valley.Disable("life21",e.Message);}
        }
        void Life21Reset(string why){
            life21Quiet=false;
            if(why=="closing"&&life21ProbeMode){
                for(int i=0;i<life21Refused.Length;i++)
                    Debug.Log($"LIFE21 refused {(Life21Refusal)i} {life21Refused[i]}");
                Debug.Log($"LIFE21 foot physics {life21Average[5]:F4} ms/frame");
            }
            Life21CrashReset();
            Life21RestoreFalls(true);
            Life21CastReset();
            Life21DisputeDrop();Life21GatherDrop();
            life21Age=life21Sweep=life21Gap=life21NoticeTime=life21History=life21Misses=0;
            life21Slow=life21OverBudget=false;
            life21Stop=Life21Stop.NoNew;life21Why=null;
            life21Window=0;life21Frames=0;
            System.Array.Clear(life21Costs,0,life21Costs.Length);
            System.Array.Clear(life21Average,0,life21Average.Length);
            System.Array.Clear(life21Busy,0,life21Busy.Length);
            life21Due[1]=life21Due[2]=-1;
            life21Search[1]=life21Search[2]=0;
            life21Retry[1]=life21Retry[2]=0;
        }
        Life21Stop Life21Gate(out string why){
            why=null;
            if(!Life21Authority)why="offline";
            else if(Events16MissionBusy||Side15Host.Events16SideBusy)why="mission";
            else if(StreetStars>0||street13Outcome!=0)why="police";
            if(why!=null)return Life21Stop.EndNow;
            if(Events16Host.Live!=null&&Events16Host.Live.Events16Active)why="event";
            else if(Valley.Testing&&!life21ProbeMode)why="test";
            else if(!StreetLife||!folkReady||!Life21RagReady)why="people";
            else if(life21Age<60)why="warmup";
            else if(life21OverBudget)why="budget";
            return why==null?Life21Stop.None:Life21Stop.NoNew;
        }
        bool Life21Event(Vector2 at){
            var h=Events16Host.Live;
            return h!=null&&h.Events16Active&&((h.Events16HomeNow-at).sqrMagnitude<1600||(h.Events16MarkNow-at).sqrMagnitude<1600);
        }
        float Life21Random(int salt)=>Valley.Hash01(++life21Roll,salt);
        void Life21Schedule(int k){
            life21Due[k]=k==1?Mathf.Lerp(180,330,Life21Random(211)):Mathf.Lerp(180,300,Life21Random(212));
            life21Retry[k]=life21Search[k]=0;
        }
        void Life21Clock(int k,float dt,float rate){
            if(life21Due[k]<0)Life21Schedule(k);
            if(life21Due[k]>0)life21Due[k]=Mathf.Max(0,life21Due[k]-dt*rate);
            if(life21Due[k]>0||life21Gap>0||life21Stop!=Life21Stop.None)return;
            life21Search[k]+=dt;life21Retry[k]-=dt;
            if(life21Search[k]>30)Life21Schedule(k);
        }
        // B shares the dispute clock for marks 2 and 3. Ask before searching,
        // then use Novel and Start only for a pair that actually got cast.
        bool Life21Ask(byte scene){
            int k=scene==1?1:2;
            if(scene<1||scene>3||life21Busy[scene]||life21Gap>0||life21Stop!=Life21Stop.None||
                life21Search[k]<=0||life21Retry[k]>0)return false;
            life21Retry[k]=.5f;
            return true;
        }
        bool Life21Novel(Vector2 at,string cause){
            for(int i=0;i<3&&i<life21History;i++)
                if(life21Causes[i]==cause||(life21Spots[i]-at).sqrMagnitude<3600)return false;
            return true;
        }
        void Life21Start(byte scene,Vector2 at,string cause){
            int i=life21History++%3;
            life21Causes[i]=cause;life21Spots[i]=at;
            life21Busy[scene]=true;life21Serial++;life21Gap=90;
            Life21Schedule(scene==1?1:2);
        }
        void Life21Done(byte scene,string how){
            if(scene<life21Busy.Length)life21Busy[scene]=false;
        }
        void Life21Tick(float dt){
            if(dt<=0)return;
            long start=Stopwatch.GetTimestamp();
            if(life21Guest!=coop16Client){Life21Reset("guest");life21Guest=coop16Client;}
            if(Life21Dedicated)return;
            Life21RestoreFalls(false);
            if(coop16Client){
                if(folkReady&&!Life21Mirroring)
                    foreach(var f in folks)if(f.alive&&f.life21!=0){f.Life21Fresh();f.act=Doing.None;}
                Life21NoticeTick(dt);
                return;
            }
            life21Age+=dt;life21Gap-=dt;
            life21Stop=Life21Gate(out life21Why);
            float hour=Valley.Hour;
            bool rush=hour>=7&&hour<9||hour>=16&&hour<18;
            Life21Clock(1,dt,(Valley.Rain>.15f?1.5f:1)*(rush?1.3f:1));
            Life21Clock(2,dt,(hour>=22||hour<2)&&DistrictOf(player)==Valley.District.Downtown?2:1);
            life21Sweep-=dt;
            Life21CastTick(dt,life21Sweep<=0);
            if(life21Sweep<=0)life21Sweep=5;
            long t=Stopwatch.GetTimestamp();life21Costs[0]+=t-start;
            Life21CrashTick(dt,life21Stop);
            long next=Stopwatch.GetTimestamp();life21Costs[1]+=next-t;t=next;
            Life21DisputeTick(dt,life21Stop);
            next=Stopwatch.GetTimestamp();life21Costs[2]+=next-t;t=next;
            life21NoticeTime+=dt;
            if(!life21Slow||(life21Frames&1)==0){
                float step=life21NoticeTime;life21NoticeTime=0;
                Life21NoticeTick(step);
                next=Stopwatch.GetTimestamp();life21Costs[3]+=next-t;t=next;
                Life21CrowdTick(step);
                life21Costs[4]+=Stopwatch.GetTimestamp()-t;
            }
            life21Frames++;life21Window+=dt;
            if(life21Window<2)return;
            double total=0;
            for(int i=0;i<life21Costs.Length;i++){
                life21Average[i]=life21Costs[i]*1000.0/Stopwatch.Frequency/life21Frames;
                if(i<5)total+=life21Average[i];
                life21Costs[i]=0;
            }
            life21OverBudget=total>.28;
            life21Slow=total>(life21Slow?.22:.36);
            life21Window=0;life21Frames=0;
        }
        // B
        partial void Life21DisputeTick(float dt,Life21Stop stop);
        partial void Life21DisputeBegin(int a,int b,string cause,float heat,ref int ticket);
        partial void Life21DisputeState(int ticket,ref bool over);
        partial void Life21DisputeDrop(); partial void Life21DisputeForce(byte ending,ref bool began);
        partial void Life21PoseBody(Folk f,CastRig rig,float dt);
        partial void Life21Say(int actor,string key,ref bool said);
        // C
        partial void Life21CrowdTick(float dt); partial void Life21NoticeTick(float dt);
        partial void Life21Head(Folk f,ref float yaw,ref float weight,float dt);
        partial void Life21Seat(Folk f,CastRig rig,float dt);
        partial void Life21Noise(Vector2 at,Life21Sound kind);
        partial void Life21Gather(Vector2 at,int most,float seconds); partial void Life21GatherDrop();
    }
}
