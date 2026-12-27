using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Rally driving (part "drive" of Rally21.cs): the rally cars' rows, pedals, turbo, differentials, bump stops, tyres on the
// stage soils for every car, the worn line, the wheel contacts for the other parts, spray, mud and hanging dust.
// The formulas are those of the twin Vehicles13/Vehicle.cs: change both together.
namespace Amherst
{
    public sealed partial class Pad16Host
    {
        // The pad last read, for the two triggers apart.
        internal Gamepad PadDrive21=>pad16ReadId>=0?InputSystem.GetDeviceById(pad16ReadId) as Gamepad:null;
    }

    public sealed partial class Homecoming
    {
        // ---- the rows ----
        VehicleTable[] rowsDrive21;
        void KeyDrive21(ref int key){
            if(Rally21.On&&!tune18Off&&street13Other&&!walking&&Rally21.Is(Body21))key=Body21;
        }
        // The numbers of the car from Rally21Rows, the axles and wheels of the body that is shown.
        VehicleTable RowDrive21(int body){
            rowsDrive21??=new VehicleTable[3];
            int i=body-Rally21.Pippin;
            if(rowsDrive21[i]!=null)return rowsDrive21[i];
            var kind=i==0?Rally21Rows.Pippin:i==1?Rally21Rows.Vetta:Rally21Rows.Quabbin;
            var row=kind.Copy();
            var axle=town.Axles18(Rally21.Shown(body));       // radius, half track, front, back
            row.Radius=new[]{axle.x,axle.x};
            row.Sockets=new Vec[4];
            for(int w=0;w<4;w++)row.Sockets[w]=new Vec((w%2==0?1:-1)*axle.y,axle.x,w<2?axle.z:axle.w);
            float share=Mathf.InverseLerp(kind.Sockets[2].Z,kind.Sockets[0].Z,kind.Com.Z);
            row.Com=new Vec(0,kind.Com.Y,Mathf.Lerp(axle.w,axle.z,share));
            return rowsDrive21[i]=row;
        }
        bool RallyDrive21=>tune18.Rally&&Drive10On;

        // ---- pedals: brake and throttle at once (left foot) ----
        float footDrive21,boostDrive21;
        void PedalsDrive21(ref float gas){
            footDrive21=0;
            if(!RallyDrive21||coop16Menu)return;
            float u=motoring?Vector3.Dot(chassis.linearVelocity,chassis.rotation*Vector3.forward):0;
            if(u<-.5f)return;
            if((Held(Key.W)||Held(Key.UpArrow))&&(Held(Key.S)||Held(Key.DownArrow))){gas=1;footDrive21=1;}
            else FootDrive21(ref gas);
            // The damage and the fades of the rally count for this throttle too.
            if(footDrive21>0){float none=0;Pedals21(ref gas,ref none);}
        }
        void FootDrive21(ref float gas){
            var pad=Pad16.On?Pad16.Host.PadDrive21:null;
            if(pad==null||!pad.added)return;
            float left=pad.leftTrigger.ReadValue(),right=pad.rightTrigger.ReadValue();
            if(left>.06f&&right>.06f){gas=Mathf.Clamp01((right-.06f)/.94f);footDrive21=Mathf.Clamp01((left-.06f)/.94f);}
        }

        // ---- engine: wheelspin, turbo, centre differential on the handbrake ----
        // Road speed as the driven wheels have it: for the power limit, the revs and the gear.
        float DrivenDrive21(float v){
            if(!RallyDrive21||!motoring)return v;
            var row=tune18;float sum=0,share=0;
            for(int i=0;i<4;i++){float d=row.Drive[i>>1];sum+=Mathf.Abs(drive10Wheels[i].omega)*row.Radius[i>>1]*d;share+=d;}
            return share>0?sum/share:v;
        }
        void ShiftDrive21(ref float v,ref float wait){
            if(!RallyDrive21)return;
            v=Mathf.Max(v,DrivenDrive21(v));wait=tune18.ShiftGap;
        }
        void TorqueDrive21(bool handbrake,ref float torque){
            var row=tune18;
            if(!RallyDrive21){boostDrive21=0;return;}
            if(row.TurboShare>0){
                float to=Mathf.Clamp01(throttle)*Mathf.InverseLerp(row.TurboFrom,row.TurboFull,rpm/row.Redline);
                boostDrive21+=(to-boostDrive21)*Mathf.Clamp01(Step/(to>boostDrive21?row.TurboUp:row.TurboDown));
                if(torque>0)torque*=1-row.TurboShare*(1-boostDrive21);
            }
            var top=Gears.top;
            if(gear>0&&torque>0){float most=top[Mathf.Min(gear,top.Length)-1];torque*=Mathf.Clamp01((most*1.02f-DrivenDrive21(0))/(most*.05f));}
            // Four-wheel drive: the centre opens and the engine eases. Rear drive: eased enough for the rears to lock.
            if(handbrake)torque*=row.Drive[0]>0?row.Drive[1]>0?.6f:1:.5f;
        }

