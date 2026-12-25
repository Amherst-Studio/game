using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;
using Debug=UnityEngine.Debug;

namespace Amherst
{
    // -campus10probe: walk up and down the biggest campus flights with the real
    // controller, check cars are stopped and joints are flush, and time the
    // queries. -campus10count <n> sets how many flights (default 16).
    public sealed partial class Homecoming
    {
        IEnumerator Campus10Probe(){
            mute=true;
            if(auditTarget==null){auditTarget=new RenderTexture(640,360,24,RenderTextureFormat.ARGB32);lens.targetTexture=auditTarget;}
            float old=Time.captureDeltaTime;Time.captureFramerate=30;
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            page=0;Navigate(-1);
            yield return Settle(10);
            var list=new List<Campus10.Flight>(Campus10.Flights);
            var centre=new Vector2(-1060,0);
            list.Sort((a,b)=>(b.rise*Mathf.Exp(-(b.q[0]-centre).magnitude/300)).CompareTo(a.rise*Mathf.Exp(-(a.q[0]-centre).magnitude/300)));
            int want=16;
            var args=Environment.GetCommandLineArgs();
            int flag=Array.IndexOf(args,"-campus10count");
            if(flag>=0)want=int.Parse(args[flag+1]);
            int fails=0,done=0;float worstJoint=0;int jointsBad=0,carOpen=0;
            foreach(var f in Campus10.Flights){
                Campus10.Frame(f,0,out var p0,out var n0);Campus10.Frame(f,f.length,out var p1,out var n1);
                foreach(float u in new[]{-.4f,0,.4f}){
                    Vector2 a=p0+n0*(u*f.width),b=p1+n1*(u*f.width);
                    float ja=Mathf.Abs(Campus10.Surface(f,0,data.Height(a))-data.Height(a));
                    float jb=Mathf.Abs(Campus10.Surface(f,f.length,data.Height(b))-data.Height(b));
                    float j=Mathf.Max(ja,jb);
                    worstJoint=Mathf.Max(worstJoint,j);if(j>.02f)jointsBad++;
                }
            }
            Debug.Log(FormattableString.Invariant($"AMHERST campus10 {(jointsBad==0?"PASS":"FAIL")} joints: {Campus10.Flights.Count} flights, worst {worstJoint*100:F1} cm, {jointsBad} samples over 2 cm"));
            foreach(var f in list){
                if(done>=want)break;
                done++;
                Vector2 At(float s){
                    if(s<0)return Campus10.At(f,0)+(Campus10.At(f,0)-Campus10.At(f,.6f)).normalized*-s;
                    if(s>f.length)return Campus10.At(f,f.length)+(Campus10.At(f,f.length)-Campus10.At(f,f.length-.6f)).normalized*(s-f.length);
                    return Campus10.At(f,s);
                }
                yield return Move10Visit(At(-1f));
                if(!town.Blocked(At(f.length*.5f),.95f))carOpen++;
                foreach(int way in new[]{1,-1}){
                    float from=way>0?-.9f:f.length+.9f,to=way>0?f.length+.9f:-.9f;
                    var start=At(from);
                    Move10Put(start,Heading(At(from+way)-start));
                    yield return Move10Frames(6);
                    float along=from,sink=0,hover=0,jump=0,last=m10Y,low=m10Y,high=m10Y;
                    float jumpAt=0;string jumpNote="";
                    int frames=0,limit=Mathf.CeilToInt((f.length+2)*45);
                    while((to-along)*way>.25f&&frames<limit){
                        // Progress is the nearest point on the way ahead.
                        for(float s=along;(to-s)*way>0&&Mathf.Abs(s-along)<.8f;s+=way*.1f)
                            if((At(s)-player).sqrMagnitude<(At(along)-player).sqrMagnitude)along=s;
                        var aim=At(along+way*.7f)-player;
                        m10InDir=aim.normalized;
                        yield return null;frames++;
                        if(Mathf.Abs(m10Y-last)>jump){jump=Mathf.Abs(m10Y-last);jumpAt=along;jumpNote=FormattableString.Invariant($"{last:F2}>{m10Y:F2} ground {data.Height(player):F2} floor {Campus10.Floor(data,player,-999):F2} lift {town.WalkLift(player):F2}");}last=m10Y;
                        low=Mathf.Min(low,m10Y);high=Mathf.Max(high,m10Y);
                        if(m10State==M10.Ground){
                            float s=Campus10.Floor(data,player,data.Height(player));
                            sink=Mathf.Max(sink,s-m10Y);hover=Mathf.Max(hover,m10Y-Mathf.Max(s,data.Height(player)+town.WalkLift(player)));
                        }
                    }
                    m10InDir=default;
                    bool ok=(to-along)*way<=.25f&&sink<.08f&&hover<.08f&&jump<.3f&&high-low>f.rise-.2f;
                    if(!ok)fails++;
                    Debug.Log(FormattableString.Invariant($"AMHERST campus10 {(ok?"PASS":"FAIL")} {(way>0?"up":"down")} flight {Campus10.Flights.IndexOf(f)} at ({f.q[0].x:F0},{f.q[0].y:F0}) rise {f.rise:F2} climbed {high-low:F2} got {Mathf.Abs(along-from):F1}/{Mathf.Abs(to-from):F1} m sink {sink*100:F0} cm hover {hover*100:F0} cm step {jump*100:F0} cm at {jumpAt:F1} [{jumpNote}] {m10State}"));
                    if((to-along)*way>.25f){
                        var ahead=At(along+way*.3f);
                        var stuck=FormattableString.Invariant($"AMHERST campus10 stuck at s {along:F1}: y {m10Y:F2} ahead floor {Move10Base(ahead):F2} ground {data.Height(ahead):F2} blocked {town.Blocked(ahead,.25f)} campus {Campus10.Blocked(data,ahead,.3f)} house {Move10House(ahead,0)} solids:");
                        Move10Gather(player,4);
                        for(int i=0;i<m10Count;i++){float d=m10Near[i].Distance(ahead,out _);if(d<.5f)stuck+=FormattableString.Invariant($" [d {d:F2} y {m10Near[i].y0:F2}..{m10Near[i].y1:F2} {m10Near[i].source}]");}
                        Debug.Log(stuck);
                    }
                }
            }
            var clock=System.Diagnostics.Stopwatch.StartNew();
            float sum=0;var probe=list[0].q[0];
            for(int i=0;i<20000;i++)sum+=Campus10.Floor(data,probe+new Vector2(i%13*.3f,i%7*.3f),0)+(Campus10.Blocked(data,probe+new Vector2(i%11*.3f,0),.3f)?1:0);
            Debug.Log(FormattableString.Invariant($"AMHERST campus10 {(fails==0&&carOpen==0?"PASS":"FAIL")} walked {done} flights both ways, {fails} failures, {carOpen} open to cars; floor+block query {clock.Elapsed.TotalMilliseconds/20:F2} us ({sum>0})"));
            Time.captureDeltaTime=old;
        }
    }
}
