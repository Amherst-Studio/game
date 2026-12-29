using UnityEngine;
using Amherst.Net16;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // The drawn crowns can be taller and wider than their trunk colliders.
        internal bool CrownContact73(Vector3 center,float radius=12){
            var at=new Vector2(center.x,-center.z);
            var lo=Cell(at-Vector2.one*19);
            var hi=Cell(at+Vector2.one*19);
            for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++){
                if(!active.TryGetValue(new Vector2Int(x,y),out var block)||block.grove==null)continue;
                foreach(var tree in block.grove){
                    if(tree.brushRange>0||(uint)tree.species>=18)continue;
                    var m=tree.pose;
                    if(m.m13+Canopy.Heights[tree.species]*m.m11<center.y-4)continue;
                    if((at-new Vector2(m.m03,-m.m23)).sqrMagnitude<radius*radius)return true;
                }
            }
            return false;
        }
    }

    public sealed partial class Homecoming
    {
        sealed partial class HeliState73
        {
            internal Vector3 pos73,velocity73,beam73,last73,exit73;
            internal Quaternion rot73;
            internal bool broken73,falling73,wreck73,active73,seeing73,leaving73,shown73;
            internal float nextShot73,damage73,spin73,age73,delay73,fuel73,look73,dark73,search73,depart73;
            internal HeliView73 view73;
        }
        static HeliState73[] Fleet73(){
            var a=new HeliState73[Net16Session.MaxPeers];
            for(int i=0;i<a.Length;i++)a[i]=new HeliState73();
            return a;
        }
        readonly HeliState73[] fleet73=Fleet73();
        readonly float[] guestY73=new float[Net16Session.MaxPeers];
        HeliState73 current73;
        HeliState73 heli73 {get=>current73??fleet73[0];set=>current73=value;}
        bool Lead73()=>!coop16Client;
        bool Inside73()=>coop29Away?(Coop29Guest.flags&F16Indoors)!=0:rooms19Room!=null;
        bool Witness73(){
            if((uint)Coop29Quarry>=fleet73.Length)return false;
            var h=fleet73[Coop29Quarry];
            return h.active73&&h.seeing73&&!h.falling73&&!h.wreck73;
        }
        static Vector2 Flat73(Vector3 v)=>new Vector2(v.x,-v.z);
        internal bool Airborne73{
            get{foreach(var h in fleet73)if(h.active73&&!h.wreck73)return true;return false;}
        }
        internal bool RadarAir73(int i,out Vector2 p){
            var h=fleet73[i];p=Flat73(h.pos73);return h.active73&&!h.wreck73;
        }
        // Easy to shake: a short patrol, a short look round, then a long way back for fuel. Seconds.
        const float Patrol73=30,Search73=Police30.AirSearch,Refuel73=120;
        void ResetHeli73(bool dispose=false){
            foreach(var h in fleet73){
                heli73=h;
                h.active73=h.seeing73=h.falling73=h.wreck73=false;
                h.delay73=h.fuel73=h.age73=0;
                HideAir73();
                if(dispose){h.view73?.Dispose73();h.view73=null;}
            }
            heli73=fleet73[0];
        }
        void HideAir73(){
            var h=heli73;
            if(h.shown73){h.view73?.Hide73();ClearEffects73();h.shown73=false;}
        }
        void DrawAir73(float dt){
            var h=heli73;
            if(coop16ServerOn||Valley.Headless)return;
            if(!h.active73||(Flat73(h.pos73)-Coop29Home).sqrMagnitude>600*600){HideAir73();return;}
            h.view73??=new HeliView73(this);
            h.shown73=true;
            h.view73.Show73(h.pos73,h.rot73,h.beam73,Valley.Night>.4f&&!h.broken73&&!h.leaving73&&!h.falling73&&!h.wreck73,h.falling73,h.wreck73,dt);
            Effects73(dt);
        }
        void RetireHeli73(int seat,float dt){
            var h=fleet73[seat];
            h.delay73=0;h.fuel73=Mathf.Max(0,h.fuel73-dt);
            if(!h.active73)return;
            heli73=h;
            if(h.falling73||h.wreck73)Fall73(dt);
            else{Leave73(h);MoveAir73(h,dt);}
            DrawAir73(dt);
            heli73=fleet73[0];
        }
        void TickHeli73(float dt){
            int seat=Coop29Quarry;
            var h=fleet73[seat];
            if(!h.active73&&street13Stars<3&&h.fuel73<=0){h.delay73=0;return;}
            heli73=h;
            h.fuel73=Mathf.Max(0,h.fuel73-dt);
            bool chase=street13Stars>=3&&street13Outcome==0&&(coop29Away||!aboard14);
            if(!chase)h.delay73=0;
            if(!h.active73){
                if(chase&&!Inside73()&&(h.delay73+=dt)>=15&&h.fuel73<=0)Dispatch73(h);
            }
            if(h.active73){
                h.age73+=dt;
                if(h.falling73||h.wreck73){
                    Fall73(dt);
                    if(!h.active73){h.fuel73=Refuel73;h.delay73=0;}
                }else{
                    if(!chase||h.age73>=Patrol73)Leave73(h);
                    if(!h.leaving73)Scan73(h,dt);
                    MoveAir73(h,dt);
                }
                DrawAir73(dt);
            }
            heli73=fleet73[0];
        }
        void Dispatch73(HeliState73 h){
            // A missing suspect gives dispatch only a location.
            var p=street13Searching?street13LastSeen:player;
            var back=coop29Away?Quaternion.Euler(0,(Coop29Guest.pose.menClear>>4)*22.5f,0)*Vector3.back:-Valley.CamForward;
            back.y=0;
            back=back.sqrMagnitude<.01f?Vector3.back:back.normalized;
            var target=data.World(p,1.2f);
            for(int k=0;k<8;k++){
                var offset=Quaternion.Euler(0,45*k,0)*back*(PoliceFoot86?114:78);
                var start=data.World(p+Flat73(offset),56);
                if((coop29Away?Vector3.Dot(back,offset)<0:Valley.Visible(start,8))||!ClearFlight73(start))continue;
                ResetDamage73();
                h.pos73=start;h.rot73=Quaternion.LookRotation(-offset);
                h.velocity73=-offset.normalized*16;
                h.beam73=h.last73=target;
                h.active73=true;h.seeing73=h.leaving73=h.falling73=h.wreck73=h.broken73=false;
                h.age73=h.damage73=h.spin73=h.delay73=h.look73=h.dark73=h.depart73=0;
                h.search73=street13Searching?Search73:0;
                h.nextShot73=5;
                if(!coop29Away)Tell("Dispatch: Air patrol is on scene.");
                return;
            }
            h.delay73=14.5f;
        }
        void Leave73(HeliState73 h){
            if(h.leaving73)return;
            h.seeing73=false;h.leaving73=true;h.fuel73=Refuel73;
            h.exit73=h.pos73-h.last73;h.exit73.y=0;
            h.exit73=h.exit73.sqrMagnitude<1?Vector3.forward:h.exit73.normalized;
            if(!coop29Away&&!coop16ServerOn&&h.age73>=Patrol73)Tell("Air patrol: Returning for fuel.");
        }
        readonly Solid8Shape[] solids73=new Solid8Shape[384];
        bool AirSolid73(Vector2 at,float height){
            if(solid8==null)return false;
            int n=solid8.Query(at,12,solids73,height-5);
            bool blocked=n==solids73.Length;
            for(int i=0;i<n;i++){
                var s=solids73[i];solids73[i]=null;
                float radius=s.source==Solid8Source.Tree?12:7;
                if(!s.dead&&s.y1>=height-5&&s.y0<height+5&&s.Distance(at,out _)<radius)blocked=true;
            }
            return blocked;
        }
        bool ClearFlight73(Vector3 p){
            // The disk and tail fit inside seven meters even at full bank.
            var at=Flat73(p);
            if(p.y<data.Height(at)+43||AirSolid73(at,p.y)||town.CrownContact73(p))return false;
            return !Physics.CheckSphere(p,7,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }
        bool Covered73(Vector3 eye,Vector3 target){
            if(Inside73()||!coop29Away&&BoltwoodBelow||town.InBuilding(player)||Police30Wood(player)||town.CrownContact73(target,4))return true;
            if(target.y<data.Height(player)-.1f)return true;
            if(coop29Away&&(Coop29Guest.pose.carsClear&64)!=0)return true;
            var deck=data.spans.At(player);
            if(deck!=null&&deck.Height(deck.Along(player))>target.y+.25f)return true;
            Vector3 line=eye-target;
            if(Physics.Linecast(eye,target+line.normalized*2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return true;
            float length=line.magnitude;
            for(float d=2;d<length-2;d+=4){
                var v=target+line*(d/length);
                var p=Flat73(v);
                float above=v.y-data.Height(p);
                if(above<0||above<19&&town.InBuilding(p)||above<13&&Police30Wood(p))return true;
            }
            return false;
        }
        void Scan73(HeliState73 h,float dt){
            // Reserve the last orbit for the last known position, even on an open road.
            if(h.search73<=0&&h.age73>=Patrol73-Search73){
                h.search73=Patrol73-h.age73+dt;
                h.seeing73=false;
            }
            bool inside=Inside73();
            Vector3 target=h.last73;
            if(!inside&&h.search73<=0){
                target=data.World(player,1.25f);
                if(coop29Away)target.y=guestY73[Coop29Quarry]+1.1f;
                else if(floor!=null)target.y=floor.Height(floor.Along(player))+1.25f;
            }
            if(h.search73>0){
                h.search73-=dt;
                if(h.search73<=0){Leave73(h);return;}
                target=h.last73+new Vector3(Mathf.Sin(h.age73*1.3f)*14,0,Mathf.Cos(h.age73*.8f)*10);
            }else if((h.look73-=dt)<=0||inside){
                h.look73+=.125f;
                var lamp=h.pos73+h.rot73*new Vector3(0,-.85f,1.65f);
                var delta=target-lamp;
                bool dark=Valley.Night>.4f&&(h.broken73||delta.sqrMagnitude>150*150||
                    Vector3.Angle(delta,h.beam73-lamp)>11);
                h.dark73=dark?h.dark73+.125f:0;
                // Passing under the nose or doubling back can put the suspect behind the crew.
                var forward=h.rot73*Vector3.forward;
                bool behind=delta.x*forward.x+delta.z*forward.z< -10;
                // A fast car is out of the crew's sight sooner than somebody running over a field.
                float sight=PoliceFoot86?Police30.AirRange:Police30.AirCar;
                if(inside||delta.sqrMagnitude>=sight*sight||behind||h.dark73>=4||Covered73(lamp,target)){
                    h.search73=Search73;h.seeing73=false;target=h.last73;
                    if(!coop29Away)Tell("Air patrol: Lost visual. Checking the area.");
                }else{
                    h.seeing73=!dark;
                    if(!dark)h.last73=target;
                    if(!dark&&street13Stars==5&&PoliceFoot86&&(!coop16On||!Coop29Safe(Coop29Quarry))&&Guns27Live&&heat21Give==0&&h.age73>=h.nextShot73&&
                        delta.sqrMagnitude<88*88&&h.spin73<=0){
                        h.nextShot73=h.age73+4.5f;
                        Guns27Fired(h.pos73+h.rot73*new Vector3(1.09f,.04f,.12f),Flat73(h.pos73),.065f,6,1,0);
                    }
                }
            }
            h.beam73=Vector3.MoveTowards(h.beam73,Vector3.Lerp(h.beam73,target,1-Mathf.Exp(-2.8f*dt)),31*dt);
        }
        void MoveAir73(HeliState73 h,float dt){
            Vector3 radial=h.pos73-h.last73;radial.y=0;
            float distance=radial.magnitude;
            radial=distance>.1f?radial/distance:Vector3.right;
            var tangent=Vector3.Cross(Vector3.up,radial);
            var desired=h.leaving73?h.exit73*35:tangent*14-radial*Mathf.Clamp((distance-52)*.72f,-13,35);
            var ahead=Flat73(h.pos73+h.velocity73*2);
            float ground=data.Height(Flat73(h.pos73));
            float altitude=Mathf.Max(ground+Mathf.Lerp(48,55,Mathf.InverseLerp(18,62,distance)),data.Height(ahead)+48);
            desired.y=Mathf.Clamp((altitude-h.pos73.y)*1.3f,-7,10);
            // Start braking a stopping distance before the rotor reaches an obstacle.
            float speed73=h.velocity73.magnitude;
            float lead73=speed73*(speed73/20+dt)+2;
            if(speed73>.1f&&(Physics.SphereCast(h.pos73,7,h.velocity73/speed73,out _,lead73,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                ||!ClearFlight73(h.pos73+h.velocity73*(lead73/speed73))))desired=Vector3.up*8;
            var v=Vector3.MoveTowards(h.velocity73,Vector3.ClampMagnitude(desired,h.leaving73||PoliceFoot86?37.5f:26),10*dt);
            var next=h.pos73+v*dt;
            if(!ClearFlight73(next)||Physics.SphereCast(h.pos73,7,v.normalized,out _,v.magnitude*dt,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                v=Vector3.up*Mathf.Clamp(h.velocity73.y+10*dt,0,8);
                if(Physics.SphereCast(h.pos73,7,Vector3.up,out _,v.y*dt,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))v=Vector3.zero;
                next=h.pos73+v*dt;
            }
            var look=h.leaving73?h.exit73:Vector3.Lerp(-radial,tangent,Mathf.Lerp(.54f,0,Mathf.InverseLerp(58,105,distance)));
            var yaw=Quaternion.LookRotation(look);
            var acceleration=Quaternion.Inverse(yaw)*(v-h.velocity73)/Mathf.Max(.001f,dt);
            var attitude=yaw*Quaternion.Euler(Mathf.Clamp(acceleration.z*1.65f,-17,17),0,Mathf.Clamp(-acceleration.x*2,-23,23));
            if(h.spin73>0){
                h.spin73=Mathf.Max(0,h.spin73-dt);
                h.rot73=Quaternion.AngleAxis(215*dt,Vector3.up)*h.rot73;
            }else h.rot73=Quaternion.RotateTowards(h.rot73,attitude,47*dt);
            h.velocity73=v;h.pos73=next;
            if(h.leaving73&&(h.depart73+=dt)>10)h.active73=false;
        }
    }
}
