using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Guests and staff on the room's spots, with the game's own townspeople (Folk9): at most eight, by the hour, made one a
// frame while the room is put up.
namespace Amherst
{
    // One temporary navigation agent per visit. The street keeps its actor and rig.
    sealed class Rooms19Visit
    {
        internal Rooms19Host.RoomNavigation nav;
        internal NavMeshAgent agent;
        internal float facing,blocked,until,retry,wait=3;
        internal Vector2 at;
        internal bool indoors,leaving,retreat;
    }

    sealed class Rooms19Guest
    {
        public Rooms19Spot spot;
        public object rig;                  // a CastRig, which only Homecoming may see
        public Folk9Library.Set clips;
        public Vector3 floor;
        public Quaternion turn;
        public float clock;
        public GameObject body;
    }

    sealed partial class Rooms19Host
    {
        const int Most=8;
        readonly Dictionary<Rooms19Live,int> planned=new Dictionary<Rooms19Live,int>();
        readonly Dictionary<Rooms19Room,Rooms19Visit> visits=new();

        internal bool HasVisitor(Rooms19Live site) =>
            site!=null&&visits.TryGetValue(site.room,out var v)&&Valley.Time<v.until;

        internal Rooms19Visit BeginVisit(Vector2 frontage,Vector2 from,float height){
            if(failed||!game||book==null||Fading)return null;
            foreach(var nav in navigation.Values){
                var site=nav.site;
                var r=site.room;
                if(!nav.link||!nav.link.isActiveAndEnabled||!nav.link.activated||nav.link.occupied||
                    site.failed||site.seats.Count!=0||!site.leaf.isActiveAndEnabled||site.leaf.Locked||!r.Open(Valley.Hour)||
                    visits.ContainsKey(r)||(frontage-new Vector2(r.x,r.y)).sqrMagnitude>4)continue;
                var p=r.Local(from);
                if(p.y>-.35f||p.y< -4||Mathf.Abs(p.x)>3.5f||!game.Rooms19Clear(from)||
                    Mathf.Abs(height-game.Rooms19Ground(from))>.2f||Rooms19Room.InRing(r.outline,p.x,p.y)||
                    !nav.Sample(new Vector3(from.x,height,-from.y),.04f,out var start))continue;
                var go=new GameObject("Street visitor");
                go.SetActive(false);
                go.transform.SetParent(site.leaf.transform,false);
                go.transform.position=start;
                var agent=go.AddComponent<NavMeshAgent>();
                agent.agentTypeID=nav.filter.agentTypeID;
                agent.areaMask=nav.filter.areaMask;
                agent.radius=BodyRadius;
                agent.stoppingDistance=.08f;
                agent.updatePosition=false;
                agent.autoTraverseOffMeshLink=false;
                go.SetActive(true);
                // Require a complete path through this door before taking over the street actor.
                var path=new NavMeshPath();
                if(agent.isOnNavMesh&&agent.navMeshOwner!=site.root.gameObject){
                    foreach(var (x,y,yaw) in nav.Destinations()){
                        if(!nav.Sample(site.World(x,y),.12f,out var goal))continue;
                        var local=site.root.InverseTransformPoint(goal);
                        if(!r.Walkable(local.x,local.z)||site.guests.Exists(g=>(goal-g.floor).sqrMagnitude<.36f))continue;
                        if(!agent.CalculatePath(goal,path)||path.status!=NavMeshPathStatus.PathComplete||!agent.SetPath(path))continue;
                        var door=agent.nextOffMeshLinkData;
                        if(!door.valid||door.owner!=nav.link)break;
                        if(!playerObstacle){
                            playerObstacle=PersonObstacle(new GameObject("Visitor avoidance"),false);
                            playerObstacle.transform.SetParent(transform,false);
                        }
                        return visits[r]=new Rooms19Visit{nav=nav,agent=agent,at=p,until=Valley.Time+2,
                            facing=(r.heading+180-yaw)*Mathf.Deg2Rad};
                    }
                }
                go.SetActive(false);
                Destroy(go);
            }
            return null;
        }

        internal void EndVisit(Rooms19Visit v){
            if(v.nav==null)return;
            visits.Remove(v.nav.site.room);
            v.nav=null;
            if(v.agent)Destroy(v.agent.gameObject);
            if(visits.Count==0&&playerObstacle){
                Destroy(playerObstacle.gameObject);
                playerObstacle=null;
            }
        }

