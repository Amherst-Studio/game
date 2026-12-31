#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // Order 91: every sitting body on the map must have something drawn under it. The bench list is not asked,
    // because a list can be right while nothing is on the screen.
    public sealed partial class Homecoming
    {
        IEnumerator Seat280Probe(){
            page=0;Navigate(-1);mute=true;
            Valley.RequestHour(13,true);
            if(!auditTarget)auditTarget=lens.targetTexture=TestPicture(1280,720);
            for(int i=0;i<600&&(missions13Book==null||!folkReady);i++)yield return null;
            var stops=new List<Vector2>();
            foreach(var place in missions13Book.Places){
                var p=new Vector2(place.X,place.Y);
                bool close=false;
                foreach(var q in stops)if((q-p).sqrMagnitude<110*110)close=true;
                if(!close)stops.Add(p);
            }
            Debug.Log($"PROBE seat280 stops={stops.Count}");
            var end=new WaitForEndOfFrame();
            int bodies=0,bare=0,pictures=0,shown=0,blank=0;
            // A renderer can be on, sized and in place while its mesh has nothing to draw. Only the picture tells.
            yield return Move10Visit(stops[0]);
            HoldCamera(new Vector3(0,900,0),new Vector3(0,900,10),50);
            for(int k=0;k<(int)KerbsideKit.Kind.Count;k++){
                var kind=(KerbsideKit.Kind)k;
                foreach(var mesh in new[]{kerbside.field.Near(k),kerbside.field.Far280(k)}){
                    var go=new GameObject("Seat280",typeof(MeshFilter),typeof(MeshRenderer));
                    go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=kerbside.field.Look(k);
                    go.transform.SetPositionAndRotation(new Vector3(0,899.6f,3.2f),Quaternion.Euler(0,160,0));
                    yield return null;yield return null;yield return end;
                    var with=CaptureView();
                    go.SetActive(false);
                    yield return null;yield return null;yield return end;
                    var without=CaptureView();
                    float change=Seat280Change(with,without);
                    Destroy(with);Destroy(without);Destroy(go);
                    if(change<.002f)blank++;
                    Debug.Log($"PROBE {(change<.002f?"FAIL":"PASS")} seat280 drawn {kind} {mesh.name} part of picture={change:F4}");
                }
            }
            ReleaseCamera();
            foreach(var at in stops){
                yield return Move10Visit(at);
                for(int i=0;i<400&&(kerbside==null||!kerbside.Idle(at));i++)yield return null;
                folkCheck=anchorClock=1e6f;
                for(int i=0;i<90;i++)yield return null;
                folkCheck=anchorClock=0;
                // Only the nearest thirty meters have real bodies: go to the sitters.
                var views=new List<Vector3>();
                foreach(var f in folks){
                    if(!f.alive||f.state!=FolkState.Sitting||(f.map-at).sqrMagnitude>110*110)continue;
                    var p=data.World(f.map,f.lift+.46f);
                    bool near=false;
                    foreach(var v in views)if((v-p).sqrMagnitude<12*12)near=true;
                    if(!near&&views.Count<6)views.Add(p);
                }
                views.Add(data.World(at,1));
                var seen=new HashSet<EntityId>();
                int here=0,bad=0;
                foreach(var view in views){
                    HoldCamera(view+new Vector3(4,2.2f,4),view,58);
                    for(int i=0;i<40;i++)yield return null;
                    yield return end;
                    var sitters=new List<(Animator body,Vector3 hips)>();
                    foreach(var a in FindObjectsByType<Animator>(FindObjectsSortMode.None)){
                        if(!a.isHuman||!a.isActiveAndEnabled||seen.Contains(a.GetEntityId()))continue;
                        var hips=a.GetBoneTransform(HumanBodyBones.Hips);
                        if(!hips||(hips.position-view).sqrMagnitude>32*32)continue;
                        var skin=a.GetComponentInChildren<SkinnedMeshRenderer>();
                        if(!skin||!skin.enabled||skin.forceRenderingOff)continue;
                        if(!Seat280Bent(a,HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg)||
                            !Seat280Bent(a,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg))continue;
                        // Someone on the lawn has the ground under them.
                        float ground=data.Height(new Vector2(hips.position.x,-hips.position.z));
                        if(hips.position.y-ground<.32f)continue;
                        sitters.Add((a,hips.position));seen.Add(a.GetEntityId());
                    }
                    if(sitters.Count==0)continue;
                    var things=FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
                    foreach(var s in sitters){
                        here++;bodies++;
                        string held=null;
                        var probe=s.hips-Vector3.up*.17f;
                        foreach(var r in things){
                            if(!r.enabled||r.forceRenderingOff||!r.sharedMaterial||!r.gameObject.activeInHierarchy)continue;
                            var b=r.bounds;
                            if(b.size.x>9||b.size.z>9||b.size.y>5)continue;
                            b.Expand(.12f);
                            if(!b.Contains(probe))continue;
                            // Not something in the hands or on the body.
                            if(r.transform.IsChildOf(s.body.transform))continue;
                            held=r.name;break;
                        }
                        // Drivers and indoor guests sit on parts of larger models: only a townsperson counts.
                        string who=s.body.transform.parent?s.body.transform.parent.name+"/"+s.body.name:s.body.name;
                        int slot=-1;
                        for(int i=0;i<folks.Length;i++)
                            if(folks[i].alive&&(data.World(folks[i].map,0)-new Vector3(s.hips.x,data.World(folks[i].map,0).y,s.hips.z)).sqrMagnitude<.5f)slot=i;
                        var g=slot<0?null:folks[slot];
                        string state=g==null?"no townsperson":$"{g.state} {g.act} faction={g.faction28} park={g.park100!=null} life={g.life21} bench={(g.sit215Bench!=null?g.sit215Bench.Ready:false)}";
                        if(held==null&&g==null)continue;
                        if(held==null){
                            bare++;bad++;
                            Debug.LogError($"PROBE FAIL seat280 at=({s.hips.x:F1},{-s.hips.z:F1}) who={who} {state}");
                        }
                        bool take=held==null?pictures<40:shown<10&&here<2;
                        if(!take)continue;
                        if(held==null)pictures++;else shown++;
                        HoldCamera(s.hips+new Vector3(2,.9f,2),s.hips,50);
                        yield return null;yield return null;
                        yield return Shot((held==null?"bare-":"held-")+(held==null?pictures:shown).ToString("00"));
                        Debug.Log($"PROBE seat280 picture {(held==null?"bare-"+pictures:"held-"+shown)} at=({s.hips.x:F1},{-s.hips.z:F1}) on={held??"nothing"} {state}");
                    }
                }
                ReleaseCamera();
                Debug.Log($"PROBE seat280 stop=({at.x:F0},{at.y:F0}) sitting={here} bare={bad}");
            }
            sit215Passed=bodies>0&&bare==0&&blank==0;
            Debug.Log($"PROBE {(sit215Passed?"PASS":"FAIL")} seat280 stops={stops.Count} sitting={bodies} bare={bare} blank models={blank}");
        }
        static float Seat280Change(Texture2D a,Texture2D b){
            int changed=0,all=0;
            for(int y=0;y<a.height;y+=4)for(int x=0;x<a.width;x+=4){
                all++;
                var d=a.GetPixel(x,y)-b.GetPixel(x,y);
                if(Mathf.Abs(d.r)+Mathf.Abs(d.g)+Mathf.Abs(d.b)>.06f)changed++;
            }
            return changed/(float)all;
        }
        static bool Seat280Bent(Animator a,HumanBodyBones upper,HumanBodyBones lower){
            var hip=a.GetBoneTransform(upper);var knee=a.GetBoneTransform(lower);
            return hip&&knee&&Vector3.Angle(knee.position-hip.position,Vector3.down)>52;
        }
    }
}
#endif
