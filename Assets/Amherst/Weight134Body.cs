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
        internal float Mass, Height, Yaw, YawRate, Lean, Bank, Shift, Drop, Spread;
        internal Vector2 Velocity, Left, Right, NextFoot;
        internal int Steps, Support, Recoveries;
        internal bool Reversing, Braking, Slipping, Falling;
        internal float Force, Load, Lift, StepSpeed, StepLength, Stride;
        internal double Distance, Time, LastContact;
        double x,y,tickDebt;
        int tick,period,stance,driveSteps,firstHalf;
        float inertia, leg, side, captureTime, lastBearing, lastDemand;
        float directionSign,brakeRate;
        double startDistance;
        bool turning, recovering, starting;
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
        internal void React(Vector2 requested,Vector2 actual,float dt){
            Vector2 loss=requested-actual;
            x-=loss.X;
            y-=loss.Y;
            Distance-=requested.Length()-actual.Length();
            if(dt<=0||requested.LengthSquared()<1e-12f)return;
            float length=actual.Length();
            if(length<1e-6f){Velocity=default;return;}
            Vector2 tangent=actual/length;
            Velocity=tangent*Min(length/dt,Max(0,Vector2.Dot(Velocity,tangent)));
        }

        // A shove is an impulse in N s. A catch is checked again at every new support.
        internal void Impulse(Vector2 impulse){
            Velocity+=impulse/Mass;
            recovering=true;
            Recoveries=0;
            Reversing=starting=turning=false;
            driveSteps=0;
            float reach=(Capture-Center).Length();
            if(reach>1.84f*leg){Falling=true;return;}
            Plan(0,false,0);
        }

        internal float StopDistance(float speed,in Weight134Ground ground){
            float grip=ground.Shoe.Grip*Gravity*ground.Normal;
            float decel=Min(grip,brakeRate>0?brakeRate:Brake(speed));
            if(speed>0)decel+=Vector2.Dot(ground.Gradient,Velocity)/speed*Gravity*ground.Normal;
            return speed*Max(0,period-tick)*Dt*(Planted?0:1)+speed*speed/(2*Max(.1f,decel));
        }

        // Allow for the last fraction of a running flight before the foot can apply the brake.
        internal static float WallSpeed(float remaining)=>remaining<.018f?0:Max(0,Sqrt(7.3f*remaining)-.11f);

        static float Brake(float speed)=>Blend(4.95f,5.78f,(speed-Walk)/(Jog-Walk));

        // Cadence belongs to the requested gait. In flight the COM still travels but there is no push.
        void Plan(float demand,bool shortStep,float rough){
            float jog=Unit((demand-Walk)/(Jog-Walk)),run=Unit((demand-Jog)/(Sprint-Jog));
            float seconds=Blend(.468f,.335f,jog)-.081f*run;
            float duty=1;
            if(recovering)seconds=.232f;
            else if(Braking&&!turning||Reversing){
                seconds=.335f;
                duty=Blend(1,.54f,(Speed-Jog)/(Sprint-Jog));
            }
            else if(turning)seconds=.35f;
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

        void Contact(in Weight134Request input,float rough){
            Steps++;
            StepSpeed=Speed;
            StepLength=(float)(Distance-startDistance);
            LastContact=Time;
            Support=-Support;
            if(Support<0)Left=NextFoot;else Right=NextFoot;
            if(recovering){
                Recoveries++;
                float miss=(Capture-NextFoot).Length();
                if(Speed<.02f&&miss<leg*.36f)recovering=false;
                else if(Recoveries>=4||miss>leg*1.15f){recovering=false;Falling=true;}
            }
            starting=false;
            if(Braking||turning||recovering)driveSteps=0;
            else if(driveSteps<12)driveSteps++;
            if(Falling||(!recovering&&input.Demand<=0&&Speed<.001f&&
               (!input.TurnOnly||Abs(Angle(Yaw,input.Goal))<.01f))){
                Settle();
                return;
            }
            Plan(input.Demand,input.Strafe,rough);
        }

        void AimFoot(Vector2 forward,float speed,float grade,float rough,in Weight134Ground ground){
            // Land ahead to absorb momentum. Shorten the reach before a riser or a drop.
            float reach=Min(leg*(Braking?.51f:.44f),speed*stance*Dt*(Braking?.54f:Blend(.47f,.385f,(speed-Walk)/2)));
            if(recovering)reach=Min(.52f*leg,speed*captureTime);
            Vector2 line=speed>.02f?Velocity/speed:forward;
            // The shoe outside a bend takes the load. Keep the inside leg below its own hip.
            float outside=Unit(Support*Bank/18);
            float width=side*(1+.68f*Spread+.85f*outside+(turning?.34f:0));
            if(LastPlant)reach=Min(.12f,reach+.055f);
            if(ShortStep)reach*=.76f;
            NextFoot=Center+line*(reach*(1-.46f*rough))-RightOf(forward)*(Support*width);
            Lift=ground.Shoe.Lift+Max(0,ground.Riser)+.13f*Max(0,grade);
        }

        // A shared traction budget covers fore-aft and lateral force. Use the remaining grip for yaw.
        void Turn(float error,float maxRate,float traction){
            float torque=traction*Height*.13f;
            float accel=Min(36,torque/inertia);
            float rate=Min(maxRate,Sqrt(2*accel*Abs(error)));
            float goal=error<0?-rate:rate;
            YawRate+=Limit(goal-YawRate,accel*Dt);
            float move=YawRate*Dt;
            if(Abs(move)>=Abs(error)&&move*error>0&&Abs(YawRate)<=accel*Dt*3){move=error;YawRate=0;}
            Yaw+=move;
        }

        void Posture(float pitch,float roll,float load,float spread,float drop){
            Lean+=(pitch-Lean)*(Dt*13);
            Bank+=(roll-Bank)*(Dt*12);
            Shift+=(load-Shift)*(Dt*19);
            Drop+=(drop-Drop)*(Dt*18);
            Spread+=(spread-Spread)*(Dt*9);
        }

        void Tick(in Weight134Request input,in Weight134Ground ground){
            Time+=Dt;
            Force=0;
            Load=Mass*Gravity*ground.Normal;
            if(Falling){Load=0;return;}
            float demand=input.Demand;
            float speed=Speed;
            if(!Active&&demand==0&&speed==0&&(!input.TurnOnly||Abs(Angle(Yaw,input.Goal))<.01f)){
                Posture(0,0,0,0,0);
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
            turning=input.TurnOnly||(!input.Strafe&&demand>0&&
                (Reversing||speed<.85f&&Abs(error)>(turning?36:70)*Degree));
            bool slow=turning||recovering||demand<=0;
            if(!Braking&&slow){
                brakeRate=recovering?4.95f:input.Strafe?6.8f:Brake(speed);
                // The last plant can absorb the remaining travel in double support.
                float hold=Min(brakeRate,ground.Shoe.Grip*Gravity*ground.Normal);
                lastBrake=Steps+Math.Max(1,(int)Ceiling(speed/(.335f*hold)));
                // Keep the current support and finish any flight before the first braking contact.
                if(Planted&&!starting&&!input.TurnOnly&&!recovering){
                    // Retain the distance already taken out of this leg.
                    float phase=Phase;
                    period=(int)Round(Hz*.335f);
                    tick=(int)Round(period*phase);
                    stance=(int)Round(period*Blend(1,.54f,(speed-Jog)/(Sprint-Jog)));
                }
            }
            if(!slow)brakeRate=0;
            Braking=slow;

            Vector2 forward=Forward(Yaw);
            float fraction=Planted?(tick+.5f)/stance:1;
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
            acceleration*=Sqrt(strength)*(input.Strafe?1.32f:1)*prep;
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
            Vector2 goalVelocity=way*target;
            Vector2 change=goalVelocity-Velocity;
            float difference=change.Length();
            float effort=acceleration*pressure;
            if(difference>effort*Dt)change*=effort*Dt/difference;

            // Resolve gravity in the tangent plane. Normal load can only come from the stance leg.
            Vector2 pull=ground.Gradient*(Gravity*ground.Normal*ground.Normal*pressure);
            Vector2 push=Mass*(change/Dt+pull);
            Force=push.Length();
            Slipping=Force>budget+.01f&&speed>.24f;
            if(Force>budget){
                push*=budget/Force;
                Force=budget;
                change=(push/Mass-pull)*Dt;
            }
            if(Planted){
                float yawError=error;
                if(input.Strafe||demand==0&&!input.TurnOnly||recovering)yawError=0;
                else if(Reversing&&speed>3.65f)yawError=0;
                else if(!turning&&speed>1.4f){
                    float travel=Atan2(Velocity.X,-Velocity.Y);
                    yawError=Angle(Yaw,travel)+Limit(Angle(travel,goal),.24f);
                }
                Turn(yawError,(turning?321:282)*Degree,Sqrt(Max(0,budget*budget-Force*Force)));
            }else Yaw+=YawRate*Dt;

            Vector2 before=Velocity;
            Velocity+=change;
            Vector2 move=(Velocity+before)*(.5f*Dt);
            x+=move.X;
            y+=move.Y;
            Distance+=move.Length();
            if(Slipping){
                // A skidding sole travels with the body instead of stretching the leg.
                if(Support<0)Left+=move;else Right+=move;
            }
            StepYaw=Yaw+Limit(turning?error:YawRate*Remaining,Min(1.65f,Remaining*5.5f));
            AimFoot(forward,speed,grade,rough,ground);
            float pitch=Vector2.Dot(change,forward)/Dt*2.75f;
            float roll=Vector2.Dot(push,RightOf(forward))/Mass*3.65f;
            if(starting&&!slow)pitch+=Blend(3,13,demand/Sprint)*(1-Phase);
            if(!slow&&demand<=Walk)pitch*=.55f;
            if(Braking)pitch*=Blend(.13f,1,speed/4.3f);
            if(recovering)pitch=Blend(24,-6,(Recoveries+Phase)*.5f);
            // Let the knee take the load over several frames before lifting the other shoe.
            float transfer=starting?Blend(.1f,1,Phase*6):1;
            float load=Support*pressure*(.026f+.012f*rough)*transfer;
            float drop=ground.Shoe.Sink+.017f*pressure+.025f*rough+(turning?.054f:0)+(input.Strafe?.036f:0);
            Posture(Limit(pitch,19)+grade*(grade>0?19:13),Limit(roll,27),load,
                Slipping||recovering?1:0,drop*transfer);
            // Once the center is caught, leave both feet down.
            if(Caught&&speed<.001f&&Velocity==default&&demand<=0){
                if(Support<0)Right=NextFoot;else Left=NextFoot;
                Settle();
            }else if(++tick>=period)Contact(input,rough);
        }

        internal Vector2 Advance(float dt,in Weight134Request input,in Weight134Ground ground){
            double fromX=x,fromY=y;
            tickDebt+=(double)dt*Hz;
            int count=(int)(tickDebt+.000001);
            tickDebt-=count;
            for(int i=0;i<count;i++)Tick(input,ground);
            return new Vector2((float)(x-fromX),(float)(y-fromY));
        }
    }
}
