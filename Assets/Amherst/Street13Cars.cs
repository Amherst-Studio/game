using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// Other people's cars. The game drives one physical car, so a taken car borrows it:
// the player's own body is hidden, the other car's fleet body is drawn on the same
// chassis, and the chassis box takes its length and width. Handling, wheels and the
// cabin camera stay the coupe's. A car that is left joins the kerbside list, so it is
// drawn, solid to walkers and can be taken again. Own car position is kept aside.
namespace Amherst
{
    public sealed partial class Neighborhood
    {
        internal Mesh Street13Shell(int type)=>fleet.Crash8Shell(type);
        // Cars parked by the map. A taken one is remembered, so that streaming does not bring it back.
        readonly HashSet<Vector2Int> street13Taken=new HashSet<Vector2Int>();
        internal static Vector2Int Street13Key(Vector2 p)=>Vector2Int.RoundToInt(p*100);
        readonly HashSet<Vector2Int> coop29PrivateMap=new HashSet<Vector2Int>();
        internal void Coop29KeepMap(){
            coop29PrivateMap.Clear();coop29PrivateMap.UnionWith(street13Taken);
        }
        internal void Coop29RestoreMap(){
            street13Taken.Clear();street13Taken.UnionWith(coop29PrivateMap);coop29PrivateMap.Clear();
        }
        internal bool Street13Gone(Vector2 center)=>street13Taken.Contains(Street13Key(center));
        bool Parking128Open(Vector2 center)=>!DealerLot78.Reserved78(center)&&!Street13Gone(center);
        // Keep the original coordinates for seeded colors across rounding boundaries.
        readonly struct Parking128Car {
            internal readonly int id,paint;
            readonly bool explicitPaint;
            internal int Type=>explicitPaint?Cars18.Ordinary78(id-44):-1;
            internal readonly Vector2 center;
            internal readonly float yaw;
            readonly float fitted;
            readonly Vector3 scale;
            internal Parking128Car(Newtonsoft.Json.Linq.JToken entry,int id){
                this.id=id;
                center=new Vector2((float)entry[1],(float)entry[3]);
                yaw=(float)entry[4];fitted=(float)entry[2];
                scale=new Vector3((float)entry[5],(float)entry[6],(float)entry[7]);
                explicitPaint=entry is Newtonsoft.Json.Linq.JArray parked&&parked.Count==9;
                paint=explicitPaint?(int)entry[8]:0;
            }
            internal Matrix4x4 Pose(WorldData data,Vector2Int cell){
                var seat=data.World(center,.012f);
                // Keep the four-tire fit on the 3528 slope unless the grade changed.
                if(cell.x==1&&cell.y==-4&&center.x>=160&&center.x<178&&center.y>=-468&&center.y<=-451&&
                    Mathf.Abs(fitted-seat.y)<=.04f)seat.y=fitted;
                return Matrix4x4.TRS(seat,data.Orientation(center,yaw),scale);
            }
        }
        // Only immutable car rows survive the worker read. Never attach a remote block.
        struct Parking128Page {
            internal Vector2Int cell;
            internal int used;
            internal Task<List<Parking128Car>> read;
        }
        readonly Parking128Page[] parking128Pages=new Parking128Page[4*Net16.Net16Session.MaxPeers];
        int parking128Use;
        static Task<List<Parking128Car>> Parking128Read(WorldData data,Vector2Int cell)=>Task.Run(()=>{
            var cars=new List<Parking128Car>();
            foreach(var entry in data.Read(cell).instances){
                int id=(int)entry[0];
                if(id>=44&&id<50)cars.Add(new Parking128Car(entry,id));
            }
            return cars;
        });
        // Keep at most one extra read in flight. A retry rechecks the live removal set.
        bool Parking128Cell(Vector2Int cell,Vector2Int key,out Vector2 center,out int type,out int paint){
            center=default;type=-1;paint=0;
            if(active.ContainsKey(cell))return true;
            int oldest=0;bool busy=false;
            for(int i=0;i<parking128Pages.Length;i++){
                ref var page=ref parking128Pages[i];
                if(page.used<parking128Pages[oldest].used)oldest=i;
                if(page.read==null)continue;
                if(!page.read.IsCompleted)busy=true;
                if(page.cell!=cell)continue;
                if(!page.read.IsCompleted)return false;
                page.used=++parking128Use;
                if(page.read.IsFaulted){
                    Debug.LogWarning($"AMHERST parking {cell} read failed: {page.read.Exception.GetBaseException().Message}");
                    page=default;return true;
                }
                foreach(var row in page.read.Result){
                    if(Street13Key(row.center)!=key||!Parking128Open(row.center))continue;
                    center=row.center;type=row.Type;paint=row.paint;
                    if(type<0){
                        var pose=row.Pose(Data,cell);
                        type=Cars18.Stand(pose);paint=Cars18.StandPaint(row.id-44,pose);
                    }
                    break;
                }
                return true;
            }
            if(!busy)parking128Pages[oldest]=new Parking128Page{cell=cell,used=++parking128Use,read=Parking128Read(Data,cell)};
            return false;
        }
        internal bool Parking128Ready(Vector2 at,out Vector2 center,out int type,out int paint){
            center=default;type=-1;paint=0;
            if(Street13Gone(at))return true;
            // A centimeter on the wire can straddle up to four cells.
            var first=Cell(at-Vector2.one*.006f);var last=Cell(at+Vector2.one*.006f);
            var key=Street13Key(at);
            for(int x=first.x;x<=last.x;x++)for(int y=first.y;y<=last.y;y++){
                if(!Parking128Cell(new Vector2Int(x,y),key,out center,out type,out paint))return false;
                if(type>=0)return true;
            }
            return true;
        }
        // The nearest one within 'gap' metres of a point.
        internal bool Street13MapCar(Vector2 p,float[] length,float[] width,ref float gap,out int type,out int paint,out Matrix4x4 pose){
            type=paint=0;pose=default;bool found=false;
            foreach(var block in active.Values){
                if(block.fixedCars!=null)foreach(var car in block.fixedCars)
                    if(Homecoming.Street13Closer(p,car.pose,length[car.type],width[car.type],ref gap)){type=car.type;paint=car.paint;pose=car.pose;found=true;}
                for(int id=44;id<50;id++){
                    if(!block.elements.TryGetValue(id,out var list))continue;
                    foreach(var at in list)if(Homecoming.Street13Closer(p,at,length[Cars18.Stand(at)],width[Cars18.Stand(at)],ref gap)){
                        type=Cars18.Stand(at);paint=Cars18.StandPaint(id-44,at);pose=at;found=true;
                    }
                }
            }
            return found;
        }
        // Out of the drawn lists and the footprints that block cars and walkers.
        internal void Street13RemoveMapCar(Matrix4x4 pose){
            var center=new Vector2(pose.m03,-pose.m23);
            street13Taken.Add(Street13Key(center));
            Patches21Stop();
            foreach(var block in active.Values)Parking128Cull(block);
        }
        // A pickup can arrive while a block is between attachment steps.
        void Parking128Cull(Block block){
            if(street13Taken.Count==0)return;
            bool Gone(in Matrix4x4 m)=>Street13Gone(new Vector2(m.m03,-m.m23));
            if(block.fixedCars!=null)for(int i=block.fixedCars.Count-1;i>=0;i--)
                if(Gone(block.fixedCars[i].pose))block.fixedCars.RemoveAt(i);
            for(int id=44;id<50;id++)if(block.elements.TryGetValue(id,out var list))
                for(int i=list.Count-1;i>=0;i--)if(Gone(list[i]))list.RemoveAt(i);
            var houses=block.tile.houses;
            for(int i=houses.Count-1;i>=0;i--)if(houses[i].low&&Street13Gone(houses[i].center))houses.RemoveAt(i);
            FleetCull316(block);
        }
    }
    public sealed partial class Homecoming
    {
        partial void Parking128Fetch(Vector2 at,ref bool ready,ref Vector2 centre,ref int type,ref int colour)=>
            ready=town.Parking128Ready(at,out centre,out type,out colour);
        bool street13Other;
        int street13Type,street13Paint;
        readonly List<ParkedSlot> street13Left=new List<ParkedSlot>(16);
        Renderer[] street13Veiled;
        Vector3 street13BoxSize,street13BoxCentre;
        bool street13BoxKept,street13CarNear;
        float street13Travel,street13Look;