        // Keys: the foot eases while they steer (Rally21Rows.Press). The pad's trigger stays as it is pressed.
        float easeDrive21=1;
        readonly float[] peakDrive21={1,1,1,1};
        void BrakeDrive21(bool slowing,float turn,ref float brake){
            bool keys=Held(Key.S)||Held(Key.DownArrow);
            if(!RallyDrive21||!keys){easeDrive21=1;return;}
            if(!slowing&&footDrive21<=0){easeDrive21=.3f;return;}
            float front=0;
            for(int i=0;i<2;i++)front=Mathf.Max(front,-drive10Wheels[i].slip.x/Mathf.Max(.01f,peakDrive21[i]));
            easeDrive21=Rally21Rows.Press(easeDrive21,front,turn,Step);
            if(slowing)brake*=easeDrive21;
        }

        // ---- per wheel ----
        readonly float[] diffDrive21=new float[4],extDrive21={-1,-1,-1,-1};
        // How far the car is in a slide, for the centre differential that opens to the rear.
        float SlidingDrive21=>tune18.SlideFront>0?Mathf.Clamp01((Mathf.Abs(Drive10Slide())-4)/8):0;
        float ShareDrive21(int axle){
            var row=tune18;float share=row.Drive[axle];
            if(!RallyDrive21||row.SlideFront<=0)return share;
            return Mathf.Lerp(share,axle==0?row.SlideFront:row.Drive[0]+row.Drive[1]-row.SlideFront,SlidingDrive21);
        }
        // Limited slip in both axles and between them: torque from the faster side to the slower.
        void DiffsDrive21(float torque,bool handbrake){
            for(int i=0;i<4;i++)diffDrive21[i]=0;
            if(!RallyDrive21)return;
            var row=tune18;float radius=row.Radius[0];
            for(int d=0;d<3;d++){
                if(d<2&&row.LockPre[d]+row.LockPull[d]+row.LockCoast[d]<=0)continue;
                if(d==2&&(row.LockPre[2]<=0||handbrake))continue;
                int a=d==1?1:0;
                float diff,inertia=.5f*row.WheelMass[a]*row.Radius[a]*row.Radius[a]+row.AxleInertia[a];
                if(d<2)diff=drive10Wheels[2*d].omega-drive10Wheels[2*d+1].omega;
                else diff=.5f*(drive10Wheels[0].omega+drive10Wheels[1].omega-(drive10Wheels[2].omega+drive10Wheels[3].omega)*row.Radius[1]/radius);
                float through=d<2?Mathf.Abs(torque)*row.Drive[d]*2:Mathf.Abs(torque)*4;
                float cap=row.LockPre[d]+(throttle>.05f?row.LockPull[d]:row.LockCoast[d])*through;
                if(d==2)cap=Mathf.Lerp(cap,20,SlidingDrive21);
                float m=Mathf.Clamp(diff*.4f*inertia/Step,-cap*.5f,cap*.5f);
                if(d<2){diffDrive21[2*d]-=m;diffDrive21[2*d+1]+=m;}
                else{diffDrive21[0]-=m*.5f;diffDrive21[1]-=m*.5f;diffDrive21[2]+=m*.5f;diffDrive21[3]+=m*.5f;}
            }
        }
        void WheelDrive21(int i,ref float drive,ref float demand){
            if(!RallyDrive21)return;
            drive+=diffDrive21[i];
            demand+=footDrive21*easeDrive21*tune18.Brake*tune18.BrakeShare[i>>1];
        }
        // The countdown: the car stays where it is, the engine may rev.
        void HeldDrive21(ref float drive,ref float demand){
            if(!Rally21.Held)return;
            drive=0;demand=tune18.Brake*2;
            var v=chassis.linearVelocity;chassis.linearVelocity=new Vector3(0,v.y,0);
        }
        // The last 50 mm of spring travel stiffen: a landing does not go straight into the stop.
        float BumpDrive21(int i,WheelCollider tire,in WheelHit hit,bool grounded){
            if(!grounded||!RallyDrive21){extDrive21[i]=-1;return 0;}
            var row=tune18;const float zone=.05f;
            float ext=tire.suspensionDistance-Drive10Travel(tire,in hit),was=extDrive21[i];extDrive21[i]=ext;
            if(ext>=zone)return 0;
            float deep=zone-ext,spring=row.Spring[i>>1],force=spring*row.StopRate*deep*deep/zone;
            float rate=was<0?0:(was-ext)/Step;
            if(rate<0)force+=row.Damper[i>>1]*rate*.3f*(1-Mathf.Max(0,ext)/zone);
            return Mathf.Clamp(force,0,row.LoadMax);
        }

