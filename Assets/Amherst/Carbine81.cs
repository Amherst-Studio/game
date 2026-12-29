using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float CarbineHarm81=3.5f, BurstGap81=1.35f, ShotGap81=.1f;
        sealed partial class Street13Officer
        {
            internal bool carbine81;
            internal int target81,round81,mag81;
            internal float tracked81,last81,report81,reload81;
            internal Vector3 aim81;
            internal Matrix4x4 pose81;

            internal void Equip81(int stars){
                // An officer keeps the weapon chosen at the door until dismissed.
                carbine81=stars==Arms29.Rows[Arms29.Carbine81].policeStars;
                last81=report81=reload81=-10;
                tracked81=round81=0;
                mag81=Arms29.Rows[Arms29.Carbine81].magazine;
                pose81=default;
            }

            internal bool Ready81(int target,float dt){
                // Losing the shot also cancels the rest of a burst.
                if(target81!=target||clock-last81>dt+.0001f){
                    if(round81!=0)guns27Cool=Mathf.Max(guns27Cool,BurstGap81);
                    target81=target;tracked81=0;round81=0;
                }
                last81=clock;
                tracked81+=dt;
                if(tracked81<=.5f||guns27Cool>0)return false;
                round81=(round81+1)%3;
                guns27Cool=round81==0?BurstGap81:ShotGap81;
                if(--mag81==0){
                    mag81=Arms29.Rows[Arms29.Carbine81].magazine;
                    reload81=clock;
                    guns27Cool=Arms29.Rows[Arms29.Carbine81].reload;
                    round81=0;
                }
                return true;
            }
        }

        static void CloseCover81(Street13Cop c){
            var open=c.cover81;
            if(!open.on)return;
            open.on=false;
            Neighborhood.peers52.Remove(open);
            System.Array.Clear(open.door,0,open.door.Length);
        }

        void Cover81(Street13Cop c,int car){
            var open=c.cover81;
            int side127=0;
            float swing127=0;
            foreach(var o in street13Officers){
                if(o==null||!o.on||o.cop!=car||o.door127Side==0||o.rag!=null||o.guns27Dead)continue;
                side127=o.door127Side;
                float t=o.clock/Door127Duration;
                swing127=Exit125Ease(0,life21Open36,t)*(1-Exit125Ease(life21Stand36,1,t));
                break;
            }
            if(side127==0&&!open.on&&live81==0&&!coop16On&&street13Stars<4)return;
            bool front=false,rear=RearDoor81(car);
            foreach(var o in street13Officers){
                if(o==null||!o.on||!o.carbine81||o.cop!=car||o.guns27Dead||o.rag!=null)continue;
                var side=new Vector2(-c.forward.y,c.forward.x);
                front=(o.map-c.map+side*1.7f).sqrMagnitude<1.15f;
                if(front)break;
            }
            if(side127==0&&!front&&!rear&&!open.on)return;
            var parts=Cars18.Body(Street13PoliceType).pieces;
            for(int i=0;i<parts.Length&&i<open.door.Length;i++){
                bool out81=front&&parts[i].part=="door_fl"||rear&&parts[i].part=="door_rl";
                // The front door can stay open as cover after the officer clears it.
                if(side127!=0&&parts[i].part==(side127<0?"door_fl":"door_fr"))
                    open.door[i]=out81?Mathf.Max(swing127,Mathf.MoveTowards(open.door[i],.88f,Valley.Dt*4)):swing127;
                else open.door[i]=Mathf.MoveTowards(open.door[i],out81?.88f:0,Valley.Dt*4);
            }
            if(open.Wide<=0){CloseCover81(c);return;}
            open.at=c.at;
            if(!open.on){open.on=true;Neighborhood.peers52.Add(open);}
        }

        bool FireCarbine81(Street13Officer o,float dt,Vector2 at,float size,Folk shooter){
            var to=at-o.map;
            o.heading=FolkTurn(o.heading,Heading(to),8*dt);
            o.arrest=0;o.guns27Drawn=true;
            Street13Stand(o,0);
            var chest=Guns27Chest(o.map,o.rig.stature);
            o.aim81=(Guns27Chest(at,size)-chest).normalized;
            if(!o.guns27Warned&&shooter==null){
                o.guns27Warned=true;
                o.guns27Cool=Mathf.Max(o.guns27Cool,Guns27CopWarn);
                FootWarn76(o);
            }
            int target=shooter==null?-1-Coop29Quarry:shooter.id;
            if(!o.Ready81(target,dt))return true;
            int index=System.Array.IndexOf(street13Officers,o);
            var muzzle=chest+o.aim81*.86f;
            if(!Valley.Headless&&o.pose81!=default){
                var point=o.pose81.MultiplyPoint3x4(muzzle70[Arms29.Carbine81]);
                if((point-chest).sqrMagnitude<1.7f)muzzle=point;
            }
            guns27CopShots++;
            if(shooter!=null){
                Coop29ReportGun(muzzle,at,1,index,Arms29.Carbine81);
                if(Valley.Hash01(++guns27Serial,2729)<.55f)Guns27Harm(guns27Shooter.slot,14,false,default,"shot");
            }else{
                if(o.round81==1&&(!coop16On||!Coop29Safe(Coop29Actor)))FootShot76(o);
                float chance=Mathf.Lerp(Guns27CopChanceNear,Guns27CopChanceFar,Mathf.InverseLerp(Guns27CopNear,Guns27CopFar,to.magnitude));
                Guns27Fired(muzzle,o.map,chance,CarbineHarm81,1,index,Arms29.Carbine81);
            }
            return true;
        }

        void HoldCarbine81(Street13Officer o,Vector3 forward){
            var aim=coop16Client||o.aim81.sqrMagnitude<.9f?forward:o.aim81;
            float raised=Mathf.SmoothStep(0,1,o.draw77);
            float kick=Mathf.Clamp01(1-(Valley.Time-o.report81)/ShotGap81);
            float reload=(o.clock-o.reload81)/Arms29.Rows[Arms29.Carbine81].reload;
            if(reload>=1||reload<0)reload=0;
            o.pose81=Arms29HoldLong(o.rig,Arms29.Carbine81,aim,raised,0,reload,kick);
            Wheels32Put(guns27Props,Arms29.Carbine81,o.pose81,reload,0,kick);
            ReloadSound76(opened70.Length+o.cop,Arms29.Carbine81,reload,o.pose81.GetPosition());
        }

        void OfficerReport81(int index,Vector3 at){
            if((uint)index>=street13Officers.Length)return;
            var o=street13Officers[index];
            if(o==null)return;
            bool first=Valley.Time-o.report81>.24f;
            o.report81=Valley.Time;
            if(coop16Client&&--o.mag81<=0){o.mag81=Arms29.Rows[Arms29.Carbine81].magazine;o.reload81=o.clock;}
            if(first||(Valley.CamPos-at).sqrMagnitude>35*35)Report76(Arms29.Carbine81,at,first);
        }
    }
}
