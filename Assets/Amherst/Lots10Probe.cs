using System.IO;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Debug=UnityEngine.Debug;

// -lots10Probe: stands in the big lots, times the lot code, checks that every kerb, pole, cart return
// and car is solid and clear of what the game already has there, and drives the car at a pole.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        List<Lots10.Rec> Lots10Near10(Vector2 at,Lots10.Kind kind){
            var found=new List<Lots10.Rec>();
            var mid=WorldData.Cell(at);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)if(town.lots10.cells.TryGetValue(mid+new Vector2Int(x,y),out var list))
                foreach(int id in list)if(town.lots10.records[id].kind==kind)found.Add(town.lots10.records[id]);
            found.Sort((a,b)=>(a.p-at).sqrMagnitude.CompareTo((b.p-at).sqrMagnitude));
            return found;
        }
        // Is there room for the body from 'from' for 'far' metres? 'first' is what would be met.
        bool Lots10Clear(Vector2 from,Vector2 way,float far,out Vector2 first){
            var dir=new Vector3(way.x,0,-way.y);
            var rot=Quaternion.LookRotation(dir,Vector3.up);
            var origin=data.World(from,.75f);
            first=new Vector2(1e9f,1e9f);
            if(Physics.CheckBox(origin,new Vector3(1.05f,.3f,2.15f),rot,1<<Solid8Layer))return false;
            if(!Physics.BoxCast(origin,new Vector3(1.05f,.3f,.1f),dir,out var hit,rot,far+2.1f,1<<Solid8Layer))return true;
            first=new Vector2(hit.point.x,-hit.point.z);
            return hit.distance>far+2.1f;
        }
        internal IEnumerator Lots10Probe(){
            while(!ready||Valley.Frame<40||solid8==null)yield return null;
            var sites=new (string name,Vector2 at)[]{("mountain-farms",new Vector2(-3279,3965)),("hampshire-mall",new Vector2(-1880,2760)),
                ("mountain-farms-east",new Vector2(-3040,4040))};
            bool pass=true;
            foreach(var site in sites){
                Teleport(site.at,0);
                float began=Time.realtimeSinceStartup;
                yield return new WaitForSecondsRealtime(3);
                while(town.Queued>0&&Time.realtimeSinceStartup-began<40)yield return null;
                yield return new WaitForSecondsRealtime(2);
                for(int quiet=0,last=-1;quiet<30&&Time.realtimeSinceStartup-began<90;quiet=town.lots10Builds==last?quiet+1:0){last=town.lots10Builds;yield return null;}
                var lots=town.lots10;
                if(lots==null){Debug.Log("AMHERST lots10 probe FAIL: no lots10");pass=false;break;}
                town.lots10Sum=town.lots10Worst=town.lots10BuildWorst=0;town.lots10Frames=0;
                for(int i=0;i<240;i++)yield return null;
                double mean=town.lots10Sum/Math.Max(1,town.lots10Frames);
                Debug.Log($"AMHERST lots10 probe {site.name}: draw mean {mean:F3} ms worst {town.lots10Worst:F3} ms, near cars {town.lots10Near.Count}, ready cars {town.lots10Far}, "+
                    $"mesh draws {town.lots10Drawn}; tiles built {town.lots10Builds}, teleport build {town.lots10JumpMs:F0} ms, "+
                    $"gather worst {town.lots10GatherWorst:F2} ms, solid worst {town.lots10SolidWorst:F2} ms {(mean<=.6&&town.lots10Worst<=4?"PASS":"FAIL")}");
                pass&=mean<=.6&&town.lots10Worst<=4;
                // Everything near: has a collider, and nothing else of the world stands inside it.
                Solid8Rebuild(site.at,Vector2.up);Solid8Ensure(site.at,80);
                Physics.SyncTransforms();
                var mine=new List<Lots10.Rec>();
                var here=WorldData.Cell(site.at);
                for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)if(lots.cells.TryGetValue(here+new Vector2Int(x,y),out var list))
                    foreach(int id in list){
                        var r=lots.records[id];
                        if(r.kind==Lots10.Kind.Island||r.kind==Lots10.Kind.Pole||r.kind==Lots10.Kind.Corral||r.kind==Lots10.Kind.Tree||
                           r.kind==Lots10.Kind.Car&&r.v/255f<=Neighborhood.Lots10ShareNow)mine.Add(r);
                    }
                int colliderWanted=0,colliderThere=0,foreign=0,trees=0,treesThere=0;
                var notes="";
                foreach(var r in mine){
                    var u=Lots10.U(r.a);var w=new Vector2(-u.y,u.x);
                    float hu=.3f,hv=.3f;
                    if(r.kind==Lots10.Kind.Island){hu=r.c*.5f;hv=r.b*.5f;}
                    else if(r.kind==Lots10.Kind.Corral){hu=r.c*.5f;hv=r.b*.5f;}
                    else if(r.kind==Lots10.Kind.Car){u=Lots10.U(r.a+Mathf.PI*.5f);w=new Vector2(-u.y,u.x);hu=.9f;hv=2.3f;}
                    // Shapes and colliders are only kept near the player.
                    if((r.p-site.at).sqrMagnitude>55*55)continue;
                    if(r.kind==Lots10.Kind.Tree){
                        trees++;
                        int n=solid8.Query(r.p,.4f,solid8Found);
                        for(int i=0;i<n;i++)if(solid8Found[i].source==Solid8Source.Tree&&(solid8Found[i].c-r.p).sqrMagnitude<.04f){treesThere++;break;}
                        continue;
                    }
                    if((r.p-site.at).sqrMagnitude<22*22){
                        colliderWanted++;
                        if(Physics.CheckSphere(data.World(r.p,r.kind==Lots10.Kind.Island?.12f:.6f),.1f,1<<(r.kind==Lots10.Kind.Island?0:Solid8Layer)))colliderThere++;
                    }
                    int found=solid8.Query(r.p,hu+hv,solid8Found);
                    for(int i=0;i<found;i++){
                        var s=solid8Found[i];
                        bool own=false;
                        foreach(var o in mine)if((o.p-s.c).sqrMagnitude<.01f){own=true;break;}
                        if(own||s.y1<data.Height(r.p)+.4f)continue;
                        bool inside=false;
                        for(int a=-2;a<=2&&!inside;a++)for(int b=-4;b<=4&&!inside;b++)
                            if(s.Distance(r.p+u*(hu*.9f*a/2)+w*(hv*.9f*b/4),out _)<0)inside=true;
                        if(inside){
                            foreign++;
                            if(foreign<=6)notes+=$" [{r.kind} {r.p.x:F1},{r.p.y:F1} has {s.source} {s.c.x:F1},{s.c.y:F1}]";
                            break;
                        }
                    }
                }
                bool solid=colliderThere==colliderWanted&&foreign==0;
                Debug.Log($"AMHERST lots10 probe {site.name}: {mine.Count} things nearby, colliders {colliderThere}/{colliderWanted} within 22 m, "+
                    $"something else inside {foreign}, island trees solid {treesThere}/{trees}{notes} {(solid?"PASS":"FAIL")}");
                pass&=solid;
            }
            // Drive-speed streaming: move 500 m in frames of 0.4 m and take the worst build slice.
            if(town.lots10!=null){
                Teleport(new Vector2(-3900,3560),0);
                yield return new WaitForSecondsRealtime(4);
                town.lots10BuildWorst=town.lots10Worst=town.lots10BuildSum=0;town.lots10Frames=0;town.lots10Sum=0;
                int before=town.lots10Builds;
                for(int i=0;i<1100;i++){
                    player=parked=new Vector2(-3900+i*.55f,3560+i*.37f);Pose(1);
                    yield return null;
                }
                bool quick=town.lots10BuildWorst<=4&&town.lots10Worst<=4;
                Debug.Log($"AMHERST lots10 probe stream: {town.lots10Builds-before} tiles over 500 m, worst build slice {town.lots10BuildWorst:F2} ms, "+
                    $"worst whole lot frame {town.lots10Worst:F2} ms, mean {town.lots10Sum/Math.Max(1,town.lots10Frames):F3} ms {(quick?"PASS":"FAIL")}");
                pass&=quick;
                var tris="";
                for(int t=0;t<6;t++){town.Lots10Tris(t,out int shell,out int glass,out int wheel);tris+=$" {shell}+{glass}+4x{wheel}";}
                Debug.Log($"AMHERST lots10 probe far-car triangles by type:{tris}");
            }
            // Over an island's kerbs at three speeds, coasting.
            if(town.lots10!=null){
                Teleport(sites[0].at,0);
                yield return new WaitForSecondsRealtime(4);
                foreach(float pace in new[]{5f,10f,15f}){
                    bool found=false;
                    foreach(var r in Lots10Near10(sites[0].at,Lots10.Kind.Island)){
                        var u=Lots10.U(r.a);var v=new Vector2(-u.y,u.x);
                        bool lamp=false;
                        foreach(var q in Lots10Near10(r.p,Lots10.Kind.Pole))if((q.p-r.p).magnitude<6){lamp=true;break;}
                        if(lamp||r.b<9)continue;
                        for(int side=0;side<4&&!found;side++){
                            var way=u*(side%2==0?1:-1);
                            var mid=r.p+v*(r.b*.5f-1.2f)*(side<2?1:-1);
                            var from=mid-way*9;
                            Solid8Rebuild(mid,way);town.Lots10Stand(from);
                            if(!Lots10Clear(from,way,18,out _))continue;
                            found=true;
                            // Twice over the same ground: first with the kerb boxes taken away, then with them.
                            float into=0,kept=0,keptFlat=0,up=1,dent=0,highFlat=0,high=0,wheel=0;int hits=0,riding=0;bool printed=false;
                            for(int with=0;with<2;with++){
                                town.Lots10KerbsOn(with==1);
                                ParkPhysics();walking=false;floor=null;player=parked=lastPose=from;heading=parkedHeading=WorldData.Heading(way);speed=pace;
                                int before=crash8Impacts;float deep=Crash8Deepest,a=-1,b=-1;
                                for(int i=0;i<600&&b<0;i++){
                                    Motor(.01f,0,0,false);
                                    if(!motoring)break;
                                    float along=Vector2.Dot(player-r.p,way),lift=chassis.position.y-data.Height(player);
                                    if(a<0&&along>-4.4f)a=speed;
                                    if(along>-4.4f){if(with==0)highFlat=Mathf.Max(highFlat,lift);else high=Mathf.Max(high,lift);}
                                    if(with==1){
                                        up=Mathf.Min(up,(chassis.rotation*Vector3.up).y);
                                        foreach(var tire in tires)if(tire.GetGroundHit(out var ground)&&ground.collider.name=="Lots10 kerb"){
                                            riding++;wheel=Mathf.Max(wheel,ground.point.y-data.Height(new Vector2(ground.point.x,-ground.point.z)));
                                        }
                                    }
                                    if(with==1&&!printed&&along>-.2f){
                                        printed=true;
                                        var say=$"AMHERST lots10 probe wheels at {pace:F0} m/s:";
                                        foreach(var tire in tires)say+=tire.GetGroundHit(out var g)?$" [{g.collider.name} {g.collider.gameObject.layer} {g.point.y-data.Height(new Vector2(g.point.x,-g.point.z)):F2}]":" [air]";
                                        Debug.Log(say);
                                        if(pace==10){
                                            yield return null;yield return new WaitForEndOfFrame();
                                            var img=CaptureView();File.WriteAllBytes(Path.Combine(TestFolder,"lots10-crossing.png"),img.EncodeToPNG());Destroy(img);
                                        }
                                    }
                                    // Past the island: the same line in both runs.
                                    if(along>3.6f)b=speed;
                                    if(i%4==3)yield return null;
                                }
                                if(with==0)keptFlat=b;else{into=a;kept=b;hits=crash8Impacts-before;dent=Crash8Deepest-deep;}
                                ParkPhysics();speed=0;
                                yield return new WaitForSecondsRealtime(.5f);
                            }
                            town.Lots10KerbsOn(true);
                            bool fine=kept>0&&kept>keptFlat-1&&riding>0&&hits==0&&dent<.001f&&up>.97f;
                            Debug.Log($"AMHERST lots10 probe crossing {pace:F0} m/s: island {r.p.x:F1},{r.p.y:F1}, speed before {into:F2} after {kept:F2} (same line, no kerb: {keptFlat:F2}), "+
                                $"wheel contacts on the kerb {riding} steps up to {wheel*100:F0} cm, body peak {(high-highFlat)*100:+0;-0} cm over no-kerb run, "+
                                $"worst tilt {Mathf.Acos(up)*Mathf.Rad2Deg:F1} deg, impacts {hits}, dent {dent*100:F1} cm {(fine?"PASS":"FAIL")}");
                            pass&=fine;
                        }
                        if(found)break;
                    }
                    if(!found){Debug.Log($"AMHERST lots10 probe crossing {pace:F0} m/s: no clear island FAIL");pass=false;}
                    yield return new WaitForSecondsRealtime(1);
                }
                // Strike a light pole from the end of its island, where nothing else is in the way.
                bool struck=false;
                foreach(var r in Lots10Near10(sites[0].at,Lots10.Kind.Pole)){
                    var u=Lots10.U(r.a);var way=new Vector2(-u.y,u.x);
                    var from=r.p-way*9;
                    Solid8Rebuild(from,way);town.Lots10Stand(from);
                    Lots10Clear(from,way,11,out var first);
                    if((first-r.p).magnitude>.8f)continue;
                    struck=true;
                    ParkPhysics();walking=false;floor=null;player=parked=lastPose=from;heading=parkedHeading=WorldData.Heading(way);speed=10;
                    int hits=crash8Impacts;float dent=Crash8Deepest,closest=9,passed=-9;
                    for(int i=0;i<160;i++){
                        Motor(.01f,0,0,false);
                        if(!motoring)break;
                        closest=Mathf.Min(closest,(player-r.p).magnitude);
                        passed=Mathf.Max(passed,Vector2.Dot(player-r.p,way));
                        if(i%4==3)yield return null;
                    }
                    bool fine=crash8Impacts>hits&&closest<3.2f&&passed<0;
                    Debug.Log($"AMHERST lots10 probe pole {r.p.x:F1},{r.p.y:F1} struck at 10 m/s: centre came within {closest:F2} m, impacts {crash8Impacts-hits}, dent {(Crash8Deepest-dent)*100:F1} cm, speed now {speed:F1} {(fine?"PASS":"FAIL")}");
                    pass&=fine;
                    ParkPhysics();speed=0;
                    break;
                }
                if(!struck){Debug.Log("AMHERST lots10 probe pole: no clear line to a pole FAIL");pass=false;}
            }
            Debug.Log($"AMHERST lots10 probe done: {(pass?"PASS":"FAIL")}");
        }
    }
}
