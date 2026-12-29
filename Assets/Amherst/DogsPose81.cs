using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        float kick81;
        Vector3 kickAt81;
        bool Kick81(){
            if(live81==0||kick81>0)return false;
            foreach(var d in dogs81){
                if(!CanHit81(d)||(d.map81-player).sqrMagnitude>1.65f||!ClearBite81(d,player))continue;
                kickAt81=Chest81(d);bodyAngle=Heading(d.map81-player);kick81=.52f;
                PlayerBody76("kick",walker.position+Vector3.up);
                if(coop16Client)Answer81(d,3);else HurtDog81(d,Coop16Me);
                return true;
            }
            return false;
        }
        bool OfficerFight81(Street13Officer o,float dt){
            if(live81==0||street13Stars<4)return false;
            foreach(var d in dogs81){
                if(d.officer81!=o||d.slot81<0||d.mode81==DogMode81.Off||d.mode81==DogMode81.Return||
                    d.mode81==DogMode81.Limp||!Target81(d,out var at))continue;
                if(d.mode81!=DogMode81.Bite&&guns27Shooter.state==3&&guns27Shooter.slot==d.slot81)return false;
                var delta=at-o.map;
                float before=delta.magnitude;
                o.arrest=0;o.guns27Drawn=false;
                o.heading=FolkTurn(o.heading,Heading(delta),8*dt);
                float step=Mathf.Clamp(before-1,0,Police30.Run[street13Stars]*dt);
                var next=o.map+delta.normalized*step;
                if(OpenStep65(next))o.map=next;else step=0;
                Street13Stand(o,step,dt);
                return true;
            }
            return false;
        }
        void FxDog81(string key,Vector2 at){
            if(!Valley.Headless)Fx76(key,Ground81(at)+Vector3.up*.5f);
        }
        void Sounds81(Dog81 d,float dt){
            if((d.voice81-=dt)<=0){
                d.voice81=1.46f;
                switch(d.mode81){
                    case DogMode81.Exit:case DogMode81.Search:
                        FxDog81((player-d.map81).sqrMagnitude>900?"dog.far":"dog.bark",d.map81);break;
                    case DogMode81.Sit:FxDog81("dog.growl",d.map81);break;
                    case DogMode81.Run:case DogMode81.Return:
                        if(d.speed81>6)FxDog81("dog.pant",d.map81);else d.voice81=.15f;
                        break;
                    case DogMode81.Bite:FxDog81("dog.snarl",d.map81);break;
                    case DogMode81.Limp:FxDog81("dog.whimper",d.map81);d.voice81=5;break;
                }
            }
            if(d.speed81>2&&(d.feet81-=dt)<=0){
                d.feet81=1.46f;
                if(RoadNear(d.map81,out var road)&&road.distance<4)FxDog81("dog.claws",d.map81);
            }
        }
        Vector3 Limb81(Dog81 d,float dt){
            CastRig rig=null;
            if(d.slot81<0){
                if(d.seat81==Coop16Me)rig=activePerson;
                else if(coop16On)rig=coop16Guests[d.seat81].rig;
            }else if(folkReady&&(uint)d.slot81<folks.Length){
                var f=folks[d.slot81];
                if(f.near>=0&&f.alive&&(f.id&65535)==(d.id81&65535)&&(f.wear&Child22)==0)rig=folkPool[f.near];
            }
            if(rig==null||!rig.body||!rig.body.gameObject.activeInHierarchy)return default;
            float pull=Mathf.Cos((d==event81?elapsed81:d.time81)*(2*Mathf.PI/.45f));
            var arm=rig.right;
            if(dt>0){
                var left=rig.left;
                var a=left.ankle.position;var b=arm.ankle.position;
                var way=rig.body.forward;
                bool kneel=d.slot81>=0;
                float sink=kneel?.39f:.105f+.04f*pull;
                rig.pelvis.position-=Vector3.up*sink;
                Reach(left.thigh,left.knee,left.ankle,a+way*(kneel?.28f:.07f),way);
                Reach(arm.thigh,arm.knee,arm.ankle,b-way*(kneel?.42f:.12f),way);
                var toward=(Ground81(d.map81)-rig.pelvis.position).normalized;
                Street13Bend(arm.upper,arm.lower,Vector3.down+toward*.5f,1);
                Street13Bend(arm.lower,arm.wrist,toward+Vector3.up*(.92f+.24f*pull),1);
                Street13Bend(left.upper,left.lower,way-Vector3.up*.3f,.85f);
                Street13Bend(left.lower,left.wrist,rig.body.right+Vector3.up*.25f,.85f);
            }
            return d.leg81?Vector3.Lerp(arm.ankle.position,arm.knee.position,.47f):
                Vector3.Lerp(arm.lower.position,arm.wrist.position,.66f);
        }
        void DogsLate81(float dt){
            if(Valley.Headless)return;
            if(kick81>0&&activePerson!=null){kick81-=dt;Fight30Leg(activePerson,kickAt81,1-kick81/.52f);}
            foreach(var d in dogs81){
                if(d.mode81==DogMode81.Off)continue;
                if(coop16Client){
                    double age=Coop16Now-d.heard81;
                    if(age>2){Change81(d,DogMode81.Off);continue;}
                    if(age<.1){
                        d.time81+=dt;
                        d.map81+=Direction(d.yaw81)*d.speed81*dt;
                        d.phase81=Mathf.Repeat(d.phase81+d.speed81*dt/(d.speed81>6?3.15f:1.24f),1);
                    }
                }
                Sounds81(d,dt);
                DrawDog81(d,dt,d.mode81==DogMode81.Bite?Limb81(d,dt):default);
            }
        }
    }
}
