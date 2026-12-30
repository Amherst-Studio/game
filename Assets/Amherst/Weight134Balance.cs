using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        float Weight134Cooldown,Weight134HandTime,Weight134Rail,Weight134RailY,Weight134Lost,Weight134Edge;
        bool Weight134Person,Weight134Touch;
        Transform Weight134Panel;
        float Weight134Shield,Weight134ShieldTime;
        Vector2 Weight134Adult;
        int Weight134Side;
        float Weight134LastDoor;
        int Weight134Catches,Weight134Trips,Weight134Braces,Weight134Falls;

        // A contact changes momentum once. Hit132 adds the localized recoil above the waist.
        void Weight134Impact(Vector2 impulse,float height,float trip=0,float landing=0,bool wound=false){
            if(!Move10Active||Move10Limp||m10State!=M10.Ground||Board18Busy||street13Outcome!=0)return;
            if(!wound&&Weight134Cooldown>0)return;
            if(!Weight134OnFoot||Weight134Traveler!=traveler||Weight134World(Weight134Motion.Velocity)!=m10Vel)
                Weight134Begin();
            ref var b=ref Weight134Motion;
            b.Impulse(Weight134Map(impulse),trip,landing);
            Weight134Cooldown=trip>0?.88f:.39f;
            Weight134Catches++;
            if(trip>0)Weight134Trips++;
            if(landing==0&&trip==0){
                var reaction=Hit132Begin(null,null,Hit132World(impulse),impulse.magnitude/76,height);
                if(reaction!=null)reaction.Weight134Wound=wound;
            }
            Weight134Support();
            m10Vel=Weight134World(b.Velocity);
            Weight134Rounding=default;
            Weight134Plant=-1;
        }

        // A hand can reduce the missed capture only if the plane is within reach of a shoulder.
        void Weight134Support(){
            ref var b=ref Weight134Motion;
            var lost=Weight134World(b.Disturbance);
            if(lost.sqrMagnitude<.25f||Weight134HandTime>0||arms29Held!=0||guns27Aiming)return;
            var dir=lost.normalized;
            var f=Direction(bodyAngle);
            var side=new Vector2(-f.y,f.x);
            float best=.65f*b.Height/1.78f;
            float high=0;
            Vector2 normal=default,plane=default;
            for(int i=0;i<m10Count;i++){
                var s=m10Near[i];
                if(s.dead||s.y0>m10Y+1.44f||s.y1<m10Y+.78f||!Move10Near56(s,player,1))continue;
                var shoulder=player+side*(Vector2.Dot(side,s.c-player)<0?-.19f:.19f);
                float gap=s.Distance(shoulder,out var n);
                if(gap<=0||Vector2.Dot(dir,n)>-.37f||Vector2.Dot(f,n)>.50f)continue;
                float top=s.y1-m10Y;
                float down=Mathf.Max(0,b.Height*.79f-top);
                float reach=Mathf.Sqrt(gap*gap+down*down);
                if(reach>=best)continue;
                best=reach;normal=n;plane=shoulder-n*gap;high=top;
            }
            if(normal==default)return;
            Weight134Normal=normal;
            Weight134Plane=player-normal*Vector2.Dot(player-plane,normal);
            Weight134Rail=high;Weight134RailY=m10Y+high;
            Weight134HandTime=.43f;
            Weight134Braces++;
            // Soft elbows absorb the impact. A nearly straight arm gives less assistance.
            b.Brace(Weight134Map(normal),Mathf.Lerp(.83f,.53f,Move10Ease(.39f,.65f,best)));
        }

        void Weight134Balance(float dt,Vector2 way,bool pushing){
            Weight134Person=false;
            Weight134ShieldTime-=dt;
            Weight134Shield=Mathf.MoveTowards(Weight134Shield,Weight134ShieldTime>0?1:0,dt*6);
            Weight134Cooldown=Mathf.Max(0,Weight134Cooldown-dt);
            Weight134HandTime=Mathf.Max(0,Weight134HandTime-dt);
            if(Weight134HandTime<=0&&Weight134Brace<.01f)Weight134Rail=0;
            ref var b=ref Weight134Motion;
            bool lip=Weight134Floor.Edge&&(b.Recovering||!pushing||Vector2.Dot(way,m10InDir)<.55f);
            Weight134Edge=Mathf.MoveTowards(Weight134Edge,lip?1:0,(lip?9:4)*dt);
            if(b.Recovering){
                Weight134Support();
                m10Vel=Weight134World(b.Velocity);
                return;
            }
            if(Weight134Cooldown>0||b.Falling)return;
            if(Weight134Bodies(dt)||Weight134Door(Neighborhood.Player18))return;
            foreach(var open in Neighborhood.peers52)if(Weight134Door(open))return;
        }

        float Weight134NextPass;

        // A person can walk into us while both of our feet are still. Check the shared bins at 30 Hz.
        bool Weight134Bodies(float dt){
            Weight134NextPass-=dt;
            if(Weight134NextPass>0||BoltwoodBelow||rooms19Room!=null||floor!=null)return false;
            Weight134NextPass=1f/30-.0001f;
            if(coop16On){
                for(int i=0;i<coop16Guests.Length;i++){
                    var g=coop16Guests[i];
                    if(g==null||!g.here||!g.heard||i==Coop16Me||Mathf.Abs(g.at.y-m10Y)>.72f||
                        (g.flags&(F16Down|F16Riding|F16Indoors))!=0)continue;
                    bool cycle=Bike29Peer(g);
                    if(!cycle&&(g.flags&F16Walking)==0)continue;
                    var sep=player-Move10Map(g.at);
                    if(!cycle&&sep.sqrMagnitude<1.6f)Weight134Anticipate(-sep,m10Vel-Direction(g.yaw)*g.speed);
                    if(sep.sqrMagnitude>(cycle?.65f*.65f:.45f*.45f)||sep.sqrMagnitude<.0001f)continue;
                    var normal=sep.normalized;
                    float closing=Vector2.Dot(Direction(g.yaw)*g.speed-m10Vel,normal);
                    if(closing<.95f)continue;
                    Weight134Impact(normal*Mathf.Clamp(closing*(cycle?46:32),56,cycle?387:163),cycle?.92f:1.28f);
                    return true;
                }
            }
            return Weight134Meet(m10Vel,false);
        }

        // Raise a forearm only on a closing path. A passerby beside the shoulder keeps walking.
        void Weight134Anticipate(Vector2 offset,Vector2 closing){
            if(arms29Held!=0||Anim125Directed||Weight134Order.Taking||Weight134Brace>.05f)return;
            float speed=closing.magnitude;
            if(speed<1.08f)return;
            var forward=Direction(bodyAngle);
            float along=Vector2.Dot(offset,closing)/speed;
            if(along<=0||along>.45f+speed*.235f||Vector2.Dot(offset,forward)<.22f||
                offset.sqrMagnitude-along*along>.41f*.41f)return;
            if(Weight134ShieldTime>0&&offset.sqrMagnitude>(Weight134Adult-player).sqrMagnitude+.03f)return;
            if(Weight134Shield<.05f)Weight134Side=Vector2.Dot(new Vector2(-forward.y,forward.x),offset)<-.045f?-1:1;
            Weight134Adult=player+offset;
            Weight134ShieldTime=.067f;
        }

        void Weight134Forearm(CastRig rig,Transform root){
            if(Weight134Shield<=0||arms29Held!=0||Weight134Brace>0||Anim125Directed||Weight134Motion.Falling)return;
            var arm=Weight134Side>0?rig.right:rig.left;
            var to=Hit132World(Weight134Adult-player);
            if(to.sqrMagnitude<.01f)return;
            var facing=to.normalized;
            var palm=root.position+Vector3.up*(1.29f*rig.WorldSize)+root.right*(Weight134Side*.134f)+
                facing*Mathf.Clamp(to.magnitude-.19f,.21f,.52f);
            Weight134Press(rig,arm,palm,Vector3.up,facing,Weight134Shield);
        }

        bool Weight134Meet(Vector2 velocity,bool blocked){
            foreach(int index in NearPeople22(player,blocked?.68f:1.27f)){
                var f=folks[index];
                if(!f.alive||f.rag!=null||f.coop29Down>0||f.state==FolkState.Sitting||
                    (f.wear&Child22)!=0||Guns27Dead(f))continue;
                var offset=f.map-player;
                if(!blocked&&offset.sqrMagnitude<1.61f&&Mathf.Abs(data.World(f.map,f.lift).y-m10Y)<.55f)
                    Weight134Anticipate(offset,velocity-f.vel);
                if(offset.sqrMagnitude>(blocked?.55f*.55f:.45f*.45f)||offset.sqrMagnitude<.0001f)continue;
                var dir=offset.normalized;
                float closing=Vector2.Dot(velocity-f.vel,dir);
                if(closing<(blocked?.24f:1.1f)||Mathf.Abs(data.World(f.map,f.lift).y-m10Y)>.65f)continue;
                float kick=Mathf.Clamp(closing*34,blocked?52:62,183);
                if(Coop29OwnCrowd&&Weight134Near(f)&&f.act==Doing.None&&f.hit132==null)
                    Hit132Begin(f,null,Hit132World(dir),kick/76,1.23f);
                Weight134Impact(-dir*kick,1.24f);
                return true;
            }
            return false;
        }

        bool Weight134Door(Neighborhood.Open18 open){
            if(open==null||!open.on||open.shown52==null||open.panels52==null||
                (Move10Map(open.at)-player).sqrMagnitude>16)return false;
            var at=new Vector3(player.x,m10Y+.98f,-player.y);
            int count=Mathf.Min(open.door.Length,Mathf.Min(open.shown52.Length,open.panels52.Length));
            for(int i=0;i<count;i++){
                if(open.door[i]<.08f||!open.shown52[i])continue;
                var panel=open.shown52[i];
                var box=open.panels52[i].box;
                if(box.size.z<.38f||box.size.y<.30f)continue;
                var edge=panel.TransformPoint(box.ClosestPoint(panel.InverseTransformPoint(at)));
                if(Mathf.Abs(edge.y-at.y)>.24f)continue;
                var away=player-Move10Map(edge);
                if(away.sqrMagnitude>.23f*.23f){
                    if(panel==Weight134Panel&&away.sqrMagnitude>.38f*.38f)Weight134Panel=null;
                    continue;
                }
                if(away.sqrMagnitude<.001f)away=player-Move10Map(open.at);
                away.Normalize();
                float into=-Vector2.Dot(away,m10Vel);
                if(into<-.1f||panel==Weight134Panel&&Mathf.Abs(open.door[i]-Weight134LastDoor)<.15f&&into<.7f)continue;
                Weight134Panel=panel;
                Weight134LastDoor=open.door[i];
                Weight134Impact(away*(74+Mathf.Clamp(into,0,3)*39),1.04f);
                return true;
            }
            return false;
        }

        void Weight134ObstacleHit(Vector2 move,Vector2 actual,float dt,bool hit,float rise){
            if(dt<=0||!Weight134OnFoot||Weight134Cooldown>0||Weight134Motion.Recovering||Weight134Motion.Falling||Weight134Order.Vault)return;
            if(Weight134Person){
                // The same blocker also covers parked cars. Slow contact there needs no counter-push.
                if(!Weight134Meet(move/dt,true)&&move.sqrMagnitude>dt*dt*3.24f)
                    Weight134Impact(-move.normalized*Mathf.Clamp(move.magnitude/dt*26,55,180),1.24f);
            }else if(hit&&(move-actual).sqrMagnitude>dt*dt*2.25f&&Weight134Brace<.2f){
                var loss=(move-actual)/dt;
                Weight134Impact(-loss.normalized*Mathf.Clamp(loss.magnitude*29,65,235),1.29f);
            }else if(rise>.088f&&Weight134Floor.Tread==0&&m10Vel.sqrMagnitude>3.7f*3.7f){
                // A low toe late in swing cannot step over the lip. Put it down and recover on the other side.
                float toe=Weight134Motion.Support>0?Weight134Left.Arc:Weight134Right.Arc;
                float risk=Move10Ease(.085f,.185f,rise)*(1-.6f*toe);
                if(risk>.26f)Weight134Impact(-m10Vel.normalized*(52+106*risk),.64f,risk);
            }
        }

        void Weight134Landing(float fall){
            // Catch the residual after knee compression. A moving landing keeps its approach direction.
            float load=Move10Ease(1.15f,5.5f,fall);
            var dir=m10Vel.sqrMagnitude>.04f?m10Vel.normalized:Direction(bodyAngle);
            // A vertical drop mainly compresses the legs. Only a small part tips the torso forward.
            float forward=Mathf.Clamp01(m10Vel.magnitude/2.5f);
            Weight134Impact(dir*Mathf.Lerp(28+54*load,46+169*load,forward),.64f,0,.37f+.63f*load);
        }

        void Weight134Fall(){
            if(!Weight134Motion.Falling){Weight134Lost=0;return;}
            // Give the protective reach time to open before surrendering the joints to physics.
            Weight134Lost=Weight134Motion.FallSeconds;
            if(!Weight134Motion.FallReady)return;
            var momentum=Hit132World(m10Vel);
            if(Move10Knock(momentum+Vector3.down*.58f,default,default,"balance")){
                Weight134Falls++;
                return;
            }
            // If the rig is unavailable the shell stays safe and recovers on its feet.
            Weight134Lost=0;
            m10Vel=Vector2.ClampMagnitude(m10Vel,1);
            Weight134Begin();
            Weight134Motion.Impulse(default,1);
        }

        void Weight134Protect(CastRig rig,Transform root){
            float w=Move10Ease(0,.11f,Weight134Lost);
            if(w<=0)return;
            var reach=Hit132World(m10Vel.normalized);
            if(reach==default)reach=root.forward;
            var axis=Vector3.Cross(Vector3.up,reach);
            rig.spine.rotation=Quaternion.AngleAxis(18*w,axis)*rig.spine.rotation;
            Weight134CatchArm(rig.left,root,reach,w);
            Weight134CatchArm(rig.right,root,reach,w);
        }

        static void Weight134CatchArm(BodySide arm,Transform root,Vector3 reach,float w){
            var side=root.right*arm.sign;
            var goal=arm.upper.position+reach*.52f+side*.12f-Vector3.up*.21f;
            var wrist=arm.wrist;
            var finger=arm.digits?[2,0];
            var palm=finger?Quaternion.FromToRotation(finger.position-wrist.position,reach)*wrist.rotation:wrist.rotation;
            var turn=Quaternion.Slerp(wrist.rotation,palm,w);
            Reach(arm.upper,arm.lower,wrist,Vector3.Lerp(wrist.position,goal,w),side*.62f-Vector3.up);
            wrist.rotation=turn;
        }
    }
}
