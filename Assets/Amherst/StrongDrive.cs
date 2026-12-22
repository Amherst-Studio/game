using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // -amherstTest -offscreenTour -strongDrive. All movement after
        // Place comes from the normal keyboard path and 10 ms motor steps.
        // This is a fixed-step visual and contact test, never a timing run.
        IEnumerator StrongDrive(){
            Require(testing&&auditTarget!=null&&page==0&&!cleanFrame&&!testThrottle&&
                castHeld.Count==0&&castTaps.Count==0&&lens.pixelWidth==1920&&lens.pixelHeight==1080,
                "Strong drive requires isolated 1080p capture");
            float saved=Time.captureDeltaTime;
            try{
                Time.captureDeltaTime=1f/30;
                mute=true;clearDay=true;LightingPreset();Navigate(-1);
                yield return StrongPass(true);
                yield return StrongPass(false);
                Debug.Log("AMHERST Strong drive passed coupe and GT, 809 to 477, offscreen without HUD");
            }finally{
                castHeld.Clear();castTaps.Clear();Time.captureDeltaTime=saved;
            }
        }

        IEnumerator StrongPass(bool useCoupe){
            string tag=useCoupe?"strong-coupe":"strong-gt";
            var west=new Vector2(49.133f,206.269f);
            var east=new Vector2(55.814f,203.820f);
            var edge=(east-west).normalized;
            var normal=new Vector2(-edge.y,edge.x);
            const float half=.1524f;
            var road=data.roads[809].points;
            var forward=(road[1]-road[0]).normalized;
            var lane=data.LanePoint(809,road[1],forward);
            var line=lane+forward*(Vector2.Dot(west-lane,normal)/Vector2.Dot(forward,normal));
            Require(Vector2.Distance(line,new Vector2(51.273847f,205.484247f))<.02f,"Strong 809 outbound lane");
            var bars=data.controls.Get(WorldData.Cell(line)).bars.FindAll(a=>a.road==809&&a.kind==1);
            Require(bars.Count==1&&bars[0].source==-16,"one driveway stop");
            var bar=bars[0];
            var post=bar.point+bar.forward*bar.span+new Vector2(-bar.forward.y,bar.forward.x)*bar.reach;
            Require(Mathf.Abs(Vector2.Dot(bar.point-line,forward))<.03f&&
                Vector2.Dot(bar.forward,forward)>.999f,"Strong stop trigger at oblique paint");

            // A shallow right turn onto eastbound Strong. The circular
            // segment starts at the oblique stripe, after a full stop.
            const float radius=9.65f;
            float from=WorldData.Heading(forward),to=64.1f*Mathf.Deg2Rad,length=radius*(to-from);
            var pivot=line+new Vector2(-forward.y,forward.x)*radius;
            var tail=pivot+new Vector2(-Mathf.Cos(to),-Mathf.Sin(to))*radius;
            var exit=WorldData.Direction(to);
            Vector2 Guide(float at){
                // Follow the surveyed 33 cm bow of the paired yellow lines
                // from wildwood-drive.mjs. Blend the test driver's inputs
                // back to the stop-line heading before the right turn.
                if(at<=0){
                    float bow=.32f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-5,-12,at));
                    return line+at*forward+new Vector2(-forward.y,forward.x)*bow;
                }
                if(at>=length)return tail+exit*(at-length);
                float a=from+at/radius;
                return pivot-radius*new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            }
            float Station(Vector2 p){
                float start=Vector2.Dot(p-line,forward),end=Vector2.Dot(p-tail,exit);
                if(start<0)return start;
                if(end>0)return length+end;
                return radius*(Mathf.Atan2(pivot.y-p.y,pivot.x-p.x)-from);
            }
            float s=-30;
            SelectVehicle(useCoupe);
            Place(Guide(s),from);
            yield return CastKey(Key.C);
            yield return Settle(40);
            Require(hood&&touring==useCoupe&&town.Tile(line)!=null&&
                Vector2.Distance(player,Guide(s))<.01f,"Strong start "+tag);

            // Use the outer envelope of the actual body including mirrors
            // plus the physical collider. Check the nearest corner against
            // the near edge of the 12-inch paint, including body pitch.
            var box=chassis.GetComponent<BoxCollider>();
            var shell=new Bounds(box.center,box.size);
            Vector3 Corner(Bounds b,int j)=>new Vector3((j&1)==0?b.min.x:b.max.x,
                (j&2)==0?b.min.y:b.max.y,(j&4)==0?b.min.z:b.max.z);
            var body=useCoupe?coupe:concept;
            foreach(var part in body.GetComponentsInChildren<MeshFilter>(true)){
                if(part.transform.parent!=body)continue;
                for(int j=0;j<8;j++)shell.Encapsulate(car.InverseTransformPoint(part.transform.TransformPoint(Corner(part.sharedMesh.bounds,j))));
            }
            Require(shell.size.x>2&&shell.size.z>4,"Strong car mesh bounds "+tag);
            float Clearance(){
                float gap=float.PositiveInfinity;
                for(int j=0;j<8;j++){
                    var q=chassis.transform.TransformPoint(Corner(shell,j));
                    gap=Mathf.Min(gap,Vector2.Dot(new Vector2(q.x,-q.z)-west,normal)-half);
                }
                return gap;
            }

            // Watch the actual guided stop independently. Never feed this
            // driver's cap to the manual car and never pause other traffic.
            var observer=new Streets.Driver();
            int frame=0,held=0,finished=0,rolling=0,contact=0,loose=0,stopFrame=0,shots=0;
            bool brake=false,leaving=false,finish=false,power=false,braked=false,restart=false;
            bool limited=false,released=false;
            float traveled=0,gapMin=100,track=0,meshGap=0,peak=0,turnMax=0,trafficGap=500;
            float stopPosition=0;
            using(var log=new StreamWriter(Path.Combine(TestFolder,tag+".csv"))){
                log.WriteLine("frame,x,south,s_m,speed_mps,gas,turn,space,steer_deg,street,track_error_m,nose_margin_m,held_frames,depart,merge_open,traffic_m,limit_mps,contacts,loose,body_y,rf_y,lf_y,rr_y,lr_y,heading_rad,qx,qy,qz,qw");
                var heights=new float[4];
                while(frame<900&&finished<12){
                    frame++;
                    // Reserve a clear approach to the merge. Cars heading
                    // west use the opposite lane, also checked below.
                    bool open=true;
                    foreach(var item in traffic){
                        if(item.road.id!=477||item.step<0)continue;
                        if(item.position.x> -12&&item.position.x<65)open=false;
                    }
                    if(held>=51&&released&&open)leaving=true;
                    float stopping=speed*speed/21.5f;
                    if(!leaving&&s>=-3.8f-stopping)brake=true;
                    if(leaving&&s>=28-stopping)finish=true;
                    bool slowing=finish||brake&&!leaving;
                    bool hold=slowing&&speed<.55f;
                    float cap=!leaving?7.1f:s<13?4.8f:6.3f;
                    int gas=slowing?(hold?0:-1):speed<cap-.15f?1:speed>cap+.65f?-1:0;
                    var rear=player-WorldData.Direction(heading)*(touring?1.325f:1.313f);
                    var ray=Guide(s+Mathf.Clamp(1.3f+.37f*speed,2.9f,4.8f))-rear;
                    float desired=Mathf.Atan2((touring?5.3f:5.598f)*Mathf.Sin(Angle(heading,WorldData.Heading(ray))),ray.magnitude)*Mathf.Rad2Deg;
                    int turn=slowing?0:desired>.4f&&steerDegrees<desired+.35f?1:desired<-.4f&&steerDegrees>desired-.35f?-1:0;
                    castHeld.Clear();
                    if(gas!=0)castHeld.Add(gas>0?Key.W:Key.S);
                    if(turn!=0)castHeld.Add(turn>0?Key.D:Key.A);
                    if(hold)castHeld.Add(Key.Space);
                    var last=player;
                    yield return null;
                    s=Station(player);
                    float delta=Vector2.Distance(last,player),error=Vector2.Distance(player,Guide(s));
                    float margin=Clearance();
                    int ground=0,dirt=0;
                    for(int i=0;i<4;i++){
                        var wheel=tires[i];
                        var at=wheel.transform.position;
                        var p=new Vector2(at.x,-at.z);
                        var tile=town.Tile(p);
                        Require(tile!=null,"Strong wheel off loaded tile");
                        if(LooseGround(p,tile.At(p)))dirt++;
                        if(wheel.GetGroundHit(out var hit)&&wheel.isGrounded){
                            ground++;heights[i]=hit.point.y;
                            meshGap=Mathf.Max(meshGap,Mathf.Abs(heights[i]-data.Height(new Vector2(hit.point.x,-hit.point.z))));
                        }else heights[i]=float.NaN;
                        if(wheel.motorTorque>100&&speed>1){if(leaving)restart=true;else power=true;}
                        braked|=!leaving&&brake&&gas<0&&wheel.brakeTorque>1500&&speed>1;
                    }
                    if(speed>1){rolling++;contact+=ground;}
                    loose+=dirt;peak=Mathf.Max(peak,speed);turnMax=Mathf.Max(turnMax,Mathf.Abs(steerDegrees));
                    traveled+=delta;track=Mathf.Max(track,error);
                    float near=500;
                    foreach(var other in town.passing){
                        Vector2 q=new Vector2(other.pose.m03,-other.pose.m23);
                        near=Mathf.Min(near,Vector2.Distance(q,player));
                    }
                    trafficGap=Mathf.Min(trafficGap,near);
                    float limit=observer.Limit(data.controls,player,WorldData.Direction(heading),speed,town.RoadTime,Time.deltaTime);
                    if(!leaving){
                        gapMin=Mathf.Min(gapMin,margin);
                        limited|=limit<3;
                        if(hold&&Mathf.Abs(speed)<.07f&&delta<.005f){
                            if(held==0){stopFrame=frame;stopPosition=s;}
                            held++;
                            released|=limited&&float.IsPositiveInfinity(limit);
                            Require(Mathf.Abs(s-stopPosition)<.035f&&ground==4&&margin<1.9f,"Strong stationary drift "+tag);
                        }else Require(held==0,"Strong premature departure "+tag);
                    }
                    finished=finish&&hold&&Mathf.Abs(speed)<.15f?finished+1:0;
                    var attitude=chassis.rotation;
                    log.WriteLine(FormattableString.Invariant($"{frame},{player.x:F4},{player.y:F4},{s:F4},{speed:F4},{gas},{turn},{(hold?1:0)},{steerDegrees:F2},{street.id},{error:F4},{margin:F4},{held},{(leaving?1:0)},{(open?1:0)},{near:F3},{limit:F3},{ground},{dirt},{chassis.position.y:F5},{heights[0]:F5},{heights[1]:F5},{heights[2]:F5},{heights[3]:F5},{heading:F7},{attitude.x:F7},{attitude.y:F7},{attitude.z:F7},{attitude.w:F7}"));
                    Require(motoring&&!chassis.isKinematic&&!walking&&!cruise&&hood&&!inspecting&&page==0&&!cleanFrame&&
                        delta<.45f&&error<1&&near>2.7f&&Mathf.Abs(Time.deltaTime-1f/30)<.0001f&&
                        (street.id==809||street.id==477),"Strong path or traffic "+tag+" frame "+frame);
                    if(!leaving)Require(margin>.05f&&street.id==809,"Strong crossed stop paint "+tag);
                    if(shots==0&&s>=-15||shots==1&&s>=-9.5f||shots==2&&held>=18||shots==3&&s>=6||shots==4&&s>=21){
                        string id=tag+"-"+new[]{"approach","sign","stop","turn","street"}[shots];
                        yield return StrongPhoto(id,shots++,west,east,normal,post,frame);
                    }
                }
            }
            castHeld.Clear();
            Debug.Log($"AMHERST {tag} frames={frame} travel={traveled:F2} contact={contact}/{4*rolling} loose={loose} meshGap={meshGap:F4} stoppedAt={stopFrame} dwell={held} margin={gapMin:F3} steer={turnMax:F1} speed={peak:F2} track={track:F3} traffic={trafficGap:F2}");
            Require(held>=51&&released&&limited&&gapMin>.05f&&power&&braked&&restart,"Strong stop and restart "+tag);
            Require(rolling>210&&contact==4*rolling&&loose==0&&meshGap<.015f,"Strong tire contacts "+tag);
            Require(shots==5&&turnMax>9&&track<1&&peak>6&&traveled>55&&s>26&&street.id==477&&finished==12,"Strong finish "+tag);
        }

        IEnumerator StrongPhoto(string id,int index,Vector2 west,Vector2 east,Vector2 normal,Vector2 post,int frame){
            yield return new WaitForEndOfFrame();
            var image=CaptureView();
            try{
                File.WriteAllBytes(Path.Combine(TestFolder,id+".png"),image.EncodeToPNG());
                var eye=lens.transform.position;
                var dir=lens.transform.forward;
                Debug.Log(FormattableString.Invariant($"AMHERST Strong lens {id} {frame} {eye.x:R} {eye.y:R} {eye.z:R} {dir.x:R} {dir.y:R} {dir.z:R} {lens.fieldOfView:R}"));
                if(index>2)yield break;
                var rgb=image.GetPixels32();
                Vector3 Pixel(Vector3 p){
                    // The hidden window can be 320x180 even though the
                    // camera is drawing into a full 1920x1080 target.
                    var view=lens.WorldToViewportPoint(p);
                    return new Vector3(view.x*image.width,view.y*image.height,view.z);
                }
                float Read(Vector2 p){
                    var px=Pixel(data.World(p,.012f));
                    int x=Mathf.FloorToInt(px.x),y=Mathf.FloorToInt(px.y);
                    if(px.z<=0||x<1||x>=1919||y<1||y>=1079)return -1;
                    float sum=0;
                    for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                        var c=rgb[x+i+(y+j)*1920];
                        sum+=.2126f*c.r+.7152f*c.g+.0722f*c.b;
                    }
                    return sum/9;
                }
                // Probe rendered paint against the asphalt on the school
                // side. At the stop itself the hood lens crops the near edge.
                int samples=0,bright=0;
                for(int i=1;i<=32;i++){
                    var q=Vector2.Lerp(west,east,i/33f);
                    float white=Read(q),asphalt=Read(q+normal*.55f);
                    if(white<0||asphalt<0)continue;
                    samples++;
                    if(white-asphalt>14)bright++;
                }
                var sign=Pixel(data.World(post,2.49f));
                Debug.Log($"AMHERST Strong paint {id} visible={bright}/{samples} postPx={sign}");
                if(index<2)Require(samples>=29&&bright>=samples*.72f&&sign.z>0&&sign.x>52&&sign.x<1868&&
                    sign.y>52&&sign.y<1028,"Strong stop stripe or sign cropped "+id);
            }finally{Destroy(image);}
        }
    }
}
