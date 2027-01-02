using UnityEngine;
using Amherst.Net16;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial class Neighbor {
            internal Streets.Approach violation440;
            internal float until440,lastBlock440;
            internal int blocker440;
        }
        enum Response440 { Calm, Horn, Follow, Chase }
        const byte TargetHeld440=4;
        Neighbor target440;
        int targetId440;
        bool following440;
        float argument440;
        int firstActor440=-1,secondActor440=-1;

        struct Witness440 {
            internal Streets.Approach bar,pending,violation;
            internal Vector2 at;
            internal bool stopped;
            internal float until,watch;
        }
        readonly Witness440[] drivers440=new Witness440[Net16Session.MaxPeers];

        static float Temper440(Neighbor c)=>c.manners22.reckless71?2:
            c.manners22.driver==Driver22.Hurried?1.55f:
            c.manners22.driver==Driver22.Careful||c.manners22.driver==Driver22.Senior71?.5f:1;

        Response440 Reaction440(Neighbor c,int key,bool impact){
            float temper=Temper440(c);
            float draw=Valley.Hash01(c.uid,key)/temper;
            var result=Rage27Draw(c.uid,key,temper,impact)?Response440.Chase:
                draw<(impact?.34f:.19f)?Response440.Follow:draw<.83f?Response440.Horn:Response440.Calm;
#if AMHERST_TESTS
            if(force440.HasValue)result=force440.Value;
#endif
            if(result==Response440.Calm)c.hornIn=Mathf.Max(c.hornIn,2);
            else{
                Sound(c,result==Response440.Horn?1:2,1);
                c.hornIn=4;c.manners22.arm=1.45f;
            }
            return result;
        }

        bool SceneBusy440=>Events16MissionBusy||SceneLive46||RaceBusy23||Side15Host.Events16SideBusy||
            QuestOn84||life21Stage!=Life21Stage.Idle;
        bool GuestScene440(Vector2 p){
            if(coop16On)for(int i=1;i<coop16Guests.Length;i++){
                var g=coop16Guests[i];
                if(g.here&&g.heard&&(g.map-p).sqrMagnitude<120*120&&
                   ((g.flags&Rage27Occupied)!=0||g.loan>=0||g.race>=0||Coop29SceneLeader(i)))return true;
            }
            return false;
        }
        bool PairBusy440(Neighbor c,Neighbor target)=>!street13On||coop16Client||SceneBusy440||
            !Life21Valid(target,targetId440)||!Rage27Eligible(target)||GuestScene440(c.lane)||Life21Event(c.lane)||Life21Event(target.lane)||
            Coop16Nearest2(c.lane)>120*120||Coop16Nearest2(target.lane)>140*140||
            !coop16ServerOn&&(street13Outcome!=0||street13Health<=0);

        void Begin440(Neighbor c,Neighbor target,Coop16Guest guest,bool follow){
            rage27Guest=guest;rage27Peer=guest==null?0:System.Array.IndexOf(coop16Guests,guest);
            rage27Count=0;
            if(rage27Peer<0){rage27Guest=null;return;}
            target440=target;targetId440=target?.uid??0;following440=follow;
            if(target!=null)target.life21=TargetHeld440;
            if(c.crash8==0)c.life21=Rage27Held;
            rage27Car=c;rage27Uid=c.uid;rage27Stage=Rage27Stage.Chase;
            c.holding=c.want=-1;c.driver.Reset();c.meeting=default;c.recover79=0;
            rage27Ready=Valley.Time+(follow?35:Rage27Cooldown);
            rage27Pace=Mathf.Abs(Rage27Velocity);rage27SeenAt=Rage27Target;
            rage27Time=rage27Lost=rage27Scan=rage27Horn=argument440=0;
            rage27Nudged=rage27Handled=false;
            rage27Pilot.repath=rage27Pilot.stuck=0;rage27Pilot.route=null;rage27Pilot.steer79=default;
            collide16PassKey[Collide16Movers]=0;
        }

        void Offense440(Neighbor victim,Neighbor target,int peer,int key,bool impact){
            if(coop16Client||victim==target||victim.life21!=0||DriverOut23(victim)||!Rage27Eligible(victim)||
                victim.annoyed440>Valley.Time||Coop16Nearest2(victim.lane)>90*90||SceneBusy440)return;
            var guest=peer>0?coop16Guests[peer]:null;
            if(target!=null){
                if(!Rage27Eligible(target)||target.life21!=0||DriverOut23(target)||Life21Event(target.lane)||
                    Life21Event(victim.lane)||GuestScene440(victim.lane)||!street13On)return;
            }else if(Rage27Busy(guest))return;
            victim.annoyed440=Valley.Time+12;
            var response=Reaction440(victim,key,impact);
            if(response<Response440.Follow||rage27Car!=null||rage27Count!=0||Valley.Time<rage27Ready)return;
            Begin440(victim,target,guest,response==Response440.Follow);
        }

        void NpcHit440(Neighbor a,Neighbor b,Vector2 va,Vector2 vb,Vector2 normal){
            if(a==null||b==null||Vector2.Dot(va-vb,normal)<Rage27Impact)return;
            bool hitA=Vector2.Dot(va,normal)<Vector2.Dot(vb,-normal);
            var victim=hitA?a:b;var other=hitA?b:a;
            Offense440(victim,other,0,other.uid^victim.planNode^44031,true);
        }

        // Compare the two moving paths, not just the distance to a signal post.
        void CutOff440(Neighbor target,int peer,Vector2 p,Vector2 velocity,Streets.Approach bar){
            if(bar.kind==3)WalkersStartle497(p,velocity);
            foreach(var c in traffic){
                if(c==target||c.crash8!=0||c.deck!=(target!=null?target.deck:peer==0?floor:null)||Rage27Driving(c)||c.annoyed440>Valley.Time)continue;
                var d=p-c.lane;
                if(d.sqrMagnitude>32*32||Vector2.Dot(d,c.Facing)<0)continue;
                var closing=c.Facing*c.speed-velocity;
                float t=Mathf.Clamp(Vector2.Dot(d,closing)/Mathf.Max(.01f,closing.sqrMagnitude),0,2);
                if(c.speed<.6f&&(d.sqrMagnitude>64||Mathf.Abs(Vector2.Dot(c.Facing,velocity.normalized))>.8f))continue;
                if((d-closing*t).sqrMagnitude>5.5f*5.5f||!Street13Line(c.lane,p))continue;
                c.holdFor=Mathf.Max(c.holdFor,.65f);
                Offense440(c,target,peer,Key440(bar)^44043,false);
            }
        }
        void Crossed440(Neighbor c){
            var d=c.driver;var b=d.waiting;
            if(b==null||c.crash8!=0||c.ride14||Rage27Driving(c)||
               b.Gap440(c.lane,c.Facing,Nose440(c),BodyWidth(c)*.5f)>=0)return;
            if(d.held440&&b.kind==1)return;
            if(d.run440||d.rolled440){
                c.violation440=b;c.until440=Valley.Time+1.8f;
                CutOff440(c,0,c.lane,c.Facing*c.speed,b);
            }
            d.Reset();
        }

        void WatchDriver440(int seat,Vector2 p,Vector2 f,float pace,float half,float width,float dt){
            ref var w=ref drivers440[seat];
            if((w.at-p).sqrMagnitude>18*18)w=default;
            if(w.pending!=null){
                // Give a stopped driver enough room to show the right turn.
                if(Vector2.Dot(f,Right22(w.pending.forward))>.48f)w.pending=null;
                else if(Valley.Time>w.until||Vector2.Dot(p-w.pending.point,w.pending.forward)>4){
                    w.violation=w.pending;w.watch=Valley.Time+1.8f;w.pending=null;
                }
            }
            var b=w.bar;
            if(b!=null&&pace>0&&b.Gap440(p,f,half,width)<0&&Vector2.Dot(p-w.at,b.forward)>0){
                if(b.kind==1&&!w.stopped||b.kind==3&&b.Aspect(town.RoadTime)==0){
                    if(b.kind==3&&w.stopped){w.pending=b;w.until=Valley.Time+1.3f;}
                    else {w.violation=b;w.watch=Valley.Time+1.8f;}
                }
                w.bar=null;
            }
            b=data.controls.Ahead440(p,f,half,width,previous:w.bar);
            if(w.bar!=b){w.bar=b;w.stopped=false;}
            if(b!=null&&Mathf.Abs(pace)<.15f&&b.Gap440(p,f,half,width)<3)w.stopped=true;
            w.at=p;
            if(w.violation!=null&&w.watch>=Valley.Time)CutOff440(null,seat,p,f*pace,w.violation);
            foreach(var c in traffic){
                if(c.crash8!=0||c.ride14||c.driver.held440||c.annoyed440>Valley.Time||Rage27Driving(c))continue;
                var delta=p-c.lane;
                float front=Vector2.Dot(delta,c.Facing);
                if(front<1||front>26||Mathf.Abs(Vector2.Dot(delta,Right22(c.Facing)))>1.7f)continue;
                float facing=Vector2.Dot(f,c.Facing);
                bool wrong=pace>4&&facing<-.75f&&front<(c.speed+pace)*1.6f;
                if(front<10&&Mathf.Abs(pace)<.4f&&c.speed<.35f&&c.exitBlock99==0&&c.holdFor<=0&&
                   c.walker100<0&&(b==null||b.kind==3&&b.Aspect(town.RoadTime)==2)){
                    c.blocked440=c.blocker440==seat+1&&trafficClock-c.lastBlock440<=dt+.001f?c.blocked440+dt:dt;
                    c.blocker440=seat+1;c.lastBlock440=trafficClock;
                }
                bool blocked=c.lastBlock440==trafficClock&&c.blocker440==seat+1&&c.blocked440>(facing<.55f?5:10);
                if(wrong||blocked)
                    Offense440(c,null,seat,c.planNode^seat^44049,false);
            }
        }
        void WatchRoad440(float dt){
            if(dt<=0||!street13On||coop16Client)return;
            foreach(var c in traffic){
                if(c.violation440!=null&&c.until440>=Valley.Time&&c.speed>.5f)
                    CutOff440(c,0,c.lane,c.Facing*c.speed,c.violation440);
            }
            if(!coop16ServerOn&&!walking&&!aboard14&&!Coop16Riding&&!cruise){
                Collide16Self(out var p,out var f);
                WatchDriver440(0,p,f,speed,shellLength*.5f,shellWidth*.5f,dt);
            }else drivers440[0]=default;
            if(coop16On)for(int seat=1;seat<coop16Guests.Length;seat++){
                var g=coop16Guests[seat];
                if(!g.here||!g.heard||(g.flags&(F16Walking|F16Down|F16Riding))!=0){drivers440[seat]=default;continue;}
                int shape=(g.flags&F16Other)!=0?g.type:g.shape78;
                bool known=(uint)shape<Valley.CarLength.Length;
                WatchDriver440(seat,g.map,Direction(g.heading),g.speed,known?Valley.CarLength[shape]*.5f:Rage27GuestLength*.5f,
                    known?Valley.CarWidth[shape]*.5f:Rage27GuestWidth*.5f,dt);
            }
        }

        bool Ready440(Neighbor c){
            if(c.crash8==0)return true;
            var loose=Life21Loose(c);
            if(loose==null||loose.wreck||loose.still>=Rage27Wait&&!Crash8CanDrive(loose)){
                Rage27Finish(true);return false;
            }
            if(loose.still<Rage27Wait)return false;
            Crash8Rejoin(c.crash8-1);
            return true;
        }
        bool HostCrowd440(Vector2 p){
            if(!coop16On||!coop16ServerOn&&(player-p).sqrMagnitude<100*100)return true;
            for(int i=1;i<coop16Guests.Length;i++)
                if(Coop29Present(i)&&Coop29Keeper(i)==255&&(coop16Guests[i].map-p).sqrMagnitude<100*100)return true;
            return false;
        }
        void Argue440(Neighbor c){
            var o=target440;
            if(!Life21On||!folkReady||following440||!HostCrowd440(c.lane)||c.deck!=null||o.deck!=null||
                c.crash8!=0||o.crash8!=0||o.curving||o.holding>=0||Mathf.Abs(o.speed)>.1f||
                (c.lane-o.lane).sqrMagnitude>100)return;
            var a=Rage27Seat(c);var b=Rage27Seat(o);
            if(!Rage27ClearDoor(a)||!Rage27ClearDoor(b)||FolkCarStep(c.lane,a)||FolkCarStep(o.lane,b))return;
            int first=Life21Make(a,Heading(b-a),1,8);
            if(!Life21Has(first,out var f))return;
            int second=Life21Make(b,Heading(a-b),1,8);
            if(!Life21Has(second,out var g)){Life21Release(first,f,true);return;}
            firstActor440=first;secondActor440=second;
            Drivers23StepOut(c,f);Drivers23StepOut(o,g);
            Life21Face(first,b);Life21Face(second,a);
            c.speed=o.speed=0;c.braking=o.braking=true;
            rage27Stage=Rage27Stage.Argument440;
        }
        void Talk440(float dt){
            if(!HostCrowd440(rage27Car.lane)||!Life21Has(firstActor440,out var f)||!Life21Has(secondActor440,out var g)||
               f.rag!=null||g.rag!=null||f.flee>0||g.flee>0||rage27Car.crash8!=0||target440.crash8!=0||
               argument440>=7){Rage27Finish(true);return;}
            int turn=(int)(argument440/2);
            bool first=(turn&1)==0;
            int speaker=first?firstActor440:secondActor440;
            if(argument440==0||turn!=(int)((argument440-dt)/2)){
                bool said=false;
                Life21Say(speaker,turn==3?"crash.settle":first?"crash.rear":"crash.front",ref said);
            }
            Life21Pose_(speaker,first?Life21Pose.Point:Life21Pose.Speak);
            Life21Pose_(first?secondActor440:firstActor440,Life21Pose.Listen);
            argument440+=dt;
        }
        void ReleaseActor440(ref int actor){
            if(Life21Has(actor,out var f)){
                if(f.rag!=null||f.flee>0)Life21Give(actor,Life21Exit.Flee,f.map);
                else Life21Release(actor,f,true);
            }
            actor=-1;
        }
        void ReleasePair440(){
            ReleaseActor440(ref firstActor440);ReleaseActor440(ref secondActor440);
            if(target440!=null&&target440.uid==targetId440&&target440.life21==TargetHeld440){
                target440.life21=0;target440.away23=0;
            }
            target440=null;targetId440=0;following440=false;
        }
    }
}
