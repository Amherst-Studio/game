using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Amherst.WorldData;


namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool Street13PunchOfficer(Vector2 dir,int row,int kind){
            float reach=Arms29.Rows[row].range;
            foreach(var o in street13Officers){
                if(o==null||!o.on||o.guns27Dead)continue;
                var rel=o.map-player;
                if(rel.sqrMagnitude>reach*reach||Vector2.Dot(rel.normalized,dir)<.2f||
                    !Fix126Reach(walker.position,data.World(o.map,town.WalkLift(o.map)),reach,o.rag!=null||o.coop29Down>0))continue;
                if(!Fight30ReportOfficer(o,kind,dir))Coop29StrikeOfficer(o,row,kind,dir);
                return true;
            }
            return false;
        }
        void Coop29StrikeOfficer(Street13Officer o,int row,int kind,Vector2 dir){
            ref readonly var weapon=ref Arms29.Rows[row];
            var push=kind==Fight30Kick?Vector3.down*4:new Vector3(dir.x,0,-dir.y)*(row==1?3.8f:3);
            o.hits+=row==1?Knife20Strength:1;o.arrest=o.down=0;
            if(!coop29Away&&row!=1)TalkDeed22(TalkWord22.punched);
            Street13Thump(o.map,kind);
            Wound80(o.rag!=null?o.rag.doll.hips.position:o.rig.spine.position,push.normalized,false);
            if(o.rag!=null&&o.rag.rising){Rag10End(o.rag);o.rag=null;Street13Floor(o,push);}
            else if(o.rag!=null)Fight30Jolt(o.rag,2,push*5);
            if(Fight30HarmOfficer(o,row==0?Fight30Damage(kind):weapon.harm,push))return;
            Street13Crime(weapon.officerWeight,weapon.officerStars);  // the officer still sees the blow
            if(o.rag==null&&o.coop29Down<=0&&(kind==Fight30Third||o.hits>=weapon.falls))Street13Floor(o,push);
            else if(o.rag==null)Hit132Begin(null,o,push,row==0?1.5f:2.2f,row==1?1.06f:1.34f);
            if(weapon.interrupt>0)o.cool=Mathf.Max(o.cool,weapon.interrupt);
        }
        void Street13Floor(Street13Officer o,Vector3 push){
            if(!Rag10On&&!coop16ServerOn)return;
            int female=o.rig.person.female?1:0;
            o.hit132Fall=Hit132FallCode(push);
            o.rag=Rag10Start(o.rig,female,push+Vector3.up,default,default,o.hit132);
            if(o.rag!=null){Hit132Release(o.rag,o.hit132,push);o.hit132?.Clear();}
            if(o.rag!=null)o.rig.steps48.Clear48();
            o.down=0;
            if(coop16ServerOn&&o.rag==null)o.coop29Down=6;
        }
    }
}