        // ---- the ground under a wheel ----
        Rally21Ground underDrive21;
        readonly Rally21Ground[] groundDrive21=new Rally21Ground[4];
        bool UnderDrive21(Vector3 at,out Drive10Surface surface){
            surface=Drive10Surface.Gravel;
            if(!Rally21.On||!town.Rally21Drawn(new Vector2(at.x,-at.z),out underDrive21)){underDrive21=default;underDrive21.stage=-1;return false;}
            if(underDrive21.soil==Rally21Soil.Mud)surface=Drive10Surface.Mud;
            return true;
        }
        void TyreDrive21(int i,in Drive10Wheel w,ref float grip,ref float peak,ref float shape,ref float rolling,out float plough,out bool knob,out float tail){
            plough=0;tail=0;
            var under=underDrive21;
            if(under.soil==Rally21Soil.None)under.stage=-1;
            underDrive21=default;underDrive21.stage=-1;
            groundDrive21[i]=under;
            knob=RallyDrive21;
            float v=chassis.linearVelocity.magnitude,loose=.4f,rut=0;
            if(under.stage>=0){
                loose=WornDrive21(in under,Mathf.Abs(w.vx)*Step,out rut);
                groundDrive21[i].loose=loose;
                var s=Rally21.Surface(knob?Body21:-1,under.soil,loose,drive10Wetness);
                grip=s.grip;peak=s.peak;shape=s.shape;rolling=s.rolling+.01f*rut;plough=s.plough+.06f*rut;tail=s.tail;
                if(knob)grip*=Mathf.Clamp(1.03f-.0022f*v,.94f,1.03f);
            }else if(knob){
                Tyre.Knob((Ground)(int)w.surface,drive10Wetness,loose,v,out grip,out peak,out shape,out rolling,out plough);
                tail=w.surface==Drive10Surface.Asphalt?.22f:w.surface==Drive10Surface.Mud?.02f:Mathf.Lerp(.12f,.04f,loose);
            }
            peakDrive21[i]=tune18.PeakX*peak;
        }
        // The earth in front of a wheel that slides sideways or is slowed pushes back.
        void PloughDrive21(float plough,in Drive10Wheel w,float radius,Vector3 forward,Vector3 right,Vector3 at,float height){
            float skid=Mathf.Max(0,Mathf.Abs(w.vx)-Mathf.Abs(w.omega)*radius)*Mathf.Sign(w.vx);
            chassis.AddForceAtPosition(forward*(-plough*w.load*Mathf.Clamp(skid/5,-1,1)),at);
            chassis.AddForceAtPosition(right*(-plough*w.load*Mathf.Clamp(w.vy/5,-1,1)),at+chassis.rotation*Vector3.up*height);
        }

