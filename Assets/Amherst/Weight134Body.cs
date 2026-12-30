using System;
using System.Numerics;
using static System.MathF;

namespace Amherst
{
    internal readonly struct Weight134Request
    {
        internal readonly Vector2 Way;
        internal readonly float Goal, Demand;
        internal readonly bool Strafe, TurnOnly;

        internal Weight134Request(float goal,float demand,bool strafe=false,bool turnOnly=false){
            Goal=goal;
            Demand=Max(0,demand);
            Way=Weight134Body.Forward(goal);
            Strafe=strafe;
            TurnOnly=turnOnly;
        }
    }

    // Map coordinates are east and south. Yaw increases clockwise from north.
    internal struct Weight134Body
    {
        internal const float Walk=1.6f, Jog=3.6f, Sprint=6.9f;
        internal const int Hz=720; // All three capture rates contain whole ticks.
        const float Dt=1f/Hz, Gravity=9.81f, Degree=PI/180;
        internal Weight134Effort Effort;
        internal float Mass, Height, Yaw, YawRate, Lean, Bank, Shift, Drop, Spread;
        internal Vector2 Velocity, Left, Right, NextFoot;
        internal int Steps, Support, Recoveries,Impact;
        internal bool Reversing, Braking, Slipping, Falling;
        internal float Force, Load, Lift, StepSpeed, StepLength, Stride;
        internal double Distance, Time, LastContact;
        double x,y,tickDebt;
        int tick,period,stance,driveSteps,firstHalf,stepsBefore;
        float inertia, leg, side, captureTime, lastBearing, lastDemand;
        float directionSign,brakeRate;
        double startDistance;
        bool turning, recovering, starting;
        Vector2 carry;
        float catching;
        internal float Trip {get;private set;}
        internal float Land {get;private set;}
        internal Vector2 Disturbance=>recovering?Velocity-carry:Velocity;
        internal float CatchRadius=>1.84f*leg;
        internal bool CanStand(float impulse,float grip){
            float change=impulse/Mass;
            return change*captureTime<CatchRadius&&change<=4*.232f*Min(4.95f,grip*Gravity);
        }
        int lastBrake;
        internal bool Caught=>Braking&&!turning&&!recovering&&Steps>=lastBrake;

        internal bool Active=>period!=0;
        internal float Speed=>Velocity.Length();
        internal float Phase=>Active?(float)tick/period:0;
        internal float Duty=>Active?(float)stance/period:1;
        internal float Remaining=>(period-tick)*Dt;
        internal bool Starting=>starting;
        internal bool Turning=>turning;
        internal float Cycle=>((Steps+firstHalf)%120+Phase)*.5f;
        internal float Launch {get;private set;}
        internal float Grade {get;private set;}
        internal float StepYaw {get;private set;}
        internal bool ShortStep {get;private set;}
        internal bool LastPlant=>Braking&&!turning&&!recovering&&Steps+1>=lastBrake;
        internal bool Planted=>!Active||tick<stance;
        internal Vector2 Anchor=>Support<0?Left:Right;
        internal Vector2 Center=>new((float)x,(float)y);
        internal Vector2 Capture=>Center+Velocity*captureTime;
        internal float CenterHeight=>Height*.55f-Drop;
        internal float ContactSeconds=>stance*Dt;
        internal float SecondsPerStep=>period*Dt;
        internal int DriveSteps=>driveSteps;
        internal bool Recovering=>recovering;
        int fallTicks;
        internal float FallSeconds=>fallTicks*Dt;
        internal bool FallReady=>fallTicks>=83;
        internal static Vector2 Forward(float yaw)=>new(Sin(yaw),-Cos(yaw));
        internal static float Angle(float from,float to){
            float d=(to-from)%(2*PI);
            return d>PI?d-2*PI:d< -PI?d+2*PI:d;
        }
        static Vector2 RightOf(Vector2 v)=>new(-v.Y,v.X);
        static float Limit(float a,float bound)=>Math.Clamp(a,-bound,bound);
        static float Unit(float a)=>Math.Clamp(a,0,1);
        static float Blend(float a,float b,float t)=>a+(b-a)*Unit(t);

        internal void SetBuild(float mass,float height){
            Mass=mass;
            Height=height;
            leg=.515f*height;
            side=.056f*height;
            inertia=mass*height*height*.0175f;
            captureTime=Sqrt(.55f*height/Gravity);
        }

