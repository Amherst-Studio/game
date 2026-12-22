using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // -amherstTest -offscreenTour -whitneyDrive [-whitneyRide].
        // The clip saves the eastbound coupe pass at 30 Hz. 10 ms motor
        // substeps and unmodified traffic. Never use this as a timing run.
        IEnumerator WhitneyDrive(){
            Require(testing&&auditTarget!=null&&page==0&&!cleanFrame&&!testThrottle&&
                castHeld.Count==0&&castTaps.Count==0&&lens.pixelWidth==1920&&lens.pixelHeight==1080,
                "Whitney drive requires isolated 1080p capture");
            float saved=Time.captureDeltaTime;
            try{
                Time.captureDeltaTime=1f/30;
                mute=true;clearDay=true;LightingPreset();Navigate(-1);
                var center=data.roads[553].points[3];
                Require((center-data.roads[716].points[2]).magnitude<.005f,"Whitney shared node");
                var bars=data.controls.Get(WorldData.Cell(center)).bars.FindAll(
                    b=>(b.point-center).sqrMagnitude<28*28&&(b.road==553||b.road==716));
                Require(bars.Count==2&&bars.TrueForAll(b=>b.road==553&&b.kind==1&&!b.allWay),
                    "Whitney two Harvard stops only");
                foreach(int dir in new[]{1,-1}){
                    // Run the game's real rule engine on the two crossing lanes.
                    // Each pass is independent. No rule consumed by a prior car.
                    var observer=new Streets.Driver();
                    var road=data.roads[716].points;
                    for(int i=-144;i<=144;i++){
                        var f=(road[i<0?2:2+dir]-road[i<0?2-dir:2]).normalized;
                        var lane=data.LanePoint(716,center+f*(.2f*i),f);
                        Require(float.IsPositiveInfinity(observer.Limit(data.controls,lane,f,6,
                            town.RoadTime,1f/30)),"Unexpected stop on North Whitney");
                    }
                }
                Debug.Log("AMHERST Whitney through 716 free 289+289");
                bool film=Array.IndexOf(Environment.GetCommandLineArgs(),"-whitneyRide")>=0;
                foreach(bool useCoupe in new[]{true,false})foreach(bool eastbound in new[]{true,false}){
                    long source=eastbound?6300399603L:6300399604L;
                    var bar=bars.Find(b=>b.source==source);
                    Require(bar!=null&&(eastbound?bar.forward.x>.97f:bar.forward.x<-.97f),
                        "Whitney Harvard approach "+source);
                    yield return WhitneyPass(useCoupe,eastbound,bar,useCoupe&&eastbound&&film);
                }
                Debug.Log("AMHERST Whitney drive passed both cars in both directions, offscreen without HUD");
            }finally{
                castHeld.Clear();castTaps.Clear();Time.captureDeltaTime=saved;
            }
        }

        IEnumerator WhitneyPass(bool useCoupe,bool eastbound,Streets.Approach bar,bool film){
            string tag=(useCoupe?"whitney-coupe":"whitney-gt")+(eastbound?"-east":"-west");
            string folder=film?Path.Combine(TestFolder,tag):null;
            if(film)Directory.CreateDirectory(folder);
            // The measured station and skew are fitted to each inbound lane.
            // Verify the packed trigger separately from the painted geometry.
            var a=eastbound?new Vector2(587.648f,1048.91089f):new Vector2(611.16335f,1049.06258f);
            var b=eastbound?new Vector2(587.108f,1051.31089f):new Vector2(610.88665f,1051.67296f);
            const float half=.2286f;
            var edge=(b-a).normalized;
            var normal=new Vector2(-edge.y,edge.x)*(eastbound?1:-1); // toward approaching car
            var post=bar.point+bar.forward*bar.span+new Vector2(-bar.forward.y,bar.forward.x)*bar.reach;
            // Follow the registered 553 polyline in travel order. The frame
            // station projects onto the incoming tangent, in metres from paint.
            var road=data.roads[553].points;
            var path=new Vector2[6];
            for(int i=0;i<6;i++){
                int k=eastbound?i:5-i;
                var f=(road[Math.Min(5,k+1)]-road[Math.Max(0,k-1)]).normalized*(eastbound?1:-1);
                path[i]=data.LanePoint(553,road[k],f);
            }
            var forward=(path[1]-path[0]).normalized;
            var line=path[0]+forward*(Vector2.Dot(a-path[0],normal)/Vector2.Dot(forward,normal));
            float Station(Vector2 p)=>Vector2.Dot(p-line,forward);
            Vector2 Guide(float at){
                int k=1;
                while(k<5&&Station(path[k])<at)k++;
                float s0=Station(path[k-1]),s1=Station(path[k]);
                return Vector2.LerpUnclamped(path[k-1],path[k],(at-s0)/(s1-s0));
            }
            float along=Vector2.Dot(line-a,edge);
            Require(along>.35f&&along<(b-a).magnitude-.35f&&Vector2.Dot(forward,bar.forward)>.995f&&
                Mathf.Abs(Vector2.Dot(line-bar.point,bar.forward))<.10f,
                "Whitney lane, measured bar and control alignment "+tag+" "+along);
            float s=-27;
            SelectVehicle(useCoupe);
            Place(Guide(s),WorldData.Heading(forward));
            yield return CastKey(Key.C);
            yield return Settle(40);
            Require(hood&&touring==useCoupe&&town.Tile(line)!=null&&
                Vector2.Distance(player,Guide(s))<.01f,"Whitney start "+tag);

            // Use the outer envelope of the actual body including mirrors
            // plus the physical collider. Check the nearest corner against
            // the near edge of the 18-inch paint, including body pitch.
            var box=chassis.GetComponent<BoxCollider>();
            var shell=new Bounds(box.center,box.size);
            Vector3 Corner(Bounds bounds,int j)=>new Vector3((j&1)==0?bounds.min.x:bounds.max.x,
                (j&2)==0?bounds.min.y:bounds.max.y,(j&4)==0?bounds.min.z:bounds.max.z);
            var body=useCoupe?coupe:concept;
            foreach(var part in body.GetComponentsInChildren<MeshFilter>(true)){
                if(part.transform.parent!=body)continue;
                for(int j=0;j<8;j++)shell.Encapsulate(car.InverseTransformPoint(part.transform.TransformPoint(Corner(part.sharedMesh.bounds,j))));
            }
            Require(shell.size.x>2&&shell.size.z>4,"Whitney car mesh bounds "+tag);
            float Clearance(){
                float gap=float.PositiveInfinity;
                for(int j=0;j<8;j++){
                    var q=chassis.transform.TransformPoint(Corner(shell,j));
                    gap=Mathf.Min(gap,Vector2.Dot(new Vector2(q.x,-q.z)-a,normal)-half);
                }
                return gap;
            }

            // Watch the actual guided stop independently. Never feed this
            // driver's cap to the manual car and never pause other traffic.
            var observer=new Streets.Driver();
            int frame=0,held=0,finished=0,rolling=0,contact=0,loose=0,stopFrame=0,shots=0;
            bool brake=false,leaving=false,finish=false,power=false,braked=false,restart=false;
            bool limited=false,released=false;
            int releaseAt=0;
            float traveled=0,gapMin=100,track=0,meshGap=0,peak=0,turnMax=0,trafficGap=500;
            float stopPosition=0;
            using(var log=new StreamWriter(Path.Combine(TestFolder,tag+".csv"))){
                log.WriteLine("frame,x,south,s_m,speed_mps,gas,turn,space,steer_deg,street,track_error_m,nose_margin_m,held_frames,depart,merge_open,traffic_m,limit_mps,contacts,loose,body_y,rf_y,lf_y,rr_y,lr_y,heading_rad,qx,qy,qz,qw");
                var heights=new float[4];
                while(frame<900&&finished<12){
                    frame++;
                    // Yield to both streams on the priority road. Compute
                    // the available gap before committing, then drive through.
                    bool open=true;
                    foreach(var item in traffic){
                        if(item.road.id!=716)continue;
                        float ahead=(item.position.y-road[3].y)*item.step;
                        if(ahead> -8&&ahead<68)open=false;
                    }
                    if(held>=51&&released&&open)leaving=true;
                    float stopping=speed*speed/21.5f;
                    if(!leaving&&s>=-3.96f-stopping)brake=true;
                    if(leaving&&s>=36-stopping)finish=true;
                    bool slowing=finish||brake&&!leaving;
                    bool hold=slowing&&speed<.55f;
                    float cap=!leaving?7.1f:6.65f;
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
                        Require(tile!=null,"Whitney wheel off loaded tile");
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
                    if(released){
                        Require(float.IsPositiveInfinity(limit),"Second stop on Harvard exit "+tag+" "+frame);
                    }else if(float.IsPositiveInfinity(limit)){
                        Require(limited&&held>=37&&!leaving,"Whitney missing or early release "+tag);
                        released=true;releaseAt=frame;
                    }else{
                        float ahead=Vector2.Dot(bar.point-player,bar.forward);
                        float expected=Mathf.Sqrt(7.4f*Mathf.Max(0,ahead-3.05f));
                        Require(Mathf.Abs(expected-limit)<.005f,"Whitney observed wrong stop "+tag);
                    }
                    if(!leaving){
                        gapMin=Mathf.Min(gapMin,margin);
                        limited|=limit<3;
                        if(hold&&Mathf.Abs(speed)<.07f&&delta<.005f){
                            if(held==0){stopFrame=frame;stopPosition=s;}
                            held++;
                            Require(Mathf.Abs(s-stopPosition)<.035f&&ground==4&&margin<1.9f,"Whitney stationary drift "+tag);
                        }else Require(held==0,"Whitney premature departure "+tag);
                    }
                    finished=finish&&hold&&Mathf.Abs(speed)<.15f?finished+1:0;
                    var attitude=chassis.rotation;
                    log.WriteLine(FormattableString.Invariant($"{frame},{player.x:F4},{player.y:F4},{s:F4},{speed:F4},{gas},{turn},{(hold?1:0)},{steerDegrees:F2},{street.id},{error:F4},{margin:F4},{held},{(leaving?1:0)},{(open?1:0)},{near:F3},{limit:F3},{ground},{dirt},{chassis.position.y:F5},{heights[0]:F5},{heights[1]:F5},{heights[2]:F5},{heights[3]:F5},{heading:F7},{attitude.x:F7},{attitude.y:F7},{attitude.z:F7},{attitude.w:F7}"));
                    Require(motoring&&!chassis.isKinematic&&!walking&&!cruise&&hood&&!inspecting&&page==0&&!cleanFrame&&
                        delta<.45f&&error<1&&near>2.7f&&Mathf.Abs(Time.deltaTime-1f/30)<.0001f&&
                        (street.id==553||street.id==716&&Mathf.Abs(player.x-road[3].x)<3),"Whitney path or traffic "+tag+" frame "+frame);
                    if(!leaving)Require(margin>.08f&&street.id==553,"Whitney crossed stop paint "+tag);
                    bool photo=shots==0&&s>=-15||shots==1&&s>=-9.5f||shots==2&&held>=18||
                        shots==3&&s>=5||shots==4&&s>=18;
                    if(film||photo){
                        string id=photo?tag+"-"+new[]{"approach","sign","stop","cross","exit"}[shots]:null;
                        yield return WhitneyPhoto(id,shots,a,b,normal,post,frame,folder);
                        if(photo)shots++;
                    }
                }
            }
            castHeld.Clear();
            Debug.Log($"AMHERST {tag} frames={frame} travel={traveled:F2} contact={contact}/{4*rolling} loose={loose} meshGap={meshGap:F4} source={bar.source} stoppedAt={stopFrame} release={releaseAt} dwell={held} margin={gapMin:F3} steer={turnMax:F1} speed={peak:F2} track={track:F3} traffic={trafficGap:F2}");
            Require(held>=51&&released&&limited&&gapMin>.08f&&power&&braked&&restart,"Whitney stop and restart "+tag);
            Require(rolling>210&&contact==4*rolling&&loose==0&&meshGap<.015f,"Whitney tire contacts "+tag);
            Require(shots==5&&track<1&&peak>6&&traveled>60&&s>34&&street.id==553&&finished==12,"Whitney finish "+tag);
        }

        IEnumerator WhitneyPhoto(string id,int index,Vector2 a,Vector2 b,Vector2 normal,Vector2 post,int frame,string folder){
            yield return new WaitForEndOfFrame();
            var image=CaptureView();
            try{
                if(folder!=null)File.WriteAllBytes(Path.Combine(folder,frame.ToString("D4")+".jpg"),image.EncodeToJPG(94));
                if(id==null)yield break;
                File.WriteAllBytes(Path.Combine(TestFolder,id+".png"),image.EncodeToPNG());
                var eye=lens.transform.position;
                var dir=lens.transform.forward;
                Debug.Log(FormattableString.Invariant($"AMHERST Whitney lens {id} {frame} {eye.x:R} {eye.y:R} {eye.z:R} {dir.x:R} {dir.y:R} {dir.z:R} {lens.fieldOfView:R}"));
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
                // Probe rendered paint against the approaching asphalt.
                // At the stop itself the hood lens crops the near edge.
                int samples=0,bright=0;
                for(int i=1;i<=32;i++){
                    var q=Vector2.Lerp(a,b,i/33f);
                    float white=Read(q),asphalt=Read(q+normal*.55f);
                    if(white<0||asphalt<0)continue;
                    samples++;
                    if(white-asphalt>14)bright++;
                }
                var sign=Pixel(data.World(post,2.49f));
                Debug.Log($"AMHERST Whitney paint {id} visible={bright}/{samples} postPx={sign}");
                if(index<2)Require(samples>=29&&bright>=samples*.72f&&sign.z>0&&sign.x>52&&sign.x<1868&&
                    sign.y>52&&sign.y<1028,"Whitney stop stripe or sign cropped "+id);
            }finally{Destroy(image);}
        }
    }
}