        internal bool VisitStep(Rooms19Visit v,int index,Vector2 from,float speed,float dt,
                                out Vector2 next,out float y,ref float heading){
            next=from;
            y=game?game.Rooms19Ground(from):0;
            var agent=v.agent;
            if(failed||!game||!agent||!agent.isOnNavMesh)return false;
            var site=v.nav.site;
            var r=site.room;
            if(v.indoors)y=site.floorY;
            v.until=Valley.Time+2;
            agent.speed=speed;
            bool open=r.Open(Valley.Hour);
            var a=r.Local(from);
            var link=agent.currentOffMeshLinkData;
            Vector2 proposed,target=default;
            if(link.valid){
                // Only the moving leaf needs manual traversal. Unity retains
                // ownership of the link until the actor reaches the other end.
                if(link.owner!=v.nav.link||v.indoors&&!v.leaving)return false;
                if(v.blocked>1.5f||!v.indoors&&a.y<0&&!open)v.retreat=true;
                var end=v.retreat?link.startPos:link.endPos;
                target=new Vector2(end.x,-end.z);
                var dir=(target-from).normalized;
                heading=WorldData.Heading(dir);
                y=VisitSurface(site,from,a.y);
                site.leaf.Sense(new Vector3(from.x,y,-from.y),new Vector3(dir.x,0,-dir.y)*speed,BodyRadius);
                proposed=Vector2.MoveTowards(from,target,Mathf.Min(.12f,speed*dt));
            }else{
                if((agent.navMeshOwner==site.root.gameObject)!=v.indoors)return false;
                if(agent.pathPending)return true;
                bool complete=agent.pathStatus==NavMeshPathStatus.PathComplete;
                bool done=!open||v.blocked>1.5f||!complete;
                if(!v.indoors&&done)return false;
                if(v.indoors&&!v.leaving&&!done&&agent.remainingDistance<=agent.stoppingDistance){
                    heading=v.facing;
                    v.wait-=dt;
                    if(v.wait>0)return true;
                    done=true;
                }
                // Unity repaths around a moving cart. Renew the exit request only
                // if the public tile or door link was lost during the visit.
                bool needsExit=v.leaving ? !agent.hasPath||!complete : done;
                if(v.indoors&&needsExit&&Valley.Time>=v.retry){
                    v.retry=Valley.Time+.5f;
                    if(agent.SetDestination(v.nav.pavement))v.leaving=true;
                }
                var pos=agent.nextPosition;
                proposed=new Vector2(pos.x,-pos.z);
            }
            var b=r.Local(proposed);
            bool street=link.valid?b.y<0:!v.indoors;
            if((proposed-from).sqrMagnitude>.18f*.18f||(!link.valid&&Mathf.Abs(agent.nextPosition.y-y)>.3f)||
                (link.valid&&!VisitorPassage(site,a,b))||(street&&!game.Rooms19Clear(proposed))||
                (!link.valid&&v.indoors&&!r.Walkable(b.x,b.y))||
                !game.Rooms19VisitorClear(index,from,proposed,street)){
                if(!link.valid)agent.nextPosition=new Vector3(from.x,y,-from.y);
                v.blocked+=dt;
                return true;
            }
            v.blocked=(proposed-from).sqrMagnitude<1e-8f?v.blocked+dt:0;
            next=proposed;
            v.at=b;
            y=link.valid?VisitSurface(site,next,b.y):street?game.Rooms19Ground(next):site.floorY;
            if(!link.valid||next!=target)return true;
            v.blocked=0;
            if(v.retreat)v.retreat=false;
            else{
                agent.CompleteOffMeshLink();
                v.indoors=!v.indoors;
            }
            return v.indoors;
        }

        float VisitSurface(Rooms19Live site,Vector2 map,float depth){
            if(site.room.name!="townhall"||depth>=-2.2f)return Surface(site,map,depth);
            return Mathf.Lerp(Surface(site,map,-2.2f),game.Rooms19Ground(map),Mathf.InverseLerp(-2.2f,-2.5f,depth));
        }