        internal void Reset(float yaw,Vector2 velocity,float mass=76,float height=1.78f,int loaded=-1){
            this=default;
            SetBuild(mass,height);
            Yaw=lastBearing=yaw;
            Velocity=velocity;
            driveSteps=velocity==default?0:6;
            Support=loaded;
            firstHalf=loaded>0?1:0;
            Right=RightOf(Forward(yaw))*side;
            Left=-Right;
            directionSign=1;
        }

        // Only the shell can remove travel. Discard the blocked component without adding sideways energy.
        static Vector2 ClearWall(Vector2 foot,Vector2 center,Vector2 normal){
            float over=Vector2.Dot(foot-center,normal)-.15f;
            return over>0?foot-normal*over:foot;
        }

        internal void React(Vector2 requested,Vector2 actual,float dt){
            Vector2 loss=requested-actual;
            x-=loss.X;
            y-=loss.Y;
            Distance-=requested.Length()-actual.Length();
            float size=loss.Length();
            if(size>1e-6f){
                var normal=loss/size;
                // A planted sole stays where it was. Only a new touchdown or skid shared the lost travel.
                if(Steps!=stepsBefore||Slipping){
                    if(Support<0)Left-=loss;else Right-=loss;
                }
                Left=ClearWall(Left,Center,normal);
                Right=ClearWall(Right,Center,normal);
                NextFoot=ClearWall(NextFoot-loss,Center,normal);
            }
            if(dt<=0||requested.LengthSquared()<1e-12f)return;
            float length=actual.Length();
            if(length<1e-6f){Velocity=carry=default;return;}
            Vector2 tangent=actual/length;
            Velocity=tangent*Min(length/dt,Max(0,Vector2.Dot(Velocity,tangent)));
            if(recovering)carry=tangent*Min(Speed,Max(0,Vector2.Dot(carry,tangent)));
        }

        // A shove is an impulse in N s. A catch is checked again at every new support.
        internal void Impulse(Vector2 impulse,float trip=0,float landing=0){
            // Straight running already has a viable next support. Catch the disturbance relative to it.
            Impact++;
            if(!Active){
                float lateral=Vector2.Dot(impulse,RightOf(Forward(Yaw)));
                if(Abs(lateral)>.1f*Mass){
                    Support=lateral>0?-1:1;
                    firstHalf=(Support>0?1:0)^(Steps&1);
                }
            }
            if(!recovering)carry=Velocity;
            Velocity+=impulse/Mass;
            Trip=Unit(trip);
            Land=Unit(landing);
            if(Trip>0||Land>0)carry*=1-.47f*Max(Trip,Land);
            catching=0;
            recovering=true;
            Recoveries=0;
            Reversing=starting=turning=Braking=false;
            driveSteps=0;
            fallTicks=0;
            Falling=Disturbance.Length()*captureTime>CatchRadius;
            // Never invent a new plant in midair. Finish the existing swing at the quicker cadence.
            float phase=Phase;
            float duty=Duty;
            bool flight=!Planted;
            Plan(0,false,0);
            tick=Math.Min(period-1,(int)Round(phase*period));
            if(flight)stance=Math.Min(tick,(int)Round(duty*period));
        }

        internal void Brace(Vector2 normal,float amount){
            // An external reaction at the hand can only remove inward momentum.
            float inward=Min(0,Vector2.Dot(normal,Velocity));
            Velocity-=normal*(inward*Unit(amount));
            carry-=normal*Min(0,Vector2.Dot(normal,carry));
            if(Disturbance.Length()*captureTime<=CatchRadius)Falling=false;
        }

        internal float StopDistance(float speed,in Weight134Ground ground){
            float grip=ground.Shoe.Grip*Gravity*ground.Normal;
            float decel=Min(grip,brakeRate>0?brakeRate:Brake(speed));
            if(speed>0)decel+=Vector2.Dot(ground.Gradient,Velocity)/speed*Gravity*ground.Normal;
            return speed*Max(0,period-tick)*Dt*(Planted?0:1)+speed*speed/(2*Max(.1f,decel));
        }

