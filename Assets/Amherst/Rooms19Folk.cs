using System.Collections.Generic;
using UnityEngine;

// Guests and staff on the room's spots, with the game's own townspeople (Folk9): at most eight, by the hour, made one a
// frame while the room is put up.
namespace Amherst
{
    // One street visitor at a time per entrance. This carries no rig,
    // GameObject or pooled street-actor reference across a stream-out.
    sealed class Rooms19Visit
    {
        internal Rooms19Room room;
        internal int index,stop;
        internal float side,blocked,until,wait=3;
        internal Vector2 at;
        internal bool leaving,yielding;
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
            site!=null&&visits.TryGetValue(site.room,out var v)&&Time.time<v.until;

        internal Rooms19Visit BeginVisit(Vector2 frontage,Vector2 from){
            if(failed||!game||book==null||Fading)return null;
            for(int i=0;i<live.Length;i++){
                var site=live[i];
                if(site==null||!site.ready||site.failed||!site.leaf||site.leaf.Locked||
                    !site.leaf.isActiveAndEnabled||site.aperture==null||!site.aperture.Ready||
                    HasVisitor(site)||(frontage-doors[i][0]).sqrMagnitude>4)continue;
                var r=site.room;
                var p=r.Local(from);
                if(!r.Open(Valley.Hour)||p.y>-.35f||p.y< -4||Mathf.Abs(p.x)>3.5f||
                    !game.Rooms19Clear(r.Map(0,-1.45f))||!r.Walkable(0,1.75f))continue;
                // Stop beside the aisle rather than blocking it during the visit.
                foreach(float side in BrowseSides){
                    if(!r.Walkable(side,1.75f)||!r.Walkable(side*.5f,1.75f))continue;
                    var v=new Rooms19Visit{room=r,index=i,at=p,side=side,until=Time.time+2};
                    visits[r]=v;
                    return v;
                }
            }
            return null;
        }
        static readonly float[] BrowseSides={-.72f,.72f};

        internal bool VisitReady(Rooms19Visit v){
            if(failed||!game||book==null||v.index>=live.Length||
                !visits.TryGetValue(v.room,out var owner)||owner!=v)return false;
            var site=live[v.index];
            if(site==null||site.failed||!site.leaf||!site.leaf.isActiveAndEnabled)return false;
            v.until=Time.time+2;
            return true;
        }
        internal void EndVisit(Rooms19Visit v){
            if(visits.TryGetValue(v.room,out var owner)&&owner==v)visits.Remove(v.room);
        }
        internal bool VisitStep(Rooms19Visit v,Vector2 from,Vector2 to,float dt,out float y){
            var site=live[v.index];
            var r=v.room;
            var a=r.Local(from);
            var b=r.Local(to);
            y=Surface(site,to,b.y);
            if(b.y<0&&!game.Rooms19Clear(to))return false;
            if(b.y>1.4f&&!r.Walkable(b.x,b.y))return false;
            if(b.y>0&&b.y<=1.4f)
                foreach(var box in r.boxes)
                    if(box.z0<1.5f&&box.z1>.25f&&Rooms19Room.InBox(box,b.x,b.y,BodyRadius))return false;
            foreach(var guest in site.guests){
                var p=new Vector2(guest.spot.x,guest.spot.y);
                if((p-b).sqrMagnitude<.25f&&(p-b).sqrMagnitude<(p-a).sqrMagnitude)return false;
            }
            var vel=(to-from)/dt;
            site.leaf.Sense(site.World(a.x,a.y),new Vector3(vel.x,0,-vel.y),BodyRadius);
            if(Mathf.Min(a.y,b.y)<BodyRadius&&Mathf.Max(a.y,b.y)>-BodyRadius&&
                (!site.aperture.Ready||!site.leaf.CanPass(site.World(b.x,b.y),BodyRadius)))return false;
            v.at=b;
            return true;
        }

        static int Stamp(Rooms19Room r)=>r.Open(Valley.Hour)?1+(int)(Valley.Hour/3):0;

        // Which spots are taken at this hour.
        public void Plan(Rooms19Live live){
            var r=live.room;
            Release(live);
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
            if(guest!=null)live.guests.Add(guest);
        }
        void Release(Rooms19Live live){
            visits.Remove(live.room);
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
            if(visits.TryGetValue(r,out var v)&&Time.time<v.until){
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
