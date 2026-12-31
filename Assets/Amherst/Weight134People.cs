using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed partial class Folk {
            internal Weight134Pedestrian Weight134Walk;
            internal float Weight134Wait;
        }

        struct Weight134Pedestrian {
            internal Weight134Body body;
            internal Weight134Ground ground;
            internal int id,frame,contact,lastPose;
            internal Vector2 from,at;
            internal float elapsed,offered,pace,blend;
            internal bool free;

            internal bool Live(Folk f)=>id==f.id&&body.Mass>0&&Time.frameCount-frame<=1&&f.rag==null;
        }

        bool Weight134Near(Folk f){
            if(f.pinned||f.life21!=0||f.park100!=null||f.faction28!=0||f.act==Doing.Bus||
                (f.wear&Child22)!=0||f.state==FolkState.Sitting||f.coop29Down>0||f.rag!=null)return false;
            float d=coop16On?Coop16Nearest2(f.map):(f.map-player).sqrMagnitude;
            return d<(f.Weight134Walk.Live(f)?144:100);
        }

        void Weight134PersonStart(Folk f,ref Weight134Pedestrian p){
            if(p.Live(f)&&(f.map-p.at).sqrMagnitude<.04f&&!p.body.Falling)return;
            p=default;
            p.id=f.id;
            p.at=f.map;
            p.contact=-1;
            p.pace=f.pace;
            float height=Mathf.Clamp(f.scale*1.75f,1.55f,2.02f);
            p.body.Reset(f.heading,Weight134Map(Vector2.ClampMagnitude(f.vel,4.4f)),
                height*height*23.4f,height,f.phase<.5f?-1:1);
        }

        void Weight134PeopleGround(ref Weight134Pedestrian p){
            if(p.contact==p.body.Steps)return;
            // Do not scan the player's nearby solids for a pedestrian on a different sidewalk.
            p.ground=new Weight134Ground(Weight134Material(GroundKind(p.at,false)));
            p.contact=p.body.Steps;
        }

        int Weight134ThinkFrame=-1,Weight134Turns;

        // A group can reach a junction together. Spread heading searches, never local avoidance or footing.
        void Weight134Schedule(Folk f,float dt){
            if(f.think>0||f.state!=FolkState.Walking||f.act!=Doing.None||f.pinned||f.life21!=0||f.flee>0||
                f.visit71!=0||f.faction28!=0||f.park100!=null||f.rag!=null||f.hurt){
                f.Weight134Wait=0;
                return;
            }
            if(Weight134ThinkFrame!=Time.frameCount){
                Weight134ThinkFrame=Time.frameCount;
                Weight134Turns=0;
            }
            // Match the .16 s navigation interval. A delayed turn cannot wait more than half an interval.
            int budget=Mathf.Max(3,Mathf.CeilToInt(folkAlive*dt/.16f));
            if(Weight134Turns>=budget&&f.Weight134Wait+dt<=.081f){
                f.think=dt*.5f;
                f.Weight134Wait+=dt;
                return;
            }
            f.Weight134Wait=0;
            Weight134Turns++;
        }

        // Reserve only ordinary navigation. Scripted arrivals and passenger marks keep their exact placement.
        void Weight134PeopleStart(Folk f,float dt,bool free=false){
            ref var p=ref f.Weight134Walk;
            p.elapsed=0;
            if(dt<=0)return;
            float elapsed=Mathf.Min(dt,.1f);
#if AMHERST_TESTS
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            if(!free)Weight134Schedule(f,elapsed);
            if(!Weight134Near(f)){
#if AMHERST_TESTS
                Weight134PeopleCost+=System.Diagnostics.Stopwatch.GetTimestamp()-began;
#endif
                return;
            }
            Weight134PersonStart(f,ref p);
            p.from=f.map;
            p.offered=dt;
            p.elapsed=elapsed;
            p.free=free;
#if AMHERST_TESTS
            Weight134PeopleCost+=System.Diagnostics.Stopwatch.GetTimestamp()-began;
#endif
        }

        // Local avoidance offers a clear step. Spend only the travel that the supporting leg can produce.
        void Weight134WalkStep(Folk f){
            ref var p=ref f.Weight134Walk;
            float dt=p.elapsed;
            if(dt<=0)return;
            p.elapsed=0;
            if(p.id!=f.id||f.rag!=null||f.hit132!=null&&f.hit132.Balancing)return;
#if AMHERST_TESTS
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            Vector2 proposal=f.map-p.from;
            float travel=proposal.magnitude;
            // A stalled frame can offer a longer navigation step than the body can take.
            if(travel>5.2f*p.offered||!p.free&&f.pinned)return;
            if(dt<p.offered){
                proposal*=dt/p.offered;
                travel*=dt/p.offered;
            }
            Weight134PeopleGround(ref p);
            ref var b=ref p.body;
            bool stopped=!p.free&&(f.state==FolkState.Standing||f.state==FolkState.Waiting||f.cine132Wait||f.pace<p.pace-.005f);
            bool clear=travel>.0001f;
            float demand=clear&&!stopped?Mathf.Min(4.4f,travel/dt):0;
            float goal=demand>0?Heading(proposal):f.heading;
            // A nearby turn starts in the shoulders even when the route is waiting.
            bool turn=demand<=0&&b.Speed<.18f&&Mathf.Abs(Angle(b.Yaw,goal))>.01f;
            var order=new Weight134Request(goal,demand,false,turn);
            var move=Weight134World(b.Advance(dt,order,p.ground,true));
            Vector2 next=p.from+move;
            bool locked=!clear&&!stopped||Vector2.Dot(move,f.guard100)<-.00001f||
                Vector2.Dot(move,f.otherGuard100)<-.00001f;
            if(!locked&&(move-proposal).sqrMagnitude>.000025f){
                if(p.free)locked=town.InBuilding(next);
                else if(f.state==FolkState.Crossing)locked=FolkCarStep(p.from,next);
                else if(folkWalks.Kind(next)==FolkWalks.None)locked=!clear||folkWalks.Kind(p.from)!=FolkWalks.None;
                else locked=FolkBumps(p.from,next);
            }
            if(locked){
                move=default;
                b.React(Weight134Map(next-p.from),default,dt);
            }
            f.map=p.at=p.from+move;
            f.vel=move/dt;
            p.pace=f.pace;
            f.heading=b.Yaw;
            p.frame=Time.frameCount;
#if AMHERST_TESTS
            Weight134PeopleCost+=System.Diagnostics.Stopwatch.GetTimestamp()-began;
            Weight134PeopleSteps++;
#endif
        }

        // Near impacts share the impulse and support test. Only the authority changes map coordinates.
        bool Weight134Bump(Folk f,Hit132Motion h){
            if(!Weight134Near(f))return false;
            ref var p=ref f.Weight134Walk;
            Weight134PersonStart(f,ref p);
            p.elapsed=0;
            p.frame=Time.frameCount;
            var force=Move10Map(h.way)*(h.force*76);
            p.body.Impulse(Weight134Map(force));
            return true;
        }

        void Weight134CatchPerson(Folk f,Hit132Motion h,float dt){
            if(dt<=0)return;
            dt=Mathf.Min(dt,.1f);
            ref var p=ref f.Weight134Walk;
            ref var b=ref p.body;
            p.frame=Time.frameCount;
            p.at=f.map;
            Weight134PeopleGround(ref p);
            if(h.blocked)b.Brace(Weight134Map(Move10Map(h.normal)),.7f);
            var move=Weight134World(b.Advance(dt,new Weight134Request(f.heading,0),p.ground,true));
            var next=f.map+move;
            if(h.blocked||town.InBuilding(next)||FolkBumps(f.map,next,true)){
                b.React(Weight134Map(move),default,dt);
                h.blocked=true;
                move=default;
            }
            f.map=p.at=f.map+move;
            f.vel=move/dt;
            f.pace=p.pace=0;
            f.bump=Mathf.Max(0,Hit132Catch-h.age);
            f.phase=Mathf.Repeat(b.Cycle,1);
            float lift=folkWalks.Kind(f.map)==FolkWalks.None?0:folkWalks.Lift(f.map);
            f.lift=Mathf.MoveTowards(f.lift,lift,dt*1.4f);
            if(!b.FallReady)return;
            int index=System.Array.IndexOf(folks,f);
            if(index>=0&&Rag10Hit(index,Vector3.down*.55f,h.force))return;
            h.Weight134Feet=false;
            p=default;
            f.vel=default;
        }

        static void Weight134PersonPose(Folk f,CastRig rig,float dt){
            ref var p=ref f.Weight134Walk;
            ref var b=ref p.body;
            if(Time.frameCount-p.lastPose>1)p.blend=0;
            p.lastPose=Time.frameCount;
            float w=p.blend=Mathf.MoveTowards(p.blend,1,dt*6);
            var root=rig.body;
            var lean=Quaternion.AngleAxis(w*b.Lean*.72f,root.right)*Quaternion.AngleAxis(-w*b.Bank*.73f,root.forward);
            rig.pelvis.position+=w*(root.right*b.Shift-Vector3.up*b.Drop*.68f);
            rig.spine.rotation=lean*rig.spine.rotation;
            rig.head.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.Inverse(lean),.66f)*rig.head.rotation;
        }

#if AMHERST_TESTS
        long Weight134PeopleCost;
        int Weight134PeopleSteps;
#endif
    }
}