        // Allow for the last fraction of a running flight before the foot can apply the brake.
        internal static Vector2 Clip(Vector2 wish,Vector2 first,float space,Vector2 second,float other){
            float a=-Vector2.Dot(wish,first)-space;
            float b=-Vector2.Dot(wish,second)-other;
            if(a<=0&&b<=0)return wish;
            var one=wish+first*Max(a,0);
            if(Vector2.Dot(one,second)>=-other)return one;
            var two=wish+second*Max(b,0);
            if(Vector2.Dot(two,first)>=-space)return two;
            // Project onto the corner itself. Alternating the two slides makes the shoulders buzz.
            float det=first.X*second.Y-first.Y*second.X;
            if(Abs(det)<.001f)return default;
            var meeting=new Vector2(first.Y*other-space*second.Y,space*second.X-other*first.X)/det;
            return meeting.LengthSquared()<=wish.LengthSquared()?meeting:default;
        }

        internal static float WallSpeed(float remaining)=>remaining<.018f?0:Max(0,Sqrt(7.3f*remaining)-.11f);

        static float BrakeDuty(float speed,float rough)=>Blend(Blend(1,.54f,(speed-Jog)/(Sprint-Jog)),1,rough);
        static float Brake(float speed)=>Blend(4.95f,5.78f,(speed-Walk)/(Jog-Walk));

        // Cadence belongs to the requested gait. In flight the COM still travels but there is no push.
        void Plan(float demand,bool shortStep,float rough){
            float jog=Unit((demand-Walk)/(Jog-Walk)),run=Unit((demand-Jog)/(Sprint-Jog));
            float seconds=Blend(.468f,.335f,jog)-.081f*run;
            float duty=1;
            if(recovering){
                seconds=.232f;
                duty=Blend(1,.57f,(carry.Length()-2.7f)/4.2f);
            }
            else if(Braking&&!turning||Reversing){
                seconds=.335f;
                duty=BrakeDuty(Speed,rough);
            }
            else if(turning)seconds=.38f;
            else if(starting)seconds=shortStep?.263f:.355f-.025f*jog;
            else if(shortStep)seconds=.278f;
            else{
                float build=Unit(driveSteps/6f);
                seconds+=run*.054f*(1-build);
                duty=1-jog*(.276f+.173f*run)*(.48f+.52f*build);
                seconds*=1-.14f*rough;
                duty=Blend(duty,1,rough);
            }
            tick=0;
            period=(int)Round(seconds*Hz);
            stance=(int)Round(period*duty);
            startDistance=Distance;
        }

        void Settle(){
            if(Speed<.001f)Velocity=default;
            tick=period=stance=driveSteps=0;
            Braking=Reversing=Slipping=turning=false;
            YawRate=0;
        }

        void Contact(in Weight134Request input,float rough,float grip){
            Steps++;
            StepSpeed=Speed;
            StepLength=(float)(Distance-startDistance);
            LastContact=Time;
            Support=-Support;
            if(Support<0)Left=NextFoot;else Right=NextFoot;
            bool caught=false;
            if(recovering){
                Recoveries++;
                float miss=(Capture-carry*captureTime-NextFoot).Length();
                // A short skid can stay balanced while the center comes back between the shoes.
                bool stable=grip<.3f&&Recoveries>=4&&Disturbance.LengthSquared()<.85f*.85f&&miss<leg*.55f;
                if(stable||Disturbance.LengthSquared()<.02f*.02f&&miss<leg*.42f&&catching>=.125f){
                    recovering=false;
                    carry=default;
                    caught=true;
                    Braking=false;
                    driveSteps=Speed>Jog?6:Speed>Walk?3:0;
                }
                else if(Recoveries>=4||miss>leg*1.15f){recovering=false;Falling=true;}
            }
            starting=false;
            if(Braking||turning||recovering)driveSteps=0;
            else if(!caught&&driveSteps<12)driveSteps++;
            if(Falling||(!recovering&&input.Demand<=0&&Speed<.001f&&
               (!input.TurnOnly||Abs(Angle(Yaw,input.Goal))<.01f))){
                Settle();
                return;
            }
            // Set the stop cadence before planning if release coincided with contact.
            if(!Braking&&input.Demand<=0&&!input.TurnOnly&&!recovering){
                brakeRate=Brake(Speed)*(1-.18f*Effort.Fatigue);
                lastBrake=Steps+Math.Max(1,(int)Ceiling(Speed/(.335f*brakeRate)));
                Braking=true;
            }
            Plan(input.Demand,input.Strafe,rough);
        }

