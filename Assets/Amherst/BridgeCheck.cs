using System;
using System.IO;
using System.Collections;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Inspect the live PhysX surfaces after the full streaming transition.
        // A downward probe at the upper road must not return the bare earth.
        IEnumerator CheckOverpasses(){
            Require(testing&&auditTarget!=null,"offline bridge test only");
            page=3;mute=true;
            int topCount=0,bottomCount=0;
            float worst=0;
            using(var audit=new StreamWriter(Path.Combine(TestFolder,"contact.csv"))){
                audit.WriteLine("road,structure,top,below,worst_m");
                foreach(var b in data.spans.spans){
                    Place(b.Center,Heading(b.Axis),1);page=3;
                    Physics.SyncTransforms();
                    int n=0,lower=0;float gap=0;
                    for(float t=-b.end+.29f;t<=b.end;t+=.77f){
                        foreach(float w in new[]{-2.65f,-.9f,0,.9f,2.65f}){
                            Vector2 p=b.Point(t,w);
                            float y=b.Height(t);
                            var start=new Vector3(p.x,y+1,-p.y);
                            Require(Physics.Raycast(start,Vector3.down,out var hit,1.03f),"missing deck "+b.id+" "+t+" "+w);
                            gap=Mathf.Max(gap,Mathf.Abs(hit.point.y-y));n++;
                            if(b.LowerEdge(p)>-1||Mathf.Abs(t)>b.end-5)continue;
                            float baseY=data.Height(p);
                            Require(y-baseY>3.8f,"road separation "+b.id+" "+t+" "+w+" "+(y-baseY));
                            Require(Physics.Raycast(new Vector3(p.x,baseY+1,-p.y),Vector3.down,out hit,1.04f),"missing ground "+b.id);
                            gap=Mathf.Max(gap,Mathf.Abs(hit.point.y-baseY));lower++;
                        }
                    }
                    audit.WriteLine($"{b.id},{b.number},{n},{lower},{gap:F6}");audit.Flush();
                    Require(gap<.006f&&lower>0,"contact error "+b.id+" "+gap);
                    worst=Mathf.Max(worst,gap);topCount+=n;bottomCount+=lower;
                    yield return null;
                }
            }
            Debug.Log($"AMHERST {data.spans.spans.Length} decks {topCount} upper {bottomCount} lower collision rays max {worst:F6}m");
            foreach(var b in data.spans.spans){
                if(b.id!=1817&&b.id!=1824)continue;
                Place(b.Point(0,1.65f),Heading(b.Axis),1);page=3;
                ToggleCar();Require(walking,"door at "+b.id);
                for(int k=0;k<60;k++){Walk(.05f,1,0);Pose(.05f);}
                Require(floor==b&&b.Along(player)>7&&walker.position.y>b.datum-.25f,"walking deck "+b.id);
                for(int k=0;k<60;k++){Walk(.05f,-1,0);Pose(.05f);}
                ToggleCar();Require(!walking&&floor==b,"return to car "+b.id);
                for(int side=-1;side<=1;side+=2){
                    Vector2 origin=b.Point(-side*(b.end+13),side*1.52f);
                    Place(origin,Heading(side*b.Axis));page=3;
                    int grounded=0,steps=0,two=0,above=0;float vertical=0;
                    while(side*b.Along(player)<b.end+11&&steps<920){
                        Motor(.02f,speed<13?1:0,0,false);
                        Require(motoring,"interrupted wheel test "+b.id+" "+b.Along(player)+" "+b.Across(player));
                        int contact=0;
                        foreach(var wheel in tires)if(wheel.isGrounded)contact++;
                        if(contact==4)grounded++;
                        if(contact<3)two++;
                        if(floor==b)above++;
                        vertical=Mathf.Max(vertical,Mathf.Abs(chassis.linearVelocity.y));
                        steps++;
                    }
                    Debug.Log($"AMHERST physics {b.id} dir {side} steps {steps} four {grounded} underThree {two} onDeck {above} peakVertical {vertical:F3}");
                    Require(steps<920&&above>170&&two<7&&floor==null,"wheel crossing "+b.id);
                    ParkPhysics();
                }
            }
            // Exercise the actual A* route, both traffic levels and the camera.
            foreach(string mode in new[]{"bridge","tunnel","rocky"}){
                BridgeDeparture(mode);page=3;
                Navigate(PinId);GuidedRide();
                Require(cruise&&remaining>170&&remaining<510,"route "+mode+" "+remaining);
                int above=0,below=0,frames=0;
                bool capture=false;
                while(cruise&&frames++<3200){
                    Drive(1/30f,0,0);
                    Pose(1/30f);town.Stream(player);street=town.Street(player,floor);
                    var b=data.spans.At(player);
                    if(b==null)continue;
                    if(floor!=null)above++;else below++;
                    Require((mode=="tunnel")==b.Lower(street.id),"street match "+mode+" "+street.id);
                    if(!capture&&(mode=="tunnel"?Mathf.Abs(b.Across(player))<2:Mathf.Abs(b.Along(player))<3)){
                        capture=true;yield return Settle(8);yield return Shot(mode+"-crossing");
                    }
                }
                Debug.Log($"AMHERST guided {mode} frames {frames} above {above} below {below}");
                Require(!cruise&&capture&&(mode=="tunnel"?above==0&&below>15:above>100&&below==0),"wrong road layer "+mode);
            }
            Jump(0);OpenMap();typing=true;
            foreach(char ch in "North Hadley bridge")Listen(ch);
            Require(results.Count>0&&results[0].name==HadleyDeck,"Hadley search");
            FindStreet(results[0]);
            Debug.Log($"AMHERST map from home {tripLength:F1}m to {previewPin.name}");
            Require(tripLength>2600&&tripLength<11500,"bridge route from home");
            yield return Settle(3);
            pin=previewPin;Jump(selection);page=3;
            Require(street.name=="North Hadley Road"&&Mathf.Sin(heading)<-.9f,"North Hadley entrance");
            Debug.Log("AMHERST bridge checks passed");
        }
        void BridgeDeparture(string mode){
            if(mode=="tunnel"){
                PlaceOnLane(2586,-2123,465,-.105f,1);
                pin=data.Pin(new Vector2(-2146,727),"Route 116");
            }else if(mode=="rocky"){
                PlaceOnLane(208,-2373,1834,1,-.09f);
                pin=data.Pin(new Vector2(-2128,1812),"Rocky Hill Road");
            }else{
                PlaceOnLane(5227,-1981,644,-1,-.09f);
                pin=data.Pin(new Vector2(-2300,614),"North Hadley Road");
            }
            pin.laneStop=true;clearDay=true;LightingPreset();
        }
    }
}
