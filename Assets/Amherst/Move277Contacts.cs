using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        float move277Recoil,Move277LastDoor;
        int Move277Catches;
        Transform Move277Panel;
        bool Move277Person;
        void Move277Impact(Vector2 impulse,float height,float trip=0,float landing=0,bool wound=false){
            if(!Move10Active||Move10Limp||m10State!=M10.Ground||Board18Busy||street13Outcome!=0)return;
            if(!wound&&move277Recoil>0)return;
            var hit=Hit132Begin(null,null,Hit132World(impulse),impulse.magnitude/76,height);
            if(hit!=null)hit.Move277Wound=wound;
            move277Recoil=.32f;
            Move277Catches++;
            m10Vel+=Vector2.ClampMagnitude(impulse/76,3);
            move277Curve=default;
        }
        bool Move277Near(Folk f){
            if(f.pinned||f.life21!=0||f.park100!=null||f.faction28!=0||f.act==Doing.Bus||
                (f.wear&Child22)!=0||f.state==FolkState.Sitting||f.coop29Down>0||f.rag!=null)return false;
            float d=coop16On?Coop16Nearest2(f.map):(f.map-player).sqrMagnitude;
            return d<100;
        }

        float Move277NextPass;

        // A person can walk into us while both of our feet are still. Check the shared bins at 30 Hz.
        bool Move277Bodies(float dt){
            Move277NextPass-=dt;
            if(Move277NextPass>0||BoltwoodBelow||rooms19Room!=null||floor!=null)return false;
            Move277NextPass=1f/30-.0001f;
            if(coop16On){
                for(int i=0;i<coop16Guests.Length;i++){
                    var g=coop16Guests[i];
                    if(g==null||!g.here||!g.heard||i==Coop16Me||Mathf.Abs(g.at.y-m10Y)>.72f||
                        (g.flags&(F16Down|F16Riding|F16Indoors))!=0)continue;
                    bool cycle=Bike29Peer(g);
                    if(!cycle&&(g.flags&F16Walking)==0)continue;
                    var sep=player-Move10Map(g.at);
                    if(sep.sqrMagnitude>(cycle?.65f*.65f:.45f*.45f)||sep.sqrMagnitude<.0001f)continue;
                    var normal=sep.normalized;
                    float closing=Vector2.Dot(Direction(g.yaw)*g.speed-m10Vel,normal);
                    if(closing<.95f)continue;
                    Move277Impact(normal*Mathf.Clamp(closing*(cycle?46:32),56,cycle?387:163),cycle?.92f:1.28f);
                    return true;
                }
            }
            return Move277Meet(m10Vel,false);
        }

        bool Move277Meet(Vector2 velocity,bool blocked){
            foreach(int index in NearPeople22(player,blocked?.68f:1.27f)){
                var f=folks[index];
                if(!f.alive||f.rag!=null||f.coop29Down>0||f.state==FolkState.Sitting||
                    (f.wear&Child22)!=0||Guns27Dead(f))continue;
                var offset=f.map-player;
                if(offset.sqrMagnitude>(blocked?.55f*.55f:.45f*.45f)||offset.sqrMagnitude<.0001f)continue;
                var dir=offset.normalized;
                float closing=Vector2.Dot(velocity-f.vel,dir);
                if(closing<(blocked?.24f:1.1f)||Mathf.Abs(data.World(f.map,f.lift).y-m10Y)>.65f)continue;
                float kick=Mathf.Clamp(closing*34,blocked?52:62,183);
                if(Coop29OwnCrowd&&Move277Near(f)&&f.act==Doing.None&&f.hit132==null)
                    Hit132Begin(f,null,Hit132World(dir),kick/76,1.23f);
                Move277Impact(-dir*kick,1.24f);
                return true;
            }
            return false;
        }

        bool Move277Door(Neighborhood.Open18 open){
            if(open==null||!open.on||open.shown52==null||open.panels52==null||
                (Move10Map(open.at)-player).sqrMagnitude>16)return false;
            var at=new Vector3(player.x,m10Y+.98f,-player.y);
            int count=Mathf.Min(open.door.Length,Mathf.Min(open.shown52.Length,open.panels52.Length));
            for(int i=0;i<count;i++){
                if(open.door[i]<.08f||!open.shown52[i])continue;
                var panel=open.shown52[i];
                var box=open.panels52[i].box;
                if(box.size.z<.38f||box.size.y<.30f)continue;
                var edge=panel.TransformPoint(box.ClosestPoint(panel.InverseTransformPoint(at)));
                if(Mathf.Abs(edge.y-at.y)>.24f)continue;
                var away=player-Move10Map(edge);
                if(away.sqrMagnitude>.23f*.23f){
                    if(panel==Move277Panel&&away.sqrMagnitude>.38f*.38f)Move277Panel=null;
                    continue;
                }
                if(away.sqrMagnitude<.001f)away=player-Move10Map(open.at);
                away.Normalize();
                float into=-Vector2.Dot(away,m10Vel);
                if(into<-.1f||panel==Move277Panel&&Mathf.Abs(open.door[i]-Move277LastDoor)<.15f&&into<.7f)continue;
                Move277Panel=panel;
                Move277LastDoor=open.door[i];
                Move277Impact(away*(74+Mathf.Clamp(into,0,3)*39),1.04f);
                return true;
            }
            return false;
        }

    }
}