        void AimFoot(Vector2 forward,float speed,float grade,float rough,in Weight134Ground ground){
            // Land ahead to absorb momentum. Shorten the reach before a riser or a drop.
            float reach=Min(leg*(Braking?.51f:.44f),speed*stance*Dt*(Braking?.54f:Blend(.47f,.385f,(speed-Walk)/2)));
            if(recovering)reach=Min(.38f*leg,speed*stance*Dt*.37f);
            if(recovering&&ground.Edge)reach=0;
            Vector2 line=speed>.02f?Velocity/speed:forward;
            // The shoe outside a bend takes the load. Keep the inside leg below its own hip.
            float outside=Unit(Support*Bank/18);
            float width=side*(1+.68f*Spread+.85f*outside+(turning?.34f:0));
            if(LastPlant)reach=Min(.12f,reach+.055f);
            if(ShortStep)reach*=.76f;
            NextFoot=Center+line*(reach*(1-.46f*rough))-RightOf(forward)*(Support*width);
            if(Slipping&&recovering)NextFoot=Center+line*.065f-RightOf(forward)*(Support*width);
            if(recovering&&!ground.Edge){
                var need=Capture-carry*captureTime-NextFoot;
                float miss=need.Length();
                if(miss>.07f)NextFoot+=need*(Min(.21f*leg,miss-.07f)/miss);
            }
            Lift=ground.Shoe.Lift+.11f*Trip+Max(0,ground.Riser)+.13f*Max(0,grade);
        }

        // A shared traction budget covers fore-aft and lateral force. Use the remaining grip for yaw.
        void Turn(float error,float maxRate,float traction,float dt){
            float torque=traction*Height*.13f;
            float accel=Min(36,torque/inertia)*(1-.12f*Effort.Carry);
            float rate=Min(maxRate,Sqrt(2*accel*Abs(error)));
            float goal=error<0?-rate:rate;
            YawRate+=Limit(goal-YawRate,accel*dt);
            float move=YawRate*dt;
            if(Abs(move)>=Abs(error)&&move*error>0&&Abs(YawRate)<=accel*dt*3){move=error;YawRate=0;}
            Yaw+=move;
        }

        void Posture(float pitch,float roll,float load,float spread,float drop,float dt){
            Lean+=(pitch-Lean)*(dt*13);
            Bank+=(roll-Bank)*(dt*12);
            Shift+=(load-Shift)*(dt*19);
            Drop+=(drop-Drop)*(dt*18);
            Spread+=(spread-Spread)*(dt*9);
        }

