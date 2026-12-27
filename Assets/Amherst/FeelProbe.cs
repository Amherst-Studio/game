#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst {
    // Carfeel test drive (-amherstTest -detail -feelProbe [-probeGT]): scripted keys on a long
    // straight road, 10 Hz trace in feel.csv and pictures of every view. Never runs in play.
    public sealed partial class Homecoming {
        Vector2[] feelLine;float[] probeArc;
        float probeAlong,probeClock,probeNext;
        readonly StringBuilder feelTrace=new StringBuilder(1<<17);
        static string F(float v)=>v.ToString("F3",System.Globalization.CultureInfo.InvariantCulture);

        bool ProbeRoad(){
            int bestRoad=-1,from=0,to=0;float best=0,score=float.NegativeInfinity;
            for(int r=0;r<data.roads.Length;r++){
                var road=data.roads[r];
                if(road==null||road.type<2||road.points.Length<2)continue;
                var p=road.points;
                for(int i=0;i<p.Length-1;i++){
                    Vector2 first=(p[i+1]-p[i]).normalized,last=first;
                    float length=0,turn=0;int j=i;
                    while(j<p.Length-1&&length<1500){
                        Vector2 d=p[j+1]-p[j];
                        if(d.sqrMagnitude<.01f){j++;continue;}
                        Vector2 n=d.normalized;
                        if(Vector2.Angle(first,n)>22||Vector2.Angle(last,n)>9||data.spans.At(p[j+1])!=null||data.spans.At((p[j]+p[j+1])*.5f)!=null)break;
                        turn+=Vector2.Angle(last,n);last=n;length+=d.magnitude;j++;
                    }
                    float s=Mathf.Min(length,1300)-turn*5;
                    if(s>score){score=s;best=length;bestRoad=r;from=i;to=j;}
                }
            }
            if(bestRoad<0)return false;
            var pick=data.roads[bestRoad];
            var line=new List<Vector2>();
            for(int i=from;i<to;i++){
                Vector2 a=pick.points[i],b=pick.points[i+1],d=(b-a).normalized;
                int n=Mathf.Max(1,Mathf.CeilToInt((b-a).magnitude/4));
                for(int k=0;k<n;k++)line.Add(data.LanePoint(pick.id,Vector2.Lerp(a,b,(float)k/n),d));
            }
            feelLine=line.ToArray();probeArc=new float[feelLine.Length];
            for(int i=1;i<feelLine.Length;i++)probeArc[i]=probeArc[i-1]+Vector2.Distance(feelLine[i-1],feelLine[i]);
            Debug.Log($"AMHERST carfeel probe road '{pick.name}' id {pick.id} type {pick.type} length {best:F0} m from {feelLine[0]} to {feelLine[feelLine.Length-1]}");
            return best>500;
        }
        Vector2 ProbeAt(float metres){
            int i=1;
            while(i<feelLine.Length-1&&probeArc[i]<metres)i++;
            return Vector2.LerpUnclamped(feelLine[i-1],feelLine[i],Mathf.InverseLerp(probeArc[i-1],probeArc[i],metres));
        }
        int ProbeSteer(){
            float best=float.PositiveInfinity;
            for(int i=1;i<feelLine.Length;i++){
                Vector2 d=feelLine[i]-feelLine[i-1],p=player-feelLine[i-1];
                float t=Mathf.Clamp01(Vector2.Dot(p,d)/Mathf.Max(.001f,d.sqrMagnitude));
                float gap=(p-t*d).sqrMagnitude;
                if(gap<best){best=gap;probeAlong=Mathf.Lerp(probeArc[i-1],probeArc[i],t);}
            }
            Vector2 rear=player-Direction(heading)*1.38f;
            Vector2 ray=ProbeAt(probeAlong+Mathf.Clamp(5+Mathf.Abs(speed)*.8f,7,34))-rear;
            float desired=Mathf.Atan2(5.6f*Mathf.Sin(Angle(heading,Heading(ray))),ray.magnitude)*Mathf.Rad2Deg;
            return desired>.45f&&steerDegrees<desired?1:desired<-.45f&&steerDegrees>desired?-1:0;
        }
        void ProbeKeys(int gas,int turn,bool space=false,bool look=false){
            castHeld.Clear();
            if(gas!=0)castHeld.Add(gas>0?Key.W:Key.S);
            if(turn!=0)castHeld.Add(turn>0?Key.D:Key.A);
            if(space)castHeld.Add(Key.Space);
            if(look)castHeld.Add(Key.Q);
        }
        void ProbeRow(string phase){
            probeClock+=Time.deltaTime;
            if(probeClock<probeNext)return;
            probeNext+=.1f;
            float u=speed;
            var up=motoring?chassis.rotation*Vector3.forward:car.forward;
            var right=motoring?chassis.rotation*Vector3.right:car.right;
            float chassisPitch=Mathf.Asin(Mathf.Clamp(up.y,-1,1))*Mathf.Rad2Deg,chassisRoll=Mathf.Asin(Mathf.Clamp(right.y,-1,1))*Mathf.Rad2Deg;
            float grade=Mathf.Atan2(data.Height(player+Direction(heading)*1.4f)-data.Height(player-Direction(heading)*1.4f),2.8f)*Mathf.Rad2Deg;
            float yawRate=motoring?chassis.angularVelocity.y:0;
            var offset=car.InverseTransformPoint(lens.transform.position);
            feelTrace.Append(F(probeClock)).Append(',').Append(phase).Append(',').Append(F(u)).Append(',').Append(F(Valley.Rpm)).Append(',')
                .Append(Valley.Gear).Append(',').Append(F(throttle)).Append(',').Append(F(tires[2].motorTorque)).Append(',').Append(F(tires[2].brakeTorque)).Append(',')
                .Append(F(swayPitch)).Append(',').Append(F(swayRoll)).Append(',').Append(F(chassisPitch-grade)).Append(',').Append(F(chassisRoll)).Append(',')
                .Append(F(u*yawRate)).Append(',').Append(F(lens.fieldOfView)).Append(',').Append(F(offset.x)).Append(',').Append(F(offset.y)).Append(',').Append(F(offset.z)).Append(',')
                .Append(F(rearSlip())).Append('\n');
            if(Mathf.RoundToInt(probeClock*10)%10==0)
                Debug.Log($"AMHERST carfeel probe t {probeClock:F1} {phase} v {u:F2} rpm {Valley.Rpm:F0} gear {Valley.Gear} thr {throttle:F2} torque {tires[2].motorTorque:F0} pitch {swayPitch:F2} roll {swayRoll:F2}");
            float rearSlip()=>tires[2].GetGroundHit(out var h)?Mathf.Abs(h.forwardSlip):0;
        }
        IEnumerator ProbeShot(string name){
            yield return new WaitForEndOfFrame();
            var image=CaptureView();
            File.WriteAllBytes(Path.Combine(TestFolder,name+".png"),image.EncodeToPNG());
            Destroy(image);
            Debug.Log($"AMHERST carfeel probe shot {name} v {speed:F1} hood {hood} cockpit {cockpit} gear {Valley.Gear}");
        }
        // A picture from a fixed point beside the car, to see the body's lean.
        IEnumerator ProbeSide(string name,Vector3 local,int gas){
            var eye=car.TransformPoint(local);
            HoldCamera(eye,car.position+Vector3.up*.6f,42);
            ProbeKeys(gas,0);
            yield return null;
            HoldCamera(car.TransformPoint(local),car.position+Vector3.up*.6f,42);
            yield return null;
            yield return ProbeShot(name);
            ReleaseCamera();
        }
        IEnumerator ProbeTap(Key key){
            castTaps.Add(key);yield return null;castTaps.Remove(key);
            yield return null;
            Debug.Log($"AMHERST carfeel probe view after {key}: hood {hood} cockpit {cockpit} walking {walking} eye {car.InverseTransformPoint(lens.transform.position)} fov {lens.fieldOfView:F1}");
        }
        void ProbeStart(){
            Place(feelLine[0],Heading(ProbeAt(8)-feelLine[0]));
        }
        IEnumerator ProbeHold(float seconds,int gas,bool look=false){
            for(float t=0;t<seconds;t+=Time.deltaTime){
                ProbeKeys(gas,ProbeSteer(),false,look);
                yield return null;
            }
        }
        IEnumerator FeelProbe(){
            Time.captureFramerate=60;
            mute=true;
            bool hud=Valley.Has("-shotHud");
            if(!hud&&auditTarget==null){
                auditTarget=TestPicture(1920,1080);
                lens.targetTexture=auditTarget;
            }
            clearDay=true;weather=0;rain=0;LightingPreset();
            Valley.TrafficCap=0;
            Navigate(-1);
            if(Valley.Has("-probeGT"))SelectVehicle(false);
            if(!ProbeRoad()){Debug.LogError("AMHERST failed carfeel probe: no straight road");yield break;}
            ProbeStart();
            yield return Settle(90);
            yield return ProbeShot("chase-rest");
            yield return ProbeSide("side-rest",new Vector3(6,1.0f,0),0);
            string phase="launch";
            feelTrace.Append("t,phase,speed,rpm,gear,throttle,torque,brake,pitch,roll,chassisPitch,chassisRoll,lat,fov,camX,camY,camZ,rearSlip\n");
            probeClock=probeNext=0;
            bool shot=false;
            long ticksBefore=feelTicks;int framesBefore=feelFrames;
            // (a) full throttle from rest
            for(float t=0;t<25;t+=Time.deltaTime){
                ProbeKeys(1,ProbeSteer());
                yield return null;
                ProbeRow(phase);
                if(!shot&&t>17){shot=true;yield return ProbeShot("chase-speed");}
                if(probeAlong>probeArc[probeArc.Length-1]-60)break;
            }
            float cost=(feelTicks-ticksBefore)*1000f/System.Diagnostics.Stopwatch.Frequency/Mathf.Max(1,feelFrames-framesBefore);
            Debug.Log($"AMHERST carfeel probe cpu {cost:F4} ms per frame (tick, step, camera, late) over {feelFrames-framesBefore} frames; road used {probeAlong:F0} m");
            // (b) lift off, (c) full brake to rest
            ProbeStart();yield return Settle(20);
            yield return ProbeHold(9,1);
            phase="lift";
            for(float t=0;t<6;t+=Time.deltaTime){ProbeKeys(0,ProbeSteer());yield return null;ProbeRow(phase);}
            phase="regain";
            for(float t=0;t<3;t+=Time.deltaTime){ProbeKeys(1,ProbeSteer());yield return null;ProbeRow(phase);}
            phase="brake";shot=false;
            for(float t=0;t<12&&speed>.6f;t+=Time.deltaTime){
                ProbeKeys(-1,ProbeSteer());yield return null;ProbeRow(phase);
                if(!shot&&t>.7f){shot=true;yield return ProbeShot("chase-brake");yield return ProbeSide("side-brake",new Vector3(6,1.0f,0),-1);}
            }
            phase="rest";
            for(float t=0;t<3;t+=Time.deltaTime){ProbeKeys(0,0,true);yield return null;ProbeRow(phase);}
            // (d) steady corner on open ground beside the road
            Vector2 start=default;float bearing=0;bool open=false;
            for(float s=30;s<probeArc[probeArc.Length-1]-200&&!open;s+=45){
                Vector2 p=ProbeAt(s);Vector2 d=(ProbeAt(s+40)-p).normalized;
                Place(p,Heading(d));yield return Settle(10);
                Vector2 right=Direction(Heading(d)+Mathf.PI*.5f),mid=p+d*62+right*36;
                open=true;
                for(float a=0;a<6.28f&&open;a+=.2f)for(float r=27;r<46&&open;r+=6){
                    Vector2 q=mid+Direction(a)*r;
                    if(town.Blocked(q,1.6f))open=false;
                }
                for(float a=0;a<62&&open;a+=3)if(town.Blocked(p+d*a,1.6f))open=false;
                if(open){start=p;bearing=Heading(d);}
            }
            Debug.Log($"AMHERST carfeel probe corner ground open={open} at {start}");
            if(open){
                Place(start,bearing);yield return Settle(20);
                phase="approach";
                Vector2 entry=start;
                for(float t=0;t<14&&Vector2.Distance(player,entry)<58;t+=Time.deltaTime){
                    ProbeKeys(speed<13.9f?1:0,0);yield return null;ProbeRow(phase);
                }
                phase="corner";shot=false;
                for(float t=0;t<9;t+=Time.deltaTime){
                    ProbeKeys(speed<13.7f?1:0,steerDegrees<4.4f?1:0);yield return null;ProbeRow(phase);
                    if(!shot&&t>3){
                        shot=true;yield return ProbeShot("chase-corner");
                        yield return ProbeSide("rear-corner",new Vector3(0,1.25f,-6.5f),1);
                    }
                    if(!motoring){Debug.Log("AMHERST carfeel probe corner stopped by an obstacle");break;}
                }
            }
            File.WriteAllText(Path.Combine(TestFolder,"feel.csv"),feelTrace.ToString());
            // Views: C goes through the outside views, bonnet, driver's seat and cinematic (Views33.cs).
            ProbeStart();ProbeKeys(0,0);yield return Settle(60);
            for(int k=0;k<7&&!hood;k++)yield return ProbeTap(Key.C);yield return Settle(20);yield return ProbeShot("bonnet-rest");
            yield return ProbeTap(Key.C);yield return Settle(40);yield return ProbeShot("cockpit-rest");
            ProbeKeys(0,0,false,true);yield return Settle(20);yield return ProbeShot("cockpit-back-rest");
            yield return ProbeHold(7,1);yield return ProbeShot("cockpit-speed");
            ProbeKeys(1,1);yield return Settle(16);yield return ProbeShot("cockpit-turn");
            for(int k=0;k<7&&View33!=ViewNormal;k++)yield return ProbeTap(Key.C);yield return Settle(20);
            ProbeStart();ProbeKeys(0,0);yield return Settle(40);
            ProbeKeys(0,0,false,true);yield return Settle(20);yield return ProbeShot("chase-back");
            SelectVehicle(!touring);ProbeStart();ProbeKeys(0,0);yield return Settle(60);yield return ProbeShot("other-chase-rest");
            for(int k=0;k<7&&!cockpit;k++)yield return ProbeTap(Key.C);yield return Settle(40);yield return ProbeShot("other-cockpit-rest");
            yield return ProbeHold(4,1);yield return ProbeShot("other-cockpit-speed");
            castHeld.Clear();
            Time.captureFramerate=0;
            Debug.Log("AMHERST carfeel probe passed");
        }
    }
}
#endif