        static bool VisitorPassage(Rooms19Live site,Vector2 a,Vector2 b){
            var room=site.room;
            if(!site.aperture.Ready||site.leaf.Locked||Mathf.Abs(b.x)+BodyRadius>room.doorWidth*.5f||
                (room.name=="townhall"&&b.y<-.87f&&Mathf.Abs(b.x)<.31f))return false;
            if(b.y>0)foreach(var box in room.boxes)
                if(box.z0<1.5f&&box.z1>.25f&&Rooms19Room.InBox(box,b.x,b.y,BodyRadius))return false;
            return Mathf.Min(a.y,b.y)>=BodyRadius||Mathf.Max(a.y,b.y)<=-BodyRadius||
                site.leaf.CanPass(site.World(b.x,b.y),BodyRadius);
        }

        NavMeshObstacle playerObstacle;
        static NavMeshObstacle PersonObstacle(GameObject body,bool stationary){
            var obstacle=body.AddComponent<NavMeshObstacle>();
            obstacle.shape=NavMeshObstacleShape.Capsule;
            obstacle.center=Vector3.up*.85f;
            obstacle.height=1.7f;
            obstacle.radius=BodyRadius;
            obstacle.carving=stationary;
            return obstacle;
        }

        static int Stamp(Rooms19Room r)=>r.Open(Valley.Hour)?1+(int)(Valley.Hour/3):0;

        // Which spots are taken at this hour.
        public void Plan(Rooms19Live live){
            var r=live.room;
            if(!planned.ContainsKey(live)&&Continuous(r))navigation.Add(live,new RoomNavigation(live));
            ReleaseGuests(live);
            planned[live]=Stamp(r);
            if(!r.Open(Valley.Hour))return;
            float h=Valley.Hour;
            float busy=h<6?.15f:h<10?.55f:h<11?.4f:h<14?.9f:h<17?.5f:h<21?.85f:.35f;
            int seed=r.name.Length*131+(int)(h/3);
            var staff=new List<int>();var others=new List<int>();
            for(int i=0;i<r.spots.Length;i++){
                var s=r.spots[i];
                // Not where the player is to stand: at the spawn point or at something to do.
                if((new Vector2(s.x,s.y)-new Vector2(r.spawnX,r.spawnY)).sqrMagnitude<1)continue;
                bool taken=false;
                // A seat beside somebody one talks to stays: it is for them.
                foreach(var a in r.actions)if((a.verb!="talk"||!s.sit)&&(new Vector2(s.x,s.y)-new Vector2(a.x,a.y)).sqrMagnitude<.55f*.55f)taken=true;
                if(taken)continue;
                (s.staff?staff:others).Add(i);
            }
            others.Sort((a,b)=>Valley.Hash01(a,seed).CompareTo(Valley.Hash01(b,seed)));
            int count=Mathf.Min(staff.Count,3);
            for(int i=0;i<count;i++)live.seats.Add(staff[i]);
            int guests=Mathf.Clamp(Mathf.RoundToInt((Most-count)*busy),1,Most-count);
            foreach(int i in others){
                if(guests<=0)break;
                var s=r.spots[i];
                bool crowded=false;
                foreach(int j in live.seats)if((new Vector2(r.spots[j].x,r.spots[j].y)-new Vector2(s.x,s.y)).sqrMagnitude<.62f*.62f)crowded=true;
                if(crowded)continue;
                live.seats.Add(i);guests--;
            }
        }
        // One person.
        void Seat(Rooms19Live live){
            if(live.seats.Count==0)return;
            int at=live.seats[live.seats.Count-1];
            live.seats.RemoveAt(live.seats.Count-1);
#if AMHERST_TESTS
            long clock=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            var guest=game.Rooms19MakeGuest(live,live.room.spots[at],at*7+live.room.name.Length*3+live.guests.Count*5);
#if AMHERST_TESTS
            guestWorst=System.Math.Max(guestWorst,(System.Diagnostics.Stopwatch.GetTimestamp()-clock)*1000.0/System.Diagnostics.Stopwatch.Frequency);
#endif
            if(guest==null)return;
            live.guests.Add(guest);
            if(Continuous(live.room))PersonObstacle(guest.body,true);
        }
        void Release(Rooms19Live live){
            navigation.Remove(live);
            ReleaseGuests(live);
        }
        void ReleaseGuests(Rooms19Live live){
            foreach(var g in live.guests){
                if(g.body)Destroy(g.body);
            }
            live.guests.Clear();live.seats.Clear();
        }
        void Pose(Rooms19Live live,float dt){
            foreach(var g in live.guests)game.Rooms19PoseGuest(g,dt);
        }
        // Somebody standing there. A step away from them is always allowed.
        public bool Stands(Rooms19Room r,float px,float py,Vector2 from){
            if(visits.TryGetValue(r,out var v)&&Valley.Time<v.until){
                float d=(v.at-new Vector2(px,py)).sqrMagnitude;
                if(d<.25f&&d<(v.at-from).sqrMagnitude)return true;
            }
            if(inside==null)return false;
            foreach(var g in inside.guests){
                if(g.spot.sit)continue;
                var at=new Vector2(g.spot.x,g.spot.y);
                float next=(at-new Vector2(px,py)).sqrMagnitude;
                if(next<.3f*.3f&&next<(at-from).sqrMagnitude)return true;
            }
            return false;
        }
    }

