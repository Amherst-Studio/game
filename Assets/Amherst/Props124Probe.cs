#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Watch=System.Diagnostics.Stopwatch;
using K124=Amherst.Props124.Kind;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool props124Passed,props124Timing;
        long props124Total,props124Peak;
        int props124Frames;

        void Props124Sample(long start)
        {
            if(!props124Timing)return;
            long ticks=Watch.GetTimestamp()-start;
            props124Frames++;
            props124Total+=ticks;
            props124Peak=Math.Max(props124Peak,ticks);
        }

        IEnumerator Props124Photo(string name,Vector3 eye,Vector3 aim,float fov,int settle=8)
        {
            HoldCamera(eye,aim,fov);
            for(int f=0;f<settle;f++)yield return null;
            yield return new WaitForEndOfFrame();
            var image=CaptureView();
            if(!image)throw new InvalidOperationException("Missing camera image "+name);
            try{File.WriteAllBytes(Path.Combine(TestFolder,"props124-"+name+".png"),image.EncodeToPNG());}
            finally{Destroy(image);}
        }

        IEnumerator Props124Visit(Vector2 at)
        {
            Teleport(at,0);
            yield return new WaitForSecondsRealtime(2);
            for(int i=0;i<900&&town.Queued>0;i++)yield return null;
            for(int i=0;i<45;i++)yield return null;
        }

        IEnumerator Props124Row()
        {
            int count=(int)K124.Enclosure+1;
            var props=new Transform[count];
            var center=data.World(player,25);
            traffic.Clear();
            for(int i=0;i<count;i++){
                var k=(K124)i;
                float lift=k==K124.Flags?5:k==K124.Sticker||k==K124.Tag||k==K124.KeyBox?1:0;
                float gap=i<4?-10:i==4?-5:0;
                props[i]=Props124.Place(k,center+new Vector3((i-13)*3.5f+5+gap,lift,0),0);
                yield return null;
            }
            for(int f=0;f<count+8;f++)yield return null;
            for(int i=0;i<count;i++){
                var group=props[i].GetComponentInChildren<LODGroup>();
                if(!group||group.lodCount!=2)throw new InvalidDataException("Missing LOD for "+(K124)i);
            }
            yield return Props124Photo("row",center+new Vector3(0,6,-81),center+Vector3.up*2,49);
            for(int i=0;i<count;i++){
                // The row hangs over a street, and a car below still knocks a display over.
                traffic.Clear();
                var p=props[i].position;
                var box=props[i].GetComponentInChildren<LODGroup>();
                if(!box)throw new InvalidDataException("Knocked over before its picture: "+(K124)i);
                var target=p+box.localReferencePoint;
                float reach=Mathf.Max(.39f,box.size*1.45f);
                yield return Props124Photo("row-"+(K124)i,target+new Vector3(.22f,.18f,-1)*reach,target,43);
            }
            Props124.SetText(props[0],"$240000");
            yield return Props124Photo("price",props[0].position-Vector3.forward*.64f,props[0].position,38);
            foreach(var prop in props)Props124.Remove(prop);
            ReleaseCamera();
        }

        IEnumerator Props124Impact()
        {
            // Find empty pavement before putting anything in the path.
            foreach(var rec in Lots10Near10(player,Lots10.Kind.Island)){
                var along=Lots10.U(rec.a);
                var side=new Vector2(-along.y,along.x);
                for(int sign=-1;sign<=1;sign+=2){
                    var from=rec.p+side*(sign*(rec.b*.5f+3.8f))-along*8;
                    Solid8Rebuild(from,along);
                    if(!Lots10Clear(from,along,22,out _))continue;
                    var line=new[]{K124.Used,K124.Chair,K124.Bucket,K124.Feather};
                    var props=new Transform[line.Length];
                    var keys=new long[line.Length];
                    for(int j=0;j<line.Length;j++){
                        var at=from+along*(6+j*2.75f);
                        props[j]=Props124.Place(line[j],data.World(at),rec.a*Mathf.Rad2Deg);
                        if(line[j]==K124.Bucket)at-=along*.186f;
                        keys[j]=Solid8Shape.KeyAt(at,(int)Solid8Source.Prop);
                    }
                    for(int f=0;f<16;f++)yield return null;
                    Solid8Rebuild(from,along);
                    var focus=data.World(from+along*10,.85f);
                    var eye=data.World(from+along*14+side*9,3.65f);
                    yield return Props124Photo("before",eye,focus,52);
                    ParkPhysics();walking=false;floor=null;
                    player=parked=lastPose=from;
                    heading=parkedHeading=WorldData.Heading(along);speed=14;
                    float passed=0,engine=Wreck31Current?.engine??0;
                    bool shot=false;
                    // Without this the game's own controls brake between two steps.
                    crash8Scripted=true;
                    // Start rolling. Wheels at rest would skid the car to a stop before the third display.
                    Engage();
                    for(int j=0;j<4;j++)tires[j].rotationSpeed=speed/tires[j].radius*Mathf.Rad2Deg;
                    for(int i=0;i<190;i++){
                        Motor(Step,0,0,false);
                        if(!motoring)break;
                        passed=Vector2.Dot(player-from,along);
                        if(!shot&&passed>7){
                            shot=true;
                            yield return Props124Photo("impact",eye,focus,52,1);
                        }
                        if(passed>18)break;
                        if(i%4==3)yield return null;
                    }
                    float exit=speed;
                    int broken=0;
                    foreach(var key in keys)if(solid8.broken.Contains(key))broken++;
                    yield return Props124Photo("after",eye,focus,52);
                    float loss=(Wreck31Current?.engine??0)-engine;
                    Debug.Log($"Props124 car broke {broken}/{line.Length}, traveled {passed:F2} m, exit {exit:F1} m/s, engine damage {loss:F4}");
                    crash8Scripted=false;ParkPhysics();speed=0;
                    foreach(var prop in props)Props124.Remove(prop);
                    ReleaseCamera();
                    if(broken!=line.Length||passed<15||exit<10||loss>0)throw new InvalidOperationException("Props124 impact failed");
                    yield break;
                }
            }
            throw new InvalidOperationException("Props124 found no clear aisle");
        }

        // -amherstTest -props124Probe
        IEnumerator Props124Probe()
        {
            while(!ready||solid8==null||Valley.Frame<40)yield return null;
            Valley.RequestHour(13,true);
            var lot=DealerLot78.Center78;
            yield return Props124Visit(lot-Vector2.up*20);
            if(!town.DealerFound78)throw new InvalidOperationException("Missing dealership");
            yield return Props124Photo("dealer",data.World(lot+new Vector2(-6,-29),4),data.World(lot-Vector2.up*8,2.8f),51);
            props124Timing=true;
            double start=Time.realtimeSinceStartupAsDouble;
            for(int i=0;i<180;i++)yield return null;
            props124Timing=false;
            double ms=1000d/Watch.Frequency;
            Debug.Log($"Props124 {props124Frames} frames, tick mean {props124Total*ms/Math.Max(1,props124Frames):F4} ms, peak {props124Peak*ms:F4} ms, full frame {(Time.realtimeSinceStartupAsDouble-start)*1000/180:F2} ms");
            ReleaseCamera();
            yield return Props124Row();
            foreach(int site in new[]{3,0}){
                var p=Props124Island(site);
                var axis=Lots10.U(props124Sites[site].angle*Mathf.Deg2Rad);
                yield return Props124Visit(p+axis*8);
                var face=new Vector3(-axis.x,0,axis.y);
                var target=data.World(p,1.22f);
                yield return Props124Photo("site-"+site,target+face*4.25f+Vector3.up*.69f,target,47);
                ReleaseCamera();
            }
            yield return Props124Impact();
            props124Passed=props124Frames>0;
            Debug.Log("PROBE Props124 "+(props124Passed?"PASS":"FAIL"));
        }
    }
}
#endif
