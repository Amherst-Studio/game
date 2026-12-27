#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst
{
    // -amherstTest -detail -groundEdges: brakes from 100 km/h over open ground, in eight directions and each time from
    // another point of the physics step, first without the contact filter of Streaming.cs and then with it. No car on its
    // wheels may be stopped by the edge between two triangles of level ground.
    public sealed partial class Homecoming
    {
        // Open ground: nothing solid within 2 m of the line, and no step in it.
        bool EdgeLineFree(Vector2 from,Vector2 way,float length){
            float last=data.Height(from);
            for(float d=0;d<=length;d+=1.5f){
                var p=from+way*d;float h=data.Height(p);
                if(town.Blocked(p,2)||Mathf.Abs(h-last)>.35f)return false;
                int n=solid8.Query(p,2,solid8Found);
                for(int i=0;i<n;i++){
                    var f=solid8Found[i];var off=p-f.c;          // Query only looks through the buckets
                    float x=f.circle?off.magnitude-f.r:Mathf.Max(Mathf.Abs(Vector2.Dot(off,f.axis))-f.hx,Mathf.Abs(off.x*f.axis.y-off.y*f.axis.x)-f.hz);
                    if(x<2&&f.y1>h+.1f&&f.y0<h+2)return false;
                }
                last=h;
            }
            return true;
        }
        IEnumerator GroundEdgeProbe(){
            mute=true;page=0;
            QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
            yield return Settle(60);
            Vector2[] places={new Vector2(2215,972),new Vector2(2120,900),new Vector2(2300,1010),new Vector2(-900,-1350),new Vector2(478.9f,2557.5f)};
            var lines=new List<(Vector2 from,float bearing)>();
            int[] stops=new int[2];float[] worst=new float[2];int passes=0;
            foreach(var place in places){
                Place(place,0);yield return Settle(90);
                lines.Clear();
                for(int turn=0;turn<8;turn++)for(int ring=0;ring<6;ring++){
                    float bearing=turn*Mathf.PI/4;
                    var from=place+WorldData.Direction(ring*Mathf.PI/3)*(ring*8);
                    if(!EdgeLineFree(from-WorldData.Direction(bearing)*3,WorldData.Direction(bearing),42))continue;
                    lines.Add((from,bearing));break;
                }
                Debug.Log($"GROUNDEDGES {lines.Count} of 8 directions free at {place}");
                for(int filter=0;filter<2;filter++){
                    town.EdgeFilter(filter==1);
                    foreach(var line in lines)for(int k=0;k<10;k++){
                        Place(line.from+WorldData.Direction(line.bearing)*(k*.137f),line.bearing+(k-5)*.01f);
                        speed=28;Engage();
                        castHeld.Clear();castHeld.Add(Key.S);
                        float before=chassis.linearVelocity.magnitude,lost=0;
                        for(float t=0;t<.8f;t+=Time.deltaTime){
                            yield return null;
                            float now=chassis.linearVelocity.magnitude;
                            lost=Mathf.Max(lost,before-now-12*Time.deltaTime);before=now;      // more than any brake takes
                        }
                        castHeld.Clear();
                        if(lost>4)stops[filter]++;
                        worst[filter]=Mathf.Max(worst[filter],lost);
                        if(filter==1)passes++;
                    }
                }
            }
            town.EdgeFilter(true);
            Debug.Log($"GROUNDEDGES {(passes>=80?"PASS":"FAIL")} enough open ground: {passes} passes each way");
            Debug.Log($"GROUNDEDGES {(stops[0]>0?"PASS":"FAIL")} the fault is there without the filter: stopped {stops[0]} times, at most {worst[0]:F1} m/s at once");
            Debug.Log($"GROUNDEDGES {(passes>0&&stops[1]==0?"PASS":"FAIL")} no stop with it: {stops[1]} times, at most {worst[1]:F1} m/s at once, {Neighborhood.groundGhosts} false contacts dropped");
        }
    }
    public sealed partial class Neighborhood
    {
        internal void EdgeFilter(bool on){foreach(var b in active.Values)if(b.contact!=null)b.contact.hasModifiableContacts=on;}
    }
}
#endif
