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

        internal int Rooms128Voice,Rooms128Speaker,Rooms128DoorMask,Rooms128Beat=-1;
        internal float Rooms128Phase=-1,Rooms128Last=-100;
        internal bool Rooms128Door,Rooms128Walk,Rooms128Cup;
        internal Transform Rooms128Head,Rooms128Item;
        internal Vector2 Counter125At,Counter125Forward;
        internal Rooms19Action Counter125Desk;
        internal Rooms19Guest Counter125Lead;
        internal float Counter125Offset,Counter125Yaw,Counter125Start=-100;
        internal int Counter125Seen,Counter125Target=-1;
#if AMHERST_TESTS
        internal float Counter125Head,Counter125Shoulder;
#endif

        internal void Counter125Reset(){
            Counter125Seen=0;Counter125Target=-1;Counter125Start=-100;Counter125Yaw=0;
        }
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

        // Late joiners need the same cast across a change of shift.
        int Stamp(Rooms19Room r)=>!r.Open(Valley.Hour)?0:game.Coop16Runs?10:1+(int)(Valley.Hour/3);

        // Which spots are taken at this hour.
        public void Plan(Rooms19Live live){
            var r=live.room;
            Release(live);
            planned[live]=Stamp(r);
            if(!r.Open(Valley.Hour))return;
            float h=game.Coop16Runs?13:Valley.Hour;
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
            Rooms128Seats(live,others,ref guests);
            foreach(int i in others){
                if(guests<=0)break;
                var s=r.spots[i];
                bool crowded=false;
                foreach(int j in live.seats)if(j>=0&&(new Vector2(r.spots[j].x,r.spots[j].y)-new Vector2(s.x,s.y)).sqrMagnitude<.62f*.62f)crowded=true;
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
            var spot=at<0?Rooms128Start(live.room):live.room.spots[at];
            var guest=game.Rooms19MakeGuest(live,spot,at*7+live.room.name.Length*3+live.guests.Count*5);
            if(guest!=null){
                guest.Rooms128Walk=at<0;
                live.guests.Add(guest);
            }
            if(live.seats.Count==0){
                Counter125Plan(live);
                Rooms128Plan(live);
            }
#if AMHERST_TESTS
            guestWorst=System.Math.Max(guestWorst,(System.Diagnostics.Stopwatch.GetTimestamp()-clock)*1000.0/System.Diagnostics.Stopwatch.Frequency);
#endif
        }

        // The case is below eye level. A shelf or partition can still block the view.
        static bool Counter125Clear(Rooms19Room room,Vector2 from,Vector2 to,float height){
            int steps=Mathf.CeilToInt((to-from).magnitude/.28f);
            for(int i=1;i<steps;i++){
                var p=Vector2.Lerp(from,to,(float)i/steps);
                if(!room.Airy(p.x,p.y,height))return false;
            }
            return true;
        }

        static void Counter125Plan(Rooms19Live live){
            var room=live.room;
            Rooms19Guest clerk=null,first=null,second=null;
            float best=float.MaxValue,pair=float.MaxValue;
            foreach(var g in live.guests){
                if(g.spot.staff&&!g.spot.sit){
                    foreach(var a in room.actions){
                        bool service=a.service=="guns"||ShopOf(room,a)>=0;
                        if(!service&&(a.verb!="talk"||g.spot.does!="till"&&g.spot.does!="desk"))continue;
                        var at=new Vector2(a.x,a.y);
                        var d=at-g.Counter125At;
                        float score=d.sqrMagnitude+(service?0:9);
                        if(score>=best||d.sqrMagnitude>2.8f*2.8f||Vector2.Dot(d,g.Counter125Forward)<=0||
                            !Counter125Clear(room,g.Counter125At,at,1.58f))continue;
                        if(clerk!=null)clerk.Counter125Desk=null;
                        clerk=g;best=score;g.Counter125Desk=a;
                    }
                }
                if(!g.spot.sit||g.spot.staff)continue;
                foreach(var other in live.guests){
                    if(other==g)break;
                    if(!other.spot.sit||other.spot.staff)continue;
                    if(Rooms128Pair(room,g.spot,other.spot,ref pair)){first=other;second=g;}
                }
            }
            if(first==null)return;
            // Both turns share the same road clock.
            first.Counter125Lead=second.Counter125Lead=first;
            first.Counter125Offset=Valley.Hash01(first.spot.x,first.spot.y)*3;
            second.Counter125Offset=first.Counter125Offset+1.9f;
            var across=second.Counter125At-first.Counter125At;
            first.Counter125Yaw=Vector2.SignedAngle(across,first.Counter125Forward);
            second.Counter125Yaw=Vector2.SignedAngle(-across,second.Counter125Forward);
        }

        void Release(Rooms19Live live){
            visits.Remove(live.room);
            foreach(var g in live.guests){
                g.Counter125Reset();g.Counter125Lead=null;g.Counter125Desk=null;
                if(g.body)Destroy(g.body);
            }
            live.guests.Clear();live.seats.Clear();
        }
        void Pose(Rooms19Live live,float dt){
#if AMHERST_TESTS
            long before=System.GC.GetAllocatedBytesForCurrentThread();
#endif
            float time=game.Rooms128Time;
            System.Span<Vector2> visitors=stackalloc Vector2[Net16.Net16Session.MaxPeers];
            for(int slot=0;slot<visitors.Length;slot++)
                if(!game.Counter125Visitor(live,slot,out visitors[slot]))visitors[slot]=Vector2.positiveInfinity;
            bool open=live.room.Open(Valley.Hour)&&!Valley.Headless;
            foreach(var g in live.guests){
                if(g.Rooms128Walk)Rooms128Step(live,g,time,dt,visitors);
                if(g.Counter125Desk!=null||g.Rooms128Door){
                    if(!open)g.Counter125Reset();
                    else if(!Fading)Rooms128Notice(live,g,dt,visitors);
                }
                g.Rooms128Phase=time;
                game.Rooms19PoseGuest(g,dt);
                if(open&&!Fading)Rooms128Speak(g,time);
            }
#if AMHERST_TESTS
            counter125Bytes+=System.GC.GetAllocatedBytesForCurrentThread()-before;
#endif
        }

        // Trading places at the counter shouldn't greet either friend twice.
        static void Counter125Choose(Rooms19Room room,Rooms19Guest g,float dt,System.ReadOnlySpan<Vector2> visitors){
            int near=0,choice=-1;
            float best=float.MaxValue;
            Vector2 direction=default;
            var desk=new Vector2(g.Counter125Desk.x,g.Counter125Desk.y);
            float age=g.clock-g.Counter125Start;
            for(int slot=0;slot<visitors.Length;slot++){
                var at=visitors[slot];
                float gap=(at-desk).sqrMagnitude;
                var d=at-g.Counter125At;
                float range=d.sqrMagnitude;
                if(gap>1.85f*1.85f||range>3.25f*3.25f)continue;
                near|=1<<slot;
                if(Vector2.Dot(d,g.Counter125Forward)<=0)continue;
                if(slot==g.Counter125Target&&age<1.65f){
                    choice=slot;direction=d;continue;
                }
                if(age<2.5f||(g.Counter125Seen&(1<<slot))!=0||gap>1.35f*1.35f||range>2.8f*2.8f||
                    range>=best||!Counter125Clear(room,g.Counter125At,at,1.58f))continue;
                best=range;choice=slot;direction=d;
            }
            g.Counter125Seen&=near;
            if(choice<0){
                // Finish the gesture without following a customer behind the counter.
                g.Counter125Target=-1;
                return;
            }
            float yaw=Mathf.Clamp(Vector2.SignedAngle(direction,g.Counter125Forward),-48,48);
            if(choice!=g.Counter125Target){
                g.Counter125Target=choice;g.Counter125Seen|=1<<choice;
                g.Counter125Start=g.clock+.12f;g.Counter125Yaw=yaw;
            }else g.Counter125Yaw=Mathf.MoveTowards(g.Counter125Yaw,yaw,120*dt);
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
                var at=g.Counter125At;
                float next=(at-new Vector2(px,py)).sqrMagnitude;
                if(next<.3f*.3f&&next<(at-from).sqrMagnitude)return true;
            }
            return false;
        }
    }

    public sealed partial class Homecoming
    {
        internal bool Counter125Visitor(Rooms19Live live,int slot,out Vector2 at){
            at=default;
            if(slot==Coop16Me){
                if(rooms19Room!=live||!Rooms19Walking)return false;
                at=live.room.Local(player);
                return true;
            }
            if(!coop16On)return false;
            var peer=coop16Guests[slot];
            if(peer==null||!peer.here||!peer.heard||peer.rig==null||!peer.rig.body||!peer.rig.body.gameObject.activeInHierarchy||
                (peer.flags&(F16Indoors|F16Walking|F16Riding|F16Down))!=(F16Indoors|F16Walking)||
                Mathf.Abs(peer.at.y-live.floorY)>.65f)return false;
            at=live.room.Local(peer.map);
            return Rooms19Room.InRing(live.room.outline,at.x,at.y);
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
                Rooms128Head=rig.head,Rooms128Speaker=128000+live.guests.Count,
                Rooms128Voice=(rig.person.female?200:212)+seed%4,
                clips=folk9Library.sets[folk9Female[who]],
                Counter125At=new Vector2(spot.x,spot.y),Counter125Forward=new Vector2(Mathf.Sin(spot.yaw*Mathf.Deg2Rad),-Mathf.Cos(spot.yaw*Mathf.Deg2Rad)),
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
            float phase=guest.Rooms128Phase<0?guest.clock:guest.Rooms128Phase+guest.Rooms128Speaker%100*1.7f;
            float clock=sit?(.2f+.026f*Mathf.Sin(phase*.45f))*idle.length:phase;
            var state=rig.steps48;
            FolkSteps48(rig,clock,dt,0,idle,grounded:state.seat48<=0,cadence59:1,chair59:sit);
            if(guest.Rooms128Door||guest.Counter125Desk!=null||guest.Counter125Lead!=null){
#if AMHERST_TESTS
                var head=rig.head.rotation;
                var spine=rig.spine.rotation;
#endif
                Counter125Look(guest,rig,dt);
#if AMHERST_TESTS
                guest.Counter125Head=Quaternion.Angle(head,rig.head.rotation);
                guest.Counter125Shoulder=Quaternion.Angle(spine,rig.spine.rotation);
#endif
            }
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
            if(guest.Rooms128Item)Rooms128Hold(guest,rig);
        }

        static void Counter125Look(Rooms19Guest g,CastRig rig,float dt){
            bool seated=g.Counter125Lead!=null;
            float t=seated?Mathf.Repeat(g.Rooms128Phase-g.Counter125Offset,8.7f):g.clock-g.Counter125Start;
            if(t<=0||t>=1.65f){
                rig.steps48.Eyes125Clear();
                return;
            }
            float release=1-Mathf.SmoothStep(0,1,(t-1.15f)/.5f);
            float look=Mathf.SmoothStep(0,1,t/.38f)*release;
            float follow=Mathf.SmoothStep(0,1,(t-.12f)/.42f)*release;
            float nod=Mathf.Sin(Mathf.PI*Mathf.Clamp01((t-.34f)/.5f))*(seated?4:6);
            float yaw=g.Counter125Yaw;
            // The eyes lead the turn. The spine already carries part of the head rotation.
            float eyes=Eyes125Step(rig.steps48,yaw*look,t<1.15f,rig.left.eye&&rig.right.eye,dt);
            float shoulder=yaw*(seated?.1f:.2f)*follow;
            rig.spine.rotation=Quaternion.AngleAxis(shoulder,Vector3.up)*Quaternion.AngleAxis(follow*1.6f,rig.body.right)*rig.spine.rotation;
            rig.head.rotation=Quaternion.AngleAxis(yaw*look-shoulder-eyes,Vector3.up)*Quaternion.AngleAxis(nod,rig.body.right)*rig.head.rotation;
            if(eyes!=0){
                var glance=Quaternion.AngleAxis(eyes,Vector3.up);
                rig.left.Look(glance);rig.right.Look(glance);
            }
        }
    }
}
