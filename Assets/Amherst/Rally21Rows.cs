// The driving rows of the three rally cars (Vehicles13/VehicleTable): measured on the Unity-free twin
// (Vehicles13/Vehicle.cs) on flat gravel and mud. No Unity types here, so the simulation compiles this file as it is.
// Rest is the game's meaning (Tune18): the car stands travel*(1-rest) under its mount. Radius, sockets and the fore-aft
// place of the weight are replaced by those of the model actually driven (Tune18.cs).
namespace Amherst {
    public static class Rally21Rows {
        static float[] A(params float[] a)=>a;
        static Vec[] S(float front,float rear,float ahead,float behind,float r)=>new[]{new Vec(front/2,r,ahead),new Vec(-front/2,r,ahead),new Vec(rear/2,r,behind),new Vec(-rear/2,r,behind)};

        // The brake on a key is all or nothing, and a front wheel that stands still does not steer. So on keys the foot eases
        // off while the player steers, just enough for the front tyres to roll. front: slip of the worse front wheel, 1 at the
        // tyre's peak. Straight ahead the wheels may lock: loose ground stops a car best that way. foot: 0..1, call per step.
        public static float Press(float foot,float front,float way,float dt){
            float steer=System.MathF.Min(1,System.MathF.Abs(way)*2.5f);
            if(steer<=0)return System.MathF.Min(1,foot+dt*5);
            float most=1-.45f*steer;
            if(front>.75f||foot>most)return System.MathF.Max(.12f,foot-dt*(front>1.5f?14:6)*steer);
            return System.MathF.Min(most,foot+dt*(front<.45f?2.5f:.8f));
        }

        // Small front-drive hatch of 2001-2006 size: 1150 kg with crew, about 200 hp turbo.
        public static readonly VehicleTable Pippin=new VehicleTable{Name="rally_pippin",Rally=true,Mass=1150,Com=new Vec(0,.46f,.219f),Inertia=new Vec(1420,1530,380),Damping=0,SpinDamping=.2f,Drag=.44f,
            Spring=A(33000,24000),Damper=A(3800,2700),Rest=A(.41f,.41f),Travel=A(.22f,.22f),StrutHeight=.17f,Bar=A(2500,7500),WheelMass=A(17,17),AxleInertia=A(.5f,0),Drive=A(2,0),BrakeShare=A(1.24f,.76f),Hand=A(0,2350),SteerAxles=A(1,0),
            Torque=640,ReverseTorque=260,Fade=1e6f,ReverseFade=8,ThrottleRate=7,Brake=800,HandAll=0,Hold=700,AnalogBrake=true,Rack=A(7.5f,3,8,2.4f,5.5f),SteerGain=7.5f,SteerSoft=18,SteerExtra=13,SteerMin=14,SteerMax=36,Counter=.35f,Catch=.5f,Spin=2,
            GripX=1.13f,GripY=A(1.03f,1.18f),LoadFall=.10f,LoadRef=A(3497,2144),LoadMax=21000,PeakX=.13f,PeakY=.15f,Shape=1.35f,RelaxX=.11f,RelaxY=.29f,RestDamping=6200,RestLoad=1200,LatHeight=.03f,Traction=A(9,9),TractionControl=false,Abs=0,
            ShiftGap=.35f,Coast=A(34,105),Governor=0,Power=108000,Stability=0,Idle=1000,Redline=7000,CruiseUp=3600,ShiftCut=.14f,Peak=1.07f,PeakAt=.70f,Fall=.85f,Launch=.9f,Gears=A(14,20.5f,27.5f,35,43,52),ReverseTop=12,Radius=A(.305f,.305f),Sockets=S(1.46f,1.46f,1.154f,-1.317f,.305f),
            SpinFrom=55,CatchFrom=12,TurboShare=.45f,TurboUp=.35f,TurboDown=.15f,TurboFrom=.30f,TurboFull=.55f,LockPre=A(60,0,0),LockPull=A(.35f,0,0),LockCoast=A(.15f,0,0)};

