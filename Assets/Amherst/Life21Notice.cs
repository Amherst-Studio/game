using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        enum Life21Focus:byte { None,Company,Passing,Speaker,Player,Car,Kerb,Sound,Scene }
        struct Life21Attention {
            public Life21Focus focus;
            public Vector2 sound,watchAt;
            public int target,roll,lastId;
            public float lastYaw,lastPitch,lastClock;
            public float delay,noise,wait,next,rest,wave,waveRest,shake,passRest;
            public float rainDue,firstHorn,secondHorn,kerbRest;
            public int weather;
            public bool watching;
        }
        partial class Folk {
            public Life21Attention life21Attention;
        }
        float life21Choose;

        // Life21Fresh is also called on a release, a teleport and a new guest id.
        // Reserve zero for that edge, even when FolkClear reuses the same serial.
        static ref Life21Attention Life21Mind(Folk f){
            if(f.life21LookRest==0){
                // Give resets the contract while the same near rig is still on screen.
                // A newly made person starts unassigned, even after a serial restart.
                ref var old=ref f.life21Attention;
                if(f.near>=0&&old.lastId==f.id&&f.look2>=old.lastClock&&f.look2-old.lastClock<.15f){
                    f.life21Yaw=old.lastYaw;f.life21Pitch=old.lastPitch;
                }
                f.life21Attention=default;
                f.life21LookRest=-1;
            }
            return ref f.life21Attention;
        }
        static float Life21CountDown(float value,float dt)=>Mathf.Max(0,value-dt);
        static void Life21Look(Folk f,Life21Focus focus,Vector2 at,float seconds,int id=0,float delay=0){
            ref var n=ref Life21Mind(f);
            bool changed=n.focus!=focus||n.target!=id||f.life21LookFor<=0;
            n.focus=focus;n.target=id;f.life21LookAt=at;
            if(!changed)return;
            n.wait=delay;f.life21LookFor=seconds;
            if(focus==Life21Focus.None)return;
            n.roll++;
            f.life21Nod=focus!=Life21Focus.Sound&&focus!=Life21Focus.Car&&focus!=Life21Focus.Kerb&&
                Valley.Hash01(f.id,2100+n.roll)<.25f?.5f:0;
        }
        bool Life21Partner(Folk f,out Vector2 at){
            at=default;
            if(f.life21==0)return false;
            if(!coop16Client){
                for(int i=0;i<life21Cast.Length;i++){
                    ref var a=ref life21Cast[i];
                    if(!a.facing||a.id!=f.id||a.scene!=f.life21||!Life21Has(i,out var person)||person!=f)continue;
                    at=a.face;return true;
                }
                return false;
            }
            // Guests receive a pose, not the scene id. Only infer a nearby partner.
            float best=16;
            foreach(var g in folks){
                if(!g.alive||g==f||g.life21==0||Vector2.Dot(g.map-f.map,Direction(f.heading))<0)continue;
                float d=(g.map-f.map).sqrMagnitude;
                if(d<best){best=d;at=g.map;}
            }
            return best<16;
        }
        void Life21Pick(int slot,Folk f,ref int looking){
            ref var n=ref Life21Mind(f);
            if(Life21Partner(f,out var face)){
                Life21Look(f,Life21Focus.Scene,face,1.7f);return;
            }
            if(n.noise>0){
                if(n.delay<=0)Life21Look(f,Life21Focus.Sound,n.sound,n.noise);
                return;
            }
            if(f.gawk>0&&f.gawkWait<=0&&f.life21==0){
                Life21Look(f,Life21Focus.Sound,f.gawkAt,f.gawk);return;
            }
            if(f.life21!=0||f.act==Doing.Phone||f.act==Doing.SitPhone)return;
            if(n.focus==Life21Focus.Player&&f.life21LookFor>0){f.life21LookAt=player;return;}
            bool kerb=f.state==FolkState.Waiting;
            if(kerb&&!coop16Client&&n.focus!=Life21Focus.Kerb&&f.clock>0&&f.think>0){
                // The existing road-clear test still decides when it is safe to go.
                if(n.kerbRest<=life21Age){
                    f.clock=Mathf.Max(f.clock,1.12f);
                    n.kerbRest=life21Age+28;
                }
            }
            bool armed=walking&&street13Bat;
            var you=player-f.map;var forward=Direction(f.heading);
            if(!kerb&&looking<3&&f.life21LookRest<0&&(walking||Mathf.Abs(speed)>6)&&
                you.sqrMagnitude<(armed?196:walking?25:144)&&Vector2.Dot(you,forward)>0&&
                Street13Line(f.map,player)&&(armed||!walking||Valley.Hash01(f.id,34+(int)(Valley.Time*.5f))<.38f)){
                float span=.8f+.7f*Valley.Hash01(f.id,n.roll+72);
                Life21Look(f,Life21Focus.Player,player,span,0,.15f+.3f*Valley.Hash01(f.id,2191));
                f.life21LookRest=20+span+n.wait;looking++;return;
            }
            // Published lane poses are available both locally and on the guest.
            float best=kerb?900:324;int car=-1;
            for(int i=0;i<Valley.CarCount&&i<Valley.Cars.Length;i++){
                ref var c=ref Valley.Cars[i];
                if(c.upper||c.speed<(kerb?.5f:9))continue;
                var rel=c.map-f.map;float d=rel.sqrMagnitude;
                if(d>=best||!kerb&&(Vector2.Dot(rel,forward)<-2||Vector2.Dot(Direction(c.heading),rel)>4))continue;
                car=i;best=d;
            }
            if(car>=0&&(n.rest<=0||n.focus==Life21Focus.Car)&&Street13Line(f.map,Valley.Cars[car].map)){
                ref var c=ref Valley.Cars[car];
                Life21Look(f,kerb?Life21Focus.Kerb:Life21Focus.Car,c.map,kerb?.75f:1.35f,c.id,.15f);
                return;
            }
            if(kerb||n.rest>0)return;
            int meet=-1,speaker=-1,companion=-1;best=49;
            for(int i=0;i<folks.Length;i++){
                var g=folks[i];if(!g.alive||g==f||g.rag!=null)continue;
                var delta=g.map-f.map;float d=delta.sqrMagnitude;if(d>49)continue;
                if(f.group!=0&&g.group==f.group&&g.act==Doing.Talk&&Speaking(g))speaker=i;
                if(f.lead==i&&f.leadId==g.id||g.lead==slot&&g.leadId==f.id||f.partner==i&&g.partner==slot){
                    companion=i;continue;
                }
                if(d>=best||g.life21!=0||Vector2.Dot(delta,forward)<0||Vector2.Dot(g.vel,forward)>-.3f)continue;
                var relative=g.vel-f.vel;
                float t=-Vector2.Dot(delta,relative)/Mathf.Max(.01f,relative.sqrMagnitude);
                if(t>0&&t<3.5f&&(delta+relative*t).sqrMagnitude<2.25f){meet=i;best=d;}
            }
            int who=speaker>=0?speaker:meet>=0?meet:companion;
            if(who<0)return;
            var other=folks[who];
            var focus=speaker>=0?Life21Focus.Speaker:meet>=0?Life21Focus.Passing:Life21Focus.Company;
            Life21Look(f,focus,other.map,1.2f,other.id,.12f);
            if(focus!=Life21Focus.Passing||f.state!=FolkState.Walking||f.lead>=0||f.flee>0||f.gawk>0)return;
            if(n.waveRest<=0&&best>5&&best<36&&f.act==Doing.None&&!f.jogger&&
                Valley.Hash01(f.id,other.id+211)<.24f){
                n.wave=1.1f;n.waveRest=15;
            }
            // Bias the existing steering early. FolkStep still owns collision, gait and right of way.
            if(!coop16Client&&best>6.76f&&best<20&&f.think<.19f){
                var right=Life21Right(forward);
                float sign=Vector2.Dot(other.map-f.map,right)>.22f?-1:1;
                var p=f.map+forward*1.4f+right*(sign*.48f);
                if(folkWalks.Kind(p)==FolkWalks.Walk&&!ParkedAt(p,.3f)){
                    f.want=f.heading+sign*.19f;f.think=.22f;
                }
            }
        }
        partial void Life21NoticeTick(float dt){
            if(!Life21On||!folkReady||folks==null||coop16ServerOn||Valley.Testing&&!life21ProbeMode)return;
            life21Choose-=dt;
            bool choose=life21Choose<=0;
            if(choose)life21Choose+=.2f;
            int looking=0;
            foreach(var f in folks){
                if(!f.alive)continue;
                ref var n=ref Life21Mind(f);
                if(f.life21LookRest>0){
                    f.life21LookRest-=dt;
                    if(f.life21LookRest<=0)f.life21LookRest=-1;
                }
                n.rest=Life21CountDown(n.rest,dt);n.waveRest=Life21CountDown(n.waveRest,dt);
                n.wave=Life21CountDown(n.wave,dt);n.shake=Life21CountDown(n.shake,dt);
                n.passRest=Life21CountDown(n.passRest,dt);
                // The sound already picked its target. Do not quantize its reaction
                // time to the next 5 Hz search for things to look at.
                if(n.delay>0){
                    n.delay-=dt;
                    if(n.delay<=0&&n.noise>0&&f.life21==0&&f.rag==null&&!f.pinned&&f.flee<=0)
                        Life21Look(f,Life21Focus.Sound,n.sound,n.noise);
                }
                else n.noise=Life21CountDown(n.noise,dt);
                if(n.wait>0)n.wait-=dt;
                else{
                    f.life21Nod=Life21CountDown(f.life21Nod,dt);
                    f.life21LookFor=Life21CountDown(f.life21LookFor,dt);
                }
                if(f.life21LookFor<=0&&n.focus!=Life21Focus.None){
                    if(n.focus==Life21Focus.Kerb)n.rest=.6f;
                    if(n.focus==Life21Focus.Car||n.focus==Life21Focus.Passing||n.focus==Life21Focus.Company||
                        n.focus==Life21Focus.Speaker)n.rest=1.4f+Valley.Hash01(f.id,n.roll);
                    n.focus=Life21Focus.None;
                }
                if(n.focus==Life21Focus.Player){f.life21LookAt=player;looking++;}
                if(n.shake>0&&n.noise>0)n.sound=player;
                if(n.focus==Life21Focus.Sound&&n.noise>0&&n.delay<=0)f.life21LookAt=n.sound;
                if(n.focus==Life21Focus.Car||n.focus==Life21Focus.Kerb){
                    bool tracked=false;
                    for(int i=0;i<Valley.CarCount&&i<Valley.Cars.Length;i++)if(Valley.Cars[i].id==n.target){
                        f.life21LookAt=Valley.Cars[i].map;tracked=true;break;
                    }
                    if(!tracked){n.focus=Life21Focus.None;f.life21LookFor=0;}
                }
                if(f.near<0||f.rag!=null){
                    f.life21Yaw=Mathf.MoveTowards(f.life21Yaw,0,dt*180);f.life21Pitch=0;
                }
            }
            if(!choose)return;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.near<0||f.rag!=null||f.pinned||!coop16Client&&Life21Claimed(i,f.id))continue;
                Life21Pick(i,f,ref looking);
            }
        }
        void Life21TurnHead(Folk f,CastRig rig,float dt,out float yaw){
            ref var n=ref Life21Mind(f);
            float goal=0;
            if(f.life21LookFor>0&&n.wait<=0){
                var delta=f.life21LookAt-f.map;
                if(delta.sqrMagnitude>.04f){
                    float angle=Angle(f.heading,Heading(delta))*Mathf.Rad2Deg;
                    if(Mathf.Abs(angle)<128)goal=angle;
                }
            }else if(f.state==FolkState.Waiting)goal=46*Mathf.Sin(f.look2*3.8f);
            if(n.shake>0)goal+=16*Mathf.Sin(n.shake*15)*Mathf.Sin(n.shake*Mathf.PI/.85f);
            goal=Mathf.Clamp(goal,-55,55);
            float turn=Mathf.Lerp(f.life21Yaw,goal,1-Mathf.Exp(-dt*9));
            yaw=Mathf.MoveTowards(f.life21Yaw,turn,Mathf.Min(12,dt*235));
            float nod=n.wait<=0?8*Mathf.Sin(f.life21Nod*2*Mathf.PI):0;
            f.life21Pitch=Mathf.MoveTowards(f.life21Pitch,nod,dt*64);
            n.lastId=f.id;n.lastClock=f.look2;n.lastYaw=yaw;n.lastPitch=f.life21Pitch;
            if(Mathf.Abs(f.life21Pitch)>.001f)
                rig.head.rotation=Quaternion.AngleAxis(f.life21Pitch,rig.body.right)*rig.head.rotation;
            if(n.wave<=0||f.life21!=0||f.act!=Doing.None||f.flee>0||f.bump>0)return;
            float t=1-n.wave/1.1f;
            float w=Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)*4);
            var left=rig.left;var body=rig.body;
            Street13Bend(left.upper,left.lower,body.forward*.55f-body.right*.72f-Vector3.up*.18f,w);
            Street13Bend(left.lower,left.wrist,Vector3.up+body.forward*.23f+body.right*(.34f*Mathf.Sin(t*15)),w);
        }
        partial void Life21Head(Folk f,ref float yaw,ref float weight,float dt){
            if(!Life21On||(uint)f.near>=folkPool.Length||Valley.Testing&&!life21ProbeMode)return;
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            Life21TurnHead(f,folkPool[f.near],dt,out yaw);weight=1;
            life21Costs[3]+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
        }
        partial void Life21Seat(Folk f,CastRig rig,float dt){
            if(!Life21On||Valley.Testing&&!life21ProbeMode)return;
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            Life21TurnHead(f,rig,dt,out f.life21Yaw);
            rig.head.rotation=Quaternion.AngleAxis(f.life21Yaw,Vector3.up)*rig.head.rotation;
            life21Costs[3]+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
        }
    }
}
