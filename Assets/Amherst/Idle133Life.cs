using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        enum Idle133Gesture {
            None, Collar, Knuckles, Hair, Sleeve, Shoulder, Belt, Neck, Cuff,
            Watch, Wipe, Chill, Fan, Wait, Check
        }
        Idle133Gesture idle133Gesture;
        float idle133Still,idle133Phase,idle133Next,idle133Scan,idle133Look;
        int idle133Beat,idle133Who=-1;
        Vector3 idle133Interest,idle133Goal;
        Idle133Action idle133Reach;
        float idle133ReachTime,idle133Length;
        bool idle133Fading,idle133Card;
        float idle133Progress=>1-idle133ReachTime/idle133Length;
        bool idle133Camera=>up14&&(Actions.Held(Cmd.Aim)||Actions.Held(Cmd.PadAim));

        static bool Idle133Input(){
            if(Actions.Blocked||Actions.Vector(Cmd.Move).sqrMagnitude>.001f||
                Actions.Vector(Cmd.Look).sqrMagnitude>.001f||Actions.Vector(Cmd.Motion)!=Vector2.zero||
                Actions.Vector(Cmd.Scroll)!=Vector2.zero)return true;
            foreach(var button in Actions.Buttons)
                if(button.IsPressed()||button.WasPressedThisFrame()||button.WasReleasedThisFrame())return true;
            return false;
        }

        internal void Idle133Shout(Vector3 at){
            if(!walking||!walker||!ready)return;
            float d=(at-walker.position).sqrMagnitude;
            if(d<2||d>324)return;
            idle133Interest=at;idle133Look=1.24f;idle133Scan=3;
        }

        void Idle133Traffic(){
            idle133Scan=.42f;
            if(rooms19Room!=null||traffic==null)return;
            float best=100;
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if(c.deck!=floor||c.speed<4)continue;
                var delta=c.lane-player;
                float d=delta.sqrMagnitude;
                if(d>=best||Vector2.Dot(delta,c.forward)>1)continue;
                best=d;
                var p=c.lane+c.forward*1.4f;
                idle133Interest=new Vector3(p.x,walker.position.y+1.3f,-p.y);
                idle133Look=.97f;idle133Scan=3.6f;
            }
        }

        void Idle133Attention(CastRig rig,float dt,ref Vector2 target){
            if(dt<=0)return;
            idle133ReachTime=Mathf.Max(0,idle133ReachTime-dt);
            var rooms=Rooms19Host.Live;
            bool fading=rooms&&rooms.Fading;
            if(fading&&!idle133Fading&&rooms.Idle133Door(out var door))
                Idle133Start(Idle133Action.Door,door,.32f);
            idle133Fading=fading;
            bool card=rooms&&rooms.Card.Length>0;
            if(card&&!idle133Card&&rooms.Idle133Use(out var mark,out bool speak))
                Idle133Start(speak?Idle133Action.Talk:Idle133Action.Pickup,mark,speak?1.9f:.95f);
            idle133Card=card;
            bool reset=idle133Who!=traveler||!walking||Move10Busy||Move10Limp||aboard14||Board18Busy||
                Coop16Riding||Bike29Riding||TriumphRiding||Lake27Mounted||up14||street13Outcome!=0;
            idle133Who=traveler;
            if(reset||guns27Aiming||street13Swing>=0||arms29Kick>0||guns27Reload>0||
                idle133ReachTime>0&&(rig.body.position-idle133Goal).sqrMagnitude>9)idle133ReachTime=0;
            bool busy=reset||pace>.01f||step20!=Step20.Rest||inspecting||Anim125Directed||anim125Talking||
                street13Outcome!=0||guns27Reload>0||arms29Kick>0||m10InDir.sqrMagnitude>.001f||Switch30Weight>0||
                onFootView||hold14>0||Shelter28Hands||heat21Gave||!GameOwnsInput||idle133ReachTime>0||
                hit132Mine!=null||Idle133Input();
            if(busy){
                idle133Still=idle133Phase=idle133Look=0;idle133Gesture=Idle133Gesture.None;
                idle133Next=5.5f+traveler*.48f;
                if(idle133ReachTime>0)Idle133Look(rig,idle133Goal,ref target);
                else if(arms29Held!=0&&draw77<.65f&&!guns27Aiming)Idle133Look(rig,Idle133Pocket(rig),ref target);
                else if(anim125Talking&&TalkBody22(current22.a,out var at,out _))
                    Idle133Look(rig,new Vector3(at.x,rig.head.position.y,-at.y),ref target);
                else if(up14&&Showing14!=Screen14.Call)target=new Vector2(6,idle133Camera?3:11);
                return;
            }
            idle133Still+=dt;
            idle133Look-=dt;idle133Scan-=dt;
            if(idle133Scan<=0&&idle133Look<=0)Idle133Traffic();
            if(idle133Look>0)Idle133Look(rig,idle133Interest,ref target);
            if(idle133Gesture==Idle133Gesture.None&&idle133Still>=Mathf.Max(4,idle133Next)){
                int beat=idle133Beat++%5;
                bool outdoors=rooms19Room==null;
                idle133Gesture=arms29Held>=Arms29.FirstGun?Idle133Gesture.Check:
                    arms29Held!=0?Idle133Gesture.None:
                    idle133Still>=60&&(idle133Next<=60||beat==0)?Idle133Gesture.Wait:
                    outdoors&&beat%2==0&&Valley.Rain>.22f?Idle133Gesture.Wipe:
                    outdoors&&beat==2&&(season22?.cold??Valley.Night)>.5f?Idle133Gesture.Chill:
                    outdoors&&beat==2&&Valley.Weather==0&&Valley.Hour>=11&&Valley.Hour<16?Idle133Gesture.Fan:
                    beat==4?Idle133Gesture.Watch:
                    (Idle133Gesture)(1+2*(traveler%4)+(beat&1));
                idle133Phase=0;
                idle133Next=idle133Still+9.8f+traveler*.55f+beat*.51f;
                if(idle133Still<60)idle133Next=Mathf.Min(60,idle133Next);
            }
            if(idle133Gesture==Idle133Gesture.None)return;
            idle133Phase+=dt/(idle133Gesture==Idle133Gesture.Wait?3.3f:2.45f);
            if(idle133Phase>=1){idle133Gesture=Idle133Gesture.None;return;}
            float look=Idle133Envelope(idle133Phase+.08f);
            var direction=idle133Gesture switch{
                Idle133Gesture.Watch or Idle133Gesture.Cuff=>new Vector2(-15,31),
                Idle133Gesture.Check or Idle133Gesture.Belt=>new Vector2(9,32),
                Idle133Gesture.Wipe=>new Vector2(-4,-13),
                Idle133Gesture.Wait=>new Vector2(34*Mathf.Sin(idle133Phase*7),6),
                _=>new Vector2(traveler%2==0?-11:11,9)
            };
            target=Vector2.Lerp(target,direction,look);
        }

        static float Idle133Envelope(float t)=>Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)*3.1f);
        static void Idle133Look(CastRig rig,Vector3 point,ref Vector2 target){
            var dir=rig.body.InverseTransformDirection(point-rig.head.position);
            float yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
            if(Mathf.Abs(yaw)>115)return;
            target=new Vector2(Mathf.Clamp(yaw,-48,48),Mathf.Clamp(-Mathf.Atan2(dir.y,
                Mathf.Sqrt(dir.x*dir.x+dir.z*dir.z))*Mathf.Rad2Deg,-20,34));
        }

        static void Idle133Hand(CastRig rig,BodySide arm,Vector3 goal,float weight){
            if(weight<=0)return;
            var before=new Life21ArmPose();before.Capture(arm);
            var bend=rig.body.right*(arm.sign*.75f)-Vector3.up-rig.body.forward*.36f;
            var palm=Arms29Palm(arm);
            var offset=palm-arm.wrist.position;
            Reach(arm.upper,arm.lower,arm.wrist,goal-offset,bend);
            Reach(arm.upper,arm.lower,arm.wrist,goal-(Arms29Palm(arm)-arm.wrist.position),bend);
            before.Blend(arm,weight);
        }

        void Idle133Act(CastRig rig,Idle133Gesture gesture,float t){
            float w=Idle133Envelope(t),size=rig.WorldSize;
            float side=gesture==Idle133Gesture.Wait?Mathf.Sin(t*10):((int)gesture&1)==0?-1:1;
            Idle133Track(rig).lean=.032f*side*w;
            if(w<=0)return;
            var r=rig.body.right;var f=rig.body.forward;var u=Vector3.up;
            float beat=Mathf.Sin(15*t);
            var chest=(rig.left.upper.position+rig.right.upper.position)*.5f;
            var head=rig.head.position;
            var hip=rig.pelvis.position;
            float shrug=gesture==Idle133Gesture.Chill?Mathf.Sin(65*t)*2:0;
            rig.spine.rotation=Quaternion.AngleAxis(w*(shrug+2.8f*beat),f)*rig.spine.rotation;
            var a=rig.right;var b=rig.left;
            switch(gesture){
                case Idle133Gesture.Wipe:
                    Idle133Hand(rig,a,head+(f*.175f+u*.09f+r*Mathf.Lerp(-.12f,.17f,Mathf.InverseLerp(.3f,.68f,t)))*size,w);break;
                case Idle133Gesture.Chill:
                    Idle133Hand(rig,a,chest+(f*.16f-r*.13f-u*.12f)*size,w);
                    Idle133Hand(rig,b,chest+(f*.2f+r*.12f-u*.21f)*size,w);break;
                case Idle133Gesture.Fan:
                    Idle133Hand(rig,a,head+(r*.18f+f*(.28f+.071f*Mathf.Sin(t*28))-u*.12f)*size,w);break;
                case Idle133Gesture.Watch:case Idle133Gesture.Cuff:
                    Idle133Hand(rig,b,chest+(f*.32f-r*.018f-u*.17f)*size,w);
                    b.wrist.rotation=Quaternion.AngleAxis(48*w,f)*b.wrist.rotation;
                    if(gesture==Idle133Gesture.Cuff)Idle133Hand(rig,a,b.wrist.position+(u*.04f+f*.02f*beat)*size,w);break;
                case Idle133Gesture.Knuckles:
                    var center=chest+(f*.31f-u*(.23f+.025f*beat))*size;
                    Idle133Hand(rig,a,center+r*.04f,w);Idle133Hand(rig,b,center-r*.04f,w);break;
                case Idle133Gesture.Hair:
                    Idle133Hand(rig,b,head+(u*.16f-r*.09f+f*.085f*beat)*size,w);break;
                case Idle133Gesture.Sleeve:
                    Idle133Hand(rig,a,b.upper.position+(f*.11f-u*(.17f+.055f*beat))*size,w);break;
                case Idle133Gesture.Shoulder:
                    Idle133Hand(rig,b,a.upper.position+(f*.086f+u*.02f*beat)*size,w);break;
                case Idle133Gesture.Neck:
                    Idle133Hand(rig,a,head+(r*.1f-u*.1f-f*.06f)*size,w);break;
                case Idle133Gesture.Belt:case Idle133Gesture.Wait:
                    Idle133Hand(rig,a,hip+(r*.19f+u*.073f+f*.143f)*size,w);
                    if(gesture==Idle133Gesture.Wait){
                        Idle133Hand(rig,b,hip+(-r*.21f+u*.07f+f*.1f)*size,w);
                        rig.spine.rotation=Quaternion.AngleAxis(5*w*beat,r)*rig.spine.rotation;
                    }
                    break;
                case Idle133Gesture.Collar:
                    Idle133Hand(rig,a,chest+(r*.068f+f*(.135f+beat*.025f)+u*.045f)*size,w);break;
            }
        }

        static void Idle133Speak(CastRig rig,float time){
            float beat=.5f+.5f*Mathf.Sin(time*4.1f);
            Life21Upper before=default;before.Capture(rig);
            Life21Gesture(rig,rig.right,Life21Pose.Palms,rig.stature,beat);
            before.Blend(rig,.35f+.33f*beat);
        }
        void Idle133Start(Idle133Action action,Vector3 point,float seconds){
            idle133Goal=point;idle133Reach=action;idle133ReachTime=idle133Length=seconds;
        }
        void Idle133Payment(int dollars,string why){
            if(dollars>=0||!walking||!ready||!walker||aboard14||street13Outcome!=0||up14)return;
            if(rooms19Room==null&&!Shops15Host.Pad16MenuUp)return;
            var goal=walker.position+walker.forward*.52f+Vector3.up*1.13f;
            if(Rooms19Host.Live)Rooms19Host.Live.Idle133Counter(ref goal);
            Idle133Start(Idle133Action.Pay,goal,1.15f);
        }

        static Vector3 Idle133Pocket(CastRig rig)=>rig.right.thigh.position+
            (rig.body.right*.096f+rig.body.forward*.115f+Vector3.up*.072f)*rig.WorldSize;

        void Idle133Reach(CastRig rig,Idle133Action action,Vector3 point,float t){
            Idle133Track(rig).Door149Contact=t>=(action==Idle133Action.Door?.73f:.32f);
            float w=Idle133Envelope(t);
            if(action==Idle133Action.Door)w=Mathf.SmoothStep(0,1,t*2.4f);
            var pocket=Idle133Pocket(rig);
            float outwards=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.61f,t));
            if(action==Idle133Action.Pay)point=Vector3.Lerp(pocket,point,outwards);
            if(action==Idle133Action.Pickup)point=Vector3.Lerp(point,pocket,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.41f,.74f,t)));
            if(action==Idle133Action.Pocket)point=pocket;
            float lean=Mathf.Clamp((point-rig.right.upper.position).magnitude-ArmLength79(rig.right),0,.31f);
            rig.spine.rotation=Quaternion.AngleAxis((6+lean*56)*w,rig.body.right)*rig.spine.rotation;
            Idle133Hand(rig,rig.right,point,w);
        }
    }

    sealed partial class Rooms19Host
    {
        internal bool Idle133Use(out Vector3 at,out bool speak){
            at=default;speak=false;
            if(inside==null||offer!=Offer.Act||(uint)offerAction>=inside.room.actions.Length)return false;
            var item=inside.room.actions[offerAction];
            if(item.verb is not ("talk" or "take"))return false;
            speak=item.verb=="talk";
            at=inside.World(item.x,item.y,speak?1.57f:1.01f);
            return true;
        }
        internal bool Idle133Door(out Vector3 point){
            point=default;
            if(inside!=null){
                if(inside.room.lift)return false;
                point=inside.World(Mathf.Clamp(inside.room.doorWidth*.5f-.1f,.18f,.48f),0,1.01f);return true;
            }
            if(entering<0||book.rooms[entering].lift)return false;
            var at=doors[entering][entryUsed];
            var side=Quaternion.Euler(0,doorHeadings[entering][entryUsed],0)*Vector3.right;
            point=new Vector3(at.x,Valley.PlayerPos.y+1.01f,-at.y)+side*Mathf.Clamp(book.rooms[entering].doorWidth*.5f-.1f,.18f,.48f);
            return true;
        }
        internal void Idle133Counter(ref Vector3 goal){
            if(inside==null)return;
            var origin=goal;
            float best=4;
            foreach(var guest in inside.guests){
                if(!guest.spot.staff)continue;
                var at=inside.World(guest.spot.x,guest.spot.y,1.13f);
                float distance=(at-origin).sqrMagnitude;
                if(distance>=best)continue;
                best=distance;
                goal=origin+Vector3.ClampMagnitude(at-origin,.14f);
            }
        }
    }
}
