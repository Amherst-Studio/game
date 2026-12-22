using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // Fixed-step driving test. A* and GuidedPath supply the reference
        // line, but only normal W/A/S/D/Space input moves the chassis.
        IEnumerator WildwoodDrive(){
            Require(testing&&auditTarget!=null&&page==0&&!cleanFrame&&!testThrottle&&castHeld.Count==0,
                "Wildwood requires an isolated offscreen drive");
            int clock=Time.captureFramerate;
            Time.captureFramerate=30;
            mute=true;clearDay=true;LightingPreset();Navigate(-1);
            try {
                for(int pass=0;pass<2;pass++)yield return WildwoodPass(pass==1);
                Debug.Log("AMHERST Wildwood 2277 both drives passed, six 1080p offscreen views without the HUD. Fixed capture, no performance timing.");
            }finally{
                castHeld.Clear();
                Time.captureFramerate=clock;
            }
        }

        IEnumerator WildwoodPass(bool inbound){
            var p=data.roads[2277].points;
            Require(p.Length==24&&p[7]==p[23]&&p[19]==new Vector2(91.22f,247.95f)&&
                p[20]==new Vector2(85,256.6f)&&p[21]==new Vector2(82.3f,269.7f),"registered Wildwood drive");
            // Intermediate stops keep A* on the long side of the loop. Both
            // directions traverse the west head, east bend and two crossings.
            int[] pins=inbound?new[]{22,17,10,7}:new[]{7,10,17,22};
            var origin=p[pins[0]];
            var plan=new List<Vector2>();
            for(int i=1;i<pins.Length;i++){
                var pin=data.Pin(p[pins[i]],"Wildwood");
                var leg=data.Route(p[pins[i-1]],pin);
                Require(leg.Count>0&&Vector2.Distance(leg[leg.Count-1],p[pins[i]])<.006f,"Wildwood pin "+pins[i]);
                plan.AddRange(leg);
            }
            Require(plan.Count==15,"Wildwood A* path length "+plan.Count);
            for(int i=0;i<plan.Count;i++)
                Require(Vector2.Distance(plan[i],p[inbound?21-i:8+i])<.006f,"Wildwood route station "+i);
            var path=new GuidedPath(origin,plan);
            var line=new List<Vector2>{origin};line.AddRange(path.points);
            var arc=new float[line.Count];
            for(int i=1;i<line.Count;i++)arc[i]=arc[i-1]+Vector2.Distance(line[i-1],line[i]);
            float end=arc[arc.Length-1];
            Require(end>228&&end<231,"Wildwood length "+end);
            Vector2 Ahead(float meters){
                int j=1;
                while(j+1<line.Count&&arc[j]<meters)j++;
                return Vector2.Lerp(line[j-1],line[j],Mathf.InverseLerp(arc[j-1],arc[j],meters));
            }
            float Project(Vector2 point,out float gap){
                float best=float.PositiveInfinity,along=0;
                for(int i=1;i<line.Count;i++){
                    Vector2 axis=line[i]-line[i-1],local=point-line[i-1];
                    float t=Mathf.Clamp01(Vector2.Dot(axis,local)/axis.sqrMagnitude);
                    float q=(local-t*axis).sqrMagnitude;
                    if(q>=best)continue;
                    best=q;along=Mathf.Lerp(arc[i-1],arc[i],t);
                }
                gap=Mathf.Sqrt(best);return along;
            }
            string tag=inbound?"wild-gt":"wild-coupe";
            float[] shots=inbound?new[]{11f,29f,184f}:new[]{23f,100f,182f};
            SelectVehicle(!inbound);
            Place(origin,WorldData.Heading(line[1]-origin));
            yield return Settle(40);
            Require(lens.pixelWidth==1920&&lens.pixelHeight==1080&&town.Tile(origin)!=null&&
                Vector2.Distance(origin,player)<.01f&&touring!=inbound,"Wildwood start "+tag);
            float s=0,distance=0,peak=0,maxError=0,maxTurn=0,maxOffset=0,maxY=0;
            int step=0,shotsTaken=0,still=0,moving=0,contact=0,loose=0;
            bool brakingNow=false,powered=false,stopped=false;
            bool first=false,second=false;
            bool sweep=inbound&&Array.IndexOf(Environment.GetCommandLineArgs(),"-lineSweep")>=0;
            string fault=null;
            using(var log=new StreamWriter(Path.Combine(TestFolder,tag+".csv"))){
                log.WriteLine("frame,x,south,progress_m,speed_mps,gas,turn,hold,steer_deg,grounded,guide_error_m,road_error_m,loose_tires");
                while(step++<1800&&still<15){
                    float forward=inbound?end-s:s;
                    float limit=Mathf.Min(8.4f,Mathf.Min(4.7f+.33f*Mathf.Max(0,Mathf.Abs(forward-115)-26),
                        5.6f+.33f*Mathf.Max(0,185-forward)));
                    var rear=player-WorldData.Direction(heading)*(touring?1.325f:1.313f);
                    var aim=Ahead(s+Mathf.Clamp(1.3f+.37f*speed,2.9f,4.8f))-rear;
                    float desired=Mathf.Atan2((touring?5.3f:5.598f)*Mathf.Sin(Angle(heading,WorldData.Heading(aim))),aim.magnitude)*Mathf.Rad2Deg;
                    int turn=desired>.4f&&steerDegrees<desired+.35f?1:desired<-.4f&&steerDegrees>desired-.35f?-1:0;
                    if(s>=end-2-speed*speed/14)brakingNow=true;
                    bool hold=brakingNow&&speed<.55f;
                    int gas=brakingNow?(hold?0:-1):speed<limit-.15f?1:speed>limit+.65f?-1:0;
                    castHeld.Clear();
                    if(gas!=0)castHeld.Add(gas>0?Key.W:Key.S);
                    if(!brakingNow&&turn!=0)castHeld.Add(turn>0?Key.D:Key.A);
                    if(hold)castHeld.Add(Key.Space);
                    var last=player;
                    yield return null;
                    s=Project(player,out var error);
                    int ground=0,dirt=0;
                    foreach(var tire in tires){
                        if(tire.isGrounded)ground++;
                        var at=tire.transform.position;
                        var xz=new Vector2(at.x,-at.z);
                        var tile=town.Tile(xz);
                        if(tile==null)fault="missing tire surface";
                        else if(LooseGround(xz,tile.At(xz)))dirt++;
                        powered|=tire.motorTorque>100&&speed>1;
                        stopped|=brakingNow&&gas<0&&tire.brakeTorque>1500&&speed>1;
                    }
                    float delta=Vector2.Distance(last,player);
                    distance+=delta;peak=Mathf.Max(peak,speed);
                    maxError=Mathf.Max(maxError,error);maxOffset=Mathf.Max(maxOffset,street.distance);
                    maxTurn=Mathf.Max(maxTurn,Mathf.Abs(steerDegrees));
                    maxY=Mathf.Max(maxY,Mathf.Abs(chassis.position.y-data.Height(player)));
                    if(speed>1){
                        moving++;
                        if(ground>=3)contact++;
                        if(ground==4&&Vector2.Distance(player,p[8])<1)first=true;
                        if(ground==4&&Vector2.Distance(player,p[18])<1)second=true;
                    }
                    still=hold&&Mathf.Abs(speed)<.25f?still+1:0;
                    loose+=dirt;
                    log.WriteLine(FormattableString.Invariant($"{step},{player.x:F3},{player.y:F3},{s:F3},{speed:F3},{gas},{(brakingNow?0:turn)},{(hold?1:0)},{steerDegrees:F2},{ground},{error:F3},{street.distance:F3},{dirt}"));
                    if(!motoring||chassis.isKinematic||walking||cruise||delta>.65f||page!=0||cleanFrame)fault="motor or collision interruption";
                    if(street.id!=2277||street.distance>1.45f||error>1.2f||town.Tile(player)==null)fault="off registered lane";
                    if(fault!=null)break;
                    // Offscreen analysis only. Capture after rendering without
                    // advancing the simulation. Both ordinary shot gates lie outside.
                    if(sweep&&step>=80&&step<=138){
                        yield return new WaitForEndOfFrame();
                        var eye=lens.transform.position;
                        var dir=lens.transform.forward;
                        Debug.Log(FormattableString.Invariant($"AMHERST LineSweep {step} {eye.x:R} {eye.y:R} {eye.z:R} {dir.x:R} {dir.y:R} {dir.z:R} {lens.fieldOfView:R}"));
                        var old=RenderTexture.active;
                        var image=new Texture2D(1152,256,TextureFormat.RGB24,false);
                        RenderTexture.active=auditTarget;
                        image.ReadPixels(new Rect(160,384,1152,256),0,0,false);
                        RenderTexture.active=old;
                        File.WriteAllBytes(Path.Combine(TestFolder,$"line-{step:D3}.png"),image.EncodeToPNG());
                        Destroy(image);
                    }
                    if(shotsTaken<shots.Length&&s>=shots[shotsTaken]){
                        yield return Shot(tag+"-"+(++shotsTaken));
                    }
                }
            }
            castHeld.Clear();
            Debug.Log($"AMHERST {tag} at={player} steps={step} travel={distance:F2} progress={s:F2}/{end:F2} peak={peak:F2} guide={maxError:F3} center={maxOffset:F3} yGap={maxY:F3} steer={maxTurn:F1} contact={contact}/{moving} loose={loose} crossings={first}/{second} brake={stopped} held={still} fault={fault}");
            Require(fault==null,"Wildwood "+tag+" "+fault);
            Require(first&&second&&powered&&stopped&&moving>500&&contact==moving&&loose==0&&maxY<.35f,"Wildwood crossing and wheel contact "+tag);
            Require(peak>7&&maxTurn>8&&s>end-4&&distance>end-6&&still==15&&shotsTaken==3,"Wildwood finish "+tag);
        }
    }
}
