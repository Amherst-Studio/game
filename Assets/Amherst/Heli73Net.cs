using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed partial class HeliState73
        {
            internal Vector3 from73,to73;
            internal Quaternion first73,second73;
            internal int oldStamp73,newStamp73;
            internal float elapsed73,interval73;
        }

        void PackAir73(ref Coop29Police m,Vector2 map){
            m.mask73=0;
            for(int i=0;i<fleet73.Length;i++){
                var h=fleet73[i];
                if(!h.active73||(Flat73(h.pos73)-map).sqrMagnitude>560*560)continue;
                heli73=h;
                RecordHeli73(m.stamp);
                m.mask73|=1<<i;
                var e=h.rot73.eulerAngles;
                m.air73[i]=new AirWire73{
                    x73=h.pos73.x,y73=h.pos73.y,z73=h.pos73.z,
                    pitch73=e.x,yaw73=e.y,roll73=e.z,
                    bx73=h.beam73.x,by73=h.beam73.y,bz73=h.beam73.z,
                    flags73=(h.broken73?1:0)|(h.falling73?2:0)|(h.wreck73?4:0)|(h.leaving73?8:0)|(h.seeing73?16:0),
                    hits73=Mathf.RoundToInt(h.damage73*255)
                };
            }
            heli73=fleet73[0];
        }
        void HearAir73(in Coop29Police m){
            for(int i=0;i<fleet73.Length;i++){
                var h=fleet73[i];
                if((m.mask73&(1<<i))==0){
                    if(h.active73){heli73=h;h.active73=false;HideAir73();}
                    continue;
                }
                var a=m.air73[i];
                var p=new Vector3(a.x73,a.y73,a.z73);
                var q=Quaternion.Euler(a.pitch73,a.yaw73,a.roll73);
                if(!h.active73){
                    heli73=h;ResetDamage73();
                    h.pos73=p;h.rot73=q;h.seen73=m.stamp;h.active73=true;
                    if((a.flags73&14)==0)Tell("Dispatch: Air patrol is on scene.");
                }
                h.from73=h.pos73;h.to73=p;h.first73=h.rot73;h.second73=q;
                h.elapsed73=0;h.oldStamp73=h.seen73;h.newStamp73=m.stamp;
                h.interval73=Mathf.Clamp(((m.stamp-h.oldStamp73)&int.MaxValue)*.001f,.025f,.15f);
                h.beam73=new Vector3(a.bx73,a.by73,a.bz73);
                if(h.seeing73&&(a.flags73&31)==0)Tell("Air patrol: Lost visual. Checking the area.");
                h.broken73=(a.flags73&1)!=0;h.falling73=(a.flags73&2)!=0;
                h.wreck73=(a.flags73&4)!=0;h.leaving73=(a.flags73&8)!=0;
                h.seeing73=(a.flags73&16)!=0;h.damage73=a.hits73/255f;
            }
            heli73=fleet73[0];
        }
        void SampleAir73(float dt){
            foreach(var h in fleet73){
                if(!h.active73)continue;
                heli73=h;
                h.elapsed73+=dt;
                if(h.elapsed73>2){h.active73=false;HideAir73();continue;}
                float t=Mathf.Clamp01(h.elapsed73/h.interval73);
                h.pos73=Vector3.Lerp(h.from73,h.to73,t);
                h.rot73=Quaternion.Slerp(h.first73,h.second73,t);
                h.seen73=(h.oldStamp73+Mathf.RoundToInt(((h.newStamp73-h.oldStamp73)&int.MaxValue)*t))&int.MaxValue;
                if(h.wreck73)h.ash73+=dt;
                DrawAir73(dt);
            }
            heli73=fleet73[0];
        }
    }
}
