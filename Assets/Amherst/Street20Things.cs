using UnityEngine;
using Kind=Amherst.KerbsideKit.Kind;

namespace Amherst
{
    // Bins that react. A car already knocks a bin loose (SolidWorld.cs); so does a person running into one. A loose
    // bin's Rigidbody is left to sleep where it comes to rest, so it can be hit again. Each game works this out for
    // itself, as with everything else that breaks: a co-op partner does not see which bins you knocked over.
    public sealed partial class Homecoming
    {
        bool street20KickFailed;

        static bool Street20IsBin(int element)=>element==(int)Kind.BinGrey||element==(int)Kind.BinBlue||element==(int)Kind.LitterBin;

        // On foot and running: the bin in the next step gives way.
        void Street20Kick(Vector2 dir){
            if(street20KickFailed||solid8==null)return;
            try{
                var next=player+dir*.35f;
                int n=Solid8Around(player,1);
                for(int i=0;i<n;i++){
                    var s=solid8Close[i];
                    if(s.dead||s.source!=Solid8Source.Prop||s.strength<=0||!Street20IsBin(s.element)||s.slot<0)continue;
                    if(s.Distance(next,out _)>=s.walk+.05f||Vector2.Dot(s.c-player,dir)<=0)continue;
                    var slot=solid8Pool[s.circle?3:2][s.slot];
                    if(slot.shape!=s)continue;
                    var push=new Vector3(dir.x,0,-dir.y)*(3.5f*Mathf.Clamp(s.strength*.03f,4,45));
                    slot.breakable.Break(new Vector3(s.c.x,slot.t.position.y,-s.c.y),push);
                    if(On(Valley.Sys.Audio))
                        AudioImpact(new Valley.Impact{point=player,probe=s.c,heading=heading,forwardSpeed=3,front=true});
                    return;
                }
            }catch(System.Exception e){
                street20KickFailed=true;
                Debug.LogException(e);
                Debug.Log("AMHERST bin kick disabled: "+e.Message);
            }
        }
    }
}
