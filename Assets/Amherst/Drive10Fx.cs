#if AMHERST_TESTS
using System.Diagnostics;
#endif
using UnityEngine;

namespace Amherst
{
    // Skid marks, tyre smoke, dust and spray from the real slip of each wheel.
    public sealed partial class Homecoming
    {
        // Twelve local emitters, then four tire smoke slots per peer.
        readonly float[] drive10Owed=new float[12+4*Net16.Net16Session.MaxPeers];
        int decals491,puffs491;
        int drive10Seed;
#if AMHERST_TESTS
        long drive10LateTicks,drive10LateWorst;int drive10LateCount;
#endif

        // Slip speed already includes tread spin and sideways motion in m/s.
        // Heat builds over about half a second. No current scrub means no new rubber.
        static void Rubber491(ref Drive10Wheel w,float heat,float wet){
            float scrub=Mathf.InverseLerp(1.6f,6,w.slideSpeed)*Mathf.Clamp01(w.load/3400);
            w.heat491=Mathf.Clamp01(heat+Step*(scrub>0?2*scrub:-3));
            float rubber=scrub*(.35f+.65f*w.heat491)*(1-.7f*wet);
            w.rubber491=rubber<.04f?0:rubber;
        }
        static float Width491(float strength)=>.115f+.055f*strength;

