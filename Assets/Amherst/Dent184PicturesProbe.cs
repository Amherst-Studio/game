#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool dent208PicturesDone;
        IEnumerator Dent208Pictures(){
            if(Valley.Headless){Debug.LogError("Pictures need graphics");yield break;}
            while(!ready||!street13On||!folkReady)yield return null;
            testing=mute=trafficNone=crash8Scripted=crash8NoParked=true;page=0;
            Coop16OnRoad(coop16Town,0);
            Valley.RequestHour(15,true);
            yield return Settle(3);
            // Turn the parked car across the sun. No crash fixture can obscure the panel.
            Place(player,Mathf.Atan2(Valley.SunDir.x,Valley.SunDir.z)+Mathf.PI*.5f);
            var hud184=GameObject.Find("Hud")?.GetComponent<UnityEngine.UIElements.UIDocument>();
            if(hud184)hud184.rootVisualElement.style.opacity=0;
            using var hold=P1ManualPhysics();
            foreach(bool coupe184 in new[]{false,true}){
                SelectVehicle(coupe184);
                speed=0;Engage();Pose(1);
                if(!crash8Built)Crash8Build();else Crash8Shape();
                int which=touring?1:0;
                var body=Crash8Prepare(which);
                var box=body.parts[0].bounds;
                foreach(var part in body.parts)box.Encapsulate(part.bounds);
                foreach(string hit in new[]{"pole","side","rear","roof"}){
                    cleanFrame=false;
                    if(!Wreck31Repair()){Debug.LogError("Repair failed");yield break;}
                    foreach(var part in body.parts)if(!part.skin.Dent208Verify(true,out _,out _)){
                        Debug.LogError("Repair left paint damage");yield break;
                    }
                    yield return null;
                    string name="dents184-"+(touring?"coupe-":"gt-")+hit;
                    var n=hit=="pole"?Vector3.back:hit=="side"?Vector3.right:hit=="rear"?Vector3.forward:Vector3.down;
                    var point=box.center-Vector3.Scale(n,box.extents);
                    if(hit!="roof")point.y=.56f;
                    Deform124Queue(Wreck31Get(Wreck31Here()),Deform124Patch.Single(point,n,12));
                    int frames=0;
                    do{
                        yield return null;
                        if(++frames>300){Debug.LogError(name+" timed out");yield break;}
                    }while(Deform124Busy);
                    if(body.deepest<=0){Debug.LogError(name+" produced no displacement");yield break;}
                    bool dent=false,scrape=false;
                    foreach(var part in body.parts)if(part.paint){
                        if(!part.skin.Dent208Verify(false,out bool z,out bool w)||part.skin.Deform129Mismatch(part.copy)>=0){
                            Debug.LogError(name+" invalid paint upload");yield break;
                        }
                        dent|=z;scrape|=w;
                    }
                    if(!dent||!scrape)Debug.LogWarning(name+" dent="+dent+" scrape="+scrape);
                    Valley.RequestHour(15,true);
                    var aim=body.root.TransformPoint(point);
                    var across=hit=="side"?Vector3.forward:Vector3.right;
                    for(int view=0;view<3;view++){
                        float distance=view==0?2.6f:view==1?1.6f:8;
                        float angle=view==0?-.85f:view==1?.7f:.3f;
                        var axis=-n+across*angle;
                        if(hit=="roof")axis+=Vector3.forward*.64f;
                        Vector3 eye=default;
                        for(int step=0;step<=6;step++){
                            var dir=body.root.rotation*(axis+Vector3.up*((view==1?.83f:.38f)+step*.25f)).normalized;
                            eye=aim+dir*distance;
                            if(!Physics.SphereCast(aim+dir*.7f,.17f,dir,out _,distance-.7f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))break;
                            if(step==6){Debug.LogError(name+" blocked camera");yield break;}
                        }
                        cleanFrame=true;
                        yield return Crash8Shot(TestFolder,name+(view==0?"-a":view==1?"-b":"-8m"),eye,aim);
                    }
                }
                Wreck31Repair();
            }
            dent208PicturesDone=true;
            Debug.Log("PROBE PASS dents184Pictures 24 views");
        }
    }
}
#endif
