// Offline C# vehicle simulator for checks. DrivePedals is shared with the game.
// Registered player cars use Handling and VehicleWheelDrive in the Unity fixed step.
// Run the Play Mode tests for tyre, steering, contact and braking behavior.
using System;
namespace Amherst {
    public struct Rot {
        public float X,Y,Z,W;public Rot(float x,float y,float z,float w){X=x;Y=y;Z=z;W=w;}
        public static Rot Yaw(float a)=>new Rot(0,MathF.Sin(a/2),0,MathF.Cos(a/2));
        public Rot Back=>new Rot(-X,-Y,-Z,W);
        public static Rot operator*(Rot a,Rot b)=>new Rot(a.W*b.X+a.X*b.W+a.Y*b.Z-a.Z*b.Y,a.W*b.Y+a.Y*b.W+a.Z*b.X-a.X*b.Z,a.W*b.Z+a.Z*b.W+a.X*b.Y-a.Y*b.X,a.W*b.W-a.X*b.X-a.Y*b.Y-a.Z*b.Z);
        public static Vec operator*(Rot q,Vec v){
            float x=q.X*2,y=q.Y*2,z=q.Z*2,xx=q.X*x,yy=q.Y*y,zz=q.Z*z,xy=q.X*y,xz=q.X*z,yz=q.Y*z,wx=q.W*x,wy=q.W*y,wz=q.W*z;
            return new Vec((1-(yy+zz))*v.X+(xy-wz)*v.Y+(xz+wy)*v.Z,(xy+wz)*v.X+(1-(xx+zz))*v.Y+(yz-wx)*v.Z,(xz-wy)*v.X+(yz+wx)*v.Y+(1-(xx+yy))*v.Z);
        }
    }
    public sealed class Body {
        public Vec Position,Velocity,Turning,Force,Torque,Spin;public Rot Rotation=new Rot(0,0,0,1);
        public void Clear(){Force=Torque=Spin=default;}
        public void Push(Vec f,Vec point,Vec com){Force+=f;Torque+=Vec.Cross(point-com,f);}
    }
    /// <summary>Keys and wheel contacts in, forces out. gas and way are -1..1 (S and A negative); hand is the handbrake.</summary>
    public sealed class Drive {
        const int Sub=8;public readonly VehicleTable T;public readonly Wheel[] Wheels;public readonly Gearbox Box;
        public float Steering,Throttle,SteerAngle;public bool Braking;readonly float wheelbase,half;DrivePedals pedals;float rackWay,rackAge;bool fresh;public float Loose=.5f,Foot,Boost,Ease;public bool Keys;readonly float[] extra=new float[8];
        public Drive(VehicleTable t){
            T=t;Wheels=new Wheel[t.Radius.Length*2];for(int i=0;i<Wheels.Length;i++)Wheels[i]=new Wheel();Box=new Gearbox(t);
            var S=t.Sockets;int n=S.Length;wheelbase=.5f*(S[0].Z+S[1].Z-S[n-2].Z-S[n-1].Z);half=.5f*(S[0].X-S[1].X)/wheelbase;Reset();
        }
        public void Reset(){Steering=Throttle=SteerAngle=rackWay=rackAge=0;pedals=default;Braking=false;fresh=true;foreach(var w in Wheels)w.Rest();}
        void Rack(float way,float v,float slide,float dt){
            float command=way==0?0:Num.Sign(way);rackAge=command==rackWay?MathF.Min(.1f,rackAge+dt):dt;rackWay=command;var r=T.Rack;
            float rate=way*Steering<0?r[0]:way==0?Num.Lerp(r[1],r[2],rackAge*10):Num.Lerp(r[3],r[4],rackAge*10);
            Steering=Num.Toward(Steering,way,dt*rate);
            float limit=Num.Clamp(MathF.Atan(wheelbase*T.SteerGain/(v*v+T.SteerSoft))*Num.Deg+T.SteerExtra,T.SteerMin,T.SteerMax),over=MathF.Abs(slide)-(T.Rally?8:4);SteerAngle=limit*Steering;
            if(over>0&&!(T.Rally&&way*slide<0)){
                if(Steering*slide>0)SteerAngle=Steering*MathF.Max(limit,MathF.Min(MathF.Abs(slide)*1.1f,32));
                float m=MathF.Max(37,T.SteerMax+2);SteerAngle=Num.Clamp(SteerAngle+Num.Sign(slide)*MathF.Min(over*T.Counter,24),-m,m);
            }
            float t=MathF.Tan(SteerAngle*Num.Rad),k=half*t;Wheels[0].Steer=MathF.Atan(t/(1-k));Wheels[1].Steer=MathF.Atan(t/(1+k));
            for(int a=1;a<Wheels.Length/2;a++){float f=T.SteerAxles[a];if(f!=0){Wheels[2*a].Steer=Wheels[0].Steer*f;Wheels[2*a+1].Steer=Wheels[1].Steer*f;}}
        }
        public void Step(Body b,float gas,float way,bool hand,float wet,float dt,float gripScale=1){
            Vec com=b.Position+b.Rotation*T.Com,ahead=b.Rotation*new Vec(0,0,1),right=b.Rotation*new Vec(1,0,0),up=b.Rotation*new Vec(0,1,0);
            float u=Vec.Dot(b.Velocity,ahead),v=MathF.Abs(u),slide=u<3?0:MathF.Atan2(Vec.Dot(b.Velocity,right),u)*Num.Deg;
            Rack(way,v,slide,dt);
            pedals.Sample(gas,u,0,dt);
            bool opposite=pedals.Service;
            Braking=pedals.Brake>0||hand&&!T.Rally;
            Throttle=Num.Toward(Throttle,Braking?0:gas,dt*(Braking?22:T.ThrottleRate));
            bool back=Throttle<0;float torque=Throttle*(back?T.ReverseTorque:T.Torque)*Num.Sat(1-v/(back?T.ReverseFade:T.Fade));
            float vd=v;if(T.Rally){vd=0;float share=0;for(int i=0;i<Wheels.Length;i++){vd+=MathF.Abs(Wheels[i].Omega)*T.Radius[i>>1]*T.Drive[i>>1];share+=T.Drive[i>>1];}vd/=share;Box.Vd=vd;}
            if(T.Power>0){float cap=T.Power*T.Radius[T.Radius.Length-1]/(4*MathF.Max(vd,1));torque=Num.Clamp(torque,-cap,cap);}
            float brake=pedals.Demand(u,T.Brake,T.AnalogBrake,T.Hold);
            if(T.Rally&&Keys){
                if(opposite&&u>0||Foot>0){float front=0;for(int i=0;i<2;i++)front=MathF.Max(front,-Wheels[i].SlipX/MathF.Max(.01f,Wheels[i].Peak));Ease=Rally21Rows.Press(Ease,front,way,dt);if(opposite)brake*=Ease;}else Ease=.3f;
            }else Ease=1;
            if(hand)brake=MathF.Max(brake,T.HandAll);
            if(torque>0&&Box.Gear>0)torque*=Box.Pull(v);
            if(T.TurboShare>0){float revs=Num.Unlerp(T.TurboFrom,T.TurboFull,Box.Rpm/T.Redline),to=Num.Sat(Throttle)*revs,spool=T.TurboUp;if(Wheels[2].Surface==Ground.Gravel||Wheels[2].Surface==Ground.Mud){to=MathF.Max(to,.85f*revs*(1-Num.Unlerp(10,30,MathF.Abs(slide))));spool*=.5f;}Boost+=(to-Boost)*Num.Sat(dt/(to>Boost?spool:T.TurboDown));if(torque>0)torque*=1-T.TurboShare*(1-Boost);}
            if(T.Rally&&Box.Gear>0&&torque>0){float top=T.Gears[Box.Gear-1];torque*=Num.Sat((top*1.02f-vd)/(top*.05f));}
            if(T.Rally&&hand)torque*=T.Drive[0]>0?T.Drive[1]>0?.6f:1:.5f;
            if(torque>0&&T.Governor>0)torque*=Num.Sat((T.Governor-v)/.6f);
            if(T.Stability>0&&!hand)torque*=Num.Sat(1-(MathF.Abs(slide)-T.Stability)/6);  // stability control: less engine in a slide
            if(pedals.Coasting)torque=0;
            if(pedals.Coasting&&!hand&&v>=DrivePedals.Stopped)brake=Box.Coast();
            b.Force+=b.Velocity*(-T.Drag*b.Velocity.Length);bool down=false;float h=dt/Sub;
            for(int i=0;i<Wheels.Length;i++){                                        // spring travel for the anti-roll bars: where the body is now over the contact it had
                var w=Wheels[i];float far=T.Travel[i>>1];w.Travel=w.Grounded?(1-Num.Sat((Vec.Dot(up,b.Position+b.Rotation*T.Sockets[i]-w.Point)-T.Radius[i>>1])/far))*far:0;
            }
            if(T.Rally){
                for(int i=0;i<4;i++)extra[i]=0;
                for(int d=0;d<3;d++){
                    if(d<2&&T.LockPre[d]+T.LockPull[d]+T.LockCoast[d]<=0)continue;
                    float ease=d==2&&T.SlideFront>0?Num.Sat((MathF.Abs(slide)-4)/8):0,diff,I0=.5f*T.WheelMass[d==1?1:0]*T.Radius[d==1?1:0]*T.Radius[d==1?1:0]+T.AxleInertia[d==1?1:0];
                    if(d<2)diff=Wheels[2*d].Omega-Wheels[2*d+1].Omega;else{if(T.LockPre[2]<=0||hand)continue;diff=.5f*(Wheels[0].Omega*T.Radius[0]+Wheels[1].Omega*T.Radius[0]-Wheels[2].Omega*T.Radius[1]-Wheels[3].Omega*T.Radius[1])/T.Radius[0];}
                    float through=d<2?MathF.Abs(torque)*T.Drive[d]*2:MathF.Abs(torque)*4,cap=T.LockPre[d]+(Throttle>.05f?T.LockPull[d]:T.LockCoast[d])*through;cap=Num.Lerp(cap,20,ease);float m=Num.Clamp(diff*.4f*I0/dt,-cap*.5f,cap*.5f);
                    if(d<2){extra[2*d]-=m;extra[2*d+1]+=m;}else{extra[0]-=m*.5f;extra[1]-=m*.5f;extra[2]+=m*.5f;extra[3]+=m*.5f;}
                }
            }
            for(int i=0;i<Wheels.Length;i++){
                int a=i>>1;var w=Wheels[i];var p=Wheels[i^1];float bar=w.Grounded&&p.Grounded?(w.Travel-p.Travel)*T.Bar[a]:0;
                if(bar!=0)b.Push(up*bar,b.Position+b.Rotation*T.Sockets[i],com);
                float R=T.Radius[a];Vec dir=w.Steer!=0?b.Rotation*new Vec(MathF.Sin(w.Steer),0,MathF.Cos(w.Steer)):ahead;
                if(fresh)w.Omega=Vec.Dot(b.Velocity,dir)/R;
                float share=T.Drive[a];if(T.SlideFront>0){float to=a==0?T.SlideFront:T.Drive[0]+T.Drive[1]-T.SlideFront;share=Num.Lerp(share,to,(MathF.Abs(slide)-4)/8);}
                float drive=Braking?0:torque*share,demand=(brake+(T.Rally?Foot*Ease*T.Brake:0))*T.BrakeShare[a];if(T.Rally)drive+=extra[i];
                if(hand){if(T.Hand[a]>0)demand+=T.Hand[a];else if(!opposite&&v>1)demand=0;}
                float I=.5f*T.WheelMass[a]*R*R+T.AxleInertia[a],stop;
                if(!w.Grounded){
                    w.Omega+=dt*drive/I;stop=dt*demand/I;w.Omega=MathF.Abs(w.Omega)<=stop?0:w.Omega-Num.Sign(w.Omega)*stop;w.Omega=Num.Clamp(w.Omega,-180,180);
                    w.SlipX=w.SlipY=w.Load=w.Fx=w.Fy=w.Slide=w.Power=0;continue;
                }
                down=true;Vec n=w.Normal,f=(dir-n*Vec.Dot(dir,n)).Unit,r=Vec.Cross(n,f);float now=Num.Clamp(w.Force+bar,0,T.LoadMax);w.Load=w.Load<=0?now:Num.Lerp(w.Load,now,.6f);
                Vec pv=b.Velocity+Vec.Cross(b.Turning,w.Point-com)-w.GroundSpeed;float vx=Vec.Dot(pv,f),vy=Vec.Dot(pv,r);
                float grip,peak,shape,rolling,plough=0,tail=w.Surface==Ground.Asphalt?.22f:w.Surface==Ground.Mud?.02f:Num.Lerp(.12f,.04f,Loose);if(T.Rally)Tyre.Knob(w.Surface,wet,Loose,v,out grip,out peak,out shape,out rolling,out plough);else Tyre.On(w.Surface,wet,T.Shape,out grip,out peak,out shape,out rolling);
                float loaded=grip*Num.Clamp(1-T.LoadFall*(w.Load/T.LoadRef[a]-1),.75f,1.15f),mux=loaded*T.GripX,muy=loaded*T.GripY[a]*gripScale;
                float px=w.Peak=T.PeakX*peak,py=T.PeakY*peak,allowed=T.Traction[MathF.Abs(way)>.5f&&gas>0?1:0]*peak,sx=0,sy=0;bool locking=hand&&T.Hand[a]>0;
                for(int j=0;j<Sub;j++){
                    Tyre.Force(T,vx,vy,w.Omega,R,w.Load,mux,muy,px,py,shape,ref w.SlipX,ref w.SlipY,h,out float fx,out float fy,0,T.Rally?tail:-1);sx+=fx;sy+=fy;float engine=drive;
                    if(engine!=0&&!hand&&T.TractionControl){float spin=w.SlipX*Num.Sign(engine);if(spin>allowed)engine*=Num.Sat(1-(spin-allowed)/.12f);}
                    w.Omega+=h*(engine-R*fx)/I;float hold=demand;
                    if(!locking&&hold>200&&MathF.Abs(vx)>2.5f&&T.Abs>0&&w.SlipX*Num.Sign(vx)<-T.Abs*peak)hold=0;
                    stop=h*hold/I;w.Omega=MathF.Abs(w.Omega)<=stop?0:w.Omega-Num.Sign(w.Omega)*stop;
                }
                w.Fx=sx/Sub;w.Fy=sy/Sub;float q=w.Omega*R-vx;w.Slide=MathF.Sqrt(q*q+vy*vy);w.Power=MathF.Sqrt(w.Fx*w.Fx+w.Fy*w.Fy)*w.Slide;
                float px2=0,py2=0;if(plough>0){float skid=MathF.Max(0,MathF.Abs(vx)-MathF.Abs(w.Omega)*R)*Num.Sign(vx);px2=-plough*w.Load*Num.Clamp(skid/5,-1,1);py2=-plough*w.Load*Num.Clamp(vy/5,-1,1);}
                b.Push(f*(w.Fx+px2-rolling*w.Load*Num.Clamp(vx,-1,1)),w.Point,com);b.Push(r*(w.Fy+py2),w.Point+up*T.LatHeight,com);
            }
            fresh=false;slide=MathF.Abs(slide);
            if(!hand&&slide>T.CatchFrom&&down){float k=(way==0?T.Catch*Num.Sat((slide-T.CatchFrom)/10):0)+T.Spin*Num.Sat((slide-T.SpinFrom)/15);if(k>0&&gripScale>=1)b.Spin.Y-=b.Turning.Y*k;}
        }
        public void After(Body b,float dt)=>Box.Step(dt,Vec.Dot(b.Velocity,b.Rotation*new Vec(0,0,1)),Throttle,Braking);
    }
    public sealed class FlatGround:IGround{public Ground Surface;public void At(float x,float z,out float height,out Vec normal,out Ground surface){height=0;normal=new Vec(0,1,0);surface=Surface;}}
    /// <summary>Rigid body with one strut per wheel over any IGround. Semi-implicit Euler, 100 steps a second.</summary>
    public sealed class VehicleSim {
        public const float Dt=.01f;public readonly VehicleTable T;public readonly Drive Drive;public readonly Body Body=new Body();public IGround Ground;public float Wet;
        public VehicleSim(VehicleTable t,IGround ground,Vec position=default,float yaw=0){T=t;Ground=ground;Drive=new Drive(t);Body.Position=position;Body.Rotation=Rot.Yaw(yaw);}
        public void Step(float gas,float way,bool hand,float gripScale=1){Drive.Step(Body,gas,way,hand,Wet,Dt,gripScale);Simulate(Dt);Drive.After(Body,Dt);}
        public void Push(float speed){Body.Velocity=Body.Rotation*new Vec(0,0,1)*speed;Drive.Reset();}
        // As Unity's wheels: at Rest the spring carries the wheel's share of the weight.
        float Carried(int a){var S=T.Sockets;float back=S[S.Length-1].Z,share=(T.Com.Z-back)/(S[0].Z-back);return .5f*T.Mass*9.81f*(a==0?share:(1-share)/(S.Length/2-1));}
        public void Simulate(float dt){
            var b=Body;Vec up=b.Rotation*new Vec(0,1,0),com=b.Position+b.Rotation*T.Com;
            for(int i=0;i<Drive.Wheels.Length;i++){
                int a=i>>1;var w=Drive.Wheels[i];Vec top=b.Position+b.Rotation*T.Sockets[i];Ground.At(top.X,top.Z,out float height,out Vec n,out Ground surface);
                float along=(top.Y-height)*n.Y/MathF.Max(.05f,Vec.Dot(up,n)),ext=along-T.Radius[a],far=T.Travel[a];
                if(ext>far){w.Grounded=w.Touched=false;w.Force=0;continue;}
                float rate=w.Touched?(w.Ext-ext)/dt:0,f=Carried(a)+T.Spring[a]*((1-T.Rest[a])*far-ext)+T.Damper[a]*rate;w.Ext=ext;w.Touched=true;if(ext<0)f+=T.Spring[a]*9*-ext;if(T.Rally){float z=.05f;if(ext<z){f+=T.Spring[a]*T.StopRate*(z-ext)*(z-ext)/z+T.Damper[a]*rate*(rate>0?0f:.3f)*(1-MathF.Max(0,ext)/z);}}
                f=MathF.Max(0,f);w.Grounded=true;w.Point=top-up*along;w.Normal=n;w.Force=f;w.Surface=surface;b.Push(n*f,w.Point+up*T.StrutHeight,com);
            }
            Vec v=b.Velocity+b.Force*(dt/T.Mass);v.Y-=9.81f*dt;b.Velocity=v*MathF.Max(0,1-T.Damping*dt);
            Vec t=b.Rotation.Back*b.Torque;t=b.Rotation*new Vec(t.X/T.Inertia.X,t.Y/T.Inertia.Y,t.Z/T.Inertia.Z);
            b.Turning=(b.Turning+(t+b.Spin)*dt)*MathF.Max(0,1-T.SpinDamping*dt);float m=b.Turning.Length;if(m>9)b.Turning*=9/m;
            com+=b.Velocity*dt;Rot q=b.Rotation,d=new Rot(b.Turning.X*dt,b.Turning.Y*dt,b.Turning.Z*dt,0)*q;q=new Rot(q.X+d.X*.5f,q.Y+d.Y*.5f,q.Z+d.Z*.5f,q.W+d.W*.5f);
            m=MathF.Sqrt(q.X*q.X+q.Y*q.Y+q.Z*q.Z+q.W*q.W);b.Rotation=new Rot(q.X/m,q.Y/m,q.Z/m,q.W/m);b.Position=com-b.Rotation*T.Com;b.Clear();
        }
        public float Speed=>MathF.Sqrt(Body.Velocity.X*Body.Velocity.X+Body.Velocity.Z*Body.Velocity.Z);
    }
}