        void Drive10Mark(){
            if(Valley.Headless||!Marks18.Live)return;
            for(int i=0;i<4;i++){
                ref var w=ref drive10Wheels[i];
                float strength=0;
                if(w.grounded){
                    bool soft=w.surface!=Drive10Surface.Asphalt;
                    float speedOver=Mathf.Abs(w.vx)+Mathf.Abs(w.vy);
                    float slid=Mathf.Clamp01((w.slideSpeed-1.4f)/5)*Mathf.Clamp01(w.load/2500);
                    if(!soft)strength=Mathf.Sqrt(w.rubber491);
                    else if(w.surface==Drive10Surface.Grass)strength=Mathf.Max(slid*1.4f,speedOver>2?.16f:0);
                    else if(w.surface==Drive10Surface.Mud)strength=Mathf.Max(slid*1.6f,speedOver>1?.3f:0);
                    else strength=Mathf.Max(slid,speedOver>2?.14f:0);
                }
                if(strength<=0){Marks18.Lift(i);continue;}
                var at=w.point+Burnout20Scrub(in w.forward);
                int kind=w.surface==Drive10Surface.Asphalt?0:w.surface==Drive10Surface.Grass||w.surface==Drive10Surface.Mud?1:2;
                float half=Width491(strength);
                if(kind!=0){
                    float speedOver=Mathf.Sqrt(w.vx*w.vx+w.vy*w.vy);
                    half=speedOver>1?Mathf.Lerp(.115f,.19f,1-Mathf.Abs(w.vx)/speedOver):.115f;
                }
                if(Marks18.Slide(i,at,w.normal,half,kind,strength)&&kind==0)decals491++;
            }
        }
        float Drive10Random()=>Valley.Hash01(++drive10Seed,41);
        void Drive10Emit(int kind,int wheel,float rate,float dt,Vector3 at,Vector3 velocity,float size,float life,float alpha){
            if(kind==0&&season22!=null)velocity+=Season22.Wind*.56f;
            int slot=kind*4+wheel;
            drive10Owed[slot]=Mathf.Min(drive10Owed[slot]+rate*dt,3);
            while(drive10Owed[slot]>=1){
                drive10Owed[slot]-=1;
                if(kind==0&&wheel<4)puffs491++;
                var scatter=new Vector3(Drive10Random()-.5f,Drive10Random()*.6f,Drive10Random()-.5f);
                kitSpray18.Tyre(kind,at+scatter*.2f,velocity+scatter*1.3f,size*(.7f+.6f*Drive10Random()),life,alpha);
            }
        }
        void Drive10Late(float dt){
            if(Valley.Headless||tires[0]==null)return;
#if AMHERST_TESTS
            long began=Stopwatch.GetTimestamp();
#endif
            bool live=motoring&&!walking;
            // The sound and the other systems read the real slip.
            if(live)for(int i=0;i<4;i++){
                ref var w=ref drive10Wheels[i];
                if(!w.grounded)continue;
                float quiet=Mathf.Clamp01((w.slideSpeed-1)/1.2f);    // no squeal from a tyre that barely moves
                Valley.WheelSlipForward[i]=w.slip.x*quiet;Valley.WheelSlipSide[i]=w.slip.y*quiet;
                Valley.WheelSlip[i]=Mathf.Sqrt(w.slip.x*w.slip.x+w.slip.y*w.slip.y)*quiet;
            }
            if(OnSpray18&&live&&dt>0)Drive10Sources(dt);
            if(coop16On&&dt>0)foreach(var g in coop16Guests)GuestRubber491(g,dt);
            if(OnSpray18)TyreFrameSpray18(dt);
#if AMHERST_TESTS
            long spent=Stopwatch.GetTimestamp()-began;
            drive10LateTicks+=spent;drive10LateCount++;if(drive10LateCount>30&&spent>drive10LateWorst)drive10LateWorst=spent;
#endif
        }
        // Rubber controls the trail. Local smoke also requires slip speed and dissipated power.
        static float SlideHeat491(in Drive10Wheel w){
            float heat=Mathf.InverseLerp(18000,54000,w.power)*Mathf.InverseLerp(3.5f,8f,w.slideSpeed);
            return Mathf.Min(w.rubber491,heat);
        }
        void SlideSmoke491(int slot,float dt,Vector3 at,Vector3 velocity,Vector3 outward,float strength,float wet,bool guest=false){
            float heat=strength*(1-wet);
            if(heat<=0){drive10Owed[slot]=0;return;}
            // Remote wheels carry a four-bit rubber level and have a lower emission budget.
            Drive10Emit(0,slot,(guest?10:14)*heat,dt,at+outward*.12f,velocity+outward*(1.8f*heat)-Vector3.up*.65f,
                guest?.28f:.18f+.14f*heat,guest?1f:.55f+.48f*heat,guest?.12f:.055f+.1f*heat);
        }
        void LiftGuest491(Coop16Guest g){
            if(!g.drawing491)return;
            for(int k=0;k<4;k++){
                int wheel=4+4*g.coop29Id+k;
                Marks18.Lift(wheel);
                drive10Owed[wheel+8]=0;
            }
            g.drawing491=false;
        }
        void GuestRubber491(Coop16Guest g,float dt){
            int bits=g.heard&&Coop16Now-g.last<.35&&(g.map-player).sqrMagnitude<100*100?g.rubber491:0;
            int first=4+4*g.coop29Id;
            if(bits==0){LiftGuest491(g);return;}
            g.drawing491=true;
            bool other=(g.flags&F16Other)!=0;
            int shape=other?g.type:g.shape78;
            var axle=shape>=0?town.Axles18(shape):default;
            var turn=Quaternion.Euler(g.pitch,g.yaw*Mathf.Rad2Deg,g.roll);
            var forward=turn*Vector3.forward;
            var normal=turn*Vector3.up;
            float lift=other?g.takenLift:g.lift;
            for(int k=0;k<4;k++){
                int level=(bits>>(4*k))&15;
                int wheel=first+k,slot=wheel+8;
                if(level==0){Marks18.Lift(wheel);drive10Owed[slot]=0;continue;}
                float sign=k%2==0?1:-1;
                var hub=shape>=0?new Vector3(sign*axle.y,0,k<2?axle.z:axle.w):
                    (g.flags&F16Coupe)!=0?sockets[k]:Original(k);
                hub.y=-lift;
                var at=g.at+turn*hub;
                float strength=Mathf.Sqrt(Mathf.Min(1,level/14f));
                if(Marks18.Live)Marks18.Slide(wheel,at,normal,Width491(strength),0,strength);
                if(!OnSpray18)continue;
                var outward=turn*Vector3.right*sign;
                var velocity=forward*(g.speed*.12f)+Vector3.up*.5f;
                if(level==15)Drive10Emit(0,slot,10,dt,at+outward*.25f+normal*.12f,
                    outward*2.5f-forward*4-Vector3.up*.7f,.28f,1f,.12f);
                else SlideSmoke491(slot,dt,at+normal*.18f,velocity,outward,level/14f,Valley.Wet,guest:true);
            }
        }
        void Drive10Sources(float dt){
            var carried=chassis.linearVelocity;
            float v=carried.magnitude;
            for(int i=0;i<4;i++){
                ref var w=ref drive10Wheels[i];
                if(!w.grounded)continue;
                var at=w.point+w.normal*.18f;
                float spin=w.omega*tires[i].radius-w.vx;
                // Spun-up rubber is thrown back, a sliding tyre's smoke stays behind it.
                var thrown=carried*.12f-w.forward*Mathf.Clamp(spin,-6,6)*.25f+Vector3.up*.5f;
                // A wheel in a burnout has its smoke or dust from Burnout20.cs already.
                bool served=burnout20Mode!=0&&w.slideSpeed>=2.5f;
                if(w.surface==Drive10Surface.Asphalt){
                    if(!served)SlideSmoke491(i,dt,at,thrown,w.right*(i%2==0?1:-1),SlideHeat491(in w),drive10Wetness);
                    if(!served&&drive10Wetness>.3f&&v>7&&i>=2)
                        Drive10Emit(2,i,Mathf.Min(34,v*1.4f),dt,at-w.forward*.35f,carried*.45f+Vector3.up*(.6f+v*.04f),.22f,.55f,.2f*drive10Wetness);
                }else if(!served&&w.surface!=Drive10Surface.Mud){          // mud raises no dust (Rally21Drive throws clods)
                    float stir=Mathf.Clamp01((v-3)/15)+Mathf.Clamp01((w.slideSpeed-1)/5);
                    float dry=1-.85f*drive10Wetness;
                    if(stir>.05f)Drive10Emit(1,i,(w.surface==Drive10Surface.Grass?3:10)*stir,dt,at,thrown+carried*.15f,.35f,1.2f,
                        (w.surface==Drive10Surface.Grass?.18f:.34f)*dry);
                }
            }
        }
        void Drive10Dispose(){
            if(Valley.Headless||!Marks18.Live)return;
            for(int i=0;i<4;i++)Marks18.Lift(i);
        }
    }
}
