using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool TownStrike84(Vector2 dir,int move){
            var h=Events16Host.Live;
            float reach=move==14?Street13PunchReach:Arms29.Rows[move].range;
            if(h==null||!h.TownTarget84(this,dir,reach*reach,false,out int i,out var at))return false;
            h.TownImpact84(this,i,move);
            Street13Thump(at,move==14?1:Arms29.Rows[move].how);
            return true;
        }

        internal static float DamageTown84(int move)=>Fight30Damage(move==15?Fight30Kick:move==14?Fight30Third:0);
        internal void BlowTown84(float bearing){
            if(!Move10Limp){Street13Blow32(Street13FighterPunch,bearing);Street13Thump(player);}
        }
        internal bool TownSight84(Vector2 at)=>Guns27Sight(Guns27Chest(player,1),Guns27Chest(at,1));

        // Quest hits use scene assists. Shot target 7 belongs to police dogs.
        const int Net124QuestHit=8;
        void TownTrace84(Vector3 from,Vector3 dir,float least,ref float best,ref Guns27Hit hit){
            var h=Events16Host.Live;
            if(h==null)return;
            for(int i=0;h.TownFoot84(i,out var at,out bool down);i++){
                var foot=data.World(at,town.WalkLift(at));
                bool head=!down&&Guns27Ball(from,dir,foot+Vector3.up*1.61f,.18f,least,ref best);
                if(head||(down?Guns27Ball(from,dir,foot+Vector3.up*.22f,.46f,least,ref best):
                    Guns27Post(from,dir,foot,.28f,1.5f,least,ref best)))hit=new Guns27Hit{kind=Net124QuestHit,index=i,head=head};
            }
        }

        static bool PoseTownFight84(CastRig rig,byte act){
            if(act<20||act>28)return false;
            var pose=act==28?Life21Pose.HandsUp:act==27?Life21Pose.Winded:Life21Pose.Guard;
            Life21Gesture(rig,rig.left,pose,1,0);
            Life21Gesture(rig,rig.right,pose,1,0);
            if(act>=21&&act<=26)Street13Arm(rig,1,(act-21)/5f);
            if(act==27)rig.spine.rotation=Quaternion.AngleAxis(-23,rig.body.right)*rig.spine.rotation;
            return true;
        }
    }

    public sealed partial class Events16Host
    {
        struct BoutTown84 {
            internal int target;
            internal float clock,stun;
            internal bool landed;
        }
        readonly BoutTown84[] boutsTown84=new BoutTown84[Events16FolkMax];
        void ResetTownFight84(){
            System.Array.Clear(fights84,0,fights84.Length);
            System.Array.Clear(boutsTown84,0,boutsTown84.Length);
        }
        partial void FightOn84(int folk,int target){
            if((uint)folk>=Events16FolkMax||target< -1||target>=Events16FolkMax||target==folk||
               !events16Folk[folk].on||events16Folk[folk].down)return;
            ref var b=ref boutsTown84[folk];
            if(!fights84[folk])b.clock=-.3f-.12f*(folk%3);
            b.target=target;fights84[folk]=true;
        }
        partial void FightOff84(int folk){
            if((uint)folk>=Events16FolkMax)return;
            fights84[folk]=false;boutsTown84[folk]=default;
            ref var f=ref events16Folk[folk];
            f.pace=0;f.act84=0;
        }
        internal bool TownFoot84(int i,out Vector2 at,out bool down){
            at=default;down=false;
            if(!events16LiveOn||events16Kind<Quest84First||!announced42&&coop29Mirror<0||!Who84(i,out _,out _,out _))return false;
            at=events16Folk[i].at;down=events16Folk[i].down;return true;
        }
        internal bool TownTarget84(Homecoming g,Vector2 dir,float best,bool stomp,out int who,out Vector2 point){
            who=-1;point=default;
            for(int i=0;TownFoot84(i,out var at,out bool down);i++){
                var delta=at-g.Events16Player;
                if(events16Folk[i].aboard||down!=stomp||delta.sqrMagnitude>best||
                   !stomp&&Vector2.Dot(delta.normalized,dir)<.2f||!g.Fix126SceneReach(at,Mathf.Sqrt(best)))continue;
                best=delta.sqrMagnitude;who=i;point=at;
            }
            return who>=0;
        }

        // Key 5 carries the actor in its low nibble and the weapon row in its high nibble.
        internal void TownImpact84(Homecoming g,int i,int move,bool head=false){
            if(!TownFoot84(i,out var at,out bool down)||move<0||move>=Arms29.Count&&move!=14&&move!=15)return;
            ref readonly var r=ref Arms29.Rows[move>=14?0:move];
            float distance=(at-g.Events16Player).magnitude;
            if(move<Arms29.FirstGun||move==14||move==15){
                if(move==15&&!down||!g.Fix126SceneReach(at,move==15?1.2f:r.range))return;
            }else if(distance>r.range+(g.coop29Helper.HasValue?.55f:0))return;
            if(coop29Mirror>=0){g.Coop29Assist(coop29Mirror,5,move*16+i);return;}
            float harm=move==0||move>=14?Homecoming.DamageTown84(move):move>=Arms29.FirstGun?Arms29.Harm(move,distance,head):r.harm;
            Harm84(g,i,harm);
        }

        internal void Harm84(Homecoming g,int folk,float harm){
            if((uint)folk>=Events16FolkMax||!events16Folk[folk].on||health84[folk]<=0||!(harm>0))return;
            if(folk==0&&Now84 is Lord124 lord){lord.Hit(g,folk,harm);return;}
            HurtTown84(folk,harm);
            if(health84[folk]<=0&&events16Kind!=38)g.Events20CallPolice(3);     // nobody calls about a title fight
            Now84?.Hit(g,folk,harm);
        }
        void HurtTown84(int i,float damage){
            health84[i]=Mathf.Max(0,health84[i]-damage);
            ref var f=ref events16Folk[i];
            f.pace=0;
            if(health84[i]<=0||health84[i]<=35&&damage>=25){Stop84(i);f.down=true;return;}
            boutsTown84[i].stun=.42f;f.act84=27;
        }
        void TickTownFight84(Homecoming g,float dt){
            for(int i=0;i<Events16FolkMax;i++){
                ref var f=ref events16Folk[i];
                ref var b=ref boutsTown84[i];
                if(b.stun>0){
                    b.stun-=dt;
                    if(b.stun<=0&&f.act84==27)f.act84=0;
                    continue;
                }
                if(!fights84[i]){
                    if(f.act84==28&&b.clock>0&&(b.clock-=dt)<=0){f.act84=0;f.pace=4.5f;}
                    continue;
                }
                int j=b.target;
                if(f.down||!f.on||j>=0&&(!events16Folk[j].on||events16Folk[j].down)){Stop84(i);continue;}
                var target=j<0?g.Events16Player:events16Folk[j].at;
                var delta=target-f.at;
                f.goal=target;
                if(delta.sqrMagnitude>1.18f*1.18f){
                    f.pace=delta.sqrMagnitude>6?3.8f:1.45f;f.act84=0;b.clock=-.22f;b.landed=false;continue;
                }
                f.pace=0;
                float turn=Events16Angle(f.face,WorldData.Heading(delta));
                f.face+=Mathf.Clamp(turn,-6*dt,6*dt);
                f.act84=20;
                if(Mathf.Abs(turn)>.6f)continue;
                b.clock+=dt;
                if(b.clock<0)continue;
                f.act84=(byte)(21+Mathf.Min(5,(int)(b.clock*17)));
                if(!b.landed&&b.clock>=.13f){
                    b.landed=true;
                    if(j>=0)HurtTown84(j,events16Folk[j].act84==20?4:9);
                    else if(g.Events16Afoot&&g.TownSight84(f.at))g.BlowTown84(WorldData.Heading(delta));
                }
                if(b.clock>=.34f){b.clock=-1.25f;b.landed=false;}
            }
        }
    }
}
