using UnityEngine;
using A13=Amherst.Activities;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        float hint132After;
        internal void Hint132Notice(string line){
            float now=Time.unscaledTime;
            // A stale instruction is worse than missing a turn in the notice queue.
            if(now<hint132After||now<toastUntil||HoldNotices36||coop16ServerOn||coop29Away||
               page!=0||window16||up14||typing||cleanFrame||!GameOwnsInput||missions13Offer>=0)return;
            hint132After=now+4;
            Tell(line,2.5f);
        }

        internal static string Hint132Walk=>Pad16Hints.Either("{EnterExit} Get off and walk","{Board} Get off and walk");
        internal static string Hint132Stop=>Pad16Hints.Either("{ReverseDrop} Stop here","{Brake} Stop here");

        void Hint132Approach(){
            if(Events16First||Rooms19Host.WantsE||Shops15Host.Events16ShopWantsE||CandidoTalkable)return;
            var e=missions13;
            if(e.State==A13.State.Idle){
                for(int i=0;i<missions13HasStart.Length;i++){
                    if(!missions13HasStart[i]||!Missions13Waiting(i))continue;
                    if((player-missions13Starts[i]).sqrMagnitude>(walking?49:169))continue;
                    Hint132Notice(!walking&&Mathf.Abs(speed)>1.5f?Hint132Stop:"Move closer to talk   {Use}");
                    return;
                }
            }else if(e.State==A13.State.Running&&e.Missing<0){
                foreach(var c in e.Now.Steps[e.StepIndex].Need){
                    if(c.Is!=A13.Is.Talk)continue;
                    var a=missions13Actors[c.Actor];
                    if(a.here&&!a.aboard&&(player-a.at).sqrMagnitude<=49)Hint132Notice("Move closer to talk   {Use}");
                }
            }
        }
    }
}
