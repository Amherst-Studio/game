#if AMHERST_TESTS
using System.Collections;
using Amherst.Net16;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool rainPassed501;
        IEnumerator Rain501Probe(){
            yield return null;
            var saved=folks;
            float before=Valley.Rain,turn=rainNext501;
            bool wet=rainFalling501;
            try{
                // Advance the same crowd through both edges without moving the live street.
                folks=new Folk[20];
                for(int i=0;i<folks.Length;i++)folks[i]=new Folk{alive=true,id=i+1,map=folkCentre+Vector2.right*i};
                folks[0].state=FolkState.Sitting;folks[0].act=Doing.Sit;
                rainFalling501=false;rainNext501=0;
                Valley.Rain=0;
                float dry=QueueSpeed(19,9);
                bool spaced=true;
                int changes=0,umbrellas=0,hoods=0,last=-100;
                for(int tick=0;tick<600;tick++){
                    Valley.Rain=tick<300?1:0;
                    int count=0;
                    RainCrowd501(tick*.1f);
                    foreach(var f in folks){
                        RainFold501(f,.1f);
                        if((f.wear&RainKit501)!=0)count++;
                    }
                    if(count!=changes){
                        spaced&=Mathf.Abs(count-changes)==1&&tick-last>=10;
                        last=tick;changes=count;
                    }
                    if(tick==299){
                        foreach(var f in folks){
                            if(f.rainOpen501==1)umbrellas++;
                            if((f.wear&RainHood501)!=0)hoods++;
                        }
                    }
                }
                bool clear=folks[0].state==FolkState.Walking&&changes==0;
                foreach(var f in folks)clear&=!RainHolding501(f);
                Valley.Rain=1;
                float slow=QueueSpeed(19,9);
                bool driving=slow<dry&&Mathf.Approximately(RainPace501(1),.9f)&&RainPace501(0)==1&&
                    RainThrow501(18,0)==0&&RainThrow501(0,1)==0&&RainThrow501(18,1)>RainThrow501(8,.5f)&&
                    Cars128Kit.RainSweep501(.66f,0)>.99f&&Cars128Kit.RainSweep501(0,0)<.01f;
                var source=folks[1];
                source.seasonOwner22=source.id;source.seasonWet22=64;
                RainCrowd501(61);
                var w=new Net16Writer(28);
                var send=new Coop29Person{slot=301,id=source.id,wear=source.wear|RainUmbrella501|Student22};
                send.Write(w);
                var r=new Net16Reader().Set(w.Data,0,w.Length);
                var received=new Coop29Person();received.Read(r);
                var guest=new Folk{id=received.id,wear=received.wear,rainUntil501=Valley.Time+10,walkCorner=Vector2.one};
                RainArrive501(guest,received.wear);
                RainMirror501(guest);
                bool mirror=w.Ok&&w.Length==28&&r.Ok&&r.Left==0&&received.slot==301&&guest.wear==send.wear&&
                    guest.seasonWet22>Valley.Time&&guest.rainOpen501==1&&guest.rainUntil501==0&&!guest.walkCorner.HasValue;
                guest.wear=Student22|RainHood501;
                RainMirror501(guest);RainFold501(guest,.1f);
                mirror&=guest.seasonWet22==0&&RainHolding501(guest)&&guest.rainOpen501<1&&guest.rainHood501>0;
                RainFold501(guest,1);
                mirror&=!RainHolding501(guest)&&guest.rainHood501==1;
                // Shelter must yield to the normal crossing state, even with a route in progress.
                rainFalling501=true;
                guest.state=FolkState.Crossing;guest.rainUntil501=Valley.Time+10;guest.walkCorner=Vector2.one;
                float pace=1;
                bool crossing=!RainWalk501(guest,ref pace,.1f)&&pace==1&&guest.rainUntil501==0&&!guest.walkCorner.HasValue;
                rainPassed501=spaced&&umbrellas>0&&hoods>0&&clear&&driving&&mirror&&crossing;
                Debug.Log($"PROBE {(rainPassed501?"PASS":"FAIL")} rain501 umbrellas={umbrellas} hoods={hoods} spaced={spaced} clear={clear} queue={dry:F2}/{slow:F2} driving={driving} mirror={mirror} crossing={crossing}");
            }finally{
                folks=saved;Valley.Rain=before;rainFalling501=wet;rainNext501=turn;
            }
        }
    }
}
#endif
