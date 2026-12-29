using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        enum DogMode81 : byte { Off, Exit, Run, Search, Leap, Bite, Toss, Return, Limp, Dodge, Sit, Guard }
        sealed class Dog81
        {
            internal DogMode81 mode81;
            internal int car81,seat81,slot81=-1,id81,round81,token81,result81;
            internal Street13Officer officer81;
            internal Vector2 map81,last81,origin81,goal81;
            internal float yaw81,time81,speed81,phase81,missing81,scan81,cool81,hop81,height81,voice81,feet81;
            internal bool leg81,seen81,command81;
            internal float blocked81;
            internal DogMode81 resume81;
            internal DogView81 view81;
            internal double heard81;
        }
        readonly Dog81[] dogs81={new Dog81(),new Dog81()};
        readonly bool[] sent81=new bool[Street13CopCount];
        int live81,serial81;
        bool Bitten81(int seat){
            if(live81==0)return false;
            foreach(var d in dogs81)if(d.mode81==DogMode81.Bite&&d.seat81==seat&&d.slot81<0)return true;
            return false;
        }
        bool HeldFolk81(Folk f){
            if(live81==0)return false;
            foreach(var d in dogs81)if(d.mode81==DogMode81.Bite&&d.slot81>=0&&d.id81==f.id)return true;
            return false;
        }
        bool OfficerShooter81(Street13Officer o,out Folk f){
            f=guns27Shooter.state==3&&folkReady&&(uint)guns27Shooter.slot<folks.Length?folks[guns27Shooter.slot]:null;
            return f!=null&&f.alive&&f.id==guns27Shooter.id&&f.rag==null&&
                (f.map-o.map).sqrMagnitude<Guns27CopFar*Guns27CopFar&&
                Guns27Sight(Guns27Chest(o.map,o.rig.stature),data.World(f.map,f.lift+1.38f*f.scale));
        }
        bool Adult81(int slot,Folk f)=>f!=null&&f.alive&&(f.wear&Child22)==0&&f.rag==null&&f.coop29Down<=0&&
            !Guns27Dead(f)&&(!Fight30Protected(slot,f,true)||Dispute81(slot,f));
        bool Dispute81(int slot,Folk f){
            foreach(var s in life21Scenes)
                if(s.ticket!=0&&s.beat==Life21Beat.Fight&&s.Attacker.slot==slot&&s.Attacker.id==f.id&&Life21Own(s.Attacker,out _))return true;
            return false;
        }
        // A fight record is valid only while the same adult is still attacking this quarry.
        int Threat81(Street13Officer o){
            if(!folkReady||!FootUp76(o))return -1;
            if(OfficerShooter81(o,out var shooter)&&Adult81(guns27Shooter.slot,shooter))return guns27Shooter.slot;
            foreach(var p in street13People)
                if(p.mode==3&&p.foe==Coop29Quarry&&Street13Alive(p,out var f)&&Adult81(p.slot,f)&&
                    (f.map-o.map).sqrMagnitude<400&&Police30Line(o.map,f.map))return p.slot;
            foreach(var m in factions28Members)
                if(m!=null&&m.present&&m.target==Coop29Quarry&&!m.dead&&!m.down&&!m.outOfFight&&
                    (m.role==Faction28Role.Attack||m.role==Faction28Role.Pistol)&&Factions28Whose(m.slot)==m&&
                    Adult81(m.slot,folks[m.slot])&&(m.map-o.map).sqrMagnitude<900&&Police30Line(o.map,m.map))return m.slot;
            foreach(var s in life21Scenes)
                if(s.ticket!=0&&s.beat==Life21Beat.Fight&&Life21Own(s.Attacker,out var attacker)&&
                    Adult81(s.Attacker.slot,attacker)&&(attacker.map-o.map).sqrMagnitude<225&&
                    Police30Line(o.map,attacker.map))return s.Attacker.slot;
            return -1;
        }
        void Change81(Dog81 d,DogMode81 mode){
            if(d.mode81==mode)return;
            if(d.mode81==DogMode81.Guard&&folkReady&&(uint)d.slot81<folks.Length){
                var f=folks[d.slot81];
                if(f.alive&&(f.id&65535)==(d.id81&65535)&&f.life21==4){
                    f.life21=0;f.life21Pose=Life21Pose.None;f.pinned=false;
                }
            }
            if(d.mode81==DogMode81.Off)live81++;
            if(d.mode81==DogMode81.Bite&&d==event81)StopEvent81();
            if(mode==DogMode81.Off){live81--;d.view81?.Show81(false);}
            d.mode81=mode;d.time81=d.feet81=d.voice81=0;
            d.speed81=0;d.origin81=d.map81;
            if(!coop16Client)dirty81=true;
            if(mode==DogMode81.Guard&&folkReady&&(uint)d.slot81<folks.Length){
                var f=folks[d.slot81];
                if(f.alive&&(f.wear&Child22)==0&&(f.id&65535)==(d.id81&65535)&&!Factions28Member(f)){
                    f.life21=4;f.life21Pose=Life21Pose.HandsUp;f.life21PoseIn=0;f.pinned=true;
                }
            }
            switch(mode){
                case DogMode81.Exit:FxDog81("dog.collar",d.map81);break;
                case DogMode81.Leap:FxDog81("dog.leap",d.map81);break;
                case DogMode81.Bite:FxDog81("dog.bite",d.map81);d.voice81=.45f;break;
                case DogMode81.Limp:FxDog81("dog.yelp",d.map81);d.voice81=.8f;break;
                case DogMode81.Toss:FxDog81("dog.collar",d.map81);break;
            }
        }
        void Release81(int car){
            sent81[car]=false;
            foreach(var d in dogs81)if(d.car81==car&&d.mode81!=DogMode81.Off)Change81(d,DogMode81.Off);
        }
        void Deploy81(Street13Officer o,Street13Cop c){
            if(street13Stars<4||live81>=2||sent81[o.cop]||Mathf.Abs(c.speed)>.45f||
                (player-c.map).sqrMagnitude>3600||!FootUp76(o))return;
            foreach(var d in dogs81){
                if(d.mode81!=DogMode81.Off)continue;
                Vector2 side=new Vector2(-c.forward.y,c.forward.x);
                if(Vector2.Dot(side,o.map-c.map)<0)side=-side;
                var rear=c.map-c.forward*.75f;
                if(!OpenStep65(rear+side*1.9f))return;
                sent81[o.cop]=true;
                d.car81=o.cop;d.seat81=c.who;d.officer81=o;d.slot81=-1;
                d.map81=rear+side*.72f;d.goal81=rear+side*1.9f;d.yaw81=Heading(side);
                d.last81=street13LastSeen;d.scan81=d.cool81=d.missing81=d.hop81=d.height81=0;
                d.seen81=d.command81=false;d.blocked81=0;d.round81=0;d.token81=++serial81&65535;
                Change81(d,DogMode81.Exit);
                FootCall76(o,"police.dog.warn",3);
                return;
            }
        }
        bool LocalSafe81=>!walking||aboard14||Coop16Riding||Lake27Mounted||Swim21Swimming||Hoops21Climbing||
            Move10Limp||Board18Busy||rooms19Room!=null||!GameOwnsInput||street13Outcome!=0||heat21Give==2||
            Bike29Riding||shotCamera||Heist29Fades()||missions13FadeLeft>0||Switch30Protected;
        bool Safe81()=>!PoliceFoot86||Inside73()||Swim21Refuge||street13Outcome!=0||heat21Give==2||
            (coop29Away?Coop29Safe(Coop29Quarry)||Move10Busy:LocalSafe81);
        void DogsTick81(float dt){
            if(live81==0||coop16Client)return;
            foreach(var d in dogs81){
                if(d.mode81==DogMode81.Off||d.seat81!=Coop29Quarry)continue;
                var car=street13Cops[d.car81];
                if(!car.on||car.who!=d.seat81||street13Stars<4||street13Outcome!=0){Change81(d,DogMode81.Off);continue;}
                Step81(d,car,dt);
            }
        }
        bool Target81(Dog81 d,out Vector2 target){
            target=player;
            if(d.slot81<0)return !Safe81();
            if(!folkReady||(uint)d.slot81>=folks.Length)return false;
            var f=folks[d.slot81];
            if(!Adult81(d.slot81,f)||f.id!=d.id81)return false;
            target=f.map;return true;
        }
        void Step81(Dog81 d,Street13Cop car,float dt){
            d.time81+=dt;d.cool81-=dt;d.scan81-=dt;
            var mode=d.mode81;
            if(mode==DogMode81.Exit){
                d.map81=Vector2.Lerp(d.origin81,d.goal81,d.time81/.42f);
                if(d.time81>=.42f)Change81(d,DogMode81.Run);
                return;
            }
            if(mode==DogMode81.Toss){
                d.map81=Vector2.Lerp(d.origin81,d.goal81,d.time81/.54f);
                if(d.time81>=6){d.cool81=1.1f;Change81(d,DogMode81.Run);}
                return;
            }
            if(mode==DogMode81.Dodge){
                d.map81=Vector2.Lerp(d.origin81,d.goal81,d.time81/.32f);
                d.missing81+=dt;                      // stepping aside is not seeing somebody
                if(d.time81>=.32f){d.cool81=1;Change81(d,d.resume81);}
                return;
            }
            if(mode==DogMode81.Guard){
                if(d.time81>=4)Recall81(d);
                return;
            }
            if(mode!=DogMode81.Bite&&Avoid81(d))return;
            if(mode==DogMode81.Limp||mode==DogMode81.Return){
                if((car.map-d.map81).sqrMagnitude<4||d.time81>18){
                    Change81(d,DogMode81.Off);return;
                }
                MoveDog81(d,car.map,mode==DogMode81.Limp?3:7,dt);return;
            }
            bool valid=Target81(d,out var target);
            if(mode==DogMode81.Bite){
                if(!valid){Recall81(d);return;}
                d.map81=target-Direction(d.yaw81)*.55f;
                Resolve81(d,dt);return;
            }
            bool handler=FootUp76(d.officer81)&&d.officer81.cop==d.car81;
            if(!handler){
                if(d.slot81>=0||d.officer81.guns27Dead||d.officer81.on){Recall81(d);return;}
                valid=false;
            }
            if(!d.command81&&d.time81>=1.55f&&mode==DogMode81.Run&&FootUp76(d.officer81)){
                d.command81=true;FootCall76(d.officer81,"police.dog.send",3);
            }
            if(d.scan81<=0){
                d.scan81=.125f;
                // The handler can see an attacker even when the player is hidden.
                int slot=handler?Threat81(d.officer81):-1;
                if(slot!=d.slot81||slot>=0&&folks[slot].id!=d.id81){
                    d.slot81=slot;d.id81=slot<0?0:folks[slot].id;
                    valid=Target81(d,out target);
                    if(mode==DogMode81.Leap){Change81(d,DogMode81.Run);return;}
                }
                d.seen81=valid&&(slot>=0||street13Seen&&!Heat21Unknown)&&
                    Police30.Looks(d.map81,Direction(d.yaw81),target,Police30Range)&&Police30Line(d.map81,target);
            }
            bool visible=valid&&(d.slot81>=0||street13Seen)&&d.seen81&&d.blocked81<.25f;
            if(d.hop81>0&&mode!=DogMode81.Leap){
                MoveDog81(d,d.map81+Direction(d.yaw81)*2,Mathf.Max(3.6f,d.speed81),dt);
                return;
            }
            if(visible){d.last81=target;d.missing81=0;}
            else if((d.missing81+=dt)>12){Recall81(d);return;}
            float distance=(d.last81-d.map81).magnitude;
            if(mode==DogMode81.Leap){
                if(!visible||d.slot81<0&&Quiet65||!ClearBite81(d,target)){d.cool81=1;Change81(d,DogMode81.Search);return;}
                MoveDog81(d,target,13,dt);
                if((d.map81-target).sqrMagnitude<.95f*.95f&&!Occupied81(d)&&d.hop81<=0){
                    if(d.slot81>=0){
                        if(Threat81(d.officer81)!=d.slot81){Change81(d,DogMode81.Search);return;}
                        for(int i=0;i<life21Scenes.Length;i++){
                            ref var scene=ref life21Scenes[i];
                            if(scene.ticket!=0&&scene.Attacker.slot==d.slot81&&scene.Attacker.id==d.id81)Life21Close(ref scene);
                        }
                    }
                    d.leg81=d.slot81<0&&(coop29Away?Mathf.Abs(Pace13):m10Speed)>3;
                    d.round81=d.result81=0;d.token81=++serial81&65535;
                    Change81(d,DogMode81.Bite);return;
                }
                if(d.time81>.52f){d.cool81=1.2f;Change81(d,DogMode81.Run);}
                return;
            }
            bool wait=visible&&((d.slot81<0&&Quiet65)||Occupied81(d));
            if(visible&&!wait&&distance<=3&&d.cool81<=0&&d.hop81<=0&&ClearBite81(d,target)){
                Change81(d,DogMode81.Leap);return;
            }
            if(distance<(wait?2.4f:.8f)){Change81(d,DogMode81.Sit);return;}
            Change81(d,visible?DogMode81.Run:DogMode81.Search);
            MoveDog81(d,d.last81,wait||!visible&&distance<5?3.6f:11,dt);
        }
        bool Avoid81(Dog81 d){
            if(!Feet13&&Dodge81(d,player,Direction(heading),2.65f,1.2f))return true;
            foreach(var car in traffic){
                if(car.gone||car.speed<.5f||(car.lane-d.map81).sqrMagnitude>49)continue;
                if(Dodge81(d,car.lane,car.Facing,BodyLength(car)*.5f+.45f,BodyWidth(car)*.5f+.25f))return true;
            }
            foreach(var c in street13Cops)
                if(c.on&&Mathf.Abs(c.speed)>.5f&&Dodge81(d,c.map,c.forward,2.7f,1.18f))return true;
            if(coop16On)for(int i=1;i<coop16Guests.Length;i++){
                var g=coop16Guests[i];
                if(g.here&&g.heard&&(g.flags&(F16Walking|F16Riding))==0&&
                    Dodge81(d,g.map,Direction(g.heading),2.65f,1.2f))return true;
            }
            return false;
        }
        bool Dodge81(Dog81 d,Vector2 at,Vector2 forward,float length,float width){
            var delta=d.map81-at;
            var side=new Vector2(-forward.y,forward.x);
            float across=Vector2.Dot(delta,side);
            if(Mathf.Abs(across)>width||Mathf.Abs(Vector2.Dot(delta,forward))>length)return false;
            var goal=d.map81+side*(across<0?-2:2);
            if(!OpenStep65(goal))return false;
            d.goal81=goal;d.resume81=d.mode81==DogMode81.Limp||d.mode81==DogMode81.Return?d.mode81:DogMode81.Run;
            Change81(d,DogMode81.Dodge);return true;
        }
        bool Occupied81(Dog81 d){
            foreach(var other in dogs81)if(other!=d&&other.mode81==DogMode81.Bite&&other.seat81==d.seat81&&other.slot81==d.slot81)return true;
            return false;
        }
        bool ClearBite81(Dog81 d,Vector2 target){
            var a=Ground81(d.map81);var b=Ground81(target);
            return Mathf.Abs(a.y-b.y)<1.2f&&OpenStep65(target)&&
                !Physics.Linecast(a+Vector3.up*.54f,b+Vector3.up*.74f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }
        Vector3 Ground81(Vector2 map)=>data.spans.Position(map,null,town.WalkLift(map)+.009f);
        void MoveDog81(Dog81 d,Vector2 goal,float pace,float dt){
            var delta=goal-d.map81;
            float range=delta.magnitude;
            if(range<.01f)return;
            d.yaw81=FolkTurn(d.yaw81,Heading(delta),dt*10);
            var way=Direction(d.yaw81);
            var next=d.map81+way*Mathf.Min(range,pace*dt);
            d.speed81=0;
            if(!OpenStep65(next)){d.hop81=0;d.blocked81+=dt;return;}
            var at=Ground81(d.map81);
            var dir=new Vector3(way.x,0,-way.y);
            float reach=Mathf.Max(.65f,dt*pace+.36f);
            if(Physics.Raycast(at+Vector3.up*1.61f,dir,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                d.hop81=0;d.blocked81+=dt;return;
            }
            d.blocked81=0;
            if(d.hop81<=0&&Physics.Raycast(at+Vector3.up*.32f,dir,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                d.hop81=.4f;d.height81=1.65f;
                if(Physics.Raycast(at+dir*.58f+Vector3.up*1.62f,Vector3.down,out var h,1.62f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    d.height81=Mathf.Clamp(1.75f-h.distance,.55f,1.7f);
            }
            d.hop81=Mathf.Max(0,d.hop81-dt);
            d.speed81=pace;d.map81=next;
            d.phase81=Mathf.Repeat(d.phase81+Mathf.Min(range,pace*dt)/(pace>6?3.15f:1.24f),1);
        }
        void Recall81(Dog81 d){
            if(FootUp76(d.officer81))FootCall76(d.officer81,"police.dog.off",3);
            Change81(d,DogMode81.Return);
        }
    }
}
