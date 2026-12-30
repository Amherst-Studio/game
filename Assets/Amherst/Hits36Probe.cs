#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int hitsFails36;
        string hitsFolder36;
        readonly WaitForEndOfFrame hitsFrame36=new WaitForEndOfFrame();

        void HitsCheck36(bool pass,string detail){
            if(!pass)hitsFails36++;
            Debug.Log($"PROBE {(pass?"PASS":"FAIL")} hits36 {detail}");
        }
        void HitsPhoto36(string scene,int frame){
            var image=CaptureView();
            if(!image){HitsCheck36(false,"empty "+scene);return;}
            try{File.WriteAllBytes(Path.Combine(hitsFolder36,$"hits36-{scene}-{frame:00}.png"),image.EncodeToPNG());}
            finally{Destroy(image);}
        }
        // Use the measured sole, including the toe on slopes.
        float HitsHeight36(BodySide leg,float scale,bool crowd){
            float Surface(Vector3 at){
                if(!crowd)return FootSurface(at);
                var p=Move10Map(at);
                return data.Height(p)+(folkWalks.Kind(p)==FolkWalks.None?0:folkWalks.Lift(p));
            }
            var heel=leg.ankle.position;var toe=leg.toe.position;
            return Mathf.Min(heel.y-leg.heelHeight*scale-Surface(heel),toe.y-leg.toeHeight*scale-Surface(toe));
        }
        IEnumerator HitsBlow36(int side,bool run){
            Guns27Empty();Guns27Stand();Move10Begin();
            if(run){castHeld.Add(Actions.Legacy(Cmd.Forward));castHeld.Add(Actions.Legacy(Cmd.Run));}
            yield return Guns27Wait(run?1.12f:.35f);
            var rig=activePerson;
            var start=player;
            var before=rig.spine.rotation;
            var incoming=m10Vel;
            float hp=street13Health,entry=m10Vel.magnitude;
            var away=-Direction(bodyAngle+side*Mathf.PI*.5f);
            // Keep the stick forward throughout the impact.
            Street13Blow32(Street13FighterPunch,Heading(away));
            bool hit=Street13Hit36&&Vector2.Dot((m10Vel-incoming).normalized,away)>.99f;
            float turn=0,push=0,low=99,high=-99,elapsed=0;
            int first=0;
            for(int frame=0;frame<40&&Street13Hit36;frame++){
                yield return null;
                elapsed+=ride19Dt;
                if(!Street13Hit36)break;
                push=Mathf.Max(push,Vector2.Dot(player-start-incoming*elapsed,away));
                turn=Mathf.Max(turn,Quaternion.Angle(before,rig.spine.rotation));
                if(first==0&&turn>1)first=frame+1;
                float l=HitsHeight36(rig.left,1,false),r=HitsHeight36(rig.right,1,false);
                low=Mathf.Min(low,Mathf.Min(l,r));high=Mathf.Max(high,Mathf.Min(l,r));
            }
            bool returned=!Move10Busy;
            castHeld.Add(Actions.Legacy(Cmd.Forward));
            var from=player;
            yield return Guns27Wait(.22f);
            castHeld.Clear();
            float cost=hp-street13Health;
            string source=side==0?"front":side==1?"right":side==2?"rear":"left";
            HitsCheck36(hit&&returned&&elapsed<=.26f+ride19Dt&&first>0&&first<=3&&turn>4&&push>.03f&&low>=-.025f&&high<.035f&&
                (run?entry>2:entry<.2f)&&(player-from).magnitude>.02f&&Mathf.Abs(cost-Street13FighterPunch*Street13Tough)<.001f,
                $"from={source} running={run} speed={entry:F2} first_frame={first} push_m={push:F3} turn_deg={turn:F1} control_s={elapsed:F3} feet_m=[{low:F3},{high:F3}] damage={cost:F2}");
        }

        IEnumerator HitsScene36(bool arrest,bool skip){
            Teleport(guns27Spot,Heading(guns27Along));
            Guns27Empty();Guns27Stand();Move10Begin();
            yield return Guns27Wait(.4f);
            string scene=arrest?"arrest":"ko";
            int count=arrest?street13Arrests:street13KnockOuts;
            if(arrest){StreetSetStars(1);Street13Begin(2);}
            else{street13Health=1;Street13Blow32(Street13FighterPunch,bodyAngle+Mathf.PI*.5f);}
            Vector3 eye=default;Quaternion turn=default;
            bool framed=false;
            float dark=-1,cut=-1,narrow=58,elapsed=0;
            bool seen=false,steady=true,pressed=false;
            int picture=0;
            float[] shots={.04f,.22f,.45f,.7f,.95f,1.2f,1.55f,1.95f,2.35f,2.77f,3.85f,4.75f};
            for(int frame=0;frame<400;frame++){
                yield return null;
                elapsed+=ride19Dt;
                float t=street13OutcomeClock;
                if(street13Outcome==0)break;
                if(!street13Moved){
                    if(arrest){
                        // Frame97 chooses the shot once both figures are posed.
                        if(!framed&&shotCamera){
                            eye=shotEye;turn=shotRotation;narrow=shotFov;framed=true;
                        }
                        steady&=arrestShot32&&shotCamera&&Mathf.Abs(lens.fieldOfView-narrow)<.1f&&Vector3.Distance(lens.transform.position,eye)<.01f&&
                            Quaternion.Angle(lens.transform.rotation,turn)<.1f;
                        var rig=activePerson;
                        seen|=t>.5f&&t<2&&arrestOfficer32!=null&&
                            Vector3.Dot(arrestOfficer32.rig.body.position-walker.position,walker.forward)<-.4f&&
                            rig.left.wrist.position.y>rig.left.upper.position.y&&rig.right.wrist.position.y>rig.right.upper.position.y;
                    }else{
                        seen|=Move10Limp&&t<1.4f&&activePerson.pelvis.position.y-FootSurface(activePerson.pelvis.position)<.55f;
                        narrow=Mathf.Min(narrow,lens.fieldOfView);
                    }
                }else if(cut<0)cut=t;
                if(Street13Dark32>0&&dark<0)dark=t;
                if(skip&&!pressed&&t>1.1f){
                    pressed=true;castTaps.Add(Actions.Legacy(Cmd.JumpBrake));
                }else if(pressed)castTaps.Clear();
                if(!skip&&picture<shots.Length&&t>=shots[picture]){
                    yield return hitsFrame36;
                    HitsPhoto36(scene,picture++);
                }
            }
            castTaps.Clear();
            bool timing=skip?pressed&&elapsed<2.7f:
                picture==12&&seen&&steady&&(arrest||Mathf.Abs(narrow-46)<.1f)&&
                Mathf.Abs(dark-(arrest?2:1.4f))<.04f&&Mathf.Abs(cut-2.8f)<.04f&&Mathf.Abs(elapsed-5)<.06f;
            HitsCheck36(timing&&street13Outcome==0&&street13Moved&&!Move10Limp&&!shotCamera&&walking&&
                street13Stars==0&&street13Health>0&&(arrest?street13Arrests:street13KnockOuts)==count+1,
                $"{scene} skip={skip} frames={picture} seen={seen} steady={steady} lens={narrow:F1} fade_s={dark:F2} cut_s={cut:F2} end_s={elapsed:F2}");
        }

        // Use the same two-car incident as Life21Probe, including the damaged shell.
        Road HitsRoad36(out int end){
            var front=new Neighbor();var rear=new Neighbor();
            var area=new Vector2(life21Places[0].x,life21Places[0].z);
            float best=float.PositiveInfinity;
            Road road=null;end=0;
            foreach(var r in data.roads){
                if(r.type<2||data.controls.direction[r.id]!=0)continue;
                for(int i=1;i<r.points.Length;i++){
                    var p=r.points[i-1];var q=r.points[i];var mid=(p+q)*.5f;
                    if((p-q).sqrMagnitude<80*80||data.spans.At(mid)!=null)continue;
                    float score=(mid-area).sqrMagnitude+Mathf.Abs(data.Height(p)-data.Height(q))*1000;
                    if(score>=best)continue;
                    var dir=(q-p).normalized;
                    Life21TestLane(front,r,i,1,mid-dir*4);Life21TestLane(rear,r,i,1,mid-dir*16);
                    if(front.deck!=null||rear.deck!=null||!Life21Aligned(front,rear)||
                        !Life21Straight(front)||!Life21Straight(rear))continue;
                    best=score;road=r;end=i;
                }
            }
            return road;
        }
        IEnumerator HitsExit36(Road road,int end){
            var dir=guns27Along;var side=Life21Right(dir);
            var mid=(road.points[end-1]+road.points[end])*.5f;
            Place(mid-dir*45-side*4,Heading(dir));
            Life21Camera(mid,side);
            for(int i=0;i<180&&(i<22||town.Queued>0);i++)yield return null;
            if(!Life21ForceRoad(road,end,false)){HitsCheck36(false,"could not stage the cars");yield break;}
            Life21Camera(life21At,side);
            float[] shots={.19f,.4f,.61f,.87f};
            int picture=0,samples=0;
            bool open=true,clear=true,dented=false;
            System.Collections.Generic.List<Mesh> cut=null;
            float low=99,high=-99;
            for(int frame=0;frame<1200&&life21Stage!=Life21Stage.Idle;frame++){
                yield return null;
                var driver=life21Pair[0];
                if(!driver.exited||!Life21Has(driver.actor,out var f))continue;
                var a=life21Cast[driver.actor];
                if(a.slid>=1)break;
                var outside=(a.door-a.seat).normalized;
                var eye=a.door+outside*3.1f-dir*1.8f;
                HoldCamera(data.World(eye,1.15f),data.World(a.door-outside*.38f,.86f),39);
                yield return hitsFrame36;
                if(!Life21Rig(f,out var rig))continue;
                float l=HitsHeight36(rig.left,f.scale,true),r=HitsHeight36(rig.right,f.scale,true);
                low=Mathf.Min(low,Mathf.Min(l,r));high=Mathf.Max(high,Mathf.Min(l,r));
                var panel=Neighborhood.Player18;
                if(a.slid>=life21Open36&&a.slid<=life21Stand36){
                    samples++;
                    // Check the rendered pieces after the fleet has drawn this pose.
                    var spot=Crash8Pose(driver.car).GetPosition();
                    var shell=Crash8Shell(driver.car);
                    dented|=shell!=null;
                    open&=panel.on&&panel.shown38>.99f&&panel.source38==shell&&(panel.at-spot).sqrMagnitude<.01f;
                    if(shell){
                        cut??=panel.rendered38;
                        open&=cut!=null&&cut.Count>0&&cut==panel.rendered38;
                    }
                    if(a.slid>=life21Clear36)
                        clear&=Vector2.Dot(Move10Map(rig.pelvis.position)-driver.car.lane,outside)>BodyWidth(driver.car)*.5f;
                }
                if(picture<shots.Length&&a.slid>=shots[picture]){
                    Debug.Log($"PROBE INFO hits36 exit={a.slid:F2} left_m={l:F3} right_m={r:F3} door={panel.Wide:F2}");
                    HitsPhoto36("exit",picture++);
                }
            }
            ReleaseCamera();
            for(int i=0;i<300&&Neighborhood.Player18.live38!=0;i++)yield return null;
            yield return null;
            int left=Neighborhood.Player18.live38;
            if(cut!=null)foreach(var mesh in cut)if(mesh)left++;
            HitsCheck36(left==0&&picture==4&&samples>10&&open&&clear&&low>=-.025f&&high<.035f,
                $"exit meshes={left} frames={picture} samples={samples} door={open} dented={dented} clear={clear} feet_m=[{low:F3},{high:F3}] stage={life21Stage}");
        }
        IEnumerator HitsProbe36(){
            yield return null;
            hitsFolder36=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR")??TestFolder;
            Directory.CreateDirectory(hitsFolder36);
            Debug.Log("PROBE INFO hits36 pictures "+hitsFolder36);
            page=0;mute=true;testThrottle=false;castHeld.Clear();castTaps.Clear();
            if(Events16Host.Live!=null)Events16Host.Live.mugger20ProbeOff=true;
            Time.captureDeltaTime=.02f;
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            // The standard driving test leaves the walker off.
            move10Known=true;move10On=!Valley.Off("move10");
            var road=HitsRoad36(out int end);
            if(road==null){HitsCheck36(false,"no straight road");yield break;}
            guns27Along=(road.points[end]-road.points[end-1]).normalized;
            guns27Spot=(road.points[end-1]+road.points[end])*.5f;
            Teleport(guns27Spot,Heading(guns27Along));
            yield return Guns27Wait(2);
            Guns27Stand();
            for(int i=0;i<500&&!(folkReady&&Rag10On&&Move10Active);i++)yield return null;
            if(!folkReady||!Rag10On||!Move10Active){HitsCheck36(false,"walker, ragdoll or crowd unavailable");yield break;}
            float density=folkScale;
            for(int run=0;run<2;run++)for(int side=0;side<4;side++)yield return HitsBlow36(side,run>0);
            for(int pass=0;pass<4;pass++)yield return HitsScene36((pass&1)!=0,pass>=2);
            folkScale=density;
            yield return HitsExit36(road,end);
            Debug.Log($"PROBE {(hitsFails36==0?"PASS":"FAIL")} hits36 finished failures={hitsFails36}");
        }
    }
}
#endif