        // Boxy four-wheel drive: centre differential, limited slip behind.
        public static readonly VehicleTable Vetta=new VehicleTable{Name="rally_vetta",Rally=true,Mass=1310,Com=new Vec(0,.48f,.101f),Inertia=new Vec(1530,1646,430),Damping=0,SpinDamping=.2f,Drag=.48f,
            Spring=A(30000,25000),Damper=A(3700,3050),Rest=A(.42f,.42f),Travel=A(.24f,.24f),StrutHeight=.18f,Bar=A(4500,6500),WheelMass=A(19,19),AxleInertia=A(.7f,.7f),Drive=A(.94f,1.06f),SlideFront=.5f,BrakeShare=A(1.16f,.84f),Hand=A(0,3050),SteerAxles=A(1,0),
            Torque=1000,ReverseTorque=420,Fade=1e6f,ReverseFade=9,ThrottleRate=8,Brake=1010,HandAll=0,Hold=890,AnalogBrake=true,Rack=A(7.5f,3,8,2.4f,5.5f),SteerGain=8,SteerSoft=20,SteerExtra=13,SteerMin=14,SteerMax=36,Counter=.6f,Catch=.5f,Spin=5,
            GripX=1.13f,GripY=A(1.03f,1.15f),RearDriveLoad=.84f,RearDriveGrip=.70f,LooseRear=1.05f,LoadFall=.10f,LoadRef=A(3598,2827),LoadMax=24000,PeakX=.13f,PeakY=.15f,Shape=1.35f,RelaxX=.12f,RelaxY=.32f,RestDamping=7000,RestLoad=1550,LatHeight=.03f,Traction=A(9,9),TractionControl=false,Abs=0,
            ShiftGap=.3f,Coast=A(44,145),Governor=0,Power=170000,Stability=0,Idle=1100,Redline=7500,CruiseUp=3800,ShiftCut=.10f,Peak=1.08f,PeakAt=.62f,Fall=.8f,Launch=.9f,Gears=A(14.5f,21,27.5f,34.5f,42,51),ReverseTop=13,Radius=A(.315f,.315f),Sockets=S(1.52f,1.52f,1.193f,-1.288f,.315f),
            SpinFrom=30,CatchFrom=12,TurboShare=.5f,TurboUp=.35f,TurboDown=.15f,TurboFrom=.30f,TurboFull=.55f,LockPre=A(40,80,120),LockPull=A(.15f,.45f,.35f),LockCoast=A(.1f,.25f,.2f)};

        // Rear-drive pickup on long-travel springs.
        public static readonly VehicleTable Quabbin=new VehicleTable{Name="rally_quabbin",Rally=true,Mass=1750,Com=new Vec(0,.45f,.171f),Inertia=new Vec(3380,3630,790),Damping=0,SpinDamping=.2f,Drag=.72f,
            Spring=A(28000,27500),Damper=A(4300,4100),Rest=A(.42f,.42f),Travel=A(.32f,.36f),StrutHeight=.25f,Bar=A(6500,2500),WheelMass=A(38,38),AxleInertia=A(0,1.6f),Drive=A(0,2),BrakeShare=A(1.12f,.88f),Hand=A(0,5450),SteerAxles=A(1,0),
            Torque=1500,ReverseTorque=680,Fade=1e6f,ReverseFade=8,ThrottleRate=6,Brake=1770,HandAll=0,Hold=1560,AnalogBrake=true,Rack=A(6.5f,2.6f,7,2,4.8f),SteerGain=8,SteerSoft=21,SteerExtra=13,SteerMin=14,SteerMax=36,Counter=.4f,Catch=.6f,Spin=5,
            GripX=1.13f,GripY=A(1.03f,1.27f),RearDriveLoad=1.04f,RearDriveGrip=.70f,LooseRear=1.15f,LoadFall=.10f,LoadRef=A(4464,4120),LoadMax=36000,PeakX=.14f,PeakY=.16f,Shape=1.35f,RelaxX=.15f,RelaxY=.42f,RestDamping=9400,RestLoad=2270,LatHeight=.03f,Traction=A(9,9),TractionControl=false,Abs=0,
            ShiftGap=.5f,Coast=A(77,250),Governor=0,Power=150000,Stability=0,Idle=800,Redline=6000,CruiseUp=2800,ShiftCut=.2f,Peak=1.07f,PeakAt=.66f,Fall=.5f,Launch=.9f,Gears=A(12.5f,21,30,40,48),ReverseTop=11,Radius=A(.40f,.40f),Sockets=S(1.56f,1.56f,1.655f,-1.435f,.40f),
            SpinFrom=30,CatchFrom=12,LockPre=A(0,250,0),LockPull=A(0,.6f,0),LockCoast=A(0,.5f,0)};
    }
}
