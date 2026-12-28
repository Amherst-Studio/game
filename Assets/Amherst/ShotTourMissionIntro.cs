using UnityEngine;
using Amherst.Activities;

namespace Amherst
{
    // After the pad (-200), before Homecoming samples controls and poses its camera.
    // Use the existing shot camera so streaming, drawing and the HUD see the same view.
    [DefaultExecutionOrder(-90)]
    internal sealed class ShotTourMissionIntro : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            new GameObject("Mission introductions").AddComponent<ShotTourMissionIntro>();
        }

        Homecoming owner;
        void Update(){
            owner=Homecoming.Game;
            if(owner)owner.IntroShotTick();
        }
        void OnDisable(){if(owner)owner.IntroShotEnd();}
    }

    public sealed partial class Homecoming
    {
        int introShotIndex=-1;
        bool introShotVisited;
        Vector2 introShotSite;
        float introShotTime,introShotLength;
        string introShotHeading;
        Vector3 introShotOrigin,introShotWide,introShotClose;
        bool introShotSecond;

        // Look over the player's shoulder, then cut closer on the same side of
        // the line. Try the other shoulder where a facade blocks the view.
        bool IntroShotPlace(Missions13Actor giver){
            var here=giver.body.root.transform.position;
            var toward=walker.position-here;
            toward.y=0;
            float span=toward.magnitude;
            if(span<.65f||span>6)return false;
            toward/=span;
            var side=Vector3.Cross(Vector3.up,toward);
            for(int i=0;i<2;i++,side=-side){
                var wide=toward*(span+1.45f)+side*1.08f;
                var close=toward*Mathf.Min(span*.65f,1.45f)+side*.82f;
                bool Clear(Vector3 delta){
                    var v=new Vector2(delta.x,-delta.z);
                    return town.CameraRange(giver.at,v.normalized,v.magnitude)>=v.magnitude-.01f;
                }
                if(!Clear(wide)||!Clear(close))continue;
                introShotOrigin=here;
                introShotWide=here+wide+Vector3.up*1.64f;
                introShotClose=here+close+Vector3.up*1.54f;
                return true;
            }
            return false;
        }

        bool IntroShotFree()=>ready&&walking&&valleyOn&&On(Valley.Sys.Missions)&&missions13!=null&&
            missions13.State==State.Idle&&!Coop16Runs&&!coop16ServerOn&&!RaceBusy23&&
            page==0&&!typing&&!cleanFrame&&!window16&&!inspecting&&!Talk16PhoneUp&&!aboard14&&
            !TriumphRiding&&!Move10Busy&&!Swim21Swimming&&!Talk16OutcomeActive&&!CandidoTalking&&
            missions13Offer<0&&missions13Later<0&&!missions13DoneUp&&!Actions.Blocked;

        internal void IntroShotEnd(){
            if(introShotIndex<0)return;
            introShotIndex=-1;
            ReleaseCamera();
            CutCamera();
            // A new phone message or an ending line may already own the caption.
            if(missions13Heading1==introShotHeading){
                missions13SaidLeft=0;
                missions13Speaker=missions13Heading1=missions13Said1="";
            }
        }

        internal void IntroShotTick(){
            if(introShotVisited&&(player-introShotSite).sqrMagnitude>64)introShotVisited=false;
            if(!IntroShotFree()){IntroShotEnd();return;}
            if(introShotIndex<0){
                int i=missions13Near;
                if(i<0||introShotVisited||shotCamera||missions13SaidLeft>0||missions13Givers==null||
                   Missions13Turned(i)||!Missions13Waiting(i)||!missions13.CanStart(i))return;
                var giver=missions13Givers[i];
                if(giver?.body?.root==null||!giver.body.root.activeInHierarchy||
                   (missions13Starts[i]-player).sqrMagnitude>3.6f*3.6f||!IntroShotPlace(giver))return;
                var def=missions13Book.Activities[i];
                var line=def.Texts[def.Message];
                introShotIndex=i;
                introShotSite=missions13Starts[i];
                introShotVisited=true;
                introShotSecond=false;
                introShotTime=0;
                introShotLength=Engine.Reading(line);
                Missions13Said(giver.name,line,introShotLength+.25f);
                string key=Pad16.UsingPad?Actions.Label(Cmd.Talk,"D-pad right"):Actions.Label(Cmd.Select,"Enter");
                missions13Heading1=introShotHeading=giver.name+"     /     "+key+"   Skip";
                CutCamera();
            }
            int index=introShotIndex;
            if(missions13Heading1!=introShotHeading||missions13Near!=index||
               (player-introShotSite).sqrMagnitude>4.5f*4.5f||missions13Givers[index]==null||
               !Missions13Waiting(index)||!missions13.CanStart(index)){
                IntroShotEnd();
                return;
            }
            introShotTime+=Mathf.Min(.066f,Time.deltaTime);
            bool skip=Actions.Tap(Cmd.Select)||Actions.Tap(Cmd.Talk)||Actions.Tap(Cmd.Interact);
            if(introShotTime>=introShotLength||skip){
                // Don't let a digit pressed before the choices appeared answer them.
                if(Missions13Digit(0)||Missions13Digit(1))return;
                IntroShotEnd();
                // The normal offer owns the decision. Never start, pay or advance here.
                Missions13Ask(index);
                return;
            }
            float progress=introShotTime/introShotLength;
            bool close=progress>=.42f;
            if(close!=introShotSecond){CutCamera();introShotSecond=close;}
            var aim=introShotOrigin+Vector3.up*(close?1.48f:1.32f);
            HoldCamera(close?introShotClose:introShotWide,aim,close?40f-4f*progress:47f-6f*progress);
        }
    }
}