        // ---- the worn line: per stage, kept for the session ----
        // Cells of 4 m along and .9 m across. swept: change of looseness. passed: metres of tyre over the cell.
        const int WearAcross21=14;
        static float[][] sweptDrive21,passedDrive21;
        float WornDrive21(in Rally21Ground g,float rolled,out float rut){
            sweptDrive21??=new float[Rally21.Stages.Length][];passedDrive21??=new float[Rally21.Stages.Length][];
            var swept=sweptDrive21[g.stage];
            if(swept==null){
                int n=((int)(Rally21.Stages[g.stage].length/4)+2)*WearAcross21;
                swept=sweptDrive21[g.stage]=new float[n];passedDrive21[g.stage]=new float[n];
            }
            var passed=passedDrive21[g.stage];
            int row=Mathf.Max(0,(int)(g.along/4))*WearAcross21,col=Mathf.Clamp(Mathf.FloorToInt(g.across/.9f)+WearAcross21/2,0,WearAcross21-1);
            int k=Mathf.Min(row+col,swept.Length-1);
            float loose=Mathf.Clamp01(g.loose+swept[k]);
            // Ruts come late, after about three passes.
            rut=Mathf.Clamp01((passed[k]-14)/12);
            if(rolled>0){
                passed[k]+=rolled;
                swept[k]=Mathf.Max(-.35f,swept[k]-.015f*rolled);
                if(col>0)swept[k-1]=Mathf.Min(.25f,swept[k-1]+.004f*rolled);
                if(col<WearAcross21-1&&k+1<swept.Length)swept[k+1]=Mathf.Min(.25f,swept[k+1]+.004f*rolled);
            }
            return loose;
        }

        // ---- the contacts for the other parts ----
        float airDrive21,fallDrive21;
        void ContactsDrive21(){
            if(!Rally21.WheelsOwned)return;
            bool all=true,none=true;
            for(int i=0;i<4;i++){
                ref var w=ref drive10Wheels[i];ref var c=ref Rally21.Wheels[i];
                bool was=c.grounded;var soil=c.ground.soil;
                c.wheel=i;c.grounded=w.grounded;
                if(w.grounded){
                    none=false;
                    c.point=w.point;c.normal=w.normal;c.forward=w.forward;c.load=w.load;c.slide=w.slideSpeed;c.power=w.power;
                    c.spin=w.omega*tires[i].radius-w.vx;
                    c.ground=groundDrive21[i];if(c.ground.soil==Rally21Soil.None)c.ground.stage=-1;
                    if(!was||c.ground.soil!=soil)Rally21.Touch(in c);
                }else{c.load=c.slide=c.spin=c.power=0;all=false;}
            }
            if(none){airDrive21+=Step;fallDrive21=Mathf.Max(fallDrive21,-chassis.linearVelocity.y);}
            else if(all){
                if(airDrive21>.2f)Rally21.Land(airDrive21,fallDrive21);
                airDrive21=fallDrive21=0;
            }
        }
        void LiftedDrive21(){
            airDrive21=fallDrive21=0;
            for(int i=0;i<4;i++){
                ref var c=ref Rally21.Wheels[i];
                c.grounded=false;c.load=c.slide=c.spin=c.power=0;
            }
        }

        // ---- spray, mud and dust ----
        // Own pools beside Drive10Fx: dust that hangs for seconds, and chips and clods that fly and fall.
        const int DustDrive21=360,ChipsDrive21=320;
        struct BitDrive21{public Vector3 at,velocity;public float life,span,size,alpha;public bool mud;}
        readonly BitDrive21[] bitsDrive21=new BitDrive21[DustDrive21+ChipsDrive21];
        readonly float[] owedDrive21=new float[5];
        Drive10Vertex[] cardsDrive21;
        Mesh meshDrive21;
        int dustNextDrive21,chipNextDrive21,aliveDrive21;

