using UnityEngine;
using T=Amherst.Lake27Table;

namespace Amherst
{
    // What water, motor and wind do to the aluminium boat, as forces at points of the hull. Unity's Rigidbody moves it.
    // Unity 6000.7 has no buoyancy for URP ("not documented": the Physics and URP manuals name none; the Water System with
    // its height queries belongs to HDRP), so the 50 patches of the hull are pushed one by one with AddForceAtPosition.
    interface ILake27Push{void At(Vector3 force,Vector3 point);void Turn(Vector3 torque);}
    struct Lake27Order
    {
        public float throttle,steer;        // 0 to 1; degrees, above zero turns the boat to the right
        public int gear;                    // 1 ahead, 0 neutral, -1 astern
        public bool running;
        public Vector3 wind;
    }
    struct Lake27Place{public Vector3 at,centre,velocity,spin;public Quaternion turn;public float mass,level;}
    sealed class Lake27Hull
    {
        const float Rho=1000,G=9.81f;
        internal float Rpm,Thrust,Wet,Speed,Tilt;        // Tilt: degrees the motor is kicked up over shallow ground
        Vector3 sum;

        // Mass, centre and inertia with so many kilograms on the seat (the person's weight sits 0.18 m above it).
        internal static void Load(float person,out float mass,out Vector3 centre,out Vector3 inertia){
            mass=0;centre=default;
            foreach(var m in T.Mass){mass+=m.w;centre+=(Vector3)m*m.w;}
            var seat=T.Seat+Vector3.up*.18f;
            mass+=person;centre=(centre+seat*person)/mass;
            inertia=T.HullSpin*T.Mass[0].w;
            foreach(var m in T.Mass)inertia+=About((Vector3)m-centre,m.w);
            if(person>0)inertia+=About(seat-centre,person)+Vector3.one*(person*.8f*.8f/12);
        }
        static Vector3 About(Vector3 r,float kg)=>new Vector3(r.y*r.y+r.z*r.z,r.x*r.x+r.z*r.z,r.x*r.x+r.y*r.y)*kg;
        // Water that swings along makes the wet boat slower to turn.
        internal Vector3 Spin(Vector3 inertia)=>Vector3.Scale(inertia,Vector3.one+T.AddedSpin*Mathf.Clamp01(Wet/.35f));

        void Push(ILake27Push to,Vector3 force,Vector3 at){sum+=force;to.At(force,at);}

