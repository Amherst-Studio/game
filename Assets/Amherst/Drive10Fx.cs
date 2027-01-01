using System.Diagnostics;
using UnityEngine;

namespace Amherst
{
    // Skid marks, tyre smoke, dust and spray from the real slip of each wheel.
    public sealed partial class Homecoming
    {
        readonly float[] drive10Owed=new float[12];
        const int drive10Laid=0; // Drive10Probe counts legacy mesh quads.
        int drive10Seed;
        long drive10LateTicks,drive10LateWorst;int drive10LateCount;

        void Drive10Mark(){
            if(Valley.Headless||!Marks18.Live)return;
            for(int i=0;i<4;i++){
                ref var w=ref drive10Wheels[i];
                float strength=0;
                if(w.grounded){
                    bool soft=w.surface!=Drive10Surface.Asphalt;
                    float speedOver=Mathf.Abs(w.vx)+Mathf.Abs(w.vy);
                    float slid=Mathf.Clamp01((w.slideSpeed-1.4f)/5)*Mathf.Clamp01(w.load/2500);
                    if(!soft)strength=slid*(1-.7f*drive10Wetness);
                    else if(w.surface==Drive10Surface.Grass)strength=Mathf.Max(slid*1.4f,speedOver>2?.16f:0);
                    else if(w.surface==Drive10Surface.Mud)strength=Mathf.Max(slid*1.6f,speedOver>1?.3f:0);
                    else strength=Mathf.Max(slid,speedOver>2?.14f:0);
                    if(!soft&&strength<.06f)strength=0;
                }
                if(strength<=0){Marks18.Lift(i);continue;}
                var at=w.point+Burnout20Scrub(in w.forward);
                var side=w.right*.115f;
                // Across the direction of travel, so a sideways slide lays a broad band.
                var travel=chassis.GetPointVelocity(w.point);travel=Vector3.ProjectOnPlane(travel,w.normal);
                if(travel.sqrMagnitude>1){
                    var across=Vector3.Cross(w.normal,travel.normalized);
                    float wide=Mathf.Lerp(.115f,.19f,1-Mathf.Abs(Vector3.Dot(travel.normalized,w.forward)));
                    side=across*(Vector3.Dot(across,w.right)<0?-wide:wide);
                }
                Marks18.Slide(i,at,w.normal,side.magnitude,w.surface==Drive10Surface.Asphalt?0:w.surface==Drive10Surface.Grass||w.surface==Drive10Surface.Mud?1:2,strength);
            }
        }
        float Drive10Random()=>Valley.Hash01(++drive10Seed,41);
        void Drive10Emit(int kind,int wheel,float rate,float dt,Vector3 at,Vector3 velocity,float size,float life,float alpha){
            if(kind==0&&season22!=null)velocity+=Season22.Wind*.56f;
            int slot=kind*4+wheel;
            drive10Owed[slot]=Mathf.Min(drive10Owed[slot]+rate*dt,3);
            while(drive10Owed[slot]>=1){
                drive10Owed[slot]-=1;
                var scatter=new Vector3(Drive10Random()-.5f,Drive10Random()*.6f,Drive10Random()-.5f);
                kitSpray18.Tyre(kind,at+scatter*.2f,velocity+scatter*1.3f,size*(.7f+.6f*Drive10Random()),life,alpha);
            }
        }
        void Drive10Late(float dt){
            if(Valley.Headless||tires[0]==null)return;
            long began=Stopwatch.GetTimestamp();
            bool live=motoring&&!walking;
            // The sound and the other systems read the real slip.
            if(live)for(int i=0;i<4;i++){
                ref var w=ref drive10Wheels[i];
                if(!w.grounded)continue;
                float quiet=Mathf.Clamp01((w.slideSpeed-1)/1.2f);    // no squeal from a tyre that barely moves
                Valley.WheelSlipForward[i]=w.slip.x*quiet;Valley.WheelSlipSide[i]=w.slip.y*quiet;
                Valley.WheelSlip[i]=Mathf.Sqrt(w.slip.x*w.slip.x+w.slip.y*w.slip.y)*quiet;
            }
            if(OnSpray18){
                if(live&&dt>0)Drive10Sources(dt);
                if(coop16On&&dt>0)foreach(var g in coop16Guests){
                    if(!g.heard||(g.flags&(F16Smoke1|F16Smoke2))==0||(g.map-player).sqrMagnitude>100*100)continue;
                    // The host sends the smoking axles, brake lamps and road speed.
                    bool standing=(g.flags&F16Braking)!=0&&Mathf.Abs(g.speed)<Burnout20Slow;
                    g.coop29Smoke+=dt*(standing?32:12);
                    if(g.coop29Smoke<1)continue;
                    g.coop29Smoke%=1;
                    var turn=Quaternion.Euler(g.pitch,g.yaw*Mathf.Rad2Deg,g.roll);
                    float lift=(g.flags&F16Other)!=0?g.takenLift:g.lift;
                    for(int k=0;k<4;k++){
                        if((g.flags&(k<2?F16Smoke2:F16Smoke1))==0)continue;
                        var at=g.at+turn*new Vector3(k%2==0?-.79f:.79f,.18f-lift,k<2?1.35f:-1.25f);
                        kitSpray18.Tyre(0,at,turn*Vector3.forward*(g.speed*.12f)+Vector3.up*.5f,
                            standing?.2f:.16f,standing?1.6f:.85f,standing?.16f:.08f);
                    }
                }
                TyreFrameSpray18(dt);
            }
            long spent=Stopwatch.GetTimestamp()-began;
            drive10LateTicks+=spent;drive10LateCount++;if(drive10LateCount>30&&spent>drive10LateWorst)drive10LateWorst=spent;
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
                    float heat=served?0:Mathf.Clamp01((w.power-9000)/30000)*(1-drive10Wetness);
                    // A skid leaves a short wisp. Only sustained wheelspin builds a cloud.
                    if(heat>0)Drive10Emit(0,i,4+10*heat,dt,at,thrown,.12f+.06f*heat,.55f+.4f*heat,.04f+.05f*heat);
                    if(drive10Wetness>.3f&&v>7&&i>=2)
                        Drive10Emit(2,i,Mathf.Min(34,v*1.4f),dt,at-w.forward*.35f,carried*.45f+Vector3.up*(.6f+v*.04f),.22f,.55f,.2f*drive10Wetness);
                }else if(!served&&w.surface!=Drive10Surface.Mud){          // mud raises no dust (Rally21Drive throws clods)
                    float stir=Mathf.Clamp01((v-3)/15)+Mathf.Clamp01((w.slideSpeed-1)/5);
                    float dry=1-.85f*drive10Wetness;
                    if(stir>.05f)Drive10Emit(1,i,(w.surface==Drive10Surface.Grass?5:16)*stir,dt,at,thrown+carried*.15f,.35f,1.2f,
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
