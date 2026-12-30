#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst {
    public sealed partial class Homecoming {
        // -amherstTest -shotTour -tunnelProbe. Spawn once per approach.
        // The car enters, brakes at the blind end and backs out under
        // wheel power, using the same forces and contact code as play.
        IEnumerator TunnelSurvey(){
            Directory.CreateDirectory(TestFolder);
            auditTarget=TestPicture(1280,720);
            lens.targetTexture=auditTarget;
            mute=true;
            Require(data.tunnels!=null,"missing tunnels");
            foreach(var b in new[]{data.tunnels.east,data.tunnels.south}){
                Vector2 dir=(b.Axis(b.end)-b.Axis(b.start)).normalized;
                float bearing=Heading(dir);
                Debug.Log($"AMHERST tunnel {b.road} streaming at {b.floor:F2}");
                Place(b.Axis(b.start-4),bearing);
                yield return Settle(12);
                Physics.SyncTransforms();
                float cross=b.East?-1657.772f:9330.467f;
                var mid=b.Point(cross,b.Center(cross),b.floor+1);
                void Contact(Vector3 origin,Vector3 normal,float distance,string name){
                    Require(Physics.Raycast(origin,normal,out var hit,distance+.12f)&&
                        hit.collider.gameObject.name==name&&Mathf.Abs(hit.distance-distance)<.1f,
                        $"tunnel {b.road} expected {name} {normal} {distance:F2}, got {hit.collider?.gameObject.name} {hit.distance:F2}");
                }
                Contact(mid,Vector3.down,1,"Service pavement");
                Contact(mid,Vector3.up,ServiceTunnels.Clear-1,"Service lining");
                var side=b.East?Vector3.forward:Vector3.right;
                Contact(mid,side,ServiceTunnels.Half,"Service lining");
                Contact(mid,-side,ServiceTunnels.Half,"Service lining");
                Contact(b.Point(b.end-4,b.Center(b.end-4),b.floor+1),b.East?Vector3.right:Vector3.back,4,"Service lining");
                Require(Physics.Raycast(mid+Vector3.up*30,Vector3.down,out var hill,30)&&
                    Mathf.Abs(hill.point.y-data.Height(b.Axis(cross)))<.10f,"hill over crossing");
                Require(!InteriorAt(b.Axis(cross),0,out _),"surface fell into crossing");
                Require(InteriorAt(b.Axis(cross),InteriorLayer(b.level),out var restored)&&
                    restored.Surface==b.level&&Mathf.Abs(restored.Height-b.floor)<.01f,"tunnel layer restore");
                SaveView($"mouth-{b.road}.png");
                crash8Scripted=true;
                int impacts=crash8Impacts,rules=crash8RuleHits;
                float far=b.start,worst=0,offset=0;
                bool reverse=false,inside=false,back=false;
                Engage();
                for(int i=0;i<3500;i++){
                    float u=b.Along(player);
                    if(!reverse&&u>b.end-7)reverse=true;
                    if(reverse&&u<b.start-3){back=true;break;}
                    float target=reverse?-4:5;
                    float gas=Mathf.Clamp((target-speed)*.42f,-.68f,.68f);
                    float error=Vector2.Dot(player-b.Axis(u),new Vector2(-dir.y,dir.x));
                    float turn=Mathf.Clamp(Angle(heading,bearing)*(reverse?-2:2)-error*.16f,-.4f,.4f);
                    var before=player;
                    Motor(Step,gas,turn,false);
                    u=b.Along(player);
                    if(i%250==0)Debug.Log($"AMHERST tunnel {b.road} t={i*Step:F1} u={u:F2} y={chassis.position.y:F2} error={error:F2} speed={speed:F2}");
                    Require(motoring&&(before-player).magnitude<.35f,$"tunnel {b.road} recovery or jump at {u:F2}");
                    far=Mathf.Max(far,u);
                    offset=Mathf.Max(offset,Mathf.Abs(error));
                    if(u>b.lip){
                        Require(boltwoodPose.Surface==b.level,"wrong tunnel level");
                        worst=Mathf.Max(worst,Mathf.Abs(chassis.position.y-b.floor));
                    }
                    if(i%25==0){
                        Pose(.1f);
                        yield return null;
                        if(!inside&&u>cross+1){
                            inside=true;
                            Require(lens.transform.position.y>b.floor&&lens.transform.position.y<b.floor+ServiceTunnels.Clear,"tunnel chase camera");
                            SaveView($"crossing-{b.road}.png");
                        }
                    }
                }
                Debug.Log($"AMHERST tunnel {b.road} end gap={b.end-far:F2} returned={back} max vertical={worst:F3} lateral={offset:F3} impacts={crash8Impacts-impacts} rules={crash8RuleHits-rules}");
                Require(inside&&back&&!BoltwoodBelow&&worst<.45f&&far<b.end-2&&
                    impacts==crash8Impacts&&rules==crash8RuleHits,"tunnel round trip "+b.road);
                ParkPhysics();crash8Scripted=false;
                if(b.East){
                    // Both portals are in one tile. Retire it before testing
                    // the lower drive so stale colliders cannot mask a miss.
                    var pavement=GameObject.Find("Service pavement");
                    Require(pavement!=null,"missing tunnel tile");
                    Place(Vector2.zero,0);
                    yield return Settle(3);
                    Require(!pavement,"stale tunnel tile");
                    Debug.Log("AMHERST tunnel tile unloaded");
                }
            }
            ReleaseCamera();
            Debug.Log("AMHERST shot tour passed");
        }
    }
}
#endif
