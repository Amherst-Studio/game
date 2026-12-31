using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Ordinary on-foot pose zero has no action progress. Leave weapon, gesture and vehicle bytes alone.
        void Move277Send(ref Coop29Player p){
            if(active72||Board18Busy||Move10Limp||Coop16Riding||
                (p.flags&(F16Walking|F16Riding|F16Down|F16Triumph))!=F16Walking)return;
            if(Move10Active&&m10State==M10.Air&&p.pose.pose==9){
                p.stride=Mathf.Clamp((int)(Mathf.Repeat(folk9Gait.phase,1)*256),0,255);
                return;
            }
            if(Move10Active&&m10State==M10.Mantle&&p.pose.pose==11){
                // Like the vault, carry the lip relative to the packet's own position.
                p.pitch=Vector3.Dot(m10Edge-new Vector3(p.x,p.y,p.z),Hit132World(m10Dir));
                p.roll=m10Edge.y-p.y;
                p.steer=m10TopY-m10FromY;
                return;
            }
            if(!Move277OnFoot)return;
            p.speed=m10Speed;
            p.stride=Mathf.Clamp((int)(Mathf.Repeat(folk9Gait.phase,1)*256),0,255);
            if(p.pose.pose!=0||p.pose.aim!=90)return;
            int gait=step20==Step20.Rest?0:step20==Step20.Stop?4:m10InRun?3:m10InJog||m10Speed>2?2:1;
            p.pose.phase=128|gait|(Move277Lower>.46f?16:0);
        }

        sealed class Move277Peer:Move277Playback {
            internal float phase,speed,low;
            internal bool fast,stopping;
            int frame=-3,stamp277;
            internal Vector3 edge277,forward277;
            internal float height277;

            internal void Read(int stamp,int person,float speed,int stride,in Coop29Pose pose,bool feet){
                stamp277=stamp;
                int flags=pose.pose==0&&pose.aim==90&&(pose.phase&128)!=0?pose.phase:
                    pose.pose==28&&pose.aim is >=1 and <=64?7:
                    speed<.04f?0:pose.pose is 5 or 6 or 7?8:speed>3.7f?3:speed>1.7f?2:1;
                if(Store(stamp,person,speed,stride,flags,feet))frame=-3;
            }

            internal Move277Peer Show(Homecoming game,Coop16Guest g,CastRig rig,float dt){
                if(!Empty&&g.pose.pose==11&&g.elapsed52<0&&dt>0&&g.steer>.4f&&g.steer<3.3f&&
                    g.track.At(stamp277*.001,out var at)){
                    forward277=Hit132World(Direction(g.heading));
                    edge277=at+forward277*Mathf.Clamp(g.pitch,-1,1.2f)+Vector3.up*Mathf.Clamp(g.roll,-.3f,3.3f);
                    height277=g.steer;
                    speed=0;
                    return this;
                }
                if(Empty||g.elapsed52>=0||dt<=0||!(g.pose.pose is >=0 and <=8||g.pose.pose==28&&g.pose.aim is >=1 and <=64))return null;
                var packet=Sample(g.track.Shown);
                phase=packet.phase;speed=packet.speed;
                fast=(packet.flags&7) is 2 or 3;
                stopping=(packet.flags&7)==4;
                float crouch=(packet.flags&16)!=0?1:0;
                low=frame==Time.frameCount-1?Mathf.MoveTowards(low,crouch,dt*4):crouch;
                frame=Time.frameCount;
                return this;
            }
        }
    }
}
