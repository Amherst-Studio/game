using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Exit125Plant=.43f,Exit125Both=.69f,Exit125Release=.84f;
        static float Exit125Ease(float start,float end,float t)=>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));

        void Exit125Late(){
            if(coop16Client&&guestDoor38!=0&&!Board18Busy)
                Panel38(guestType38,guestAt38,guestDoor38<0,Mathf.Abs(guestDoor38));
            if(!Life21On)return;
            if(Life21Mirroring){Exit125Mirror();return;}
#if AMHERST_TESTS
            if(life21Audit!=null){
                Exit125Finish(ref exit125Front,in life21Pair[0]);
                Exit125Finish(ref exit125Rear,in life21Pair[1]);
            }
#endif
            if(life21Stage==Life21Stage.Idle)return;
            Life21DoorLate32();
            foreach(var d in life21Pair){
                if(d.car==null||d.car.uid!=d.uid||!Life21Has(d.actor,out var f))continue;
                ref var a=ref life21Cast[d.actor];
                if(a.slide==0||f.life21!=1||f.flee>0||f.bump>0||f.coop29Down>0||!Life21Rig(f,out var rig))continue;
                Exit125Pose(f,rig,d.car,d.side,a.door,a.slid,a.slide);
            }
        }

        // The host sends the crossing in map position and the rise in lift.
        // Invert its smoothstep so a stalled snapshot also holds the pose.
        static float Exit125Phase(float x)=>.5f-Mathf.Sin(Mathf.Asin(1-2*Mathf.Clamp01(x))/3);
        void Exit125Mirror(){
            if(folkPoolUser==null||folks==null)return;
            foreach(int slot in folkPoolUser){
                if((uint)slot>=folks.Length)continue;
                var f=folks[slot];
                if(f.life21Pose!=Life21Pose.Crouch||f.coop29Down>0||!Life21Rig(f,out var rig))continue;
                foreach(var car in traffic){
                    if(!DriverOut23(car)||f.rig!=Drivers23Rig(car.uid,Seat23.Driver))continue;
                    var delta=f.map-car.lane;
                    float across=Vector2.Dot(delta,Life21Right(car.forward));
                    float reach=BodyWidth(car)*.5f+.42f;
                    if(Mathf.Abs(across)<.20f||Mathf.Abs(across)>reach+.32f||
                       Mathf.Abs(Vector2.Dot(delta,car.forward))>.32f)continue;
                    bool panel=guestDoor38!=0&&guestUid38==car.uid;
                    float side=Mathf.Sign(across);
                    if(panel&&side*guestDoor38<0)continue;
                    var door=car.lane+Life21Right(car.forward)*(side*reach);
                    float rise=1-(f.lift-Exit125Lift(door))/Life21SeatLift;
                    float cross=Mathf.InverseLerp(.36f,reach,Mathf.Abs(across));
                    float t=rise>.012f?Mathf.Lerp(life21Clear36,life21Stand36,Exit125Phase(rise)):
                        Mathf.Lerp(life21Open36,life21Clear36,Exit125Phase(cross));
                    if(cross<.015f&&rise<.012f)
                        t=panel?Mathf.Min(t,Mathf.Abs(Angle(Heading(car.forward),f.heading))/(5*1.15f)):0;
                    if(rise>.988f)t=panel?Mathf.Lerp(1,life21Stand36,Mathf.Abs(guestDoor38)):1;
                    Exit125Pose(f,rig,car,side,door,t,0);
                    break;
                }
            }
        }

        float Exit125Lift(Vector2 p)=>folkWalks.Kind(p)==FolkWalks.None?0:folkWalks.Lift(p);
        float Exit125Street(Vector3 point){
            var p=Move10Map(point);
            return data.Height(p)+Exit125Lift(p)+.004f;
        }

        // Keep the car's fitted cushion and the two street marks in separate frames.
        struct Exit125Door {
            internal Vector3 origin,ahead,outward,seat,stand,bench;
            internal Quaternion frame;
            internal float side,t,swing;
            internal Cars18Body body;
            internal Cars18Piece panel;
            internal Vector3 Local(Vector3 p)=>Quaternion.Inverse(frame)*(p-origin);
            internal Vector3 PanelPoint(Vector3 p){
                var q=Local(p);
                if(panel.kind=="slide")return q-panel.Axis*(panel.open*swing);
                return panel.Pivot+Quaternion.AngleAxis(side*panel.open*swing,Vector3.up)*(q-panel.Pivot);
            }
            internal float Gap(Vector3 p){
                if(panel==null||panel.panel52.box.size.z<.1f)return float.PositiveInfinity;
                return Mathf.Sqrt(panel.panel52.box.SqrDistance(PanelPoint(p)));
            }
            // The shoulder goes behind the door as it opens. Its rear edge swings back on closing.
            internal Vector3 Clear(Vector3 point,float radius){
                if(panel==null||panel.panel52.box.size.z<.1f)return default;
                var box=panel.panel52.box;
                var p=PanelPoint(point);
                var delta=p-box.ClosestPoint(p);
                float distance=delta.magnitude;
                if(distance>=radius)return default;
                if(distance>.0001f)delta*=radius/distance-1;
                else{
                    float inside=box.extents.x+side*(p.x-box.center.x);
                    float behind=p.z-box.min.z;
                    delta=inside<behind?Vector3.left*(side*(inside+radius)):Vector3.back*(behind+radius);
                }
                if(panel.kind!="slide")delta=Quaternion.AngleAxis(-side*panel.open*swing,Vector3.up)*delta;
                return frame*delta;
            }
        }

        void Exit125Pose(Folk f,CastRig rig,Neighbor car,float side,Vector2 door,float t,int direction){
#if AMHERST_TESTS
            long start125=System.GC.GetAllocatedBytesForCurrentThread();
#endif
            if((f.wear&Child22)!=0||above23==null||
               (uint)f.rig>=built23||!Drivers23Seat(car.type,Seat23.Driver,f.rig,out var cushion,out _))return;
            Drivers23CarPose(car,out var origin,out var frame);
            var ahead=new Vector3(car.forward.x,0,-car.forward.y).normalized;
            var outward=Vector3.Cross(Vector3.up,ahead)*side;
            var d=new Exit125Door{
                body=Cars18.Body(car.type),side=side,t=t,origin=origin,frame=frame,
                seat=origin+frame*cushion,stand=data.World(door,Exit125Lift(door)+.004f),
                ahead=ahead,outward=outward,swing=direction!=0?Mathf.Abs(Swing38(car)):
                    guestUid38==car.uid?Mathf.Abs(guestDoor38):0
            };
            foreach(var part in d.body.pieces)if(part.part==(side<0?"door_fl":"door_fr")){d.panel=part;break;}

            float release=Exit125Ease(Exit125Release,1,t);
            float turn=Exit125Ease(.04f,.41f,t);
            float rise=Exit125Ease(.42f,.82f,t);
            float load=Exit125Ease(.23f,.46f,t)*(1-Exit125Ease(.62f,.89f,t));
            var facing=Quaternion.Slerp(Quaternion.LookRotation(ahead),Quaternion.LookRotation(outward),turn);
            rig.body.rotation=Quaternion.Slerp(facing,rig.body.rotation,release);
            var standing=rig.pelvis.position;
            var hips=data.World(f.map);
            // The passenger-side exit crosses the bench before the feet go out.
            d.bench=data.World(car.lane+Life21Right(car.forward)*(.36f*side))-d.seat;
            hips-=d.bench*(1-Exit125Ease(0,.32f,t));
            hips-=ahead*(.105f*f.scale*load);
            float tall=standing.y-rig.body.position.y;
            hips.y=Mathf.Lerp(d.seat.y,d.stand.y+tall,rise);
            rig.pelvis.position=Vector3.Lerp(hips,standing,release);

            // The crowd already leaned into the crouch. Unwind it as the weight transfers.
            float bend=Mathf.Lerp(-5,34,turn)*(1-rise)+5*load;
            // An interruption can clear the gesture before the slide ends.
            float pitch=f.life21Pose==Life21Pose.Crouch?bend-34*Mathf.SmoothStep(0,1,f.life21PoseIn):0;
            rig.spine.rotation=Quaternion.AngleAxis(pitch,rig.body.right)*rig.spine.rotation;
            rig.head.rotation=Quaternion.AngleAxis(-.6f*pitch,rig.body.right)*rig.head.rotation;
            rig.pelvis.position+=d.Clear(rig.head.position,.14f);
            float edge=d.Local(rig.head.position).x*side-d.body.width;
            if(edge<.21f){
                float drop=Over18(rig,origin,frame*Vector3.up,.239f*rig.WorldSize,d.body.roofInside);
                rig.pelvis.position-=Vector3.up*(drop*(1-Exit125Ease(.06f,.21f,edge)));
            }
            var lead=side<0?rig.left:rig.right;
            var trail=side<0?rig.right:rig.left;
            var first=Exit125Foot(in d,lead,f.scale,true,out var turnA);
            var second=Exit125Foot(in d,trail,f.scale,false,out var turnB);
            float sink=Mathf.Max(Folk9Drop(lead,first),Folk9Drop(trail,second));
            rig.pelvis.position-=Vector3.up*(sink*(1-release));
            Exit125Leg(rig,lead,first,turnA,release);
            Exit125Leg(rig,trail,second,turnB,release);
            Exit125Hand(in d,rig,lead,f.scale,rise);
            Exit125Hand(in d,rig,trail,f.scale,rise);
            // Hand the actual last pose to the crowd's fade back to walking.
            if(f.life21Pose==Life21Pose.Crouch)f.life21Motion.last.Capture(rig);
#if AMHERST_TESTS
            Exit125Sample(in d,f,rig,lead,trail,car,direction,System.GC.GetAllocatedBytesForCurrentThread()-start125);
#endif
        }

        Vector3 Exit125Foot(in Exit125Door d,BodySide leg,float size,bool first,out Quaternion rotation){
            float step=first?Exit125Ease(.14f,Exit125Plant,d.t):Exit125Ease(.255f,.59f,d.t);
            float down=first?Exit125Ease(.32f,Exit125Plant,d.t):Exit125Ease(.51f,Exit125Both,d.t);
            var start=d.seat+d.frame*new Vector3(.11f*leg.sign,0,.48f*size);
            // Bring both feet across the footwell with the hips on a right-side exit.
            start+=d.bench*Exit125Ease(.035f,.315f,d.t);
            start.y=d.origin.y+d.body.floor+leg.heelHeight*size+.015f;
            // Neither the hips nor a turning knee may drag the loaded shoe.
            var mark=d.stand+(d.ahead*(first?-.14f:.105f)+d.outward*(first?.035f:-.055f))*size;
            float ground=Exit125Street(mark);
            float slope=Mathf.Clamp((Exit125Street(mark+d.outward*.17f)-ground)/.17f,-.23f,.23f);
            var flat=Quaternion.LookRotation(d.outward+Vector3.up*slope);
            rotation=Quaternion.Slerp(d.frame*Quaternion.Euler(-22,0,0),flat,step)*leg.restFoot;
            var goal=Vector3.Lerp(start,mark,step);
            float sill=d.origin.y+d.body.floor+.105f;
            goal.y=Mathf.Lerp(Mathf.Lerp(start.y,sill+leg.heelHeight*size,Exit125Ease(0,.48f,step)),
                ground+leg.heelHeight*size,down);
            return goal;
        }

        static void Exit125Leg(CastRig rig,BodySide leg,Vector3 goal,Quaternion turn,float release){
            var thigh=leg.thigh.localRotation;
            var knee=leg.knee.localRotation;
            var ankle=leg.ankle.localRotation;
            var pole=rig.body.forward+rig.body.right*(leg.sign*.22f)+Vector3.up*.28f;
            Reach(leg.thigh,leg.knee,leg.ankle,goal,pole);
            leg.ankle.rotation=turn;
            if(release<=0)return;
            leg.thigh.localRotation=Quaternion.Slerp(leg.thigh.localRotation,thigh,release);
            leg.knee.localRotation=Quaternion.Slerp(leg.knee.localRotation,knee,release);
            leg.ankle.localRotation=Quaternion.Slerp(leg.ankle.localRotation,ankle,release);
        }

        static void Exit125Hand(in Exit125Door d,CastRig rig,BodySide arm,float size,float rise){
            var outside=rig.body.right*arm.sign;
            var rim=d.origin+d.frame*(d.body.Wheel+Vector3.right*(arm.sign*d.body.wheelSize));
            var brace=Vector3.Lerp(arm.thigh.position,arm.knee.position,.66f)+
                (Vector3.up*.095f+outside*.025f)*size;
            var rest=arm.thigh.position+(outside*.14f+rig.body.forward*.07f-Vector3.up*.12f)*size;
            var goal=Vector3.Lerp(rim,Vector3.Lerp(brace,rest,rise),Exit125Ease(.02f,d.side>0?.18f:.3f,d.t));
            // Leave room past the wrist for the palm and fingers.
            ArmTo(arm,goal+d.Clear(goal,.14f),outside-Vector3.up-rig.body.forward*.4f);
        }
    }
}