    public sealed partial class Homecoming
    {
        internal bool Rooms19VisitorClear(int index,Vector2 from,Vector2 to,bool outdoors){
            bool Closer(Vector2 p)=>(p-to).sqrMagnitude<.25f&&(p-to).sqrMagnitude<(p-from).sqrMagnitude;
            if(walking&&Closer(player)||outdoors&&(FolkCarStep(from,to)||FolkBumps(from,to)))return false;
            foreach(int j in NearPeople22(from,2))
                if(index!=j&&folks[j].alive&&Closer(folks[j].map))return false;
            return true;
        }

        internal Rooms19Guest Rooms19MakeGuest(Rooms19Live live,Rooms19Spot spot,int seed){
            if(!folk9On||folk9Library==null||walker==null)return null;
            int who=Valley.HashInt(seed,folk9Bodies);
            // Another body than those already in the room, as far as there are others.
            for(int k=0;k<folk9Bodies;k++){
                bool used=false;
                foreach(var g in live.guests)if(g.body&&g.body.name.StartsWith(folk9Prefabs[who].name))used=true;
                if(!used)break;
                who=(who+1)%folk9Bodies;
            }
#if AMHERST_TESTS
            Hitch36.Current?.Guest(who);
#endif
            var rig=new CastRig(folk9Prefabs[who],live.people,1900+live.guests.Count);
            var guest=new Rooms19Guest{spot=spot,rig=rig,body=rig.body.gameObject,clock=seed*.73f,
                clips=folk9Library.sets[folk9Female[who]],
                floor=live.World(spot.x,spot.y)+Vector3.up*.006f,
                turn=Quaternion.Euler(0,live.room.heading+180-spot.yaw,0)};
            rig.person.Wear(Valley.HashInt(seed+11,People20Rig.Outfits));
            rig.body.gameObject.SetActive(true);
            Rooms19PoseGuest(guest,0);
            return guest;
        }

        internal void Rooms19PoseGuest(Rooms19Guest guest,float dt){
            var rig=(CastRig)guest.rig;
            if(!rig.body)return;
            guest.clock+=dt;
            rig.body.SetPositionAndRotation(guest.floor,guest.turn);
            bool sit=guest.spot.sit;
            var idle=guest.clips[sit?"sit_chair_idle_neutral_01":guest.spot.staff?"idle_neutral_02":"idle_neutral_01"];
            float clock=sit?(.2f+.012f*Mathf.Sin(guest.clock*.45f))*idle.length:guest.clock;
            var state=rig.steps48;
            FolkSteps48(rig,clock,dt,0,idle,grounded:state.seat48<=0,cadence59:1,chair59:sit);
            state.seat48=Mathf.MoveTowards(state.seat48,sit?1:0,dt*4);
            float weight=Mathf.SmoothStep(0,1,state.seat48);
            if(weight<=0)return;
            // On this seat: the hips a hand above it, the feet on the floor before it, or on the stool's ring.
            Vector3 f=guest.turn*Vector3.forward,right=guest.turn*Vector3.right,up=Vector3.up;
            float z=guest.spot.z;
            rig.body.position+=(guest.floor+up*(z+.1f)-rig.pelvis.position)*weight;
            for(int i=0;i<2;i++){
                var side=i==0?rig.left:rig.right;
                var foot=guest.floor+f*.38f+right*(side.sign*.12f)+up*(side.heelHeight+Mathf.Max(0,z-.5f));
                var flat=Quaternion.Slerp(side.ankle.rotation,guest.turn*side.restFoot,weight);
                var bend=Vector3.Slerp(side.knee.position-side.thigh.position,f+up,weight);
                Reach(side.thigh,side.knee,side.ankle,Vector3.Lerp(side.ankle.position,foot,weight),bend);
                side.ankle.rotation=flat;
            }
        }
    }
}
