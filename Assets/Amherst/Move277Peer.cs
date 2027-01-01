using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Fallen489=-1,Front489=-2,Back489=-3;
        const float RiseLength489=Rag10Rise1+Rag10Rise2+Rag10Rise3;
        const int Hands489=144,Free489=145,Palm536=146;

        void Move277Send(ref Coop29Player p){
            if(active72||Board18Busy||Coop16Riding||
                (p.flags&(F16Walking|F16Riding|F16Triumph))!=F16Walking)return;
            if((p.flags&F16Down)!=0){
                // The two physics worlds need not settle on the same side.
                if(m10Doll?.doll!=null&&!m10Doll.rising){
                    var hips=m10Doll.doll.now[0];
                    p.x=hips.x;p.z=hips.z;
                }
                if(m10Doll!=null&&m10Doll.rising){
                    p.pose.pose=0;p.pose.held=0;p.pose.aim=m10Doll.faceUp?2:1;
                    p.pose.phase=Coop29Phase(m10Doll.rise/RiseLength489);
                    p.yaw=Coop16Wrap(m10Doll.yaw*Mathf.Deg2Rad);
                    p.x=m10RiseAt.x;p.z=-m10RiseAt.y;
                }
                return;
            }
            if(!Move10Active||rooms19Room!=null)return;
            if(m10State==M10.Air&&p.pose.pose==9){
                p.speed=m10Vel.magnitude;
                p.stride=Mathf.Clamp((int)(Mathf.Repeat(folk9Gait.phase,1)*256),0,255);
                // A drop can begin above the last ground packet. A leap can lose speed in midair.
                bool drawn=walker.gameObject.activeSelf&&m10Posed==M10.Air;
                bool launched=drawn?m10Leapt:m10Vy+M10Gravity*m10Time>1;
                bool running=drawn?leap308:m10Vel.sqrMagnitude>4;
                p.pose.aim=!launched?0:!running?1:move277TakeLeft?3:2;
                return;
            }
            if(p.pose.pose is 10 or 11&&m10State is M10.Vault or M10.Mantle){
                var forward=Hit132World(m10Dir);
                var side=Vector3.Cross(Vector3.up,forward);
                bool vault=m10State==M10.Vault;
                bool hands=arms29Held==0&&!(vault&&m10NoHands);
                var offset=m10Edge-new Vector3(p.x,p.y,p.z);
                // Keep the lip fixed even when the palm lands farther along the rail.
                p.pitch=Vector3.Dot(offset,forward);
                p.roll=m10Edge.y-p.y;p.steer=m10TopY-m10FromY;
                p.pace=Mathf.Clamp(128+Mathf.RoundToInt((m10ToY-m10FromY)*50),0,255);
                p.run=Mathf.Clamp(Mathf.RoundToInt(m10Depth*100),1,255);
                p.stride=Mathf.Clamp(128+Mathf.RoundToInt(Vector3.Dot(offset,side)*100),0,255);
                p.pose.aim=!hands?Free489:vault&&m10HasPalm?Palm536:Hands489;
                if(p.ExplicitPalm511){
                    var grip=m10Palm-m10Edge;
                    p.palm511=new Vector2(Vector3.Dot(grip,side),Vector3.Dot(grip,forward));
                }
                return;
            }
            if(m10State is not (M10.Ground or M10.Land or M10.Roll))return;
            p.speed=m10Speed;
            p.stride=Mathf.Clamp((int)(Mathf.Repeat(folk9Gait.phase,1)*256),0,255);
            p.pose.crouch511=p.pose.CanCrouch536&&Move277Lower>0;
            if(!walker.gameObject.activeSelf){
                // First-person views can skip the local animation graph.
                p.stride=(int)(Mathf.Repeat(stride/(Mathf.PI*2),1)*256);
                return;
            }
            if(p.pose.pose!=0||p.pose.aim!=90)return;
            // Send the chosen turn or stop before speed and facing reveal it.
            // A running landing can go straight to Ground. The peer reads the fall only on touchdown.
            p.pose.phase=128|player308.Motion489|(m10LastLandFall>1.15f?64:0);
            p.roll=100*Mathf.Clamp01(player308.Progress489);
            p.run=Mathf.Clamp(Mathf.RoundToInt(folk9Gait.speed*25),0,255);
            p.pace=Coop29Phase(player308.first489);
            p.pitch=100*Mathf.Min(1,player308.age489);
            p.steer=100*player308.entry489;
        }

        void DrawFall489(Coop16Guest g,in Move277Packet sample){
            var fall=g.coop29Fall;
            if(!fall.rising){
                // Rag10Late must not put the uncorrected local doll back over this pose.
                fall.remote489=true;
                P1DrawDoll(fall);
                // Mirror horizontal travel while they fall. Keep local limb rotations and floor clearance.
                var d=fall.doll;
                var hips=d.hips.position;
                var shift=(sample.action is Front489 or Back489?sample.spot:g.at)-hips;
                shift.y=Rag10Ground(hips+shift)-Rag10Ground(hips);
                d.root.position+=shift;
                if(sample.action is not (Front489 or Back489))return;
                g.rig.steps48.gait.Reset48(0,0);
                Rag10Rise(fall,sample.action==Back489,sample.yaw*Mathf.Rad2Deg,sample.spot);
            }
            if(!fall.used)return;
            float dt=Mathf.Max(0,sample.progress*RiseLength489-fall.rise);
            Rag10Rising(fall,dt);
            // Hands and knees carry the first two keys. Both soles support the stand from crouch.
            if(fall.rise>=Rag10Rise1+Rag10Rise2)Support308(g.rig,dt,true,3);
        }

        sealed class Move277Peer:Move277Playback {
            Player308 player;
            byte shownReset536;
            int previous=-1,lastStride321;
            float peak,airTime;
            internal float phase,progress489,blend489;
            internal int motion489;
            internal bool other489;
            Ledge489 ledge;
            Vector3 direction489;

            internal bool Down489(Coop16Guest g,in Move277Packet sample)=>Empty?(g.flags&F16Down)!=0:sample.action<0;

            internal void Read(in Coop29Player p,Coop16Guest g,Vector3 at){
                var pose=p.pose;
                bool feet=(p.flags&(F16Walking|F16Riding|F16Triumph|F16Other|F16Indoors))==F16Walking;
                // Aim 90 is a stagger. Only the numbered actions share pose 28.
                bool special511=pose.pose==28&&pose.aim is >=1 and <=64;
                int stride=p.stride,action=special511?0:pose.pose;
                float progress=pose.phase/255f;
                float age=-1,entry=0,blend=-1,first=0;
                int flags=special511?7:
                    p.speed<.04f?0:pose.pose is 5 or 6 or 7?8:p.speed>3.7f?3:p.speed>1.7f?2:1;
                if((p.flags&F16Down)!=0){
                    action=pose.pose==0&&pose.aim==1?Front489:pose.pose==0&&pose.aim==2?Back489:Fallen489;
                    if(action!=Fallen489)age=progress*RiseLength489;
                }else if(feet&&pose.pose is 10 or 11){
                    // Latch the lip once. Packet rounding must not walk the hands along the rail.
                    if(Empty||g.pose.pose!=pose.pose||pose.phase<g.pose.phase||g.rigPerson!=p.person||
                        (at-ledge.edge).sqrMagnitude>36){
                        var forward=Hit132World(Direction(p.yaw));
                        var side=Vector3.Cross(Vector3.up,forward);
                        var edge=at+forward*Mathf.Clamp(p.pitch,-5,2)+Vector3.up*Mathf.Clamp(p.roll,-1,3.3f);
                        edge+=side*((p.stride-128)*.01f);
                        float height=Mathf.Clamp(p.steer,0,3.3f);
                        ledge=new Ledge489{edge=edge,forward=forward,height=height,
                            hands=pose.aim!=Free489,depth=p.run*.01f,landing=edge.y-height+(p.pace-128)*.02f,
                            palm=p.ExplicitPalm511?edge+side*p.palm511.x+forward*p.palm511.y:null};
                    }
                    stride=lastStride321;
                    age=progress*EdgeLength489(pose.pose==11,ledge.height,ledge.depth,ledge.height<=Vault144Height);
                    g.pitch=g.roll=g.steer=0;
                }else{
                    lastStride321=stride;
                    if(pose.pose==9){flags=pose.aim;age=progress*.85f;}
                    else if(feet&&pose.pose==0&&pose.aim==90&&(pose.phase&128)!=0){
                        flags=pose.phase&~16;progress=Mathf.Clamp01(p.roll*.01f);
                        blend=p.run*.04f;first=p.pace/255f;
                        age=Mathf.Clamp01(p.pitch*.01f);entry=Mathf.Clamp01(p.steer*.01f);
                        g.pitch=g.roll=g.steer=0;
                    }
                }
                if(pose.crouch511)flags|=16;
                if(Store(p.stamp,p.person,p.speed,stride,flags,feet,action,progress,ledge,p.yaw,at,age,entry,blend,first,pose.reset536)){
                    previous=-1;player=default;direction489=default;
                }
            }

            internal void Pose308(Homecoming game,Coop16Guest g,CastRig rig,float dt){
                var s=rig.steps48;
                if(dt<=0||s.frame48==Time.frameCount)return;
                var root=rig.body;
                var packet=Sample(g.track.Shown);
                if(packet.takeoffY489.HasValue){
                    var at=root.position;at.y=packet.takeoffY489.Value;root.position=at;
                }
                var delta=root.position-s.at48;
                bool drop=packet.action==9&&Mathf.Abs(delta.y)<3&&delta.x*delta.x+delta.z*delta.z<1;
                if(shownReset536!=packet.reset536||s.frame48!=Time.frameCount-1||delta.sqrMagnitude>1&&!drop){
                    player=default;previous=-1;delta=direction489=default;
                    // Keep the two marks from the crouch through the last recovery blend.
                    if(s.move221Rise?.Started489!=true){
                        s.move221Rise?.Move221Cut();
                        s.Clear48();
                    }
                    s.gait.Reset48(0,packet.phase);
                }
                shownReset536=packet.reset536;
                s.at48=root.position;s.frame48=Time.frameCount;s.facing48=root.rotation;
                var set=game.folk9Library.players[rig.person.female?1:0];
                var pose=game.folk9Blend;
                int action=Empty?g.pose.pose:packet.action;
                float t=Empty?g.pose.phase/255f:packet.progress;
                if(action is 9 or 10 or 11 or 28){
                    if(action==9){
                        airTime=previous==9&&t>=1?Mathf.Max(.85f,airTime+dt):.85f*t;
                        peak=previous==9?Mathf.Max(peak,g.at.y):g.at.y;
                    }
                    M10 state=action switch{9=>M10.Air,10=>M10.Vault,11=>M10.Mantle,_=>M10.Stagger};
                    var lip=packet.ledge;
                    var clip=Air308(set,pose,s.fade48,ref player,state,t,action==9?airTime:t,
                        packet.flags!=0,packet.flags is 2 or 3,packet.flags==3,dt,lip.height);
                    pose.Apply(rig.person);
                    s.gait.contact=0;
                    if(action is 10 or 11&&lip.forward!=default&&(lip.edge-g.at).sqrMagnitude<36)
                        game.Edge308(rig,clip,t,lip.edge,lip.forward,action==11,lip.edge.y-lip.height,
                            lip.hands,false,lip.depth,lip.landing,dt,true,player.Support(pose),lip.palm);
                    else if(action==9)game.ReleaseAir536(rig,dt,true);
                    else s.soles.Clear();
                }else{
                    bool follow=!Empty&&g.elapsed52<0&&action is >=0 and <=8;
                    int flags=packet.flags;
                    motion489=follow&&(flags&128)!=0?flags&15:-1;
                    blend489=motion489>=0?packet.blend489:-1;
                    other489=(flags&32)!=0;progress489=t;phase=packet.phase;
                    if(previous==9)player.Land(set,motion489>=0?(flags&64)!=0?2:0:peak-g.at.y);
                    float distance=new Vector2(delta.x,delta.z).magnitude;
                    float actual=follow?packet.speed:distance/dt;
                    if(player.air!=null){player.grade=0;distance=actual*dt;delta=direction489=default;}
                    // A held network sample has no displacement, even in the middle of a stair or strafe.
                    if(distance>.0001f&&delta!=default)direction489=new Vector3(delta.x,0,delta.z);
                    else if(actual>.05f){delta.x=direction489.x;delta.z=direction489.z;}
                    else direction489=default;
                    bool moving=motion489>=0?motion489 is not (0 or 4 or 5):actual>.055f;
                    player.Ground(game,rig,root,set,pose,s.fade48,ref s.gait,actual,distance,rig.stepSize48,g.idle,
                        dt,delta,moving,actual>2.4f,follow&&(flags&16)!=0?1:0,follow?this:null,false);
                    pose.Apply(rig.person);
                    s.move221Rise?.Move221Stand(dt);
                    if(action is 12 or 13 or 27 or Coop29PronePose)s.soles.Clear();
                    else game.PlantFeet(rig,dt,true);
                }
#if AMHERST_TESTS
                game.SamplePeer489(g,pose,s.fade48.Key,action,packet.ledge.height);
#endif
                previous=action;
            }
        }
    }
}