        void Tick(in Weight134Request input,in Weight134Ground ground,int width){
            float dt=width*Dt;
            Time+=dt;
            Force=0;
            Load=Mass*Gravity*ground.Normal;
            if(Falling){
                // Preserve the approach momentum while the hands open before the ragdoll takes over.
                Load=0;
                if(FallReady)return;
                fallTicks+=width;
                x+=Velocity.X*dt;
                y+=Velocity.Y*dt;
                Distance+=Velocity.Length()*dt;
                return;
            }
            if(recovering)catching+=dt;
            else{
                Trip=Max(0,Trip-dt*3);
                Land=Max(0,Land-dt*3);
            }
            float demand=input.Demand;
            float speed=Speed;
            Effort.Exert(speed,Grade,dt);
            float fatigue=Effort.Fatigue;
            demand-=Max(0,demand-Jog)*.36f*fatigue;
            if(!Active&&demand==0&&speed==0&&(!input.TurnOnly||Abs(Angle(Yaw,input.Goal))<.01f)){
                Launch=0;
                ShortStep=false;
                Grade=0;
                Posture(0,0,0,0,0,dt);
                return;
            }
            float goal=input.Goal;
            Vector2 way=input.Way;
            float grade=Vector2.Dot(ground.Gradient,way);
            ShortStep=input.Strafe;
            Grade=grade;
            float rough=Unit(Abs(ground.Riser)*4+Abs(grade)*1.45f);
            if(!Active){
                starting=demand>0&&speed<.2f;
                turning=input.TurnOnly||(!input.Strafe&&speed<.85f&&Abs(Angle(Yaw,goal))>70*Degree);
                if(turning)directionSign=Angle(Yaw,goal)<0?-1:1;
                Plan(demand,input.Strafe,rough);
            }
            // A tap borrows the first push and sets the swing foot down once.
            if(demand>0){
                lastDemand=demand;
                lastBearing=goal;
            }else if(starting&&!turning&&!input.TurnOnly&&!ground.Edge&&Phase<.59f){
                demand=Min(Walk,lastDemand);
                goal=lastBearing;
                way=Forward(goal);
            }

            float error=Angle(Yaw,goal);
            if(Abs(error)>178*Degree&&error*directionSign<0)error+=directionSign*2*PI;
            if(Abs(error)>2*Degree)directionSign=Sign(error);
            float along=speed>.01f?Vector2.Dot(Velocity,way)/speed:1;
            if(input.Strafe||input.TurnOnly||demand<=0||recovering)Reversing=false;
            else if(!Reversing&&speed>.85f&&along<-.59f)Reversing=true;
            if(Reversing&&speed<.35f&&Abs(error)<38*Degree)Reversing=false;
            turning=!recovering&&(input.TurnOnly||(!input.Strafe&&demand>0&&
                (Reversing||speed<.85f&&Abs(error)>(turning?36:70)*Degree)));
            bool slow=turning||recovering||demand<=0;
            // Drive comes from the requested effort and rises over four contacts.
            Launch=slow||input.Strafe?0:Unit((demand-Walk)/2)*Unit((4-driveSteps-Phase)/2.6f);
            if(!Braking&&slow){
                brakeRate=(recovering?4.95f:input.Strafe?6.8f:Brake(speed))*(1-.18f*fatigue);
                // The last plant can absorb the remaining travel in double support.
                float hold=Min(brakeRate,ground.Shoe.Grip*Gravity*ground.Normal);
                lastBrake=Steps+Math.Max(1,(int)Ceiling(speed/(.335f*hold)));
                // Keep the current support and finish any flight before the first braking contact.
                if(Planted&&!starting&&!input.TurnOnly&&!recovering){
                    // A loaded foot cannot enter flight because the new cadence has a shorter stance.
                    float phase=Phase;
                    period=(int)Round(Hz*.335f);
                    stance=(int)Round(period*BrakeDuty(speed,rough));
                    tick=Math.Min(stance-1,(int)Round(period*phase));
                }
            }
            if(!slow)brakeRate=0;
            Braking=slow;

            Vector2 forward=Forward(Yaw);
            float fraction=Planted?(tick+.5f*width)/stance:1;
            float pressure=Planted?(.72f+1.68f*fraction*(1-fraction))*period/stance:0;
            Load*=pressure;
            float budget=ground.Shoe.Grip*Load;
            float prep=starting?Unit((Phase-.074f)*5.4f):1;
            float shorten=ground.Shoe.Reach*(1-.34f*rough);
            // A stride sets the intended reach. The leg cannot perform unlimited work to get there.
            float reach=leg*(.48f+.39f*Min(6,driveSteps));
            // A longer first contact buys time to shift weight.
            Stride=slow?0:Min(demand*SecondsPerStep,reach)*shorten;
            // Transfer one foot per tread even when the stick asks for a run.
            if(ground.Tread>0)Stride=Min(Stride,ground.Tread);
            float target=Stride/SecondsPerStep;
            float acceleration=Blend(3.18f,1.74f,(speed-2.9f)/2.05f);
            float strength=76/Mass;
            acceleration*=Sqrt(strength)*(input.Strafe?1.32f:1)*prep*(1-.24f*fatigue-.085f*Effort.Carry);
            if(target>speed)acceleration*=1-.75f*Max(0,grade);
            if(!slow&&speed>target)acceleration=Brake(speed);
            if(!slow&&!input.Strafe&&speed>.2f&&along<.97f)
                acceleration=Max(acceleration,Blend(3.8f,6.2f,(1-along)*1.45f));
            if(slow){
                float uphill=Vector2.Dot(ground.Gradient,Velocity)/Max(.1f,speed);
                acceleration=Max(.4f,brakeRate+Gravity*uphill*ground.Normal);
            }
            // A trailing leg near full extension has little useful stroke left.
            float extension=Vector2.Dot(Center-Anchor,forward)/leg;
            if(!slow&&!input.Strafe)acceleration*=Blend(1,.35f,(extension-.58f)*3);
            Vector2 goalVelocity=recovering?carry:way*target;
            Vector2 change=goalVelocity-Velocity;
            float difference=change.Length();
            float effort=acceleration*pressure;
            if(difference>effort*dt)change*=effort*dt/difference;

            // Resolve gravity in the tangent plane. Normal load can only come from the stance leg.
            Vector2 pull=ground.Gradient*(Gravity*ground.Normal*ground.Normal*pressure);
            Vector2 push=Mass*(change/dt+pull);
            Force=push.Length();
            Slipping=Force>budget+.01f&&speed>.24f;
            if(Force>budget){
                push*=budget/Force;
                Force=budget;
                change=(push/Mass-pull)*dt;
            }
            if(Planted){
                float yawError=error;
                if(input.Strafe||demand==0&&!input.TurnOnly||recovering)yawError=0;
                else if(Reversing&&speed>3.65f)yawError=0;
                else if(!turning&&speed>1.4f){
                    float travel=Atan2(Velocity.X,-Velocity.Y);
                    yawError=Angle(Yaw,travel)+Limit(Angle(travel,goal),.24f);
                }
                Turn(yawError,(turning?321:282)*Degree*(1-.085f*Effort.Carry),Sqrt(Max(0,budget*budget-Force*Force)),dt);
            }else Yaw+=YawRate*dt;

            Vector2 before=Velocity;
            Velocity+=change;
            Vector2 move=(Velocity+before)*(.5f*dt);
            x+=move.X;
            y+=move.Y;
            Distance+=move.Length();
            if(Slipping){
                // A skidding sole travels with the body instead of stretching the leg.
                if(Support<0)Left+=move;else Right+=move;
            }
            StepYaw=Yaw+Limit(turning?error:YawRate*Remaining,Min(1.65f,Remaining*5.5f));
            AimFoot(forward,speed,grade,rough,ground);
            float pitch=Vector2.Dot(change,forward)/dt*2.75f;
            float roll=Vector2.Dot(push,RightOf(forward))/Mass*3.65f;
            if(starting&&!slow)pitch+=Blend(3,13,demand/Sprint)*(1-Phase);
            if(!slow&&demand<=Walk)pitch*=.55f;
            if(Braking)pitch*=Blend(.13f,1,speed/4.3f);
            if(recovering){
                float fore=Vector2.Dot(Disturbance,forward);
                float sidePush=Vector2.Dot(Disturbance,RightOf(forward));
                float catchLean=Blend(18,-4,(Recoveries+Phase)*.5f);
                pitch=Blend(Limit(fore,1)*catchLean,27,Trip)+Land*9;
                roll=Limit(sidePush,1)*catchLean;
            }
            // Let the knee take the load over several frames before lifting the other shoe.
            float transfer=starting?Blend(.1f,1,Phase*6):1;
            float load=Support*pressure*(.026f+.012f*rough)*transfer;
            float drop=ground.Shoe.Sink+.017f*pressure+.025f*rough+(turning?.054f:0)+(input.Strafe?.036f:0)+.043f*Trip+.089f*Land;
            Posture(Limit(pitch,19)+grade*(grade>0?19:13),Limit(roll,27),load,
                Slipping||recovering?1:0,drop*transfer,dt);
            // Once the center is caught, leave both feet down.
            if(Caught&&speed<.001f&&Velocity==default&&demand<=0){
                if(Support<0)Right=NextFoot;else Left=NextFoot;
                Settle();
            }else if((tick+=width)>=period)Contact(input,rough,ground.Shoe.Grip);
        }

