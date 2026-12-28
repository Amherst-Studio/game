using UnityEngine;

namespace Amherst
{
    // Nose to tail with a stopped car and the pedal down: after half a second it gives way and can be
    // pushed aside, forwards or in reverse. A hit always did this; leaning on a car did not, and a player
    // between two stopped cars could never leave.
    // Held still for longer, a car against the flank gives way as well: reversing with the wheel turned swings
    // the nose into the car alongside, and steering into it forwards does the same.
    public sealed partial class Homecoming
    {
        const float Shove18After=.5f,Shove18Gap=.22f,Pin18After=1.2f;
        float shove18,pin18;int shove18Count;
        float pinPedal60,pinDirection60;
        Vector2 pinStart60;
        // How far off the way of the push a car may stand to be moved, as a cosine.
        float Pin18Side=>pin18>Pin18After?-.5f:.3f;
        // Called before each physics step.
        void Shove18(){
            float v18=chassis.linearVelocity.sqrMagnitude;
            // A wedged bumper rocks back and forth and cuts throttle during reverse delay.
            // Count the held pedal only while the car makes little progress.
            if(Mathf.Abs(pinPedal60)<.4f||v18>1){shove18=pin18=0;return;}
            float direction60=Mathf.Sign(pinPedal60);
            var center60=SolidMap(chassis.position);
            if(pin18==0||direction60!=pinDirection60||(center60-pinStart60).sqrMagnitude>.4f*.4f){
                pinStart60=center60;pinDirection60=direction60;pin18=0;
            }
            pin18+=Step;
            if(pin18<=Pin18After&&throttle*direction60<.4f){shove18=0;return;}
            if((shove18+=Step)<Shove18After)return;
            shove18=Shove18After-.2f;                    // look again a little later
            var way=shellForward*direction60;
            int done=0;
            if(!crash8NoParked&&Lots10Watch(way*1.5f,pin18>Pin18After))shove18Count++;
            else Shove18On(shellMap,shellForward,shellLength,shellWidth,way,ref done,0);
        }
        // Whatever stands against this box in the way of the push goes loose. A loose car may itself be up against
        // the next in a queue: then that one gives way too, up to three cars on.
        void Shove18On(Vector2 at,Vector2 forward,float length,float width,Vector2 way,ref int done,int depth){
            if(solidLive)for(int i=0;i<SolidCount;i++){
                var c=solids[i].car;
                if(c==null||c.uid!=solids[i].uid||c.deck!=floor||c.crash8!=0||(c.lane-at).sqrMagnitude>8*8)continue;
                if(BoxGap(at,forward,length,width,c.lane,c.Facing,BodyLength(c),BodyWidth(c),out var to)<Shove18Gap&&Vector2.Dot(way,to)>Pin18Side&&Crash8Wake(c))shove18Count++;
            }
            for(int m=0;m<street13Cops.Length&&m<6;m++){
                var c=street13Cops[m];
                if(c==null||!c.on||collide16Slot[m]!=0||(c.map-at).sqrMagnitude>8*8)continue;
                if(BoxGap(at,forward,length,width,c.map,c.forward,Valley.CarLength[Street13PoliceType],Valley.CarWidth[Street13PoliceType],out var to)<Shove18Gap&&Vector2.Dot(way,to)>Pin18Side&&Collide16Loosen(m)!=null)shove18Count++;
            }
            if(!crash8NoParked)for(int i=0;i<parkedNear.Count;i++){
                var p=parkedNear[i];
                if((p.map-at).sqrMagnitude>8*8)continue;
                if(BoxGap(at,forward,length,width,p.map,p.forward,p.length,p.width,out var to)<Shove18Gap&&Vector2.Dot(way,to)>Pin18Side&&Crash8WakeParked(in p)){shove18Count++;break;}
            }
            if(!crash8NoParked&&Shove18Map(at,forward,length,width,way))shove18Count++;
            if(depth>=2)return;
            for(int k=0;k<Crash8Slots;k++){
                var s=crash8Cars[k];
                if(s==null||!s.active||(done&1<<k)!=0)continue;
                var map=SolidMap(s.body.position);
                if((map-at).sqrMagnitude>8*8)continue;
                var facing=Collide16Flat(s.body.rotation,Vector2.up);
                float l=Valley.CarLength[s.type%Valley.CarLength.Length],w=Valley.CarWidth[s.type%Valley.CarWidth.Length];
                if(BoxGap(at,forward,length,width,map,facing,l,w,out var to)>=Shove18Gap||Vector2.Dot(way,to)<=Pin18Side)continue;
                done|=1<<k;
                Shove18On(map,facing,l,w,way,ref done,depth+1);
            }
        }
        // A car that is part of the map: out of the map as when the player gets into one, and loose in its place.
        bool Shove18Map(Vector2 at,Vector2 forward,float length,float width,Vector2 way){
            for(int k=-1;k<2;k++){
                float near=width*.5f+Shove18Gap;
                if(!town.Street13MapCar(at+forward*(length*.5f*k),Valley.CarLength,Valley.CarWidth,ref near,out int type,out int paint,out var pose))continue;
                var map=new Vector2(pose.m03,-pose.m23);var facing=new Vector2(pose.m02,-pose.m22).normalized;
                float l=Valley.CarLength[type],w=Valley.CarWidth[type];
                if(BoxGap(at,forward,length,width,map,facing,l,w,out var to)>=Shove18Gap)continue;
                if(Vector2.Dot(way,to)<=Pin18Side){
                    // A turning nose can press a corner even as the center backs away.
                    var side60=new Vector2(-forward.y,forward.x);
                    if(pin18<=Pin18After||at!=shellMap||pinDirection60>=0||
                        Vector2.Dot(map-at,forward)<=0||Vector2.Dot(map-at,side60)*steering>=0)continue;
                }
                var slot=new ParkedSlot{map=map,forward=facing,type=type,paint=paint,length=l,width=w,pose=pose};
                if(coop16On)return Coop29Shove(slot,4,0);
                if(!Crash8WakeParked(in slot))return false;
                town.Street13RemoveMapCar(pose);Street13Unsolid(map);
                return true;
            }
            return false;
        }
        // A loose car the player is leaning on rolls more easily than one with its brakes locked.
        bool Shove18Eases(Vector3 at){
            if(Mathf.Abs(throttle)<.4f||!motoring||chassis.linearVelocity.sqrMagnitude>9)return false;
            var d=at-chassis.position;d.y=0;
            return d.sqrMagnitude<11*11;
        }
    }
}
