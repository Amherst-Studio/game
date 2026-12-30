#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// -coop16Probe -coop16Only action30: the guest stomps somebody to death, beats an officer to death and drives
// away from the police. The host, who counts the blows and keeps the guest's stars, checks what arrives.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Action30Start=19,Action30Stomped=20,Action30Officer=21,Action30InCar=22,Action30Gone=23;
        static readonly Vector2 action30Road=new Vector2(-2114,358);       // a country start of Police30Probe
        bool action30Watching33;
        int action30Kicks33;
        Folk action30Hit33;

        void Action30Blow33(in Coop29Blow blow,int slot,float before,double next){
            var g=coop16Guests[blow.seat];
            var f=slot<0?null:folks[slot];
            bool found=Coop29Where(1,blow.index,blow.seen,out var at,out _);
            var rel=found?Move10Map(at)-g.map:default;
            float delta=f==null?0:f.guns27Hurt-before;
            if(delta>0&&action30Hit33==null)action30Hit33=f;
            if(f==action30Hit33&&blow.how==Fight30Kick&&delta==Fight30StompHarm)action30Kicks33++;
            bool clear=found&&Guns27Sight(Guns27Chest(g.map,1),at+Vector3.up*1.25f);
            Debug.Log($"PROBE NOTE coop16 action30 host id={blow.index} how={blow.how} seen={blow.seen} ageMs={Coop16Stamp-blow.seen} "+
                $"guest={g.map} poseAgeMs={(Coop16Now-g.last)*1000:F0} flags={g.flags} held={g.pose.held} rateMs={System.Math.Max(0,next-Coop16Now)*1000:F0} "+
                $"rewind={found} distance={rel.magnitude:F2} dot={Vector2.Dot(rel,Direction(blow.yaw)):F2} clear={clear} "+
                $"down={f?.rag!=null||f?.coop29Down>0} rising={f?.rag?.rising} hurt={before}+{delta}");
        }

        IEnumerator Action30Shot(string name){
            yield return new WaitForEndOfFrame();
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(folder!=null)ScreenCapture.CaptureScreenshot(Path.Combine(folder,"action30-"+name+".png"));
            yield return null;
        }
        IEnumerator Action30Guest(){
            Coop16OnRoad(coop16Town,9);
            yield return Coop16Stage(Action30Start,90);
            Missions13StepOut();
            yield return Coop16Wait(3);
            Folk victim=null;
            for(int attempt=0;attempt<30&&victim==null;attempt++){
                float best=80*80;
                foreach(var f in folks){
                    if(!f.alive||f.rag!=null||f.state==FolkState.Sitting||(f.wear&Child22)!=0||Guns27Dead(f)||Factions28Member(f))continue;
                    float d=(f.map-player).sqrMagnitude;
                    if(d<best){best=d;victim=f;}
                }
                if(victim==null)yield return Coop16Wait(1);
            }
            Coop16Check(victim!=null,"action30 somebody to hit");
            if(victim!=null){
                int id=victim.id;
                var track=coop16FolkTracks[System.Array.IndexOf(folks,victim)];
                for(int swing=0;swing<6&&victim.alive&&victim.id==id&&victim.rag==null;swing++){
                    // Approach from the side so a jogger stays in reach through the windup.
                    Fight30Face(victim.map+Direction(victim.heading+Mathf.PI*.5f)*.8f,victim.map);
                    yield return Coop16Wait(.1f);
                    yield return Missions13Press(Key.Z);
                    while(street13Swing>=0&&!street13Landed)yield return null;
                    Debug.Log($"PROBE NOTE coop16 action30 swing {swing} id={victim.id&65535} seen={Coop29Shown(track)} guest={player} target={victim.map} "+
                        $"distance={(victim.map-player).magnitude:F2} reach={Arms29Reach:F2} combo={street13Combo} landed={street13Landed} officer={street13Officers[0].on}");
                    yield return Coop16Wait(.6f);
                    if(swing==0)Coop16Check(victim.rag==null&&victim.hit132!=null,"action30 the first punch staggers the target");
                }
                Coop16Check(victim.rag!=null,"action30 the guest's punch floors them here",
                    $"walking {walking} limp {Move10Limp} busy {Move10Busy} metres {(victim.map-player).magnitude:F1} alive {victim.alive} own crowd {Coop29OwnCrowd}");
                int stomps=0;
                for(int k=0;k<5&&victim.alive&&victim.id==id&&!Guns27Dead(victim);k++){
                    // A kick wakes the body. Follow up while it lies within reach.
                    yield return Coop16Until(()=>victim.rag==null||victim.rag.rising||(stomps>0||victim.rag.frozen)&&Fight30Lies(victim.rag),8);
                    if(!coop16Waited||!Fight30Lies(victim.rag)||Guns27Dead(victim))break;
                    Fight30Beside(victim.rag,.8f);
                    yield return null;
                    int before=fight30Stomps;
                    yield return Missions13Press(Key.Semicolon);
                    while(fight30Stomp>=0&&!fight30Landed)yield return null;
                    bool started=fight30Stomps>before;
                    if(started&&fight30Landed&&fight30Id==victim.id&&fight30Gap>=0&&fight30Gap<=.15f)stomps++;
                    Debug.Log($"PROBE NOTE coop16 action30 stomp {k} id={victim.id&65535} seen={Coop29Shown(track)} guest={player} target={victim.map} "+
                        $"began={started} landed={started&&fight30Landed} gap={fight30Gap:F3} rising={victim.rag?.rising}");
                    while(fight30Stomp>=0)yield return null;
                }
                yield return Coop16Until(()=>Guns27Dead(victim),5);
                Coop16Check(stomps>=2&&victim.id==id&&Guns27Dead(victim),"action30 the guest stomps them dead",$"stomps {stomps} dead {Guns27Dead(victim)}");
                yield return Action30Shot("guest-after");
            }
            yield return Coop16Stage(Action30Stomped,90);

            var o=street13Officers[0];
            yield return Coop16Until(()=>o.on&&!o.guns27Dead&&(o.map-player).sqrMagnitude<20*20,30);
            Coop16Check(coop16Waited,"action30 an officer stands at the guest");
            for(int swing=0;swing<30&&o.on&&!o.guns27Dead;swing++){
                var way=(o.map-player).sqrMagnitude>.01f?(o.map-player).normalized:Direction(bodyAngle);
                player=lastPose=o.map-way*1.1f;
                heading=bodyAngle=yaw=Heading(way);
                street13Health=Street13MaxHealth;
                yield return Coop16Wait(.2f);
                yield return Missions13Press(Key.Z);
                yield return Coop16Wait(.6f);
            }
            yield return Coop16Until(()=>o.guns27Dead,5);
            Coop16Check(o.guns27Dead,"action30 the officer the guest beats is dead for the guest",$"hurt {o.guns27Hurt:F0}");
            yield return Action30Shot("guest-officer");
            yield return Coop16Stage(Action30Officer,120);

            walking=false;
            Coop16OnRoad(action30Road,0);
            yield return Coop16Stage(Action30InCar,60);
            yield return Coop16Until(()=>street13Stars>0,20);
            Coop16Check(coop16Waited,"action30 the guest is wanted","stars "+street13Stars);
            int had=street13Stars;float began=police30Clock;
            yield return Police30Drive(had,1,1);
            Coop16Check(street13Stars==0,"action30 the guest drives away from all stars",$"had {had} left {street13Stars} after {police30Clock-began:F0} s");
            yield return Coop16Stage(Action30Gone,60);
        }
        IEnumerator Action30Host(){
            Coop16OnRoad(coop16Town,0);
            yield return Coop16Stage(Action30Start,90);
            Missions13StepOut();
            var g=coop16Guests[1];
            action30Hit33=null;action30Kicks33=0;action30Watching33=true;
            bool posed=false,shot=false;float began=Time.realtimeSinceStartup;
            while(coop16PeerStage<Action30Stomped&&Time.realtimeSinceStartup-began<150){
                bool stomping=g.pose.pose==Fight30StompPose;
                posed|=stomping;
                // Stand by so that the figure and the body are in this game too.
                if((player-g.map).sqrMagnitude>12*12){player=lastPose=g.map+new Vector2(3.5f,0);heading=bodyAngle=yaw=Heading(g.map-player);}
                if(stomping&&!shot){
                    shot=true;
                    yield return Coop16Wait(.3f);
                    var side=Direction(g.heading+Mathf.PI*.5f);
                    HoldCamera(data.World(g.map+side*2.6f,1),data.World(g.map,.6f),40);
                    yield return Action30Shot("host-sees-stomp");
                    ReleaseCamera();
                }
                yield return null;
            }
            action30Watching33=false;
            Coop16Check(posed,"action30 the host sees the guest stomp");
            Coop16Check(action30Kicks33>=2&&action30Hit33!=null&&Guns27Dead(action30Hit33),"action30 the host counts the guest's blows to death",
                $"hurt {action30Hit33?.guns27Hurt:F0} stomps at 34 each {action30Kicks33}");
            yield return Coop16Stage(Action30Stomped,30);

            // An officer of the guest's own car, put beside him.
            StreetSetStars(0);
            Coop16Raise(1,1,1);
            var c=street13Cops[0];
            c.who=1;c.on=c.sent=true;c.route=null;c.speed=0;c.map=c.goal=g.map+new Vector2(6,0);c.forward=Vector2.up;c.repath=1e9f;
            var o=Guns27Cop(0,g.map+new Vector2(1.2f,0));
            began=Time.realtimeSinceStartup;
            while(coop16PeerStage<Action30Officer&&Time.realtimeSinceStartup-began<100){
                o.arrest=0;o.cool=99;c.who=1;
                yield return null;
            }
            Coop16Check(o.guns27Dead,"action30 the officer the guest beats is dead at the host",$"hurt {o.guns27Hurt:F0} on {o.on}");
            yield return Coop16Stage(Action30Officer,30);

            StreetSetStars(0);Coop29ClearGuest(1);      // the host stood by and may share the guest's crimes
            Coop16OnRoad(g.map+new Vector2(400,0),0);
            yield return Coop16Stage(Action30InCar,60);
            yield return Coop16Wait(2);
            Coop16Raise(1,2,2);
            began=Time.realtimeSinceStartup;float log=0;bool seen=false,searched=false;int wanted=0;
            while(coop16PeerStage<Action30Gone&&Time.realtimeSinceStartup-began<200){
                var r=coop29Records[1];
                wanted=Mathf.Max(wanted,g.stars);seen|=r.street13Seen;searched|=r.street13Searching;
                if(Time.realtimeSinceStartup>=log){
                    log=Time.realtimeSinceStartup+1;
                    float car=1e9f;
                    foreach(var cop in street13Cops)if(cop.on&&cop.who==1)car=Mathf.Min(car,Vector2.Distance(cop.map,g.map));
                    Debug.Log($"PROBE NOTE coop16 action30 guest at ({g.map.x:F0},{g.map.y:F0}) {g.speed:F0} m/s, nearest police car {car:F0} m");
                    Debug.Log($"PROBE NOTE coop16 action30 guest stars={g.stars} seen={r.street13Seen} searching={r.street13Searching} earned={r.police30Earned:F1} wait={r.street13Alert:F1} from the place last seen={Vector2.Distance(g.map,r.street13LastSeen):F0} m");
                }
                yield return null;
            }
            Coop16Check(wanted>0&&searched,"action30 the host searches for the guest",$"stars {wanted} seen {seen} searching {searched}");
            Coop16Check(g.stars==0,"action30 the host drops the guest's stars","stars "+g.stars);
            yield return Coop16Stage(Action30Gone,120);
        }
    }
}
#endif
