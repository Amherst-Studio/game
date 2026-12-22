using UnityEngine;
using System.Collections;

namespace Amherst {
    public sealed partial class Homecoming {
        IEnumerator CheckReservoirs(){
            Require(testing&&auditTarget!=null,"reservoir test isolation");
            mute=true;
            foreach(var entry in new[]{
                (2580,-3648,38.7f),(5905,1717,88.5f),(6167,937,88.15f),
                (5123,1097,48f),(14243,11423,64.25f)
            }){
                Vector2 p=new(entry.Item1,entry.Item2);
                Place(p,0);yield return Settle(3);
                Require(data.lakes.Distance(p)>3&&town.Blocked(p,.24f)&&data.Height(p)<entry.Item3-.4f,"open water "+p);
            }
            foreach(var p in new[]{new Vector2(2597.6f,-3772.9f),new Vector2(2722.5f,-3601.5f)}){
                Place(p,0);yield return Settle(4);
                Require(data.lakes.Distance(p)<-3&&data.Height(p)>38.87f&&!town.Blocked(p,.24f),"dry island "+p);
            }
            Debug.Log("AMHERST five water interiors blocked, both mapped Atkins islands dry");
            int samples=0,walls=0;
            float path=0;
            for(int j=3;j<Winsor.Line.Length;j++){
                var a=Winsor.Line[j-1];var b=Winsor.Line[j];
                var along=(b-a).normalized;
                var right=new Vector2(-along.y,along.x);
                float span=(a-b).magnitude;
                path+=span;Place(a,WorldData.Heading(along));yield return Settle(2);
                for(float s=.1f;s<span;s+=.53f){
                    var p=a+s*along;
                    if(p.x<13938||p.x>14397)continue;
                    for(int side=-1;side<=1;side+=2){
                        var q=p+right*(Winsor.Edge*side);
                        Require(town.Blocked(q,.24f),"missing parapet "+q);walls++;
                        var lane=p+right*(1.77f*side);
                        Require(!town.Blocked(lane,1.08f),"lane obstruction "+lane);
                        var check=data.Nearest(town.Tile(lane),lane);
                        Require(check.id==Winsor.Road&&check.width>=4.54f,"crest coverage "+lane);
                        samples++;
                    }
                }
            }
            Require(samples>2300&&walls==samples,"incomplete crest checks");
            Debug.Log($"AMHERST Winsor {path:F2}m along crest and approaches, {samples} clear lane samples and {walls} barrier contacts");
            PlaceOnLane(Winsor.Road,13960,12076,1,-1);
            Navigate(15);GuidedRide();Require(cruise&&remaining>640&&remaining<810,"Quabbin arrival path "+remaining);
            yield return Settle(6);
            Debug.Log($"AMHERST Quabbin route from the west {remaining:F1}m");
            for(int j=0;cruise&&j<250;j++){
                speed=10;Advance(.34f);yield return null;
                Require(!town.Blocked(player,.93f),"guided car in stone "+player);
            }
            Require(!cruise&&Near(15,1)&&speed==0,"Winsor stop");
            yield return Settle(8);yield return Shot("arrive");
            Debug.Log("AMHERST Winsor arrival passed");
        }
    }
}
