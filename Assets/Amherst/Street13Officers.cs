using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Amherst.WorldData;


namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool Street13PunchOfficer(Vector2 dir,bool bat,int combo){
            bool finisher=bat||combo==3;
            float reach=Street13PunchReach+(bat?.4f:0);
            foreach(var o in street13Officers){
                if(o==null||!o.on||o.rag!=null||o.coop29Down>0||o.guns27Dead)continue;
                var rel=o.map-player;
                if(rel.sqrMagnitude>reach*reach||Vector2.Dot(rel.normalized,dir)<.2f)continue;
                int kind=bat?Fight30Bat:combo==3?Fight30Third:Fight30Jab;
                if(Fight30ReportOfficer(o,kind,dir))return true;
                o.hits++;o.arrest=0;
                TalkDeed22(TalkWord22.punched);
                Street13Thump(o.map,bat);
                if(Fight30HarmOfficer(o,Fight30Damage(kind),new Vector3(dir.x,0,-dir.y)*3))return true;
                if(finisher||o.hits>=3)Street13Floor(o,new Vector3(dir.x,0,-dir.y)*3);
                Street13Crime(Street13HeatOfficer,2);
                return true;
            }
            return false;
        }
        void Street13Floor(Street13Officer o,Vector3 push){
            if(!Rag10On&&!coop16ServerOn)return;
            int female=o.rig.person.female?1:0;
            o.rag=Rag10Start(o.rig,female,push+Vector3.up,default,default);
            o.down=0;
            if(coop16ServerOn&&o.rag==null)o.coop29Down=6;
        }
    }
}
