using UnityEngine;

namespace Amherst
{
    // Nose to tail with a stopped car and the pedal down: after half a second it gives way and can be
    // pushed aside, forwards or in reverse. A hit always did this; leaning on a car did not, and a player
    // between two stopped cars could never leave. -noshove18 switches it off.
    public sealed partial class Homecoming
    {
        const float Shove18After=.5f,Shove18Gap=.22f;
        static readonly bool shove18Off=Valley.Has("-noshove18");
        float shove18;int shove18Count;
        // Called before each physics step.
        void Shove18(){
            if(shove18Off||Mathf.Abs(throttle)<.4f||chassis.linearVelocity.sqrMagnitude>1){shove18=0;return;}
            if((shove18+=Step)<Shove18After)return;
            shove18=Shove18After-.2f;                    // look again a little later
            var way=shellForward*Mathf.Sign(throttle);
            if(solidLive)for(int i=0;i<SolidCount;i++){
                var c=solids[i].car;
                if(c==null||c.uid!=solids[i].uid||c.deck!=floor||c.crash8!=0||(c.lane-shellMap).sqrMagnitude>8*8)continue;
                if(BoxGap(shellMap,shellForward,shellLength,shellWidth,c.lane,c.Facing,BodyLength(c),BodyWidth(c),out var to)<Shove18Gap&&Vector2.Dot(way,to)>.3f&&Crash8Wake(c))shove18Count++;
            }
            for(int m=0;m<street13Cops.Length&&m<6;m++){
                var c=street13Cops[m];
                if(c==null||!c.on||collide16Slot[m]!=0||(c.map-shellMap).sqrMagnitude>8*8)continue;
                if(BoxGap(shellMap,shellForward,shellLength,shellWidth,c.map,c.forward,Valley.CarLength[Street13PoliceType],Valley.CarWidth[Street13PoliceType],out var to)<Shove18Gap&&Vector2.Dot(way,to)>.3f&&Collide16Loosen(m)!=null)shove18Count++;
            }
            if(crash8NoParked)return;
            if(Lots10Watch(way*1.5f)){shove18Count++;return;}
            for(int i=0;i<parkedNear.Count;i++){
                var p=parkedNear[i];
                if((p.map-shellMap).sqrMagnitude>8*8)continue;
                if(BoxGap(shellMap,shellForward,shellLength,shellWidth,p.map,p.forward,p.length,p.width,out var to)<Shove18Gap&&Vector2.Dot(way,to)>.3f&&Crash8WakeParked(in p)){shove18Count++;break;}
            }
        }
        // A loose car the player is leaning on rolls more easily than one with its brakes locked.
        bool Shove18Eases(Vector3 at){
            if(shove18Off||Mathf.Abs(throttle)<.4f||!motoring||chassis.linearVelocity.sqrMagnitude>9)return false;
            var d=at-chassis.position;d.y=0;
            return d.sqrMagnitude<6.5f*6.5f;
        }
    }
}
