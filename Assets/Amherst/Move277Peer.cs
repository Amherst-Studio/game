using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Ordinary on-foot pose zero has no action progress.
        void Move277Send(ref Coop29Player p){
            if(active72||Board18Busy||Move10Limp||Coop16Riding||
                (p.flags&(F16Walking|F16Riding|F16Down|F16Triumph))!=F16Walking)return;
            if(Move10Active&&m10State==M10.Air&&p.pose.pose==9){
                p.speed=m10Vel.magnitude;
                p.stride=Mathf.Clamp((int)(Mathf.Repeat(folk9Gait.phase,1)*256),0,255);
                return;
            }
            if(Move10Active&&p.pose.pose==10&&Vault144Plant){
                // During a vault there is no stride. Keep the palm on the same rail end on peers.
                var forward=Hit132World(m10Dir);
                var side=Vector3.Cross(Vector3.up,forward);
                float across=Vector3.Dot(m10Edge-Hit132World(m10From),side);
                int lateral=Mathf.Clamp(Mathf.RoundToInt(across*100)+16,0,31);
                // Zero depth marks a separate grip. Keep the body on the original edge.
                if(m10HasPalm)p.palm511=new Vector2(Vector3.Dot(m10Palm-m10Edge,side),Vector3.Dot(m10Palm-m10Edge,forward));
                int depth=m10HasPalm?0:Mathf.Clamp(Mathf.RoundToInt(m10Depth*20),1,7);
                p.stride=lateral|(depth<<5);
                p.pose.aim=Vault144Aim;
                p.pitch=Vector3.Dot(m10Edge-new Vector3(p.x,p.y,p.z),forward)+(m10HasPalm?0:Mathf.Min(.051f,m10Depth*.38f));
                p.roll=m10TopY-p.y;
                p.steer=m10TopY-Mathf.Lerp(m10FromY,m10ToY,p.pose.phase/255f);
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
            if(p.pose.pose is 5 or 6 or 7)p.pose.crouch511=Move277Lower>.46f;
            if(p.pose.pose!=0||p.pose.aim!=90)return;
            int gait=step20==Step20.Rest?0:step20==Step20.Stop?4:m10InRun?3:m10InJog||m10Speed>2?2:1;
            p.pose.phase=128|gait|(Move277Lower>.46f?16:0);
        }

        sealed class Move277Peer:Move277Playback {
            Player308 player;
            int previous=-1;
            bool jumped,leap,left;
            float peak,airTime;
            internal float phase,speed,low;
            internal bool fast,stopping;
            int frame=-3;
            internal Vector3 edge277,forward277;
            internal float height277;
            float vaultDepth321;
            internal Vector3? palm511;
            int lastStride321;

            internal void Read(in Coop29Player p,bool feet,Coop16Guest g,Vector3 at){
                var pose=p.pose;
                int stride=p.stride;
                float speed=p.speed;
                if(pose.pose==10&&pose.aim!=Vault144Aim)g.Vault144Forward=default;
                if(feet&&pose.pose==10&&pose.aim==Vault144Aim){
                    // Latch both points once so packet rounding cannot drag the hand.
                    if(g.pose.pose!=10||g.pose.aim!=Vault144Aim||pose.phase<g.pose.phase){
                        g.Vault144Forward=Hit132World(Direction(p.yaw));
                        g.Vault144Edge=at+g.Vault144Forward*Mathf.Clamp(p.pitch,-4,1.2f)+Vector3.up*Mathf.Clamp(p.roll,-.2f,3.3f);
                        vaultDepth321=(stride>>5)*.05f;
                        var side=Vector3.Cross(Vector3.up,g.Vault144Forward);
                        g.Vault144Edge+=side*(((stride&31)-16)*.01f);
                        palm511=vaultDepth321==0?g.Vault144Edge+side*p.palm511.x+g.Vault144Forward*p.palm511.y:null;
                    }
                    g.Vault144Ground=g.Vault144Edge.y-Mathf.Clamp(p.steer,0,3.3f);
                    g.pitch=g.roll=g.steer=0;
                    stride=lastStride321;
                }else lastStride321=stride;
                if(pose.pose==11&&(g.pose.pose!=11||pose.phase<g.pose.phase)){
                    // A lip too low for the hands must not leave them on the last one.
                    height277=g.steer>.4f&&g.steer<3.3f?g.steer:0;
                    forward277=Hit132World(Direction(g.heading));
                    edge277=at+forward277*Mathf.Clamp(g.pitch,-1,1.2f)+Vector3.up*Mathf.Clamp(g.roll,-.3f,3.3f);
                }
                // Those channels carried the lip, not the lean of the body.
                if(pose.pose==11&&feet)g.pitch=g.roll=g.steer=0;
                bool special511=pose.pose==28&&pose.aim is >=1 and <=64;
                int flags=pose.pose==0&&pose.aim==90&&(pose.phase&128)!=0?pose.phase:
                    special511?7:
                    speed<.04f?0:pose.pose is 5 or 6 or 7?8:speed>3.7f?3:speed>1.7f?2:1;
                if(pose.crouch511)flags|=16;
                int action=special511?0:pose.pose;
                if(Store(p.stamp,p.person,speed,stride,flags,feet,action,pose.phase/255f)){
                    frame=-3;previous=-1;player=default;
                }
            }

            internal void Pose308(Homecoming game,Coop16Guest g,CastRig rig,float dt){
                var s=rig.steps48;
                if(dt<=0||s.frame48==Time.frameCount)return;
                var root=rig.body;
                var delta=root.position-s.at48;
                if(s.frame48!=Time.frameCount-1||delta.sqrMagnitude>1){
                    player=default;previous=-1;s.Clear48();s.gait.Reset48(0,g.stride);delta=default;
                }
                s.at48=root.position;s.frame48=Time.frameCount;s.facing48=root.rotation;
                var packet=Sample(g.track.Shown);
                var set=game.folk9Library.players[rig.person.female?1:0];
                var pose=game.folk9Blend;
                int action=Empty?g.pose.pose:packet.action;
                float t=Empty?g.pose.phase/255f:packet.progress;
                if(action is 9 or 10 or 11 or 28){
                    if(action==9){
                        airTime=previous==9&&t>=1?Mathf.Max(.85f,airTime+dt):.85f*t;
                        if(previous!=9){
                            peak=g.at.y-delta.y;
                            jumped=false;leap=s.gait.speed>2||packet.speed>2;left=packet.phase<.5f;
                        }
                        peak=Mathf.Max(peak,g.at.y);
                        jumped|=delta.y>.002f&&t<.46f;
                    }
                    M10 state=action switch{9=>M10.Air,10=>M10.Vault,11=>M10.Mantle,_=>M10.Stagger};
                    var clip=Air308(set,pose,s.fade48,ref player,state,t,action==9?airTime:t,jumped,leap,left,dt,height277);
                    pose.Apply(rig.person);
                    s.gait.contact=0;
                    if(action==11&&height277>.4f&&(edge277-g.at).sqrMagnitude<30)
                        game.Edge308(rig,clip,t,edge277,forward277,true,edge277.y-height277,true,false,dt:dt,guest:true,down:player.Support(pose));
                    else if(action==10&&g.Vault144Forward!=default&&(g.Vault144Edge-g.at).sqrMagnitude<30){
                        var edge=g.Vault144Edge-g.Vault144Forward*Mathf.Min(.051f,vaultDepth321*.38f);
                        game.Edge308(rig,clip,t,edge,g.Vault144Forward,false,g.Vault144Ground,true,false,vaultDepth321,
                            dt:dt,guest:true,down:player.Support(pose),palm:palm511);
                    }
                    else if(action==10)
                        game.Support308(rig,dt,true,player.Support(pose),root.position.y);
                    else s.soles.Clear();
                }else{
                    if(previous==9)player.Land(set,peak-g.at.y);
                    float distance=new Vector2(delta.x,delta.z).magnitude;
                    bool follow=!Empty&&g.elapsed52<0&&action is >=0 and <=8;
                    var peer=follow?this:null;
                    phase=packet.phase;speed=packet.speed;
                    fast=(packet.flags&7) is 2 or 3;
                    stopping=(packet.flags&7)==4;
                    float crouch=(packet.flags&16)!=0?1:0;
                    low=frame==Time.frameCount-1?Mathf.MoveTowards(low,crouch,dt*4):crouch;
                    frame=Time.frameCount;
                    float actual=peer?.speed??distance/dt;
                    bool moving=actual>.055f&&peer?.stopping!=true;
                    player.Ground(game,rig,root,set,pose,s.fade48,ref s.gait,actual,distance,rig.stepSize48,g.idle,
                        dt,delta,moving,actual>2.4f||peer?.fast==true,peer?.low??0,peer,false);
                    pose.Apply(rig.person);
                    if(action is 12 or 13 or 27 or Coop29PronePose)s.soles.Clear();
                    else game.PlantFeet(rig,dt,true);
                }
                previous=action;
            }

        }
    }
}
