#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // A survey can include deliberate obstructions. Report each pass for
        // inspection instead of silently discarding a blocked starting point.
        IEnumerator TerrainSurvey(List<ShotRow> rows){
            Require(!Valley.Headless,"terrain survey needs streamed building geometry");
            bool known=move10Known,on=move10On,scripted=move10Scripted,none=trafficNone;
            bool swimKnown=swim21Known,swimEnabled=swim21Live;
            float frameTime=Time.captureDeltaTime;
            var names=new HashSet<string>();
            try{
                mute=true;trafficNone=true;
                move10Known=move10On=move10Scripted=true;
                swim21Known=swim21Live=true;
                // Render fewer frames on long drives. Physics still runs at
                // its normal 100 Hz, with one observation per fixed step.
                if(rows.TrueForAll(r=>r.mode=="coast"))Time.captureDeltaTime=.05f;
                yield return Settle(10);
                var last=new Vector2(float.PositiveInfinity,0);
                foreach(var r in rows){
                    Require(names.Add(r.name),"duplicate survey location "+r.name);
                    float length=Vector2.Distance(r.eye,r.aim);
                    Require(length>=1&&length<=24,"invalid terrain segment "+r.name);
                    Vector2 mid=(r.eye+r.aim)*.5f;
                    bool carRun=r.mode=="coast";
                    if(carRun||(mid-last).sqrMagnitude>72*72){
                        Place(carRun?r.eye:mid,Heading((r.aim-r.eye).normalized));
                        yield return Settle(8);
                        last=carRun?new Vector2(float.PositiveInfinity,0):mid;
                    }
                    for(int frame=0;frame<180&&!TerrainReady(r);frame++)yield return null;
                    Require(TerrainReady(r)&&solid8!=null,"terrain not resident at "+r.name);
                    Solid8Ensure(mid,length*.5f+6);
                    if(carRun){
                        yield return TerrainCoast(r);
                        continue;
                    }
                    walking=true;parked=mid+new Vector2(400,400);
                    TerrainLeg(r.name,r.eye,r.aim,1);
                    TerrainLeg(r.name,r.aim,r.eye,-1);
                    walking=false;
                }
                Debug.Log($"AMHERST terrain survey recorded {names.Count} segments");
            }finally{
                Time.captureDeltaTime=frameTime;
                swim21Known=swimKnown;swim21Live=swimEnabled;
                trafficNone=none;move10Known=known;move10On=on;move10Scripted=scripted;
            }
        }

        bool TerrainReady(ShotRow r){
            for(int k=0;k<=4;k++){
                var p=Vector2.Lerp(r.eye,r.aim,k*.25f);
                if(town.Tile(p)==null||!town.FabricFloorsReady(Cell(p)))return false;
            }
            return true;
        }

        void TerrainLeg(string name,Vector2 a,Vector2 b,int sign){
            Vector2 dir=(b-a).normalized;
            float length=(b-a).magnitude;
            floor=data.spans.Enter(a,dir);
            lastPose=a;
            Move10Put(a,Heading(dir));
            int resets=m10Resets,blocked=0,water=0,rail=0,houses=0,wet=0;
            float step=0,side=0,travel=0;
            string obstacle="clear",nearest="none";
            float gap=2; // Signed clearance capped at the query radius, in metres.
            int samples=Mathf.CeilToInt(length*4);
            for(int k=0;k<=samples;k++){
                var p=Vector2.Lerp(a,b,(float)k/samples);
                if(town.Blocked(p,.02f))blocked++;
                if(town.InBuilding(p))houses++;
                if(town.Crash8Water(p,.6f))water++;
                if(town.Swim21Surface(p,out _))wet++;
                if(BridgeBarrier(p,.94f))rail++;
                float ground=data.Height(p);
                int n=solid8.Query(p,2,solid8Found);
                bool found=false;
                for(int i=0;i<n;i++){
                    var s=solid8Found[i];
                    if(s.y1<=ground+.1f||s.y0>=ground+2)continue;
                    float distance=s.Distance(p,out _);
                    if(distance<gap){gap=distance;nearest=s.source.ToString();}
                    if(!found&&distance<=.95f){obstacle=s.source.ToString();found=true;}
                }
            }
            m10InDir=dir;
            // Use the normal motor at 60 Hz without waiting for a rendered
            // frame between every step. No jumping or input assistance.
            for(int k=0;k<60*(length+1)&&travel<length-.025f;k++){
                float y=m10Y;
                Move10Walk(1f/60,1,0);Layer();
                travel=Vector2.Dot(player-a,dir);
                side=Mathf.Max(side,(player-a-dir*travel).magnitude);
                step=Mathf.Max(step,Mathf.Abs(m10Y-y));
                if(side>1||m10Resets!=resets)break;
            }
            m10InDir=default;
            Debug.Log(FormattableString.Invariant($"AMHERST terrain leg {name} {sign} travel={travel:F3} side={side:F3} step={step:F3} reset={m10Resets-resets} state={m10State} rise={data.Height(b)-data.Height(a):F3} blocked={blocked} water={water} rail={rail} house={houses} solid={obstacle} wet={wet} gap={gap:F3} nearest={nearest}"));
        }

        IEnumerator TerrainCoast(ShotRow r){
            Vector2 dir=(r.aim-r.eye).normalized;
            float length=Vector2.Distance(r.aim,r.eye);
            int hits=crash8Impacts,rules=crash8RuleHits,air=0,longest=0;
            float startError=Vector2.Distance(player,r.eye);
            string contact="none";
            speed=9;Engage();
            float last=chassis.linearVelocity.magnitude,worst=0,travel=0,side=0;
            var next=new WaitForFixedUpdate();
            float start=Time.time;
            while(motoring&&Time.time-start<length/4+1&&travel<length){
                yield return next;
                if(crash8Other!=null)contact=crash8Other.name.Replace(' ','_');
                bool grounded=false;
                for(int i=0;i<4;i++)grounded|=tires[i].isGrounded;
                air=grounded?0:air+1;
                longest=Mathf.Max(longest,air);
                float now=chassis.linearVelocity.magnitude;
                worst=Mathf.Max(worst,last-now);last=now;
                travel=Vector2.Dot(player-r.eye,dir);
                side=Mathf.Max(side,(player-r.eye-dir*travel).magnitude);
                if(side>2||last<.2f)break;
            }
            // An abrupt stop may leave a pending 50 ms impact. Keep the
            // measured endpoint and wait only for that window to close.
            for(int k=0;k<6&&motoring&&crash8Window>0;k++)yield return next;
            Debug.Log(FormattableString.Invariant($"AMHERST terrain coast {r.name} travel={travel:F3} length={length:F3} side={side:F3} impacts={crash8Impacts-hits} loss={worst:F3} contact={contact} rules={crash8RuleHits-rules} air={longest} start={startError:F3}"));
            ParkPhysics();
        }
    }
}
#endif