        // Sample an authoritative stride on the same delayed clock as the remote root.
        // No second position is integrated and packet loss cannot start another step.
        internal void Follow(float dt,Vector2 velocity,float yaw,float cycle,int hint,float grade,bool slipped,
            Weight134Surface surface=Weight134Surface.Asphalt){
            bool brakingContact=Active&&Braking&&!recovering;
            float old=Speed;
            float speed=velocity.Length();
            var forward=Forward(yaw);
            float angular=Angle(Yaw,yaw)/Max(dt,.001f);
            float change=Limit((speed-old)/Max(dt,.001f),6);
            YawRate=Blend(YawRate,angular,1-Exp(-dt*18));
            Yaw=yaw;
            Velocity=velocity;
            // A single root correction or stair lip is not a hillside.
            grade=Grade+Limit((Limit(grade,.42f)-Grade)*(1-Exp(-dt*10)),dt*1.8f);
            Grade=grade;
            Effort.Exert(speed,grade,dt);
            bool active=hint!=0;
            bool exchange=(cycle<.5f?-1:1)!=Support;
            if(exchange){Support=-Support;Steps++;}
            if(!active){
                Settle();
                Launch=0;
                starting=recovering=ShortStep=false;
                Lean=Blend(Lean,0,1-Exp(-dt*13));
                Bank=Blend(Bank,0,1-Exp(-dt*12));
                Drop=Blend(Drop,0,1-Exp(-dt*18));
                Shift=Blend(Shift,0,1-Exp(-dt*19));
                Spread=Blend(Spread,0,1-Exp(-dt*9));
                return;
            }
            if(!Active)driveSteps=speed>2?6:0;
            else if(exchange)driveSteps=Math.Min(12,driveSteps+1);
            starting=driveSteps==0;
            Reversing=hint==6;
            Braking=hint==4||hint==6||hint==7;
            turning=hint==5||Reversing;
            if(!recovering&&hint==7)Impact++;
            recovering=hint==7;
            carry=default;
            ShortStep=hint==8;
            Slipping=slipped;
            if(Braking)lastBrake=Steps+(speed<1.4f?1:3);
            float gait=hint==3?Sprint:hint==2?Jog:Walk;
            float rough=Unit(Abs(grade)*1.45f);
            // The local motor sets toe-off at impact. Recomputing it as speed falls pins the heel too long.
            if(!Braking||recovering||exchange||!brakingContact){
                Plan(gait,ShortStep,rough);
                if(exchange&&Braking&&!recovering)
                    stance=(int)Round(period*BrakeDuty(Max(old,speed),rough));
            }
            var ground=new Weight134Ground(surface);
            float u=cycle*2-(Support>0?1:0);
            tick=(int)(Math.Clamp(u,0,.99999f)*period);
            Launch=hint==3||hint==2?Unit((4-driveSteps-Phase)/2.6f):0;
            Stride=(Braking||turning?0:gait)*SecondsPerStep*ground.Shoe.Reach;
            StepYaw=Yaw+Limit(YawRate*Remaining,1.4f);
            float pressure=Planted?(.72f+1.68f*Phase/Duty*(1-Phase/Duty))/Duty:0;
            float pitch=change*2.75f;
            if(starting&&!Braking&&!turning)pitch+=Blend(3,13,gait/Sprint)*(1-u);
            if(!Braking&&gait==Walk)pitch*=.55f;
            if(Braking)pitch*=Blend(.13f,1,speed/4.3f);
            Lean=Blend(Lean,Limit(pitch,19)+grade*(grade>0?19:13),1-Exp(-dt*13));
            Bank=Blend(Bank,Limit(speed*YawRate*3.65f,27),1-Exp(-dt*12));
            float transfer=starting?Blend(.1f,1,Phase*6):1;
            Shift=Blend(Shift,Support*pressure*(.026f+.012f*rough)*transfer,1-Exp(-dt*19));
            float drop=.017f*pressure+.025f*rough+(turning?.054f:0)+(ShortStep?.036f:0);
            Drop=Blend(Drop,(drop+ground.Shoe.Sink)*transfer,1-Exp(-dt*18));
            Spread=Blend(Spread,slipped||recovering?1:0,1-Exp(-dt*9));
            AimFoot(forward,speed,grade,rough,ground);
        }

