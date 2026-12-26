using System.Collections.Generic;
using UnityEngine;

// Guests and staff on the room's spots, with the game's own townspeople (Folk9): at most eight, by the hour, made one a
// frame while the room is put up.
namespace Amherst
{
    sealed class Rooms19Guest
    {
        public Rooms19Spot spot;
        public object rig;                  // a CastRig, which only Homecoming may see
        public Folk9Body skeleton;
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
            var clock=System.Diagnostics.Stopwatch.StartNew();
            var guest=game.Rooms19MakeGuest(live,live.room.spots[at],at*7+live.room.name.Length*3+live.guests.Count*5);
            guestWorst=System.Math.Max(guestWorst,clock.Elapsed.TotalMilliseconds);
            if(guest!=null)live.guests.Add(guest);
        }
        void Release(Rooms19Live live){
            foreach(var g in live.guests)if(g.body)Destroy(g.body);
            live.guests.Clear();live.seats.Clear();
        }
        float poseClock;
        void Pose(Rooms19Live live,float dt){
            // Breathing is slow: a third of the frames is enough.
            poseClock+=dt;
            if(poseClock<.05f)return;
            foreach(var g in live.guests)game.Rooms19PoseGuest(g,poseClock);
            poseClock=0;
        }
        // Somebody standing there. A step away from them is always allowed.
        public bool Stands(Rooms19Room r,float px,float py,Vector2 from){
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
        readonly Folk9Pose rooms19Pose=new Folk9Pose();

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
            var rig=new CastRig(folk9Prefabs[who],live.people,1900+live.guests.Count);
            var guest=new Rooms19Guest{spot=spot,rig=rig,body=rig.body.gameObject,clock=seed*.73f,
                skeleton=new Folk9Body(folk9Library,folk9Female[who],rig.body,rig.named),clips=folk9Library.sets[folk9Female[who]],
                floor=live.World(spot.x,spot.y)+Vector3.up*.006f,
                turn=Quaternion.Euler(0,live.room.heading+180-spot.yaw,0)};
            int look=Valley.HashInt(seed+11,folk9Looks);
            if(look>0){
                var skin=rig.body.GetComponentInChildren<SkinnedMeshRenderer>(true);
                var set=skin.sharedMaterials;
                var other=Resources.Load<Material>("Folk9/p"+who.ToString("D2")+"_look"+look);
                for(int s=0;s<set.Length;s++)if(other&&set[s].name.EndsWith("_body"))set[s]=other;
                skin.sharedMaterials=set;
            }
            rig.body.gameObject.SetActive(true);
            Rooms19PoseGuest(guest,0);
            return guest;
        }

        internal void Rooms19PoseGuest(Rooms19Guest guest,float dt){
            var rig=(CastRig)guest.rig;
            if(!rig.body)return;
            guest.clock+=dt;
            rig.body.SetPositionAndRotation(guest.floor,guest.turn);
            var pose=rooms19Pose;pose.Begin();
            if(!guest.spot.sit){
                var idle=guest.clips[guest.spot.staff?"idle_neutral_02":"idle_neutral_01"];
                pose.Add(idle,guest.clock/idle.length,1);
                pose.Apply(guest.skeleton);
                return;
            }
            var seat=guest.clips[((int)guest.clock&1)==0?"sit_chair_idle_neutral_01":"sit_chair_idle_neutral_01"];
            pose.Add(seat,.2f+.012f*Mathf.Sin(guest.clock*.45f),1);
            pose.Apply(guest.skeleton);
            // On this seat: the hips a hand above it, the feet on the floor before it, or on the stool's ring.
            Vector3 f=guest.turn*Vector3.forward,right=guest.turn*Vector3.right,up=Vector3.up;
            float z=guest.spot.z;
            rig.body.position+=guest.floor+up*(z+.1f)-rig.pelvis.position;
            foreach(var side in new[]{rig.left,rig.right}){
                var foot=guest.floor+f*.38f+right*(side.sign*.12f)+up*(side.heelHeight+Mathf.Max(0,z-.5f));
                Reach(side.thigh,side.knee,side.ankle,foot,f+up);
                side.ankle.rotation=guest.turn*side.restFoot;
            }
        }
    }
}
