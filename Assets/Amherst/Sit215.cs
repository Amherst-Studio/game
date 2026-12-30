using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // A placement can outlive its renderer, or be queued behind hundreds of other props.
    internal sealed class Sit215Bench
    {
        internal readonly Vector3 Base;
        readonly Vector2 forward;
        internal Transform view;
        MeshRenderer renderer;
        internal static int revision;
        bool removed;
        internal Sit215Bench(Vector3 at,Vector2 direction){Base=at;forward=direction;}
        internal void Bind(MeshRenderer shown){renderer=shown;view=shown.transform;revision++;}
        internal void Remove(){removed=true;renderer=null;view=null;revision++;}
        internal bool Ready=>!removed&&(Valley.Headless||renderer&&renderer.enabled&&!renderer.forceRenderingOff&&view.gameObject.activeInHierarchy&&
            view.up.y>.985f&&(view.position-Base).sqrMagnitude<.0025f);

        // Both bench meshes have a 46.8 cm seat between the arms.
        internal bool Supports(Vector3 contact){
            if(!Ready)return false;
            var d=contact-Base;
            var local=view?view.InverseTransformPoint(contact):
                new Vector3(d.x*forward.y+d.z*forward.x,d.y,d.x*forward.x-d.z*forward.y);
            return Mathf.Abs(local.y-.468f)<=.12f&&Mathf.Abs(local.x)<.8f&&Mathf.Abs(local.z)<.235f;
        }
    }

    public sealed partial class Homecoming
    {
        readonly Sit215Bench[] sit215Switch=new Sit215Bench[4];
        sealed partial class Folk
        {
            internal Sit215Bench sit215Bench;
            internal Vector2 sit215Spot;
            internal int sit215Revision=-1,sit215ShelterVersion;
            internal float sit215Lift;
            internal bool sit215Shelter;
        }

        int Sit215Place(KerbsideProps.Placed bench,Vector2 p){
            var board=bench.seat215;
            if(!board.Supports(new Vector3(p.x,board.Base.y+.468f,-p.y)))return -1;
            int slot=StreetNewAt(p,Heading(bench.forward));
            if(slot<0)return -1;
            var f=folks[slot];
            f.sit215Bench=bench.seat215;f.sit215Shelter=false;
            f.sit215Spot=p;
            // Use the board height, even when the ground slopes between the two ends.
            f.lift=bench.seat215.Base.y+.468f-.46f*f.scale-.004f-data.Height(p);
            f.sit215Lift=f.lift;
            f.clock=1e6f;f.face=p+bench.forward;
            f.state=FolkState.Sitting;f.act=Valley.Hash01(f.id,41)<.45f?Doing.SitPhone:Doing.Sit;
            f.wear&=~((1<<(int)StreetKit.Item.Umbrella)|(1<<(int)StreetKit.Item.Hood));
            return slot;
        }

        void Sit215Validate(Folk f){
            if((f.map-f.sit215Spot).sqrMagnitude<.01f&&Mathf.Abs(f.lift-f.sit215Lift)<=.12f&&
                (f.sit215Bench!=null?f.sit215Bench.Ready:f.sit215Shelter&&Shelter28Built))return;
            f.state=FolkState.Standing;f.act=Doing.None;
            f.clock=f.think=f.pace=0;f.vel=default;
        }

        bool Sit215Shelter(Vector2 at){
            if(!Shelter28Built||(at-shelter28Site.centre).sqrMagnitude>36)return false;
            for(int i=0;i<shelter28Seats.Length;i++)
                if((at-Shelter28SeatMap(i)).sqrMagnitude<.01f)return true;
            return false;
        }

        readonly System.Collections.Generic.Dictionary<Vector2Int,Factions28Thing> sit215YardSpots=new(10);
        static Vector2Int Sit215Key(Vector2 at)=>new(Mathf.RoundToInt(at.x*10),Mathf.RoundToInt(at.y*10));
        void Sit215YardSpot(Vector2 at,Factions28Thing kind)=>sit215YardSpots[Sit215Key(at)]=kind;

        // The existing packet carries the hips during the slide, not the final chair position.
        void Sit215YardMirror(Faction28Member m,Vector2 at){
            if((m.goal-at).sqrMagnitude<.25f&&Sit215Yard(m.goal))return;
            foreach(var pair in sit215YardSpots){
                var chair=(Vector2)pair.Key*.1f;
                if((chair-at).sqrMagnitude<.25f){m.goal=chair;return;}
            }
            m.seated=false;
        }
        bool Sit215Yard(Vector2 at){
            if(!factions28YardBuilt||factions28YardBroken)return false;
            if(!sit215YardSpots.TryGetValue(Sit215Key(at),out var kind))return false;
            if(Valley.Headless)return true;
            var model=factions28Models[(int)kind];
            return model!=null&&model.near&&model.material;
        }

        // Guests can finish streaming later. Retry missing furniture only when the set changes.
        void Sit215Mirror(Folk f,Vector2 spot){
            if(f.faction28!=0)return;
            if(f.sit215Revision!=Sit215Bench.revision||f.sit215Spot!=spot||f.sit215ShelterVersion!=shelter28Version){
                f.sit215ShelterVersion=shelter28Version;
                f.sit215Revision=Sit215Bench.revision;f.sit215Spot=spot;
                f.sit215Bench=null;f.sit215Shelter=Sit215Shelter(spot);
                float ground=data.Height(spot);
                f.sit215Lift=shelter28Site.origin.y-ground;
                benchScratch.Clear();
                KerbsideProps.Benches(spot,1,benchScratch);
                foreach(var b in benchScratch){
                    var seat=b.seat215;
                    if(!seat.Supports(new Vector3(spot.x,seat.Base.y+.468f,-spot.y)))continue;
                    f.sit215Bench=seat;
                    f.sit215Lift=seat.Base.y+.468f-.46f*f.scale-.004f-ground;
                    break;
                }
            }
            Sit215Validate(f);
        }
    }
}
