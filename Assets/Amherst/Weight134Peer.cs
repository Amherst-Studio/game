using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Ordinary on-foot pose zero has no action progress. Leave weapon, gesture and vehicle bytes alone.
        void Weight134Send(ref Coop29Player p){
            if(!Weight134OnFoot||active72||Board18Busy||Move10Limp||Coop16Riding||
                (p.flags&(F16Walking|F16Riding|F16Down|F16Triumph))!=F16Walking)return;
            ref var b=ref Weight134Motion;
            p.speed=b.Speed;
            p.stride=(b.Support<0?0:128)+Mathf.Clamp((int)(b.Phase*128),0,127);
            if(p.pose.pose!=0||p.pose.aim!=90)return;
            int gait=!b.Active?0:b.Recovering?7:b.Reversing?6:b.Turning?5:b.Braking?4:
                m10InRun?3:m10InJog||b.Speed>2||b.Launch>0?2:1;
            p.pose.phase=128|gait|(b.Slipping?8:0)|(Weight134Lower>.46f?16:0)|
                (Mathf.RoundToInt(Weight134Brace*3)<<5);
        }

        sealed class Weight134Peer:Weight134Playback {
            internal readonly Weight134View view=new();
            int frame=-3;
            Vector3 at;
            Weight134Surface surface;
            double shown;

            internal void Read(int stamp,int person,float speed,int stride,in Coop29Pose pose,bool feet){
                int flags=pose.pose==0&&pose.aim==90&&(pose.phase&128)!=0?pose.phase:
                    pose.pose==28&&pose.aim is >=1 and <=64?7:
                    speed<.04f?0:pose.pose is 5 or 6 or 7?8:speed>3.7f?3:speed>1.7f?2:1;
                if(Store(stamp,person,speed,stride,flags,feet))frame=-3;
            }

            internal Weight134View Show(Homecoming game,Coop16Guest g,CastRig rig,float dt){
                if(Empty||g.elapsed52>=0||dt<=0||(g.flags&F16Indoors)!=0||
                    !(g.pose.pose is >=0 and <=8||g.pose.pose==28&&g.pose.aim is >=1 and <=64))return null;
                var now=g.track.Shown;
                var packet=Sample(now);
                var position=rig.body.position;
                bool fresh=frame!=Time.frameCount-1||(position-at).sqrMagnitude>1.5f||now<shown;
                frame=Time.frameCount;
                var delta=position-at;
                at=position;
                float interval=(float)(now-shown);
                shown=now;
                var line=Move10Map(delta);
                float distance=line.magnitude;
                var dir=distance>.0002f?line/distance:Direction(g.yaw);
                ref var b=ref view.body;
                if(fresh){
                    view.Release();
                    view.brace=view.low=view.edge=view.wind=0;
                    float height=Mathf.Clamp(Stature27.Hero*rig.stepSize48/Stature27.HeroImport,1.52f,1.99f);
                    b.Reset(g.yaw,Weight134Map(dir*packet.speed),height*height*(rig.person.female?22.8f:24),height,
                        packet.phase<.5f?-1:1);
                }
                // Use the root's display time. A stalled connection holds the last loaded leg.
                if(fresh||interval>0){
                    float grade=fresh||distance<.003f?0:Mathf.Clamp(delta.y/distance,-.42f,.42f);
                    float elapsed=fresh?dt:Mathf.Min(.1f,interval);
                    int hint=packet.flags&7;
                    if(packet.flags==8)hint=8;
                    if(fresh||(packet.phase<.5f?-1:1)!=b.Support)
                        surface=game.Weight134Material(game.GroundKind(Move10Map(position),false));
                    b.Follow(elapsed,Weight134Map(dir*packet.speed),g.yaw,packet.phase,hint,grade,
                        (packet.flags&136)==136,surface);
                    view.low=Mathf.MoveTowards(view.low,(packet.flags&16)!=0?1:0,elapsed*3.6f);
                    view.brace=Mathf.MoveTowards(view.brace,((packet.flags>>5)&3)/3f,elapsed*8);
                }
                view.clock=g.idle;
                view.free=g.pose.held==0&&g.pose.pose is 0 or 28;
                view.room=view.otherRoom=float.PositiveInfinity;
                if(view.brace>0)game.Weight134PeerWall(view,position);
                return view;
            }
        }

        float Weight134PeerGround(Vector2 p,float height){
            float surface=Move10Base(p,height);
            return Mathf.Abs(surface-height)<.44f?surface:height;
        }

        void Weight134PeerWall(Weight134View v,Vector3 root){
            var p=Move10Map(root);
            var facing=Direction(v.body.Yaw);
            int count=solid8?.Query(p,1.1f,move132Nearby,root.y+.76f)??0;
            float best=1.12f;
            v.normal=-facing;
            v.wall=p+facing*.49f;
            v.rail=0;
            for(int i=0;i<count;i++){
                var shape=move132Nearby[i];
                if(shape.dead||shape.y1<root.y+.76f||shape.y0>root.y+1.32f)continue;
                float d=shape.Distance(p,out var normal);
                if(d<0||d>=best||Vector2.Dot(facing,normal)>-.16f)continue;
                best=d;
                v.normal=normal;
                v.wall=p-normal*d;
                v.room=Mathf.Max(0,d-.485f);
                v.rail=shape.y1-root.y;
            }
        }
    }
}