        // A car found beside the walker.
        struct Street13Find {
            public int kind;                 // 0 none, 1 traffic, 2 kerbside, 3 lot, 4 parked by the map
            public int type,paint;
            public Matrix4x4 pose;
            public float gap;
            public Neighbor car;
            public ParkedSlot slot;
            public Lots10.Car lot;
        }

        void Street13CarsStart(){street13Left.Clear();}
        void Street13CarsDispose(){
            Street13Show();
            Street13BoxRestore();
            foreach(var slot in street13Left)Street13Unlist(slot.map);
            street13Left.Clear();
            street13Other=false;
        }

        static float Street13BoxGap(Vector2 p,Vector2 at,Vector2 forward,float length,float width){
            var d=p-at;
            float x=Mathf.Max(0,Mathf.Abs(d.x*forward.y-d.y*forward.x)-width*.5f);
            float z=Mathf.Max(0,Mathf.Abs(Vector2.Dot(d,forward))-length*.5f);
            return Mathf.Sqrt(x*x+z*z);
        }
        Street13Find Street13Nearby(){
            var best=new Street13Find{gap=Street13TakeReach};
            if(BoltwoodBelow||boltwoodParked)return best;
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if(c.ride14||c.speed>Street13TakeSpeed||c.road==null||(c.lane-player).sqrMagnitude>36||Bus30Occupied(c))continue;
                float gap=Street13BoxGap(player,c.lane,c.forward.normalized,BodyLength(c),BodyWidth(c));
                if(gap<best.gap)best=new Street13Find{kind=1,gap=gap,car=c};
            }
            for(int i=0;i<parkedNear.Count;i++){
                var s=parkedNear[i];
                if((s.map-player).sqrMagnitude>36)continue;
                float gap=Street13BoxGap(player,s.map,s.forward,s.length,s.width);
                if(gap<best.gap)best=new Street13Find{kind=2,gap=gap,slot=s};
            }
            // Cars left by the player, also where the kerbside list is not drawn.
            for(int i=0;i<street13Left.Count;i++){
                var s=street13Left[i];
                if((s.map-player).sqrMagnitude>36)continue;
                float gap=Street13BoxGap(player,s.map,s.forward,s.length,s.width);
                if(gap<best.gap)best=new Street13Find{kind=2,gap=gap,slot=s};
            }
            if(town.lots10!=null)foreach(var lot in town.lots10Near){
                if(lot.gone||(lot.map-player).sqrMagnitude>36)continue;
                float gap=Street13BoxGap(player,lot.map,lot.forward,lot.length,lot.width);
                if(gap<best.gap)best=new Street13Find{kind=3,gap=gap,lot=lot};
            }
            float near=best.gap;
            if(town.Street13MapCar(player,Valley.CarLength,Valley.CarWidth,ref near,out int type,out int paint,out var pose))
                best=new Street13Find{kind=4,gap=near,type=type,paint=paint,pose=pose};
            return best;
        }
        // Is a map-parked car closer than 'gap'? Its front is along the pose's z, as for every fleet car.
        internal static bool Street13Closer(Vector2 p,Matrix4x4 pose,float length,float width,ref float gap){
            var at=new Vector2(pose.m03,-pose.m23);
            if((at-p).sqrMagnitude>36)return false;
            float d=Street13BoxGap(p,at,new Vector2(pose.m02,-pose.m22).normalized,length,width);
            if(d>=gap)return false;
            gap=d;return true;
        }

