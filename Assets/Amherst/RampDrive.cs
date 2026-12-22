using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // -amherstTest -offscreenTour -rampDrive. Add -raisedTable to
        // require the physical crest on every wheel. No save access.
        IEnumerator RampDrive(){
            Require(testing&&auditTarget!=null&&page==0&&!cleanFrame&&!testThrottle&&
                castHeld.Count==0&&castTaps.Count==0&&lens.pixelWidth==1920&&lens.pixelHeight==1080,
                "Ramp drive requires isolated offscreen 1080p");
            bool raised=Array.IndexOf(Environment.GetCommandLineArgs(),"-raisedTable")>=0;
            float prior=Time.captureDeltaTime;
            try {
                // Sample each rendered update. Motor continues to simulate
                // in ordinary 10 ms substeps, with no direct chassis writes.
                Time.captureDeltaTime=1f/30;
                mute=true;clearDay=true;LightingPreset();Navigate(-1);
                yield return RampPass(true,raised);
                yield return RampPass(false,raised);
                Debug.Log($"AMHERST Wildwood ramp drive passed raised={raised} 1080p fixed capture without HUD");
            }finally{
                castHeld.Clear();castTaps.Clear();Time.captureDeltaTime=prior;
            }
        }

        IEnumerator RampPass(bool inbound,bool raised){
            // 2025 paint axes in map metres. The registered road 808 now
            // bends west at the south end. Aim along its right-hand lane
            // through the opening, without changing the route or terrain.
            var center=new Vector2(41.040823f,307.58743f);
            var across=new Vector2(.9973461f,.07280627f);
            var south=new Vector2(-across.y,across.x);
            int sign=inbound?1:-1;
            string tag=inbound?"ramp-in":"ramp-out";
            Vector2 Guide(float station){
                float x=inbound?39.8f+.0056f*station*station:
                    42.57f+.079f*station+.002f*station*station;
                return new Vector2(x,center.y+sign*station);
            }
            float s=-16.6f;
            SelectVehicle(inbound);
            Place(Guide(s),WorldData.Heading(Guide(s+1)-Guide(s)));
            yield return CastKey(Key.C);
            yield return Settle(38);
            Require(hood&&!inspecting&&town.Tile(player)!=null&&touring==inbound&&
                Vector2.Distance(Guide(s),player)<.01f,"ramp departure "+tag);
            // Symmetric bands in crossing coordinates. The reference chord
            // is fitted to actual contacts along each distinct wheel path.
            var count=new int[4,3];
            var sum=new Vector2[4,3];
            var previous=new Vector3[4];
            var gates=new[]{-14f,-9.4f,-5.45f};
            var labels=new[]{"approach","sign","rail"};
            int frame=0,still=0,snap=0,moving=0,contacts=0,loose=0;
            float speedMax=0,turnMax=0,gapMax=0,errorMax=0,stepMax=0,meshMax=0,travel=0;
            bool powered=false,braked=false,stop=false;
            using(var log=new StreamWriter(Path.Combine(TestFolder,tag+".csv"))){
                log.WriteLine("frame,x,south,station_m,speed_mps,gas,turn,hold,steer_deg,body_y,body_vy,street,route_error_m,track_error_m,wheel,grounded,loose,hit_x,hit_south,hit_y,u_m,v_m,mesh_y,hub_y,spring_travel_m,load_N,rpm");
                while(frame<390&&still<12){
                    frame++;
                    var rear=player-WorldData.Direction(heading)*(touring?1.325f:1.313f);
                    var ray=Guide(s+Mathf.Clamp(1.6f+.42f*speed,3.3f,4.8f))-rear;
                    float desired=Mathf.Atan2((touring?5.3f:5.598f)*Mathf.Sin(Angle(heading,WorldData.Heading(ray))),ray.magnitude)*Mathf.Rad2Deg;
                    if(s>=12.6f-speed*speed/14)stop=true;
                    bool hold=stop&&speed<.55f;
                    int turn=stop?0:desired>.4f&&steerDegrees<desired+.35f?1:desired<-.4f&&steerDegrees>desired-.35f?-1:0;
                    int gas=stop?(hold?0:-1):speed<5.25f?1:speed>6.1f?-1:0;
                    castHeld.Clear();
                    if(gas!=0)castHeld.Add(gas>0?Key.W:Key.S);
                    if(turn!=0)castHeld.Add(turn>0?Key.D:Key.A);
                    if(hold)castHeld.Add(Key.Space);
                    var last=player;
                    yield return null;
                    float delta=Vector2.Distance(player,last);
                    travel+=delta;s=sign*(player.y-center.y);
                    float err=Vector2.Distance(player,Guide(s));
                    Require(motoring&&!chassis.isKinematic&&!walking&&!cruise&&hood&&!inspecting&&
                        page==0&&!cleanFrame&&delta<.45f&&err<.75f&&street.id==808&&
                        Mathf.Abs(Time.deltaTime-1f/30)<.0001f,"ramp control "+tag+" frame "+frame);
                    errorMax=Mathf.Max(errorMax,err);
                    gapMax=Mathf.Max(gapMax,street.distance);
                    speedMax=Mathf.Max(speedMax,speed);
                    turnMax=Mathf.Max(turnMax,Mathf.Abs(steerDegrees));
                    if(speed>1)moving++;
                    for(int i=0;i<4;i++){
                        var wheel=tires[i];
                        var pos=wheel.transform.position;
                        var xz=new Vector2(pos.x,-pos.z);
                        var tile=town.Tile(xz);
                        Require(tile!=null,"ramp tire tile");
                        bool dirt=LooseGround(xz,tile.At(xz));
                        if(dirt)loose++;
                        powered|=wheel.motorTorque>100&&speed>1;
                        braked|=stop&&gas<0&&wheel.brakeTorque>1500&&speed>1;
                        wheel.GetWorldPose(out var hub,out _);
                        float stroke=wheel.suspensionDistance-Vector3.Dot(pos-hub,wheel.transform.up);
                        bool grounded=wheel.GetGroundHit(out var hit)&&wheel.isGrounded;
                        var p=new Vector2(hit.point.x,-hit.point.z);
                        float u=Vector2.Dot(p-center,across),v=Vector2.Dot(p-center,south);
                        float meshY=grounded?data.Height(p):float.NaN;
                        if(grounded){
                            if(speed>1)contacts++;
                            if(frame>1&&previous[i]!=Vector3.zero)stepMax=Mathf.Max(stepMax,Mathf.Abs(previous[i].y-hit.point.y));
                            meshMax=Mathf.Max(meshMax,Mathf.Abs(hit.point.y-meshY));
                            int band=Mathf.Abs(v)<.8f?1:Mathf.Abs(v)>5.5f&&Mathf.Abs(v)<7.2f?(v<0?0:2):-1;
                            if(band>=0){
                                if(band==1)Require(Mathf.Abs(u)<4.2672f&&speed>4,"tire beyond crossing or stopped");
                                count[i,band]++;sum[i,band]+=new Vector2(v,hit.point.y);
                            }
                        }
                        previous[i]=grounded?hit.point:Vector3.zero;
                        log.WriteLine(FormattableString.Invariant($"{frame},{player.x:F4},{player.y:F4},{s:F4},{speed:F4},{gas},{turn},{(hold?1:0)},{steerDegrees:F3},{chassis.position.y:F5},{chassis.linearVelocity.y:F5},{street.id},{street.distance:F4},{err:F4},{i},{(grounded?1:0)},{(dirt?1:0)},{p.x:F4},{p.y:F4},{hit.point.y:F5},{u:F4},{v:F4},{meshY:F5},{hub.y:F5},{stroke:F5},{hit.force:F2},{wheel.rpm:F3}"));
                    }
                    still=hold&&Mathf.Abs(speed)<.25f?still+1:0;
                    if(snap<gates.Length&&s>=gates[snap]){
                        string name=tag+"-"+labels[snap++];
                        var eye=lens.transform.position;
                        var dir=lens.transform.forward;
                        Debug.Log(FormattableString.Invariant($"AMHERST Ramp lens {name} {frame} {eye.x:R} {eye.y:R} {eye.z:R} {dir.x:R} {dir.y:R} {dir.z:R} {lens.fieldOfView:R}"));
                        yield return Shot(name);
                    }
                }
            }
            castHeld.Clear();
            Debug.Log($"AMHERST {tag} frames={frame} motion={travel:F2} speed={speedMax:F2} steer={turnMax:F2} track={errorMax:F3} street={gapMax:F3} contacts={contacts}/{moving*4} loose={loose} maxStep={stepMax:F4} meshGap={meshMax:F4}");
            Require(still==12&&snap==3&&s>10.5f&&travel>27&&speedMax>5&&turnMax>.25f&&powered&&braked,"ramp braking or steering "+tag);
            Require(moving>110&&contacts==moving*4&&loose==0&&stepMax<.025f&&meshMax<.015f,"ramp contact "+tag);
            for(int i=0;i<4;i++){
                for(int b=0;b<3;b++)Require(count[i,b]>=6,"missing tire band "+tag);
                Vector2 a=sum[i,0]/count[i,0],mid=sum[i,1]/count[i,1],beyond=sum[i,2]/count[i,2];
                float rise=mid.y-Mathf.Lerp(a.y,beyond.y,Mathf.InverseLerp(a.x,beyond.x,mid.x));
                Debug.Log($"AMHERST {tag} wheel={i} chordRise={rise:F5} samples={count[i,0]}/{count[i,1]}/{count[i,2]}");
                if(raised)Require(rise>.05f&&rise<.11f,"ramp contact rise "+tag+" tire "+i+" "+rise);
            }
        }
    }
}
