#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool sit215Passed;

        Vector3 Sit215Contact(Folk f){
            var d=WorldData.Direction(f.heading);
            return data.World(f.map,f.lift+.004f+.46f*f.scale)-new Vector3(d.x,0,-d.y)*(.05f*f.scale);
        }

        IEnumerator Sit215Probe(){
            page=0;Navigate(-1);mute=true;
            Valley.RequestHour(13,true);
            if(Valley.Headless||coop16On){Debug.LogError("sit215 needs offline graphics");yield break;}
            if(!auditTarget)auditTarget=lens.targetTexture=TestPicture(1280,720);
            var benches=new List<KerbsideProps.Placed>();
            var end=new WaitForEndOfFrame();
            int checks=0,failures=0,pictures=0;
            bool removed=false;
            int areas=0;
            foreach(var at in new[]{new Vector2(-406.42f,1683),new Vector2(-402,1532),
                new Vector2(-365,1668),new Vector2(-1155,83),new Vector2(-1210,285)}){
                yield return Move10Visit(at);
                for(int frame=0;frame<600&&(!folkReady||kerbside==null||!kerbside.Idle(at));frame++)yield return null;
                if(!folkReady||kerbside==null){Debug.LogError("sit215 missing crowd or furniture");yield break;}
                benches.Clear();KerbsideProps.Benches(at,105,benches);
                for(int frame=0;frame<180;frame++){
                    bool waiting=false;
                    foreach(var b in benches)if(!b.seat215.Ready)waiting=true;
                    if(!waiting)break;
                    yield return null;
                }
                if(at.y==1683)foreach(var b in benches)if((b.position-at).sqrMagnitude<144)
                    Debug.Log($"PROBE sit215 South Pleasant bench={b.position:F2} forward={b.forward:F2} ready={b.seat215.Ready}");
                // Exercise both ends without depending on the hourly occupancy roll.
                folkCheck=anchorClock=1e6f;
                foreach(var b in benches){
                    if(!b.seat215.Ready)continue;
                    var side=new Vector2(-b.forward.y,b.forward.x);
                    for(int sign=-1;sign<=1;sign+=2){
                        var p=b.position+side*(sign*.45f)-b.forward*.02f;
                        if(!StreetTaken(p,.55f))Sit215Place(b,p);
                    }
                }
                for(int i=0;i<20;i++)yield return null;
                yield return end;
                int before=checks;
                benches.Clear();KerbsideProps.Benches(at,115,benches);
                Folk sample=null;
                foreach(var f in folks){
                    if(!f.alive||f.state!=FolkState.Sitting||f.rag!=null||(f.map-at).sqrMagnitude>110*110)continue;
                    checks++;
                    var point=Sit215Contact(f);
                    if(f.near>=0&&folkPool[f.near].steps48.seat48>=.99f)
                        point=folkPool[f.near].pelvis.position-Vector3.up*(.11f*f.scale);
                    // Check the rendered board independently of the sitter's cached assignment.
                    bool supported=false;
                    foreach(var b in benches){
                        var t=b.seat215.view;
                        if(!t||!t.gameObject.activeInHierarchy||t.up.y<.985f)continue;
                        var local=t.InverseTransformPoint(point);
                        if(Mathf.Abs(local.x)>.8f||Mathf.Abs(local.z)>.235f||Mathf.Abs(local.y-.468f)>.12f)continue;
                        if(!t.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||!r.sharedMaterial)continue;
                        supported=true;break;
                    }
                    if(supported){
                        if(f.sit215Bench?.Ready==true&&(sample==null||(f.map-at).sqrMagnitude<(sample.map-at).sqrMagnitude))sample=f;
                        continue;
                    }
                    failures++;
                    Debug.LogError($"PROBE FAIL sit215 id={f.id} map={f.map:F2} contact={point:F3}");
                    if(pictures>=8)continue;
                    HoldCamera(point+new Vector3(2,1,2),point,55);
                    yield return null;yield return Shot("sit215-"+(++pictures));
                    ReleaseCamera();
                }
                Debug.Log($"PROBE sit215 at={at} benches={benches.Count} seated={checks-before}");
                if(checks>before)areas|=at.y<1000?4:at.x>-380?2:1;
                if(sample!=null&&!removed){
                    var target=data.World(sample.map,sample.lift+.7f);
                    HoldCamera(target+new Vector3(2,1,2),target,55);
                    yield return null;
                    var view=sample.sit215Bench?.view;
                    if(!view){ReleaseCamera();continue;}
                    view.gameObject.SetActive(false);
                    for(int i=0;i<20;i++)yield return null;
                    removed=sample.alive&&sample.state!=FolkState.Sitting;
                    if(!removed){
                        failures++;Debug.LogError($"PROBE FAIL sit215 lost support at {sample.map}");
                        if(pictures<8)yield return Shot("sit215-"+(++pictures));
                    }
                    if(view)view.gameObject.SetActive(true);
                    ReleaseCamera();
                }
                folkCheck=anchorClock=0;
            }
            sit215Passed=failures==0&&areas==7&&removed;
            Debug.Log($"PROBE {(sit215Passed?"PASS":"FAIL")} sit215 areas={areas}/7 checked={checks} stood={removed} failures={failures}");
        }
    }
}
#endif
