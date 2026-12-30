using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Exit125Plant=.43f,Exit125Both=.69f,Exit125Release=.84f;
        static float Exit125Ease(float start,float end,float t)=>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));

        const float Door127Duration=1.15f,Door127Wait=.84f;
        partial class Folk {
            internal float door127Left;
        }

        // The crowd already sends the crouch and the spot beside the car.
        void Door127Taken(Folk f,int type,Vector2 at,float yaw,Vector2 thief){
            if((f.wear&Child22)!=0||!Life21On)return;
            var ahead=Direction(yaw);
            var right=Life21Right(ahead);
            int side=Vector2.Dot(thief-at,right)<0?-1:1;
            var body=Cars18.Body(type);
            var mark=at+right*(side*(body.width+.40f))+ahead*(body.Seat.z+.045f);
            if(town.InBuilding(mark))return;
            f.map=f.from=f.goal=mark;f.lift=Exit125Lift(mark);
            f.heading=f.want=Heading(right*side);f.fleeWay=right*side;
            f.life21Pose=Life21Pose.Crouch;f.life21First=12;
            var stand=body.Stand;stand.x=side*Mathf.Abs(stand.x);
            foreach(var p in body.pieces)if(p.part==(side<0?"door_fl":"door_fr")&&p.kind!="slide"&&p.panel52.box.size.z>.1f){
                stand=Boarding52.Door127Stand(side,p.panel52.box,p.Pivot,p.open,out _);break;
            }
            float walk=Mathf.Min(1.4f,(at+right*stand.x+ahead*stand.z-thief).magnitude/Pace18);
            f.door127Left=walk+Open18Long+Door127Wait+.12f;
        }

        static bool Door127Hold(Folk f,float dt){
            f.door127Left-=dt;
            if(f.door127Left>0&&f.rag==null&&f.coop29Down<=0&&f.bump<=0&&!f.hurt&&f.life21Pose==Life21Pose.Crouch){
                f.pace=0;f.vel=default;
                return true;
            }
            f.door127Left=f.life21First=0;
            if(f.life21Pose==Life21Pose.Crouch)f.life21Pose=Life21Pose.None;
            return false;
        }

        // Give the driver the opening before the new driver crosses the sill.
        float Door127Advance(Boarding52 m,float time,float dt){
            float open=m.walk+Open18Long;
            if(!m.entering||m.door<0||time>open||time+dt<open||m.door127Held>=Door127Wait)return time+dt;
            if(!m.door127Taken&&folks!=null){
                foreach(var f in folks)if(Door127Match(m,f)){m.door127Taken=true;break;}
            }
            if(!m.door127Taken)return time+dt;
            m.door127Held+=time+dt-open;
            if(m.door127Held<Door127Wait)return open;
            return open+m.door127Held-Door127Wait;
        }
        static bool Door127Match(Boarding52 m,Folk f){
            if(f==null||!f.alive||f.life21Pose!=Life21Pose.Crouch||f.life21==1||
               f.rag!=null||f.coop29Down>0||(f.wear&Child22)!=0)return false;
            var p=m.Local(new Vector3(f.map.x,m.origin.y,-f.map.y));
            return Mathf.Abs(p.x*m.side-m.width-.40f)<.10f&&Mathf.Abs(p.z-m.door127SeatZ-.045f)<.12f;
        }

        void Door127Late(){
            if(above23==null)return;
            for(int i=0;i<street13Officers.Length;i++){
                var o=street13Officers[i];
                if(o==null||!o.on||o.door127Side==0||o.guns27Dead||o.rag!=null||o.coop29Down>0)continue;
                var c=street13Cops[o.cop];
                if(!c.on)continue;
                Door127Driver(o.rig,folk9Bodies+i,Street13PoliceType,c.at,c.turn,o.door127Side,
                    o.rig.body.position,o.clock/Door127Duration,c.cover81.Wide,1,1,0);
            }
            if(folkPoolUser==null||folks==null)return;
            if(Playing55)Door127Pull(motion52,board18Time);
            if(coop16On)foreach(var g in coop16Guests)
                if(g!=null&&g.here&&g.elapsed52>=0&&g.door127Driver<0)Door127Pull(g.boarding52,g.elapsed52);
        }
        void Door127Pull(Boarding52 m,float time){
            if(!m.entering||m.door<0||m.door127Type<0||time>m.walk+Open18Long)return;
            foreach(int slot in folkPoolUser){
                if((uint)slot>=folks.Length)continue;
                var f=folks[slot];
                if(!Door127Match(m,f)||!Life21Rig(f,out var rig))continue;
                float t=Mathf.Clamp01((time-m.walk-Boarding52.Take55+m.door127Held)/
                    (Open18Long-Boarding52.Take55+Door127Wait));
                Door127Driver(rig,f.rig,m.door127Type,m.origin,m.frame,m.side,rig.body.position,t,
                    m.Swing(time-m.walk),f.scale,f.wide,34*Mathf.SmoothStep(0,1,f.life21PoseIn));
                f.life21Motion.last.Capture(rig);
                return;
            }
        }
        void Door127Driver(CastRig rig,int index,int type,Vector3 at,Quaternion frame,int side,
            Vector3 stand,float t,float swing,float size,float wide,float crouch){
            if((uint)index>=built23||!Drivers23Seat(type,Seat23.Driver,index,out var seat,out float seated))return;
            var ahead=Vector3.ProjectOnPlane(frame*Vector3.forward,Vector3.up).normalized;
            var outward=Vector3.Cross(Vector3.up,ahead)*side;
            var d=new Exit125Door{body=Cars18.Body(type),side=side,t=t,origin=at,frame=frame,
                seat=at+frame*seat,stand=stand,ahead=ahead,outward=outward,swing=swing};
            foreach(var p in d.body.pieces)if(p.part==(side<0?"door_fl":"door_fr")){d.panel=p;break;}
            var start=at+frame*new Vector3(side*Mathf.Abs(seat.x),seat.y,seat.z);
            d.bench=start-d.seat;
            float fit=Mathf.Lerp(seated,1,Exit125Ease(.23f,.43f,t));
            rig.body.localScale=new Vector3(wide,size,wide)*fit;
            rig.door127Scaled=index<folk9Bodies&&fit<1;
            var hips=Vector3.Lerp(start,stand,Exit125Ease(life21Open36,.54f,t));
            Door127Pose(ref d,rig,hips,size*fit,crouch);
        }

        void Exit125Late(){
            Door127Late();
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
                    if(rise>.988f)t=panel?Mathf.Lerp(1,life21Stand36,Exit125Phase(Mathf.Abs(guestDoor38))):1;
                    Exit125Pose(f,rig,car,side,door,t,0);
                    break;
                }
            }
        }

        float Exit125Lift(Vector2 p)=>folkWalks==null||folkWalks.Kind(p)==FolkWalks.None?0:folkWalks.Lift(p);
        float Exit125Street(Vector3 point){
            var p=Move10Map(point);
            return data.Height(p)+Exit125Lift(p)+.004f;
        }

        // Keep the car's fitted cushion and the two street marks in separate frames.
        struct Exit125Door {
            internal Vector3 origin,ahead,outward,seat,stand,bench;
            internal Quaternion frame;
            internal float side,t,swing;
            internal float anim128Arc;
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
            static float Board131Duck(float edge,float crossing,float seated,bool fullCabin){
                if(!fullCabin)edge=Mathf.Abs(edge);
                return Mathf.Max(seated,crossing*(1-Exit125Ease(.16f,.32f,edge)));
            }
            internal Vector3 Board131Head(Vector3 head,float crown,float width,float roof,
                float crossing,float seated,float radius,bool fullCabin=false){
                var move=radius>0?Clear(head,radius):Vector3.zero;
                var local=Local(head+move);
                float weight=Board131Duck(local.x*side-width,crossing,seated,fullCabin);
                float drop=local.y+crown-roof+.035f;
                if(drop<=0||weight<=0)return move;
                var down=frame*Vector3.down*drop;
                move+=down*weight;
                if(radius<=0)return move;
                // Ducking can put the head back against the panel. Slide clear at roof height.
                var shift=Clear(head+move,radius,true);
                if(shift.sqrMagnitude<=0)return move;
                // A sideways step can carry the crown farther under the roof.
                float edge=Local(head+move+shift).x*side-width;
                return move+shift+down*Mathf.Max(0,Board131Duck(edge,crossing,seated,fullCabin)-weight);
            }
            // The shoulder goes behind the door as it opens. Its rear edge swings back on closing.
            internal Vector3 Clear(Vector3 point,float radius,bool level=false){
                if(panel==null||panel.panel52.box.size.z<.1f)return default;
                var box=panel.panel52.box;
                var p=PanelPoint(point);
                var delta=p-box.ClosestPoint(p);
                if(level&&delta.y!=0){
                    if(delta.sqrMagnitude>=radius*radius)return default;
                    delta.y=0;
                }
                float distance=delta.magnitude;
                if(distance>=radius)return default;
                if(distance>.0001f)delta*=radius/distance-1;
                else{
                    float inside=box.extents.x+side*(p.x-box.center.x);
                    float behind=p.z-box.min.z;
                    float outside=box.size.x-inside;
                    if(level&&outside<Mathf.Min(inside,behind))delta=Vector3.right*(side*(outside+radius));
                    else delta=inside<behind?Vector3.left*(side*(inside+radius)):Vector3.back*(behind+radius);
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

            if(d.panel!=null&&d.panel.kind!="slide"&&d.panel.panel52.box.size.z>=.1f)
                d.anim128Arc=Exit125Ease(Exit125Both,Exit125Release,t);
            d.bench=data.World(car.lane+Life21Right(car.forward)*(.36f*side))-d.seat;
            Door127Pose(ref d,rig,data.World(f.map),f.scale,f.life21Pose==Life21Pose.Crouch?
                34*Mathf.SmoothStep(0,1,f.life21PoseIn):0);
            if(f.life21Pose==Life21Pose.Crouch)f.life21Motion.last.Capture(rig);
#if AMHERST_TESTS
            Exit125Sample(in d,f,rig,side<0?rig.left:rig.right,side<0?rig.right:rig.left,car,direction,
                System.GC.GetAllocatedBytesForCurrentThread()-start125);
#endif
        }

        void Door127Pose(ref Exit125Door d,CastRig rig,Vector3 hips,float size,float crouch){
            float t=d.t,side=d.side;
            var ahead=d.ahead;
            var outward=d.outward;
            float release=Exit125Ease(Exit125Release,1,t);
            float turn=Exit125Ease(.04f,.41f,t);
            float rise=Exit125Ease(.42f,.82f,t);
            float load=Exit125Ease(.23f,.46f,t)*(1-Exit125Ease(.62f,.89f,t));
            var facing=Quaternion.Slerp(Quaternion.LookRotation(ahead),Quaternion.LookRotation(outward),turn);
            rig.body.rotation=Quaternion.Slerp(facing,rig.body.rotation,release);
            var standing=rig.pelvis.position;
            // Cross the bench before putting a shoe outside.
            hips-=d.bench*(1-Exit125Ease(0,.32f,t));
            hips-=ahead*(.105f*size*load);
            float tall=standing.y-rig.body.position.y;
            hips.y=Mathf.Lerp(d.seat.y,d.stand.y+tall,rise);
            // Carry the shoulders behind the swinging edge while both shoes bear weight.
            var back=ahead*(.17f*size*d.anim128Arc*(1-Exit125Ease(.94f,1,t)));
            rig.pelvis.position=Vector3.Lerp(hips,standing,release)-back;

            float pitch=(Mathf.Lerp(-5,34,turn)*(1-rise)+5*load-crouch)*(1-release);
            rig.spine.rotation=Quaternion.AngleAxis(pitch,rig.body.right)*rig.spine.rotation;
            rig.head.rotation=Quaternion.AngleAxis(-.6f*pitch,rig.body.right)*rig.head.rotation;
            // The player blends into a fitted seat pose. A street driver needs the whole roof.
            rig.pelvis.position+=d.Board131Head(rig.head.position,.239f*rig.WorldSize,d.body.width,
                d.body.roofInside,1,0,.14f,fullCabin:true);
            var lead=side<0?rig.left:rig.right;
            var trail=side<0?rig.right:rig.left;
            var first=Exit125Foot(in d,lead,size,true,out var turnA);
            var second=Exit125Foot(in d,trail,size,false,out var turnB);
            float sink=Mathf.Max(Folk9Drop(lead,first),Folk9Drop(trail,second));
            rig.pelvis.position-=Vector3.up*(sink*(1-release));
            Exit125Leg(rig,lead,first,turnA,release);
            Exit125Leg(rig,trail,second,turnB,release);
            Exit125Hand(in d,rig,lead,size,rise);
            Exit125Hand(in d,rig,trail,size,rise);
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
            var goal=Vector3.Lerp(start,mark,step);
            var flat=Door127Sole(mark,d.outward,out float ground);
            if(Mathf.Abs(ground-d.stand.y)>.35f){
                ground=d.stand.y;flat=Quaternion.LookRotation(d.outward);
            }
            rotation=Quaternion.Slerp(d.frame*Quaternion.Euler(-22,0,0),flat,step)*leg.restFoot;
            float sill=d.origin.y+d.body.floor+.105f;
            goal.y=Mathf.Lerp(Mathf.Lerp(start.y,sill+leg.heelHeight*size,Exit125Ease(0,.48f,step)),
                ground+leg.heelHeight*size,down);
            return goal;
        }

        Quaternion Door127Sole(Vector3 mark,Vector3 forward,out float ground){
            ground=Exit125Street(mark);
            float slope=Mathf.Clamp((Exit125Street(mark+forward*.17f)-ground)/.17f,-.23f,.23f);
            return Quaternion.LookRotation(forward+Vector3.up*slope);
        }

        static Vector3 Door127Pole(CastRig rig,BodySide leg)=>
            rig.body.forward+rig.body.right*(leg.sign*.22f)+Vector3.up*.28f;

        static void Exit125Leg(CastRig rig,BodySide leg,Vector3 goal,Quaternion turn,float release){
            var thigh=leg.thigh.localRotation;
            var knee=leg.knee.localRotation;
            var ankle=leg.ankle.localRotation;
            Reach(leg.thigh,leg.knee,leg.ankle,goal,Door127Pole(rig,leg));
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
            var upper=arm.upper.localRotation;
            var lower=arm.lower.localRotation;
            var wrist=arm.wrist.localRotation;
            if(d.anim128Arc<1)goal+=d.Clear(goal,.14f)*(1-d.anim128Arc);
            ArmTo(arm,goal,outside-Vector3.up-rig.body.forward*.4f);
            float release=Exit125Ease(Exit125Release,1,d.t);
            arm.upper.localRotation=Quaternion.Slerp(arm.upper.localRotation,upper,release);
            arm.lower.localRotation=Quaternion.Slerp(arm.lower.localRotation,lower,release);
            arm.wrist.localRotation=Quaternion.Slerp(arm.wrist.localRotation,wrist,release);
            if(d.anim128Arc>0)Anim128ClearPalm(in d,arm,size);
        }

        // A short arm can miss the wrist target. The returning walk can move it again.
        static void Anim128ClearPalm(in Exit125Door d,BodySide arm,float size){
            // Walk the contact around the rear edge, never across the door to the nearer face.
            float angle=Mathf.PI*Mathf.InverseLerp(1,Exit125Release,d.t);
            var normal=new Vector3(d.side*Mathf.Cos(angle),0,-Mathf.Sin(angle));
            var box=d.panel.panel52.box;
            var palm=Arms29Palm(arm);
            var point=d.PanelPoint(palm);
            var corner=box.min;
            if(normal.x>0)corner.x=box.max.x;
            float depth=Vector3.Dot(corner-point,normal)+.05f+.015f*size;
            if(depth<=0)return;
            // The free hand can be behind the tangent plane but clear of the actual door.
            float move=depth<.02f?25*depth*depth:depth-.01f;
            move*=Exit125Ease(0,.25f,d.anim128Arc)*(1-Exit125Ease(.1f,.45f,Mathf.Sqrt(box.SqrDistance(point))));
            if(move<.00001f)return;
            normal=d.frame*(Quaternion.AngleAxis(-d.side*d.panel.open*d.swing,Vector3.up)*normal);
            // Tuck the fingers first. Half a palm limits this turn to 30 degrees.
            var fingers=palm-arm.wrist.position;
            var curl=Quaternion.FromToRotation(fingers,fingers+normal*(.5f*fingers.magnitude*Exit125Ease(0,.25f,move)));
            var hand=curl*arm.wrist.rotation;
            move-=Vector3.Dot(curl*fingers-fingers,normal);
            var shoulder=arm.upper.position;
            var reach=arm.wrist.position-shoulder;
            float along=Vector3.Dot(reach,normal);
            var tangent=reach-normal*along;
            along+=move;
            // Keep the elbow bent as the hand slides along the panel.
            float limit=Mathf.Max(reach.magnitude,Reach64(arm,20));
            float near=Mathf.Sqrt(Mathf.Max(0,reach.sqrMagnitude-along*along));
            float span=Mathf.Sqrt(Mathf.Max(0,limit*limit-along*along));
            var goal=shoulder+normal*along+tangent.normalized*Mathf.Clamp(tangent.magnitude,near,span);
            var pole=Quaternion.FromToRotation(reach,goal-shoulder)*(arm.lower.position-shoulder);
            ArmTo(arm,goal,pole);
            arm.wrist.rotation=hand;
        }
    }
}
