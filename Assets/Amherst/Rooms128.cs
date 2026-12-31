using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Amherst
{
    sealed partial class Rooms19Host
    {
        Rooms19Live doors207Previous;

#if ENABLE_MONO
        // Compile the first occupied storefront without opening a door or spawning guests.
        internal void Flight233Door(System.Action<System.Delegate> compile){
            compile((System.Action)PreparePassages);
            compile((System.Action<Rooms19Live>)Seat);
            compile((System.Action<Rooms19Live>)Rooms128Plan);
            compile((System.Action<Rooms19Live>)Counter125Plan);
            compile((System.Func<Transform,Vector3,Vector3,float,float,bool,Doorway>)Doorway.Create);
            compile((System.Func<Doorway>)gameObject.AddComponent<Doorway>);
            compile((System.Func<HingeJoint>)gameObject.AddComponent<HingeJoint>);
        }
#endif

        // Sample after Update so the door has its current lock and peers have their rendered poses.
        void Awake()=>StartCoroutine(Doors207Passages());
        System.Collections.IEnumerator Doors207Passages(){
            while(!failed){
                yield return null;
#if AMHERST_TESTS
                long flight237Guests=Load13.Begin();
#endif
                if(enabled&&!failed&&game&&live!=null)Doors207Frame();
#if AMHERST_TESTS
                Load13.End(Load13.Flight233Guests,flight237Guests);
#endif
            }
        }

        void Doors207Frame(){
            // A walk out skips Out, but the next arrival still deserves a greeting.
            if(doors207Previous!=null&&doors207Previous!=inside)Rooms128Leave(doors207Previous);
            doors207Previous=inside!=null&&Continuous(inside.room)?inside:null;
            if(Valley.Paused)return;
            bool plannedOne=false;
            foreach(var site in live){
                if(site==null||site.failed||!site.leaf)continue;
                bool occupied=game.Coop16Runs&&game.Doors207Peers(site);
                if(site!=inside&&!Valley.Headless)game.Doors207Seat(site);
                // A shop can open while the player waits outside. Seat still adds one person per frame.
                if(plannedOne||HasVisitor(site)||!planned.TryGetValue(site,out int shift)||shift==Stamp(site.room))continue;
                if(shift!=0&&(site==inside||occupied))continue;
                Plan(site);
                plannedOne=true;
            }
        }

        // Give each nearby door its own frame before the walker reaches the porch.
        internal System.Collections.IEnumerator Step162Aprons(){
            while(!failed){
                yield return null;
#if AMHERST_TESTS
                // A scan can visit every door without building an apron.
                long flight237Scan=Load13.Begin();
#endif
                if(game!=null&&doors!=null)
                for(int i=0;i<doors.Length;i++)for(int d=0;d<doors[i].Length;d++){
                    if(aprons!=null&&aprons[i]!=null&&aprons[i][d]>0)continue;
                    var at=doors[i][d];
                    if((game.Flight197DoorFocus-at).sqrMagnitude>LoadAt*LoadAt||!game.Rooms19Resident(at))continue;
                    // Warm the destination during the climb, between tile uploads.
                    if(game.Flight197Busy)break;
#if AMHERST_TESTS
                    Load13.Next(Load13.Flight237Scan,ref flight237Scan);
#endif
                    ApronLength(i,d);
#if AMHERST_TESTS
                    Load13.End(Load13.Flight233Apron,flight237Scan);
#endif
                    yield return null;
#if AMHERST_TESTS
                    flight237Scan=Load13.Begin();
#endif
                    if(failed||game==null)yield break;
                }
#if AMHERST_TESTS
                Load13.End(Load13.Flight237Scan,flight237Scan);
#endif
            }
        }

        // Prefer a small turn across a nearby table over a straight stare or a twisted neck.
        static bool Rooms128Pair(Rooms19Room room,Rooms19Spot a,Rooms19Spot b,ref float best){
            var p=new Vector2(a.x,a.y);
            var q=new Vector2(b.x,b.y);
            var d=q-p;
            float angle=Mathf.Atan2(d.x,-d.y)*Mathf.Rad2Deg;
            float yaw=Mathf.Abs(Mathf.DeltaAngle(a.yaw,angle));
            float other=Mathf.Abs(Mathf.DeltaAngle(b.yaw,angle+180));
            float score;
            if(room.name=="antonios"){
                // The bar stools are .71 m apart. Don't talk past another customer.
                if(d.sqrMagnitude<.62f*.62f||d.sqrMagnitude>=1||
                    Mathf.Abs(Mathf.DeltaAngle(a.yaw,b.yaw))>10||
                    Mathf.Abs(yaw-90)>10||Mathf.Abs(other-90)>10)return false;
                score=d.sqrMagnitude+.15f*(p+q).sqrMagnitude;
            }else{
                if(d.sqrMagnitude<1||d.sqrMagnitude>=4||yaw>45||other>45)return false;
                score=Mathf.Abs((yaw+other)*.5f-24)+.15f*(p+q).sqrMagnitude;
            }
            if(score>=best||!Counter125Clear(room,p,q,1.24f))return false;
            best=score;
            return true;
        }

        // Follow the guest route and stool row in room space, before the tile mesh is uploaded.
        static Rooms19Part[] View133Diner(Rooms19Part[] parts,Rooms19Room room){
#if AMHERST_TESTS
            int changed=0;
#endif
            var door=Rooms128Start(room);
            float aisle=door.y+View133DinerLeg;
            foreach(var part in parts){
                if(part.kind!=Rooms19File.Tile)continue;
                for(int i=0;i<part.vertices.Length;i++){
                    ref var v=ref part.vertices[i];
                    var p=v.pos;
                    if(Mathf.Abs(p.y)>.01f||((v.normal>>8)&255)!=127)continue;
                    float lane=Mathf.Abs(p.z-aisle);
                    float entry=Mathf.Max(Mathf.Abs(p.x-room.spawnX),p.z-aisle);
                    float worn=Mathf.Clamp01(1.28f-1.55f*Mathf.Min(lane,entry));
                    foreach(var seat in room.spots){
                        if(!seat.sit||seat.y<aisle||seat.y>aisle+1.3f)continue;
                        float x=p.x-seat.x,z=p.z-seat.y;
                        worn=Mathf.Max(worn,.84f*Mathf.Clamp01(1.25f-4*(x*x+z*z)));
                    }
                    if(worn<=0)continue;
                    float rub=worn*(.12f+.11f*Valley.Hash01(p.x,p.z,133));
                    // Glaze wears off the red tiles. Pale tiles pick up shoe dirt.
                    if(v.r>2*v.g){
                        v.r=(ushort)(v.r*(1+.46f*rub));
                        v.g=(ushort)Mathf.Lerp(v.g,v.r,rub*.65f);
                        v.b=(ushort)Mathf.Lerp(v.b,v.r,rub*.42f);
                    }else{
                        v.r=(ushort)(v.r*(1-.73f*rub));
                        v.g=(ushort)(v.g*(1-.83f*rub));
                        v.b=(ushort)(v.b*(1-rub));
                    }
#if AMHERST_TESTS
                    changed++;
#endif
                }
            }
#if AMHERST_TESTS
            view133Tiles=changed;
#endif
            return parts;
        }
        const float View133DinerLeg=1.52f;
        static void Rooms128Seats(Rooms19Live live,List<int> others,ref int guests){
            var r=live.room;
            // A new seating plan can arrive while the same room is still loading.
            if(r.name=="diner"&&live.reading!=null&&live.reading.AsyncState!=r)
                live.reading=live.reading.ContinueWith(static (read,state)=>
                    View133Diner(read.GetAwaiter().GetResult(),(Rooms19Room)state),r,TaskScheduler.Default);
            if(r.name is "diner" or "store"){
                live.seats.Add(-1);
                guests--;
            }
            if(guests<2||r.name is not ("antonios" or "diner" or "lookout" or "franklin"))return;
            // Reserve both seats before scattered singles fill the room.
            int left=-1,right=-1;
            float best=float.MaxValue;
            foreach(int i in others){
                var a=r.spots[i];
                if(!a.sit)continue;
                foreach(int j in others){
                    if(j==i)break;
                    var b=r.spots[j];
                    if(b.sit&&Rooms128Pair(r,a,b,ref best)){left=i;right=j;}
                }
            }
            if(left<0)return;
            live.seats.Add(left);live.seats.Add(right);guests-=2;
        }

        void Rooms128Plan(Rooms19Live live){
            var r=live.room;
            Rooms19Guest greeter=null;
            float best=64;
            var door=new Vector2(r.spawnX,r.spawnY);
            bool phone=false,cup=false;
            foreach(var g in live.guests){
                if(g.spot.staff&&!g.spot.sit){
                    var d=door-g.Counter125At;
                    float angle=Mathf.Abs(Vector2.SignedAngle(d,g.Counter125Forward));
                    float score=d.sqrMagnitude+(g.Counter125Desk==null?6:0);
                    if(angle<=112&&score<best&&Counter125Clear(r,g.Counter125At,door,1.58f)){
                        best=score;greeter=g;
                    }
                }
                if(!g.spot.sit||g.spot.staff)continue;
                // A sideways glance keeps the shoulders over the stool.
                if(g.Counter125Lead!=null&&r.name=="antonios")
                    g.Counter125Yaw=Mathf.Clamp(g.Counter125Yaw,-55,55);
                if(!cup&&g.Counter125Lead!=null&&g.Counter125Lead!=g&&
                    r.name is "antonios" or "diner" or "lookout" or "franklin"){
                    game.Rooms128Equip(g,true);
                    cup=true;
                }else if(!phone&&g.Counter125Lead==null){
                    game.Rooms128Equip(g,false);
                    phone=true;
                }
            }
            if(greeter!=null)greeter.Rooms128Door=true;
        }

        void Rooms128Notice(Rooms19Live live,Rooms19Guest g,float dt,System.ReadOnlySpan<Vector2> visitors){
            var r=live.room;
            // A preview can hide the shopper. Keep the counter's memory until it closes.
            if(Shops15Host.Pad16MenuUp&&!game.Coop16Runs)return;
            if(g.Counter125Desk!=null)Counter125Choose(r,g,dt,visitors);
            if(!g.Rooms128Door)return;
            var door=new Vector2(r.spawnX,r.spawnY);
            int present=0,arrival=-1;
            for(int i=0;i<visitors.Length;i++){
                var p=visitors[i];
                if(float.IsInfinity(p.x))continue;
                if(arrival<0&&(g.Rooms128DoorMask&(1<<i))==0){
                    // The sill can be outside the outline. Wait for a clear view down the aisle.
                    bool close=(p-door).sqrMagnitude<1.45f;
                    if(close&&Counter125Clear(r,g.Counter125At,p,1.58f))arrival=i;
                    else if(Continuous(r)&&p.y<door.y)continue;
                }
                present|=1<<i;
            }
            g.Rooms128DoorMask=present;
            if(arrival<0||g.clock-g.Counter125Start<2.5f)return;
            var at=visitors[arrival];
            g.Counter125Target=arrival;
            g.Counter125Yaw=Mathf.Clamp(Vector2.SignedAngle(at-g.Counter125At,g.Counter125Forward),-68,68);
            g.Counter125Start=g.clock+.12f;
            g.Rooms128Last=g.Counter125Start;
        }

        void Rooms128Speak(Rooms19Guest g,float time){
            if(g.Rooms128Door){
                float age=g.clock-g.Rooms128Last;
                if(age<.24f||age>.65f)return;
                g.Rooms128Last=-100;
                int variant=g.Rooms128Voice%4;
                string hello=variant switch{0=>"Hey, how's it going?",1=>"Oh, hey there.",2=>"Good to see you.",_=>"How you doing?"};
                if(!Shops15Host.Pad16MenuUp&&!game.Rooms19Talking)
                    Rooms128Line(g,hello,1,true);
                return;
            }
            var lead=g.Counter125Lead;
            if(lead==null)return;
            float t=time-g.Counter125Offset;
            int beat=Mathf.FloorToInt(t/8.7f);
            if(g.Rooms128Beat==beat||Mathf.Abs(t-beat*8.7f-.42f)>.16f)return;
            g.Rooms128Beat=beat;
            bool ask=lead==g;
            string words=ask?"You eat yet?":"Just coffee. Does that count?";
            // Keep most of the conversation below earshot. Never answer a question the room missed.
            bool audible=!Shops15Host.Pad16MenuUp&&!game.Rooms19Talking&&
                (ask||time-lead.Rooms128Last<2.6f&&!Voice76.Speaking76(lead.Rooms128Speaker));
            if(Rooms128Line(g,words,0,audible)&&ask)g.Rooms128Last=time;
        }

        bool Rooms128Line(Rooms19Guest g,string words,int rank,bool audible){
            var head=g.Rooms128Head;
            game.Face315RoomSpeaker(g);
            int voice=rank==0&&g.Counter125Lead!=g?g.Rooms128Voice/4*4:g.Rooms128Voice;
            var line=Voice76.Find76(words,voice);
            if(audible&&Voice76.Play76(line,g.Rooms128Speaker,rank,head.position,12,head))return true;
            game.Face127Say(g.Rooms128Speaker,head,head.position,words,"calm",duration:1.15f);
            return false;
        }

        void Rooms128Leave(Rooms19Live live){
            if(doors207Previous==live)doors207Previous=null;
            foreach(var g in live.guests){
                Voice76.Hush76(g.Rooms128Speaker);
                g.Counter125Reset();
                g.Rooms128DoorMask=0;
                g.Rooms128Last=-100;
                g.Rooms128Phase=-1;
            }
        }

        static Rooms19Spot Rooms128Start(Rooms19Room r)=>r.name=="diner"
            ?new Rooms19Spot{x=.52f,y=.78f,yaw=180}
            :new Rooms19Spot{x=-.55f,y=.86f,yaw=180};

        // Walk from the entrance to a booth or a shelf and back. Turn while stopped at the aisle.
        static void Rooms128Step(Rooms19Live live,Rooms19Guest g,float time,float dt,System.ReadOnlySpan<Vector2> visitors){
            bool diner=live.room.name=="diner";
            float leg=diner?View133DinerLeg:3.19f,side=diner?5.03f:-3f;
            // Allow four seconds to browse and two to turn at the door.
            float half=diner?13:11;
            float t=Mathf.Repeat(time,2*half);
            float u=t>=half?2*half-2-t:t;
            float target=Mathf.SmoothStep(0,leg,u/3)+Mathf.SmoothStep(0,Mathf.Abs(side),(u-4)/(diner?6:4));
            var at=g.Counter125At;
            // Recover along the aisle after waiting for a friend, never across a shelf.
            float distance=at.y-g.spot.y+Mathf.Abs(at.x-g.spot.x);
            bool entering=g.Rooms128Phase<0;
            float step=entering?target:Mathf.MoveTowards(distance,target,1.65f*dt);
            var next=new Vector2(g.spot.x+Mathf.Sign(side)*Mathf.Max(0,step-leg),g.spot.y+Mathf.Min(leg,step));
            if(!entering)foreach(var p in visitors){
                float gap=(next-p).sqrMagnitude;
                if(gap<.49f*.49f&&gap<(at-p).sqrMagnitude){next=at;break;}
            }
            g.Counter125At=next;
            g.floor=live.World(next.x,next.y,.006f);
            float turn=(diner?90:-90)*Mathf.SmoothStep(0,1,u-3);
            turn+=180*(Mathf.SmoothStep(0,1,t-half+1)+Mathf.SmoothStep(0,1,t-2*half+1.5f));
            if(!entering&&Mathf.Abs(distance-target)>.1f){
                var travel=next-at;
                if(travel.sqrMagnitude<1e-8f)return;
                turn=Mathf.Atan2(travel.x,travel.y)*Mathf.Rad2Deg;
            }
            g.turn=Quaternion.Euler(0,live.room.heading+turn,0);
        }
    }

    public sealed partial class Homecoming
    {
        // Seats are visible through the door before the local player starts the room's pose loop.
        internal void Doors207Seat(Rooms19Live site){
            foreach(var guest in site.guests){
                if(!guest.spot.sit||!guest.body||((CastRig)guest.rig).steps48.seat48>=1)continue;
                Rooms19PoseGuest(guest,.25f);
                break;
            }
        }

        internal bool Doors207Peers(Rooms19Live site){
            bool occupied=false;
            var room=site.room;
            for(int i=0;i<coop16Guests.Length;i++){
                var peer=coop16Guests[i];
                if(i==Coop16Me||peer==null||!peer.here||!peer.heard||Coop16Now-peer.last>1.5||
                    (peer.flags&(F16Walking|F16Riding|F16Down))!=F16Walking)continue;
                var feet=peer.at;
                if(Mathf.Abs(feet.y-site.floorY)>.85f)continue;
                var local=room.Local(new Vector2(feet.x,-feet.z));
                bool near=local.sqrMagnitude<16;
                if((peer.flags&F16Indoors)!=0&&(Rooms19Room.InRing(room.outline,local.x,local.y)||
                    near&&Mathf.Abs(local.x)<room.doorWidth*.5f&&Mathf.Abs(local.y)<1)){
                    occupied=true;
                    // An after-hours exit must also open on a bystander's screen.
                    if(site.aperture.Ready)site.leaf.Locked=false;
                }
                if(!near)continue;
                // The rendered track includes backing out and strafing, unlike facing direction.
                Vector3 velocity=Vector3.zero;
                if(peer.track.At(peer.track.Shown-.05,out var before)&&(feet-before).sqrMagnitude<1)
                    velocity=(feet-before)*20;
                site.leaf.Sense(feet,velocity,.24f);
            }
            return occupied;
        }

        internal float Rooms128Time=>town.RoadTime;

        internal void Rooms128Equip(Rooms19Guest g,bool cup){
            if(streetKit==null)return;
            g.Rooms128Cup=cup;
            g.Rooms128Item=streetKit.Rooms128Carry(cup?StreetKit.Item.Coffee:StreetKit.Item.Phone,cup?7:0,g.body.transform);
            g.Rooms128Item.localScale=Vector3.one/g.body.transform.lossyScale.y;
            if(cup)streetKit.Rooms128Carry(StreetKit.Item.Lid,0,g.Rooms128Item);
        }

        static void Rooms128Hold(Rooms19Guest g,CastRig rig){
            var item=g.Rooms128Item;
            if(!g.Rooms128Cup){
                Coop29HoldPhone(rig,rig.body,item,1,true);
                item.position-=item.rotation*new Vector3(0,.035f,.035f);
                return;
            }
            var arm=rig.right;
            var up=Vector3.up;
            var f=g.turn*Vector3.forward;
            var right=g.turn*Vector3.right;
            float lift=.5f+.5f*Mathf.Sin(g.Rooms128Phase*1.24f+g.Counter125Offset);
            var center=arm.upper.position+f*.32f-right*.035f-up*(.15f-.06f*lift);
            Grip77(arm,center,right-up,f,up,.042f);
            item.SetPositionAndRotation(Center77(arm,.042f),g.turn);
        }
    }
}