        void AddBitDrive21(bool dust,Vector3 at,Vector3 velocity,float size,float span,float alpha,bool mud){
            int i=dust?(dustNextDrive21=(dustNextDrive21+1)%DustDrive21):DustDrive21+(chipNextDrive21=(chipNextDrive21+1)%ChipsDrive21);
            bitsDrive21[i]=new BitDrive21{at=at,velocity=velocity,life=span,span=span,size=size,alpha=alpha,mud=mud};
        }
        void SprayDrive21(float dt){
            var carried=chassis.linearVelocity;float v=carried.magnitude,dry=1-.85f*drive10Wetness;
            // Everyone throws stones on gravel; the long plume belongs to the rally.
            bool rally=RallyDrive21||Rally21.Running>=0;
            int rear=-1;float wild=0;               // how hard the wheels dig: a slide smokes
            for(int i=0;i<4;i++){
                ref var w=ref drive10Wheels[i];
                if(!w.grounded||w.surface!=Drive10Surface.Gravel&&w.surface!=Drive10Surface.Mud)continue;
                bool mud=w.surface==Drive10Surface.Mud;
                if(i>=2&&!mud)rear=i;
                float spin=w.omega*tires[i].radius-w.vx;
                float stir=Mathf.Clamp01((Mathf.Abs(spin)-1)/6)+Mathf.Clamp01((w.slideSpeed-2)/8)+Mathf.Clamp01((v-6)/30)*(mud?.6f:.3f);
                if(!mud)wild=Mathf.Max(wild,Mathf.Clamp01(stir-.2f));
                owedDrive21[i]=Mathf.Min(owedDrive21[i]+(rally?38:16)*stir*dt,3);
                while(owedDrive21[i]>=1){
                    owedDrive21[i]-=1;
                    var scatter=new Vector3(Drive10Random()-.5f,Drive10Random(),Drive10Random()-.5f);
                    var thrown=carried*.5f-w.forward*Mathf.Clamp(spin,-10,10)*.45f+w.right*((i&1)==0?1:-1)*Drive10Random()+
                        Vector3.up*(1+Drive10Random()*(mud?2.4f:1.8f))+scatter*1.6f;
                    AddBitDrive21(false,w.point+Vector3.up*.08f+scatter*.15f,thrown,(mud?.05f:.018f)*(.6f+Drive10Random()),
                        mud?.8f:.65f,.9f,mud);
                }
            }
            if(rear<0||v<4){owedDrive21[4]=0;return;}
            owedDrive21[4]=Mathf.Min(owedDrive21[4]+v*dt/1.6f,4);
            while(owedDrive21[4]>=1){
                owedDrive21[4]-=1;
                var at=(drive10Wheels[2].grounded&&drive10Wheels[3].grounded?(drive10Wheels[2].point+drive10Wheels[3].point)*.5f:drive10Wheels[rear].point)
                    -carried*(owedDrive21[4]*1.6f/Mathf.Max(v,1));
                var scatter=new Vector3(Drive10Random()-.5f,Drive10Random()*.5f,Drive10Random()-.5f);
                AddBitDrive21(true,at+Vector3.up*.35f+scatter,carried*.07f+Vector3.up*.35f+scatter,.7f+.4f*Drive10Random(),rally?8:2.2f,
                    (rally?.3f+.16f*wild:.12f)*dry*Mathf.Clamp01((v-4)/12),false);
            }
        }
        void DrawDrive21(float dt){
            if(cardsDrive21==null){
                cardsDrive21=new Drive10Vertex[(DustDrive21+ChipsDrive21)*4];
                meshDrive21=Drive10Mesh("Rally dust and spray",DustDrive21+ChipsDrive21);
            }
            var eye=lens.transform.position;
            var right=lens.transform.right;var up=lens.transform.up;
            float fog=Valley.FogDensity*.6f,light=Mathf.Lerp(1,.1f,Mathf.Clamp01(Valley.Night));
            aliveDrive21=0;
            for(int k=0;k<bitsDrive21.Length;k++){
                ref var bit=ref bitsDrive21[k];
                if(bit.life<=0)continue;
                bit.life-=dt;
                if(bit.life<=0)continue;
                bool dust=k<DustDrive21;
                if(dust)bit.velocity*=Mathf.Exp(-dt*1.4f);else bit.velocity.y-=9.81f*dt;
                bit.at+=bit.velocity*dt;
                float age=1-bit.life/bit.span;
                float size=dust?bit.size*(1+3.5f*Mathf.Sqrt(age)):bit.size;
                float alpha=dust?bit.alpha*Mathf.Clamp01(age*20)*(1-age):bit.alpha*Mathf.Clamp01(bit.life*6);
                float far=Vector3.Distance(eye,bit.at);
                var tint=(dust?new Color(.60f,.53f,.42f):bit.mud?new Color(.13f,.085f,.05f):new Color(.36f,.33f,.28f))*light;
                tint.a=alpha*Mathf.Clamp01((far-1.5f)*(dust?.25f:.6f))*Mathf.Exp(-far*fog);
                float angle=k*2.4f;
                var x=(right*Mathf.Cos(angle)+up*Mathf.Sin(angle))*size;
                var y=(up*Mathf.Cos(angle)-right*Mathf.Sin(angle))*size;
                // A chip is small: its whole card is the middle of the soft puff, so that it reads as solid.
                Vector2 low=dust?Vector2.zero:new Vector2(.3f,.3f),high=dust?Vector2.one:new Vector2(.7f,.7f);
                int at=aliveDrive21++*4;
                cardsDrive21[at]=new Drive10Vertex{at=bit.at-x-y,tint=tint,uv=low};
                cardsDrive21[at+1]=new Drive10Vertex{at=bit.at+x-y,tint=tint,uv=new Vector2(high.x,low.y)};
                cardsDrive21[at+2]=new Drive10Vertex{at=bit.at-x+y,tint=tint,uv=new Vector2(low.x,high.y)};
                cardsDrive21[at+3]=new Drive10Vertex{at=bit.at+x+y,tint=tint,uv=high};
            }
            Drive10Upload(meshDrive21,drive10Ink,cardsDrive21,aliveDrive21,new Bounds(eye,Vector3.one*900));
        }