        void Street13CarsTick(float dt){
            // Stepped out of a taken car (the stock F key did it).
            if(street13Other&&walking&&!bailRoll70&&!boltwoodParked)Street13Leave(parked,parkedHeading,parkFloor);
            street13Look-=dt;
            if(street13Look<=0){street13Look=.25f;street13CarNear=Feet13&&rooms19Room==null&&!TriumphDoor()&&!Lake27Door()&&(parked-player).sqrMagnitude>25&&!Near14(out _)&&Manual20Near(Street13Nearby());}
            // F on foot. The player's own car in reach has already taken the key: then we are no longer walking.
            if(bus30ExitFrame==Time.frameCount||aboard14)return;
            if(!Coop16Riding&&Feet13&&rooms19Room==null&&!TriumphDoor()&&!Lake27Door()&&street13WasWalking&&Tap(Key.F)&&!Board18Busy&&!Move10Busy&&!Move10Limp&&!Near14(out _)&&!Missions13Claims())Street13Take();
        }
        // The taken car, in place of the player's own body. After Pose: handed over before it, the car was
        // drawn where it stood one picture ago, behind a camera that had already moved on.
        Vector3 street13Drawn;Vector4 street13Lift;
        void Street13OtherSubmit(float dt){
            if(!street13On||!street13Other||walking&&!bailRoll70||aboard14||dt<=0)return;
            if(street13Outcome!=0)dt=0;
            street13Travel+=(bailRoll70?p1Along:speed)*dt;
            Street13BoxFit();
            var pose=Matrix4x4.TRS(car.position,car.rotation,Vector3.one);
            var motion=Tune18Motion(dt);street13Drawn=car.position;street13Lift=motion.lift;
            if(bus30Taken)return;
            Neighborhood.Motion18Give(in pose,in motion);
            Wreck127Submit(pose.GetPosition());
            town.passing.Add(new Neighborhood.PassingCar{type=street13Type,paint=street13Paint,cars128Id=cars128Taken,travel=street13Travel,braking=braking||footDrive21>0,pose=pose,lift=Upgrades20Body});
        }
        Overpasses.Deck Park126Deck(ParkedSlot slot){
            var at=slot.map;
            var deck=data.spans.At(at);
            if(deck==null)return null;
            // The car can face across the span. Its parked height identifies the road.
            float y=slot.pose.m13-.012f;
            return Mathf.Abs(y-deck.Height(deck.Along(at)))<Mathf.Abs(y-data.Height(at))?deck:null;
        }
        bool Street13Take(){
            if(dealerBlockedFrame78==Time.frameCount)return true;
            var found=Street13Nearby();
            if(found.kind==0)return false;
            long wreckKey=found.kind==1?Wreck31Traffic(found.car):Wreck31Park(found.kind==2?found.slot.map:
                found.kind==3?found.lot.map:new Vector2(found.pose.m03,-found.pose.m23));
            if(Wreck31Dead(wreckKey)){Tell("The engine is dead");return true;}
            Vector2 at;float facing;Overpasses.Deck deck;int type,paint;bool occupied=false;
            if(found.kind==1){
                var c=found.car;
                if(Coop16AskCar(c))return true;
                at=c.lane;facing=Heading(c.Facing);deck=c.deck;type=c.type;paint=c.color;occupied=!Life21Owner(c)&&!DriverOut23(c);
                if(c.crash8!=0)Crash8Release(c.crash8-1);
                for(int i=0;i<SolidCount;i++)if(solids[i]!=null&&solids[i].car==c){solids[i].car=null;solids[i].go.SetActive(false);}
                traffic.Remove(c);
            }else if(found.kind==2){
                var s=found.slot;
                at=s.map;facing=Heading(s.forward);type=s.type;paint=s.paint;
                if(coop16On)return Coop29Claim(found,at,facing,type,paint);
                deck=Park126Deck(s);
                Street13Unlist(s.map);
                for(int i=street13Left.Count-1;i>=0;i--)if(Coop16CarKey(street13Left[i].map)==Coop16CarKey(s.map))street13Left.RemoveAt(i);
                Street13Unsolid(s.map);
            }else if(found.kind==4){
                at=new Vector2(found.pose.m03,-found.pose.m23);facing=Heading(new Vector2(found.pose.m02,-found.pose.m22));
                deck=null;type=found.type;paint=found.paint;
                if(coop16On)return Coop29Claim(found,at,facing,type,paint);
                town.Street13RemoveMapCar(found.pose);
                Street13Unsolid(at);
            }else{
                var lot=found.lot;
                at=lot.map;facing=Heading(lot.forward);deck=null;type=lot.type;paint=lot.paint;
                if(coop16On)return Coop29Claim(found,at,facing,type,paint);
                Street13Unsolid(lot.map);
                lot.gone=true;town.lots10.gone.Add(lot.id);
                town.Lots10Hide316(lot);
            }
            var side=Direction(facing+Mathf.PI*.5f);
            bool resumeLoan=lent21>=0&&type==Rally21.Shown(lent21)&&wreckKey==Wreck31Park(loanAt21);
            if(lent21>=0&&!resumeLoan){lent21=-1;came21=false;cameBuild21=null;}
            Wreck31Move(wreckKey,resumeLoan?Wreck31Rally(Coop16Me):Wreck31Taken(Coop16Me));
            var thief127=player;
            Street13Enter(at,facing,deck,type,paint,found.kind==1?Cars128Traffic(found.car.uid):found.slot.cars128Id);
            bus30Taken=found.kind==1?found.car.manners22.job==Job22.Bus:found.kind==2&&found.slot.bus30;
            if(occupied){
                Street13Driver(at-side*1.9f,at,type==Cars18.Muscle);Drivers23Match(found.car.uid,type,at,facing,thief127);
                Street13Crime(Street13HeatTake,1,street13LastDriver);
                Tell("You took the car",2.5f);
            }else Tell(Pad16Hints.Either("{Forward} {Left} {ReverseDrop} {Right} Drive  /  {EnterExit} Step out","{Gas} Drive  /  {Move} Steer  /  {Board} Step out"),3);
            Physics.SyncTransforms();
            return true;
        }
        void Street13Enter(Vector2 at,float facing,Overpasses.Deck deck,int type,int paint,int cars128Id=0){
            cars128Taken=cars128Id!=0?cars128Id:Cars128Park(at);
            // Not seen doing it: the police are looking for the wrong car.
            if(street13Stars>0&&!street13Seen)street13Changed=true;
            if(walking)Street13KeepOwn();
            ParkPhysics();Move10LimpDrop();
            walking=onFootView=cruise=hood=false;
            player=lastPose=at;floor=deck;heading=bodyAngle=yaw=facing;speed=gaze=pitch=0;
            bus30Taken=false;
            street13Other=true;street13Type=type;street13Paint=paint;street13Travel=0;
            Upgrades20Entered(at,type,paint);
            Street13BoxFit();
            Navigate(target);
            Street13Watch();
        }
        // The taken car stays where it is. Own car back to being "the parked car".
        void Street13Leave(Vector2 at,float facing,Overpasses.Deck deck){
            // Walking away from a shared loan parks the reserved car, never the temporary body.
            bool loan=UsingLoan31;
            if(loan&&coop16On&&!reserved21){
                // There is no street grant for a temporary grid car.
                if(!coop16Client)Wreck31Forget(Wreck31Rally(Coop16Me));
                lent21=-1;came21=false;
                parked=street13OwnMap;parkedHeading=street13OwnHeading;parkFloor=street13OwnDeck;
                street13Other=bus30Taken=false;Street13Show();Street13BoxRestore();
                return;
            }
            if(reserved21){
                if(!coop16Client)Wreck31Forget(Wreck31Rally(Coop16Me));
                upgrades20Taken=cameBuild21;cameBuild21=null;bus30Taken=cameBus21;
                street13Type=cameShape21;street13Paint=camePaint21;cars128Taken=cars128Reserved;
                lent21=-1;reserved21=came21=false;
            }
            var slot=new ParkedSlot{cars128Id=cars128Taken,bus30=bus30Taken,map=at,forward=Direction(facing),type=street13Type,paint=street13Paint,roll=0,
                length=Valley.CarLength[street13Type],width=Valley.CarWidth[street13Type],
                pose=Matrix4x4.TRS(data.spans.Position(at,deck,.012f),data.spans.Rotation(at,facing,deck),Vector3.one)};
            if(coop16On)Coop29ReturnCar(at,facing,Coop29Paint(slot.type,slot.paint,slot.bus30),slot.pose.m13-data.Height(at));
            else{
                Wreck31Move(loan?Wreck31Rally(Coop16Me):Wreck31Taken(Coop16Me),Wreck31Park(at));
                if(street13Left.Count>=12){
                    int oldest=0;while(oldest<street13Left.Count&&Upgrades20Keeps(street13Left[oldest].map))oldest++;
                    if(oldest<street13Left.Count){Street13Unlist(street13Left[oldest].map);street13Left.RemoveAt(oldest);}
                }
                street13Left.Add(slot);Coop29List(slot);
            }
            parked=street13OwnMap;parkedHeading=street13OwnHeading;parkFloor=street13OwnDeck;
            street13Other=bus30Taken=false;
            if(loan&&lent21>=0)loanAt21=at;
            Upgrades20Left(at,facing);
            Street13Show();
            if(MissionBus56)Street13BoxFit();else Street13BoxRestore();
        }
        void Coop29List(ParkedSlot slot){
            var key=WorldData.Cell(slot.map);
            if(!parkedCells.TryGetValue(key,out var list))parkedCells[key]=list=new List<ParkedSlot>();
            list.Add(slot);parkedNear.Add(slot);
        }
        void Street13Unlist(Vector2 at){
            RareTaken78(at);
            if(parkedCells.TryGetValue(WorldData.Cell(at),out var list))
                for(int i=list.Count-1;i>=0;i--)if(Coop16CarKey(list[i].map)==Coop16CarKey(at))list.RemoveAt(i);
            for(int i=parkedNear.Count-1;i>=0;i--)if(Coop16CarKey(parkedNear[i].map)==Coop16CarKey(at))parkedNear.RemoveAt(i);
            town?.KerbRemove316(at);
        }
        // Its static box, as in Lots10Watch.
        void Street13Unsolid(Vector2 at){
            if(solid8==null)return;
            Solid8Shape shape=null;
            int found=solid8.Query(at,.5f,solid8Found);
            for(int i=0;i<found;i++)if(solid8Found[i].source==Solid8Source.Car&&Coop16CarKey(solid8Found[i].c)==Coop16CarKey(at)){shape=solid8Found[i];break;}
            if(shape==null)return;
            if(shape.slot>=0&&shape.slot<solid8Pool[0].Count&&solid8Pool[0][shape.slot].shape==shape)Solid8Release(solid8Pool[0][shape.slot],0);
            solid8.Kill(shape);
        }

