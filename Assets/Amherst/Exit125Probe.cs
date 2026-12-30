#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Observe the two real drivers in -life21Probe. The road test owns completion.
        struct Exit125Trace {
            internal int id,uid,dir,bin,held;
            internal int anim128PanelFrame,anim128PanelSide;
            internal float anim128PanelPhase;
            internal bool duplicate;
            internal float first,drift,low,air,gap,roof,sill,last;
            internal long bytes;
            internal Vector3 heel,toe;
        }
        Exit125Trace exit125Front,exit125Rear;
        int exit125OutShots,exit125BackShots;

        void Exit125Finish(ref Exit125Trace trace,in Life21Driver d){
            if(trace.dir==0)return;
            bool same=d.car!=null&&d.uid==trace.uid&&d.car.uid==d.uid;
            bool actor=same&&Life21Has(d.actor,out var person125)&&person125.id==trace.id;
            if(actor&&life21Cast[d.actor].slide==trace.dir)return;
            bool done=trace.dir>0?actor&&life21Cast[d.actor].slid>=1&&DriverOut23(d.car):
                same&&d.inside&&d.actor<0&&!DriverOut23(d.car);
            if(!done||trace.held<2){
                Debug.Log($"EXIT125 car={trace.uid} dir={trace.dir} completed={done} last={trace.last:F3} held={trace.held} interrupted or incomplete coverage");
            }else{
                string joint=trace.anim128PanelSide==0?"head":trace.anim128PanelSide<0?"leftPalm":"rightPalm";
                life21Audit.Check(trace.first>=0&&trace.drift<.04f&&trace.air<.04f&&trace.low>.06f&&
                    trace.roof>=-.01f&&trace.sill>=-.01f&&trace.gap>=0&&trace.bytes==0&&!trace.duplicate,
                    $"Exit125 pose car={trace.uid} dir={trace.dir} contact={trace.first:F3} held={trace.held} drift={trace.drift:F3} air={trace.air:F3} knee={trace.low:F3} roof={trace.roof:F3} sill={trace.sill:F3} panel={trace.gap:F3} allocated={trace.bytes} duplicate={trace.duplicate} panelFrame={trace.anim128PanelFrame} panelT={trace.anim128PanelPhase:F5} panelJoint={joint}");
            }
            trace=default;
        }

        float Exit125Sole(BodySide foot,float size)=>Mathf.Min(
            foot.ankle.position.y-foot.heelHeight*size-Exit125Street(foot.ankle.position),
            foot.toe.position.y-foot.toeHeight*size-Exit125Street(foot.toe.position));

        void Exit125Sample(in Exit125Door d,Folk f,CastRig rig,BodySide lead,BodySide trail,
            Neighbor car,int dir,long bytes){
            if(life21Audit==null&&!coop29LawTesting)return;
            bool rear=life21Pair[1].car==car;
            ref var trace=ref (rear?ref exit125Rear:ref exit125Front);
            bool fresh=trace.id!=f.id||trace.dir!=dir;
            if(fresh)trace=new Exit125Trace{id=f.id,uid=car.uid,dir=dir,first=-1,bin=-1,low=10,gap=10,roof=10,sill=10};
            else trace.bytes+=bytes;
            trace.last=d.t;
            for(int i=0;i<sitterCount23;i++)
                if(sitters23[i].key==car.uid&&sitters23[i].seat==Seat23.Driver)trace.duplicate=true;
            var heel=lead.ankle.position;
            var toe=lead.toe.position;
            float road=Exit125Street(heel);
            float sole=Exit125Sole(lead,f.scale),other=Exit125Sole(trail,f.scale);
            float knee=Mathf.Min(lead.knee.position.y-Exit125Street(lead.knee.position),
                trail.knee.position.y-Exit125Street(trail.knee.position));
            var hip=d.Local(rig.pelvis.position);
            if(Mathf.Abs(hip.x*d.side-d.body.width)<.15f)trace.sill=Mathf.Min(trace.sill,hip.y-d.body.floor);
            var head=d.Local(rig.head.position);
            float roof=d.body.roofInside-head.y-.239f*rig.WorldSize;
            if(Mathf.Abs(head.x)<=d.body.width+.06f)trace.roof=Mathf.Min(trace.roof,roof);
            trace.low=Mathf.Min(trace.low,knee);
            // A door can wait several frames at the same phase while the hands keep moving.
            float headGap=d.Gap(rig.head.position)-.11f;
            float leadGap=d.Gap(Arms29Palm(lead))-.04f,trailGap=d.Gap(Arms29Palm(trail))-.04f;
            float gap=Mathf.Min(headGap,Mathf.Min(leadGap,trailGap));
            if(gap<trace.gap){
                trace.anim128PanelFrame=Time.frameCount;
                trace.anim128PanelPhase=d.t;
                trace.anim128PanelSide=gap==headGap?0:gap==leadGap?lead.sign:trail.sign;
            }
            trace.gap=Mathf.Min(trace.gap,gap);
            if(trace.first<0&&Mathf.Abs(sole)<.015f&&d.Local(heel).x*d.side>d.body.width)
                trace.first=d.t;
            if(d.t>=Exit125Plant&&d.t<=Exit125Release){
                if(trace.held++==0){trace.heel=heel;trace.toe=toe;}
                trace.drift=Mathf.Max(trace.drift,Mathf.Max(Vector3.Distance(heel,trace.heel),Vector3.Distance(toe,trace.toe)));
                trace.air=Mathf.Max(trace.air,Mathf.Abs(sole));
            }
            int bin=Mathf.RoundToInt(d.t*20);
            if(bin==trace.bin)return;
            trace.bin=bin;
            Debug.Log(System.FormattableString.Invariant(
                $"EXIT125 car={car.uid} actor={f.id} dir={dir} side={d.side} size={f.scale:F3} t={d.t:F3} road={road:F3} hip={rig.pelvis.position.y-road:F3} sillX={hip.x*d.side-d.body.width:F3} sillY={hip.y-d.body.floor:F3} roof={roof:F3} panel={gap:F3} ankle={heel.y-road:F3} sole={sole:F3} other={other:F3} knee={knee:F3} drift={trace.drift:F3}"));
            if(dir==0||life21Audit==null)return;
            // The first car owns the four original views. Use the second for the low strip.
            if(!rear||life21Audit.path==null||!shotCamera||!lens)return;
            ref int shots=ref (dir>0?ref exit125OutShots:ref exit125BackShots);
            if(bin!=1&&bin!=7&&bin!=9&&bin!=11&&bin!=13&&bin!=15&&bin!=19)return;
            if((shots&(1<<bin))!=0)return;
            shots|=1<<bin;
            var aim=d.stand+Vector3.up*.8f-d.outward*.24f;
            var eye=aim+d.outward*2.1f-d.ahead*2.15f-Vector3.up*.40f;
            StartCoroutine(Exit125Photo(eye,aim,$"exit125-{(dir>0?"out":"in")}-{bin*5:00}"));
        }

        IEnumerator Exit125Photo(Vector3 eye,Vector3 aim,string name){
            var oldEye=shotEye;var oldTurn=shotRotation;float oldFov=shotFov;
            HoldCamera(eye,aim,45);
            lens.transform.SetPositionAndRotation(shotEye,shotRotation);lens.fieldOfView=shotFov;
            try{yield return Life21Photo(name);}
            finally{
                if(shotEye==eye){
                    shotEye=oldEye;shotRotation=oldTurn;shotFov=oldFov;
                    lens.transform.SetPositionAndRotation(oldEye,oldTurn);lens.fieldOfView=oldFov;
                }
            }
        }
    }
}
#endif