        // ---- the host's calls ----
        partial void DriveStart21(){Rally21.WheelsOwned=Drive10On;}
        partial void DriveTick21(float dt){
            if(Rally21.WheelsOwned&&(!motoring||walking))LiftedDrive21();
        }
        partial void DriveLate21(float dt){
            if(!Drive10On||Valley.Classic||tires[0]==null||Valley.Off("puffs")||!Drive10FxReady())return;
            if(motoring&&!walking&&dt>0)SprayDrive21(dt);
            DrawDrive21(dt);
        }
        partial void DriveReset21(){
            boostDrive21=footDrive21=0;
            for(int i=0;i<bitsDrive21.Length;i++)bitsDrive21[i].life=0;
            LiftedDrive21();
        }
        partial void DriveDispose21(){
            DriveReset21();
            if(meshDrive21)Destroy(meshDrive21);
            meshDrive21=null;cardsDrive21=null;rowsDrive21=null;
        }
        // Move a car that is being driven without parking it first. Far away PutBack21 parks it instead: the ground there has to
        // be streamed before the wheels can stand on it.
        partial void PutBack21Drive(Vector2 map,float bearing,float speed,ref bool done){
            boostDrive21=footDrive21=0;LiftedDrive21();
            var top=Gears.top;
            gear=1;while(gear<top.Length&&speed>top[gear-1]*.8f)gear++;
            shiftAge=9;shiftCut=0;
            if(!motoring||(map-player).sqrMagnitude>150*150)return;
            var turn=data.spans.Rotation(map,bearing,null);
            var at=data.spans.Position(map,null,.03f);
            chassis.position=at;chassis.rotation=turn;
            chassis.transform.SetPositionAndRotation(at,turn);
            chassis.linearVelocity=turn*Vector3.forward*speed;chassis.angularVelocity=Vector3.zero;
            Physics.SyncTransforms();
            Drive10Rest();
            for(int i=0;i<4;i++)extDrive21[i]=-1;
            player=lastPose=map;floor=null;heading=bodyAngle=yaw=bearing;gaze=pitch=0;this.speed=speed;
            steering=steerDegrees=throttle=reverseDelay=0;braking=false;
            crash8Safe=at;crash8SafeTurn=turn;crash8Flipped=0;crash8Told=false;smooth19Kept=false;
            done=true;
        }
    }
}