        internal Vector2 Advance(float dt,in Weight134Request input,in Weight134Ground ground,bool nearby=false){
            stepsBefore=Steps;
            double fromX=x,fromY=y;
            tickDebt+=(double)dt*Hz;
            int count=(int)(tickDebt+.000001);
            tickDebt-=count;
            // Group at most 1/60 s for a pedestrian. Never group across lift, contact or the first brake.
            while(count>0){
                int width=1;
                if(nearby&&!Falling){
                    if(!Active){
                        if(input.Demand==0&&Velocity==default&&(!input.TurnOnly||Abs(Angle(Yaw,input.Goal))<.01f))
                            width=Math.Min(12,count);
                    }else{
                        bool pivot=input.TurnOnly||Reversing||Abs(Angle(Yaw,input.Goal))>35*Degree;
                        // The first braking tick can shorten this stance. Group pivots only after that remap.
                        bool bend=pivot&&!input.TurnOnly&&!Reversing&&Velocity.LengthSquared()>.85f*.85f&&
                            Vector2.Dot(Velocity,input.Way)>=0;
                        if(Braking||input.Demand>0&&(!pivot||bend)){
                            int boundary=(Planted?stance:period)-tick;
                            width=Math.Max(1,Math.Min(boundary,Math.Min(pivot?3:12,count)));
                        }
                    }
                }
                Tick(input,ground,width);
                count-=width;
            }
            return new Vector2((float)(x-fromX),(float)(y-fromY));
        }
    }
}