        // One physics step. "clear": metres of water under the propeller's lower blade tip.
        internal void Step(in Lake27Place p,in Lake27Order order,float clear,float dt,ILake27Push to){
            Vector3 right=p.turn*Vector3.right,up=p.turn*Vector3.up,fore=p.turn*Vector3.forward;
            float speed=p.velocity.magnitude,ahead=Vector3.Dot(p.velocity,fore);
            Speed=ahead;sum=default;
            Push(to,Vector3.down*(p.mass*G),p.centre);
            float g=Mathf.Clamp01((speed-T.VPlane0)/(T.VPlane1-T.VPlane0)),lift=T.CLow+(T.CPlane-T.CLow)*g*g*(3-2*g);
            float wet=0,area=0;
            foreach(var q in T.Hull){
                var at=p.at+p.turn*q.at;var n=p.turn*q.normal;
                area+=q.area;
                float d=p.level-at.y,k=q.soft*Mathf.Sqrt(Mathf.Max(0,1-n.y*n.y))+1e-4f;
                d=d>k?d:d>-k?(d+k)*(d+k)/(4*k):0;
                if(d<=0)continue;
                float e=Mathf.Clamp01(d/.05f);wet+=q.area*e;
                var u=p.velocity+Vector3.Cross(p.spin,at-p.centre);
                float pace=u.magnitude,into=Vector3.Dot(u,n);
                // At rest the water carries; moving, it presses on the skin and rubs along it.
                float press=Mathf.Max(e*.5f*Rho*(lift*pace*into+T.CDamp*(into-Vector3.Dot(p.velocity,n))),-Rho*G*d);
                Push(to,Vector3.up*(-Rho*G*d*q.area*n.y)-n*(press*q.area)-(u-n*into)*(.5f*Rho*T.Cf*pace*q.area*e),at);
            }
            Wet=wet/area;
            float share=Mathf.Clamp01(Wet/.35f);
            if(speed>.3f&&share>0){
                // The bow wave the boat has to climb before it slides.
                float a=(speed-T.VHump)/T.WHump;a=p.mass*G*share*Mathf.Exp(-a*a);
                to.Turn(right*(-T.HumpBow*a*Mathf.Clamp01(ahead/speed)));
                Push(to,new Vector3(p.velocity.x,0,p.velocity.z)*(-T.Hump*a/speed),p.centre);
            }
            foreach(var q in T.Keel){
                var at=p.at+p.turn*q;
                if(at.y>p.level)continue;
                float side=Vector3.Dot(p.velocity+Vector3.Cross(p.spin,at-p.centre),right);
                Push(to,right*(-.5f*Rho*T.KeelArea*(T.KeelLift*Mathf.Abs(ahead)+T.KeelDrag*Mathf.Abs(side))*side),at);
            }
            Motor(p,order,clear,dt,to);
            var air=order.wind-p.velocity;
            float blow=.6f*T.WindCd*new Vector2(air.x,air.z).magnitude;
            Push(to,right*(Vector3.Dot(air,right)*blow*T.WindSide)+fore*(Vector3.Dot(air,fore)*blow*T.WindFront),p.at+up*.45f+fore*.15f);
            // Water carried along makes the boat heavier, differently each way: that share of the sum is taken back.
            var body=new Vector3(Vector3.Dot(sum,right),Vector3.Dot(sum,up),Vector3.Dot(sum,fore));
            for(int i=0;i<3;i++){float w=T.Added[i]*share;body[i]*=w/(1+w);}
            to.At(-(right*body.x+up*body.y+fore*body.z),p.centre);
        }
        void Motor(in Lake27Place p,in Lake27Order order,float clear,float dt,ILake27Push to){
            Tilt=Mathf.MoveTowards(Tilt,clear<.03f?65:clear<.12f?Tilt:0,dt*(clear<.03f?160:60));
            var swing=Quaternion.AngleAxis(-Mathf.Clamp(order.steer,-45,45),Vector3.up);
            var kick=Quaternion.AngleAxis(Tilt,Vector3.right);
            var at=p.at+p.turn*(T.TiltPivot+kick*(T.Pivot+swing*(T.Prop-T.Pivot)-T.TiltPivot));
            Vector3 fore=p.turn*(swing*Vector3.forward),side=p.turn*(swing*Vector3.right);
            float e=Mathf.Clamp01((p.level-at.y+.02f)/.14f);
            var u=p.velocity+Vector3.Cross(p.spin,at-p.centre);
            float along=Vector3.Dot(u,fore),across=Vector3.Dot(u,side);
            Thrust=0;
            if(order.running){
                if(Rpm<300)Rpm=T.Idle;
                var K=T.Torque;int i=0;while(i<K.Length-2&&Rpm>K[i+1].x)i++;
                float full=Mathf.Max(0,Mathf.LerpUnclamped(K[i].y,K[i+1].y,(Rpm-K[i].x)/(K[i+1].x-K[i].x)));
                float open=Mathf.Clamp01(order.throttle)*(order.gear>0?1:order.gear<0?.6f:.35f);
                float torque=full*open-(1-open)*1.6f*Rpm/3000+7*Mathf.Clamp01((T.Idle+150-Rpm)/300),n=Rpm/60/T.Gear,slope=0;
                if(order.gear!=0&&e>0){
                    const float d4=T.PropD*T.PropD*T.PropD*T.PropD;
                    float J=along*order.gear/(Mathf.Max(n,1)*T.PropD);
                    float kt=Mathf.Clamp(T.Kt0*(1-J/T.J0),-.25f,.5f),kq=Mathf.Clamp(T.Kq0*(1-J/T.Jq),.004f,.07f);
                    float load=Rho*kq*n*n*d4*T.PropD*e/(T.Gear*T.GearEff);
                    torque-=load;slope=2*load/Mathf.Max(Rpm*Mathf.PI/30,30);
                    if(Tilt<28)Thrust=Rho*kt*n*n*d4*e*(order.gear>0?1:-.62f);
                }
                Rpm=Mathf.Clamp(Rpm+dt*torque/(T.Inertia+dt*slope)*30/Mathf.PI,0,6400);
            }else Rpm=Mathf.Max(0,Rpm-4000*dt);
            if(Thrust!=0)Push(to,fore*Thrust,at);
            if(e>0)Push(to,side*(-.5f*Rho*T.Skeg*e*T.SkegLift*Mathf.Sqrt(across*across+along*along)*across)+fore*(-.5f*Rho*T.LegDrag*e*Mathf.Abs(along)*along),at);
        }
    }
}