        // ---- where the player's own car is while they are in another
        Vector2 street13OwnMap;float street13OwnHeading;Overpasses.Deck street13OwnDeck;
        // Called before Street13Enter changes anything: on foot, "parked" is always the own car.
        void Street13KeepOwn(){street13OwnMap=parked;street13OwnHeading=parkedHeading;street13OwnDeck=parkFloor;}

        void Street13SaveOwnCar(Valley.Store store){
            store.SetBool("street13.away",street13Other&&!walking);
            if(!street13Other)return;
            store.SetFloat("street13.ownx",street13OwnMap.x);store.SetFloat("street13.owny",street13OwnMap.y);
            store.SetFloat("street13.ownh",street13OwnHeading);
        }
        // Quit at the wheel of a taken car: start on foot there, own car where it was.
        void Street13LoadOwnCar(Valley.Store store){
            var own=new Vector2(store.GetFloat("street13.ownx",parked.x),store.GetFloat("street13.owny",parked.y));
            walking=true;speed=0;
            parked=own;parkedHeading=store.GetFloat("street13.ownh",parkedHeading);
            parkFloor=data.spans.Enter(own,Direction(parkedHeading));
            Upgrades20Aside();
            Pose(1);
            street13WasWalking=true;
        }

        // ---- looks and size
        void Street13HideOwnCar(){
            if(!street13Other||walking||street13Veiled!=null||car==null)return;
            // After the first posed frame: the seated driver is a child of the car by then.
            street13Veiled=car.GetComponentsInChildren<Renderer>(true);
            // They stay in sight, on this car's own seat (Tune18.cs).
            foreach(var r in street13Veiled)if(!r.transform.IsChildOf(driver))r.forceRenderingOff=true;
        }
        void Street13Show(){
            if(street13Veiled==null)return;
            // The loan still owns the hidden body after the street car is parked.
            foreach(var r in street13Veiled)if(r!=null)
                r.forceRenderingOff=missions13Lent&&missions13Hidden.Contains(r)&&(!MissionBus56||!r.transform.IsChildOf(driver));
            street13Veiled=null;
        }
        void Street13BoxFit(){
            if(chassis==null)return;
            var box=chassis.GetComponent<BoxCollider>();
            if(Deform124Fitted(box))return;
            var size=new Vector3(Valley.CarWidth[DrivenShape56],.76f,Valley.CarLength[DrivenShape56]);
            if(box.size==size&&box.center==new Vector3(0,.64f,0))return;
            // Whatever it is now is the own car's (B may have swapped bodies), unless that is put aside already.
            if(!street13BoxKept){street13BoxSize=box.size;street13BoxCentre=box.center;street13BoxKept=true;}
            box.size=size;box.center=new Vector3(0,.64f,0);
        }
        void Street13BoxRestore(){
            if(!street13BoxKept||chassis==null)return;
            var box=chassis.GetComponent<BoxCollider>();
            box.size=street13BoxSize;box.center=street13BoxCentre;street13BoxKept=false;
        }

    }
}
