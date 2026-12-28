using UnityEngine;
using Kind=Amherst.KerbsideKit.Kind;

namespace Amherst
{
    // Bins that react. A car already knocks a bin loose (SolidWorld.cs); so does a person running into one. A loose
    // bin's Rigidbody is left to sleep where it comes to rest, so it can be hit again. The host records the break for everyone.
    public sealed partial class Homecoming
    {
        bool street20KickFailed;

        static bool Street20IsBin(int element)=>element==(int)Kind.BinGrey||element==(int)Kind.BinBlue||element==(int)Kind.LitterBin;

        // A distant street may exist only on its keeper's machine. A bin report
        // must be beside the sender, in a cell the host cannot check yet. The
        // shape is checked again before this record can affect a streamed prop.
        const int Street20BinReport=5;
        partial void Coop29RemoteBin(in Coop29Request q,Vector2 at,float distance,ref bool yes){
            if(q.kind!=Street20BinReport||q.value!=(int)Solid8Source.Prop||distance>9*9||
                !coop16ServerOn&&!Coop29IsKeeper(Coop29Keeper(q.seat))||
                solid8!=null&&solid8.cells.ContainsKey(WorldData.Cell(at))||
                Coop29Find(4,at)>=0)return;
            yes=Coop29ThingAdd(4,at,3.5f,(short)q.index*.0001f,q.value)!=0;
        }

        // On foot and running: the bin in the next step gives way.
        void Street20Kick(Vector2 dir,float feet){
            if(street20KickFailed||solid8==null)return;
            try{
                var next=player+dir*.35f;
                int n=Solid8Around(player,1);
                for(int i=0;i<n;i++){
                    var s=solid8Close[i];
                    if(s.dead||s.source!=Solid8Source.Prop||s.strength<=0||!Street20IsBin(s.element))continue;
                    if(s.y1<feet+.3f||s.y0>feet+1.2f)continue;   // standing on it, or it is on another level
                    if(s.Distance(next,out _)>=s.walk+.05f||Vector2.Dot(s.c-player,dir)<=0)continue;
                    // The car's colliders are only kept about the car, so a walker may meet a bin that has none.
                    var push=new Vector3(dir.x,0,-dir.y)*(3.5f*Mathf.Clamp(s.strength*.03f,4,45));
                    if(coop16On){
                        int yaw=Mathf.RoundToInt(Mathf.Atan2(push.x,push.z)*10000)&65535;
                        if(!Coop29Ask(Coop29Break,Street20BinReport,yaw,s.c,(int)s.source,null))return;
                    }else{
                        var slot=s.slot>=0?solid8Pool[Solid8Kind(s)][s.slot]:null;
                        if(!Coop29BreakShape(s,slot?.breakable,push))continue;
                    }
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
