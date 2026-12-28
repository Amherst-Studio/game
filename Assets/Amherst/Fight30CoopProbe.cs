#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// -coop16Probe -coop16Only action30: the guest floors somebody, stomps them to death and runs from the police;
// the host, who counts blows and stars, checks what arrives. Pictures go to AMHERST_OUTPUT.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Action30Stomped=20,Action30Wanted=21,Action30Gone=22;

        IEnumerator Action30Shot(string name){
            yield return new WaitForEndOfFrame();
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(folder!=null)ScreenCapture.CaptureScreenshot(Path.Combine(folder,"action30-"+name+".png"));
            yield return null;
        }
        IEnumerator Action30Guest(){
            Missions13StepOut();
            yield return Coop16Wait(3);
            Folk victim=null;
            for(int attempt=0;attempt<30&&victim==null;attempt++){
                float best=80*80;
                foreach(var f in folks){
                    if(!f.alive||f.rag!=null||f.state==FolkState.Sitting||(f.wear&Child22)!=0||Guns27Dead(f))continue;
                    float d=(f.map-player).sqrMagnitude;
                    if(d<best){best=d;victim=f;}
                }
                if(victim==null)yield return Coop16Wait(1);
            }
            Coop16Check(victim!=null,"action30 somebody to hit");
            if(victim!=null){
                for(int swing=0;swing<6&&victim.rag==null;swing++){
                    var dir=Direction(victim.heading);
                    player=lastPose=victim.map-dir*.8f;
                    heading=bodyAngle=yaw=Heading(dir);
                    yield return Coop16Wait(.3f);
                    bodyAngle=heading=Heading(victim.map-player);
                    yield return Missions13Press(Key.Z);
                    yield return Coop16Wait(.6f);
                }
                Coop16Check(victim.rag!=null,"action30 the guest's punch floors them here");
                int stomps=0;
                for(int k=0;k<5&&victim.alive&&!Guns27Dead(victim);k++){
                    yield return Coop16Until(()=>victim.rag!=null&&Fight30Lies(victim.rag),8);
                    if(victim.rag==null)break;
                    yield return Coop16Wait(1.5f);
                    Fight30Beside(victim.rag,.8f);
                    yield return Coop16Wait(.6f);
                    int before=fight30Stomps;
                    yield return Missions13Press(Key.Z);
                    if(fight30Stomps>before)stomps++;
                    yield return Coop16Wait(1.6f);
                }
                yield return Coop16Until(()=>Guns27Dead(victim),5);
                Coop16Check(stomps>=2&&coop16Waited,"action30 the guest stomps them dead",$"stomps {stomps} dead {Guns27Dead(victim)} rag {victim.rag!=null}");
                yield return Action30Shot("guest-after");
            }
            yield return Coop16Stage(Action30Stomped,90);
            StreetSetStars(0);
            yield return Coop16Wait(3);
            Street13Crime(1,2);
            yield return Coop16Until(()=>street13Stars>0,20);
            Coop16Check(coop16Waited,"action30 the guest is wanted","stars "+street13Stars);
            yield return Coop16Stage(Action30Wanted,60);
            int had=street13Stars;
            Coop16OnRoad(coop16Town+new Vector2(-2300,-600),0);
            float began=Time.realtimeSinceStartup;bool searching=false;int least=had;
            while(street13Stars>0&&Time.realtimeSinceStartup-began<90){
                searching|=street13Searching;least=Mathf.Min(least,street13Stars);
                street13Health=Street13MaxHealth;
                yield return null;
            }
            Coop16Check(searching,"action30 the guest sees the search");
            Coop16Check(street13Stars==0,"action30 the guest loses all stars",$"had {had} left {street13Stars} after {Time.realtimeSinceStartup-began:F0} s");
            yield return Coop16Stage(Action30Gone,120);
        }
        IEnumerator Action30Host(){
            Missions13StepOut();
            var g=coop16Guests[1];
            Folk hit=null;bool posed=false,shot=false;float worst=0,began=Time.realtimeSinceStartup;
            while(coop16PeerStage<Action30Stomped&&Time.realtimeSinceStartup-began<150){
                foreach(var f in folks)if(f.alive&&f.guns27Hurt>worst&&(f.map-g.map).sqrMagnitude<6*6){worst=f.guns27Hurt;hit=f;}
                bool stomping=(g.flags&F16Stomp)!=0;
                posed|=stomping;
                // Stand by so that the figure and the body are in this game too.
                if((player-g.map).sqrMagnitude>12*12){player=lastPose=g.map+new Vector2(3.5f,0);heading=bodyAngle=yaw=Heading(g.map-player);}
                if(stomping&&!shot){
                    shot=true;
                    yield return Coop16Wait(.3f);
                    var side=Direction(g.heading+Mathf.PI*.5f);
                    HoldCamera(data.World(g.map+side*2.6f,1),data.World(g.map,.6f),40);
                    yield return Action30Shot("host-sees-stomp");
                    ReleaseCamera();
                }
                yield return null;
            }
            Coop16Check(posed,"action30 the host sees the guest stomp");
            Coop16Check(hit!=null&&Guns27Dead(hit),"action30 the host counts the guest's blows to death",$"hurt {worst:F0}");
            yield return Coop16Stage(Action30Stomped,30);
            StreetSetStars(0);      // the host stood by and shares the guest's crimes: the police would go after him first
            Coop16OnRoad(g.map+new Vector2(260,0),0);
            int wanted=0;
            yield return Coop16Until(()=>(wanted=Mathf.Max(wanted,g.stars))>0,30);
            Coop16Check(wanted>0,"action30 the host has the guest's stars","stars "+wanted);
            yield return Coop16Stage(Action30Wanted,60);
            yield return Coop16Until(()=>g.stars==0,100);
            Coop16Check(coop16Waited,"action30 the host drops the guest's stars","stars "+g.stars);
            yield return Coop16Stage(Action30Gone,120);
        }
    }
}
#endif
