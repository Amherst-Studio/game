using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
#if AMHERST_TESTS
        long trafficTicks79,chaseTicks79;
#endif
        internal struct Steer79 {
            public float wheel79,travel79,slide79;
            public int phase79;
            float lock79,base79,rear79,side79,arc79,clock79,load79,turn79;
            float restRoll79,restYaw79;
            Vector2 restMove79;
            int model79;
            bool wall79;
            Vector2 start86;
            internal int tries86;
            float rest86;
            internal bool Try86(Vector2 at){
                // A shuffle in place is still the same obstruction.
                // After five he gives it a rest, then looks again: what was in the way may have gone.
                float now=Valley.Time;
                if(tries86==0||(at-start86).sqrMagnitude>100||now-rest86>20){start86=at;tries86=0;}
                if(tries86>=5)return false;
                tries86++;rest86=now;
                return true;
            }
            internal void Forward86(){
                CancelRoll79();phase79=3;arc79=0;
            }
            public float Radius79(int shape,bool bus,int service79){
                Fit79(shape,bus,service79);
                return base79/Mathf.Tan(lock79);
            }
            public void Start79(float side,float angle=Mathf.PI){
                turn79=Mathf.Clamp(angle,1.2f,Mathf.PI);
                phase79=1;arc79=0;side79=side<0?-1:1;wall79=false;
            }

            void Fit79(int shape,bool bus,int service79=0){
                int key=bus?-100:service79>0?-service79:shape+100;
                if(model79==key)return;
                model79=key;
                var b=Cars18.Body(shape);
                base79=bus?6.1f:Mathf.Max(1.5f,b.front-b.back);
                rear79=bus?3:Mathf.Clamp(-b.back,.3f*base79,.7f*base79);
                if(!bus&&service79!=0){
                    base79=service79==1?4.01f:2.99f;
                    rear79=service79==1?1.77f:1.33f;
                }
                float envelope=bus?5.71f:b.length+Mathf.Max(0,b.tread)*.5f;
                lock79=Mathf.Min(34*Mathf.Deg2Rad,Mathf.Atan(base79/Mathf.Max(3.75f,envelope*1.45f)));
            }
            public void CancelRoll79(){
                restMove79=default;restRoll79=restYaw79=clock79=0;
            }
            public void Block79(Vector2 at,float side=0){
                if(phase79==2)return;
                CancelRoll79();
                if(!Try86(at))return;
                wall79=true;phase79=2;arc79=0;
                side79=side!=0?Mathf.Sign(side):wheel79<0?-1:1;
            }
            float Aim79(Vector2 offset,Vector2 f,float speed,float dt,bool reverse,float bias=0){
                float cross=f.x*offset.y-f.y*offset.x;
                float curve=2*cross/Mathf.Max(.25f,offset.sqrMagnitude);
                if(reverse&&Vector2.Dot(offset,f)>0)curve=0;
                float aim=phase79==0?Mathf.Atan(base79*curve):side79*lock79*(phase79==2?-1:1);
                wheel79=Mathf.MoveTowards(wheel79,Mathf.Clamp(aim+bias,-lock79,lock79),
                    dt*4*lock79/(1+.035f*Mathf.Abs(speed)));
                // The rack reached its target. Reuse the requested curvature.
                if(phase79==0&&bias==0&&wheel79==aim)return curve;
                return Mathf.Tan(wheel79)/base79;
            }
            // Follow the rear contact, then restore the body center around the new axle.
            void Roll79(ref Vector2 p,ref Vector2 f,float ds,float curvature,float dt){
                if(ds==0)return;
                float yaw=ds*curvature;
                var right=new Vector2(-f.y,f.x);
                float sin=Mathf.Sin(yaw),cos=Mathf.Cos(yaw);
                var next=f*cos+right*sin;
                p+=(f+next)*(.5f*ds)+(next-f)*rear79+right*(slide79*dt);
                f=next;travel79+=ds;
                if(phase79!=0)arc79+=Mathf.Abs(yaw);
            }
            public void Lane79(ref Vector2 position,ref Vector2 forward,Vector2 point,Vector2 tangent,
                float meters,int shape,float dt,Homecoming game,bool bus=false,int service79=0){
                if(dt<=0||meters==0)return;
                Fit79(shape,bus,service79);
                // Recover small route errors over several rolls, never while parked.
                float error=Vector2.Dot(point-position,tangent)-meters;
                float allowance=.2f*Mathf.Abs(meters);
                meters+=Mathf.Clamp(error*dt*2,-allowance,allowance);
                float speed=meters/dt;
                slide79=0;
                float look=Mathf.Clamp(base79*.92f+Mathf.Abs(speed)*.14f,2.5f,8);
                int steps=Mathf.Clamp(Mathf.CeilToInt(dt*50),1,12);
                float step=meters/steps,h=dt/steps;
                float limit=1.08f/(rear79*Mathf.Abs(speed));
                for(int i=0;i<steps;i++){
                    var offset=point-position+tangent*((meters<0?-look:look)-step*(steps-i))+
                        (forward-tangent)*rear79;
                    float curve=Aim79(offset,forward,speed,h,meters<0);
                    Roll79(ref position,ref forward,step,Mathf.Clamp(curve,-limit,limit),h);
                }
                forward.Normalize();
            }
            static float Wheel79(float damage)=>damage>=1?.36f:1-.2f*damage;
            static float Tire79(float request,float capacity,float shape){
                float ratio=request/Mathf.Max(.01f,capacity);
                if(ratio<=1)return request;
                // Traffic follows a kinematic path and needs its own saturation curve.
                float scale=Mathf.Tan(Mathf.PI/(2*shape));
                return capacity*Mathf.Sin(shape*Mathf.Atan(scale*ratio));
            }
            public void Drive79(ref Vector2 position,ref Vector2 forward,ref float speed,Vector2 target,
                float want,int shape,float dt,Homecoming game,Wreck31Damage damage=null,float gain=100){
                if(dt<=0)return;
                Fit79(shape,false);
                var row=game.Tune18Row(shape);
                var surface=game.Drive10Under(new Vector3(position.x,0,-position.y),false);
                game.Drive10Grip(surface,Mathf.Clamp01(Mathf.Max(game.rain,Valley.Wet)),out float grip,out _,out float curve,out float rolling);
                if(surface==Drive10Surface.Asphalt)curve=row.Shape;
                float front=grip*9.81f*row.GripY[0];
                float rear=grip*9.81f*(surface!=Drive10Surface.Asphalt&&row.LooseRear>0?row.LooseRear:row.GripY[1]);
                float power=damage?.Power??1;
                float longitudinal=grip*9.81f*row.GripX;
                if(damage!=null){
                    var w=damage.wheel;
                    front*=.5f*(Wheel79(w[0])+Wheel79(w[1]));
                    rear*=.5f*(Wheel79(w[2])+Wheel79(w[3]));
                    want*=power*(damage.Flats==0?1:.45f);
                    longitudinal*=.25f*(Wheel79(w[0])+Wheel79(w[1])+Wheel79(w[2])+Wheel79(w[3]));
                }
                float drive=4/(row.Mass*row.Radius[1]);
                float brake=Mathf.Min(longitudinal,row.Brake*drive);
                float limit=Mathf.Min(lock79,row.SteerMax*Mathf.Deg2Rad);
                lock79=limit;
                float maxCurve=Mathf.Tan(limit)/base79;
                // Retain the unused part of the last 50 Hz step for faster displays.
                // A partial contact can stop a car before its predicted endpoint.
                if(speed==0&&Mathf.Abs(restRoll79)>.002f)CancelRoll79();
                var origin=position;
                float previousRoll=travel79;
                var previousForward=forward;
                float interval=Mathf.Max(.000001f,-clock79);
                target-=origin;
                position=restMove79;
                float catchUp=restYaw79;
                forward=forward*Mathf.Cos(catchUp)+new Vector2(-forward.y,forward.x)*Mathf.Sin(catchUp);
                travel79+=restRoll79;
                clock79=Mathf.Min(.24f,clock79+dt);
                Vector2 previous=default;

                const float h=.01f;
                while(clock79>.000001f){
                    interval=.02f;
                    previous=position;previousRoll=travel79;previousForward=forward;
                    clock79-=.02f;
                    for(int k=0;k<2;k++){
                        var delta=target-position;
                        float along=Vector2.Dot(delta,forward),side=forward.x*delta.y-forward.y*delta.x;
                        float v=Mathf.Abs(speed),look=3+v*.48f;
                        float dist=Mathf.Max(.1f,delta.magnitude);
                        var pursuit=delta*(Mathf.Min(look,dist)/dist);
                        if(phase79==0&&want>.1f&&dist>1&&(along<-.2f||along<2&&2*Mathf.Abs(side)>maxCurve*dist*dist)){
                            Start79(Mathf.Abs(side)<.05f?-1:side,Mathf.Atan2(Mathf.Abs(side),along));
                        }
                        // Stop before changing gear. Unwind the rack while stopped.
                        float stop=arc79+.5f*v*v*maxCurve/brake;
                        bool end=phase79==1&&stop>=turn79*.31f||phase79==2&&stop>=(wall79?.48f:turn79*.275f);
                        if(end&&v<.05f){
                            speed=0;phase79++;arc79=0;end=false;
                        }
                        if(phase79==3&&(along>.96f*dist||arc79>turn79*.44f||wall79&&arc79>.5f)){
                            phase79=0;arc79=0;wall79=false;
                        }
                        bool reverse=phase79==2;
                        float bend=Aim79(pursuit,forward,v,h,reverse,(damage?.steeringOffset??0)*Mathf.Deg2Rad);
                        bend=Mathf.Clamp(bend,-maxCurve,maxCurve);
                        float desired=Mathf.Min(want,Mathf.Sqrt(.87f*Mathf.Min(front,rear)/Mathf.Max(.0001f,Mathf.Abs(bend))));
                        if(phase79!=0){
                            bool ready=wheel79*side79*(reverse?-1:1)>=limit*.85f;
                            bool moving=want>0||reverse&&wall79&&power>0;
                            desired=end||!ready||!moving?0:reverse?-2.6f:Mathf.Min(3,want);
                        }
                        if(speed*desired<0)desired=0;
                        float pull=(reverse?row.ReverseTorque:row.Torque)*drive*Mathf.Clamp01(1-v/(reverse?row.ReverseFade:row.Fade));
                        if(row.Power>0)pull=Mathf.Min(pull,row.Power/(row.Mass*Mathf.Max(1,v)));
                        pull=Mathf.Min(gain,Mathf.Min(longitudinal,Mathf.Max(0,pull*power-rolling*9.81f)));
                        float was=speed;
                        speed=Mathf.MoveTowards(speed,desired,h*(Mathf.Abs(desired)<v?brake:pull));
                        float accel=(speed-was)/h;
                        load79=Mathf.Lerp(load79,accel*.022f,h*9);
                        float budget=Mathf.Sqrt(Mathf.Max(.1f,1-accel*accel/(longitudinal*longitudinal)));
                        float request=v*v*Mathf.Abs(bend);
                        float a=Tire79(request,front*(1-load79)*budget,curve);
                        float b=Tire79(request,rear*(1+load79)*budget,curve);
                        float actual=request>.001f?bend*Mathf.Min(a,b)/request:bend;
                        float skid=Mathf.Sign(bend)*Mathf.Clamp((a-b)*.18f-(request-a)*.035f,-1.5f,1.5f);
                        slide79=Mathf.MoveTowards(slide79,skid,h*4);
                        if(v<1)slide79=0;
                        float maxYaw=1.06f/(rear79*Mathf.Max(1,Mathf.Abs(speed)));
                        Roll79(ref position,ref forward,speed*h,Mathf.Clamp(actual,-maxYaw,maxYaw),h);
                    }
                }
                float remain=Mathf.Clamp01(-clock79/interval);
                restMove79=(position-previous)*remain;
                restRoll79=(travel79-previousRoll)*remain;
                restYaw79=Mathf.Atan2(previousForward.x*forward.y-previousForward.y*forward.x,
                    Vector2.Dot(previousForward,forward))*remain;
                position=origin+(position-restMove79);
                travel79-=restRoll79;
                forward=Vector2.Lerp(forward,previousForward,remain).normalized;
            }
        }

        partial class Neighbor {
            public Vector2 facing18,at18;
            public Vector2 Facing=>facing18==default?forward:facing18;
            public Steer79 steer79;
            public float odo79,recover79;
            internal float offset86;
            public bool backing79;
            public int Service79=>bus30Leg>=0||manners22.job==Job22.Bus||manners22.job==Job22.Fire?1:manners22.job==Job22.Tractor?2:0;
        }
        void Facing18(Neighbor car,float dt){
            if(coop16Client&&!car.ride14)return;
            float meters=car.traveled-car.odo79;
            car.odo79=car.traveled;
            car.backing79=meters<0;
            if(meters<0&&car.lane==car.at18)return; // Reverse86 already rolled the axles.
            if(car.crash8!=0||car.facing18==default||
                !car.ride14&&Coop16Nearest2(car.lane)>175*175){
                car.facing18=car.forward;car.at18=car.lane;car.offset86=car.crash8Swerve;
                return;
            }
            if(Rage27Driving(car))return;
            var beforePose440=car.at18;var beforeDir440=car.facing18;var beforeSteer440=car.steer79;
            float before=car.steer79.travel79;
            car.steer79.Lane79(ref car.at18,ref car.facing18,car.lane,car.forward,meters,car.type,dt,this,car.duty22==Duty22.Bus,car.Service79);
            // The steering target can still be behind the stripe when the outside corner crosses it.
            if(meters>0&&car.driver.held440&&car.driver.waiting.Gap440(car.at18,car.facing18,Nose440(car),BodyWidth(car)*.5f)<0){
                car.at18=beforePose440;car.facing18=beforeDir440;car.steer79=beforeSteer440;
                car.speed=0;car.braking=true;
            }
            car.traveled=car.odo79=car.traveled-meters+(car.steer79.travel79-before);
            if(car.crash8Past!=0&&meters>=0)
                car.offset86=car.crash8Swerve+Vector2.Dot(car.at18-car.lane,new Vector2(-car.forward.y,car.forward.x));
            car.lane=car.at18;
            if(car.ride14)car.forward=car.facing18;
        }
        // Hold the route still until the car can join it under its own power.
        void Recover79(Neighbor c,float dt){
            if(c.recover79<4&&c.recover79+dt>=4&&c.hornIn<=0)Sound(c,1,.75f);
            c.recover79+=dt;
            if(c.recover79>28){
                c.gone=c.braking=true;c.speed=0;c.backing79=false;
                c.manners22.blink=3;c.manners22.signalAge=Valley.Time;return;
            }
            if(c.holdFor>0){c.holdFor-=dt;return;}
            Vector2 lane=c.curving?OnCurve(c,c.along,out c.forward):TrafficLane(c,c.position,c.to,out c.forward);
            Vector2 at=c.lane,f=c.Facing;
            float travel=c.steer79.travel79;
            if(c.steer79.phase79==0&&Vector2.Dot(f,c.forward)<.45f)
                c.steer79.Start79(f.x*c.forward.y-f.y*c.forward.x,Vector2.Angle(f,c.forward)*Mathf.Deg2Rad);
            var old=c.steer79;
            c.steer79.Drive79(ref at,ref f,ref c.speed,lane+c.forward*7,3,c.type,dt,this,Wreck31At(Wreck31Traffic(c)));
            if(at!=c.lane&&(c.driver.held440&&c.driver.waiting.Gap440(at,f,Nose440(c),BodyWidth(c)*.5f)<0||
                Obstacle22(c,at,f)||ParkedHitsCar(at,f,BodyLength(c),BodyWidth(c))||
                town.InBuilding(at+f*(Mathf.Sign(c.speed)*BodyLength(c)*.5f))||SolidBlocks(c,at,f,c.deck))){
                bool front=Vector2.Dot(at-c.lane,c.Facing)>=0;
                c.steer79=old;c.speed=0;c.braking=true;
                if(front)c.steer79.Block79(c.lane);
                else {c.steer79.Forward86();}
                return;
            }
            c.lane=c.at18=at;c.facing18=f;
            c.traveled+=c.steer79.travel79-travel;c.backing79=c.traveled<c.odo79;c.odo79=c.traveled;
            c.braking=c.speed<=0;
            if(c.steer79.phase79!=0||Vector2.Dot(f,c.forward)<.91f)return;
            c.recover79=0;
            float ahead=Vector2.Dot(at-lane,c.forward);
            if(ahead>0){
                float odometer=c.traveled;
                MoveCar(c,ahead);PoseCar(c);
                c.traveled=odometer;
            }
            c.crash8Blend=at-(ahead>0?c.lane:lane);c.lane=at;
        }
    }
}
