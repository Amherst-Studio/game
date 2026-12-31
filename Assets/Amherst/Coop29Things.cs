using System;
using System.Collections.Generic;
using UnityEngine;
using Amherst.Net16;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Ordered by creation time. Only the authority allocates numbers. Zero means no grant.
        readonly Coop29Item[] coop29Things=new Coop29Item[256];
        int coop29Count,coop29Number;
        readonly HashSet<Vector2Int> coop29Kerb=new HashSet<Vector2Int>();
        readonly Coop29Thing coop29Batch=new Coop29Thing{items=new Coop29Item[58]};
        readonly List<ParkedSlot> coop29PrivateCars=new List<ParkedSlot>();
        readonly HashSet<int> coop29PrivateLots=new HashSet<int>();
        readonly List<Gone30> coop29PrivatePosts=new();
        readonly HashSet<long> coop29PrivateBreaks=new HashSet<long>();
        readonly Coop29Item[] coop29Loans=new Coop29Item[Net16Session.MaxPeers];
        // Only a newly created garage car accepts one save from its owner.
        readonly Coop29Item[] coop29Imports=new Coop29Item[Net16Session.MaxPeers];
        readonly Coop29Item[] coop29Picks=new Coop29Item[Net16Session.MaxPeers];
        readonly int[] coop29HeldCar=new int[Net16Session.MaxPeers];
        internal static int Cars128Park(Vector2 p){
            int x=Mathf.RoundToInt(p.x*100),y=Mathf.RoundToInt(p.y*100);
            // Adjacent blocks cannot alias. Keep the positive keys for moving traffic.
            return unchecked((x+46341*y)|int.MinValue);
        }
        static Vector2 Coop29At(in Coop29Item t)=>new Vector2(t.x,t.y);
        // Appearance 12 is reserved only for the shuttle on the box truck chassis.
        // Decode it before using the normal 0..11 fleet paint palette.
        const int Bus30Appearance=Cars18.BoxTruck|(12<<8);
        static int Coop29Paint(int type,int paint,bool bus=false)=>bus&&type==Cars18.BoxTruck?
            Bus30Appearance:type|((paint%12+12)%12)<<8;
        static int Coop29Colour(int data)=>data==Bus30Appearance?6:data>>8;
        static bool Coop29Fleet(int data)=>data==Bus30Appearance||data>=0&&(data&255)<Cars18.Loaded&&(data>>8)<12;
        // Paints 12 through 15 were unused. Keep all 192 original pairs at their old codes.
        static int Cars124Code(int type,int paint)=>type<16?type|(paint<<4):192+(type-16)*12+paint;
        static int Cars124Appearance(int code){
            int pair=code&255;
            return pair<192?Coop29Paint(pair&15,pair>>4):Coop29Paint(16+(pair-192)/12,(pair-192)%12);
        }
        static bool Coop29Car(in Coop29Item t)=>t.kind==1||t.kind==2&&Coop29Fleet(t.data);
        int Coop29Index(int number){
            for(int i=0;i<coop29Count;i++)if(coop29Things[i].number==number)return i;
            return -1;
        }
        int Coop29Find(int kind,Vector2 at){
            for(int i=0;i<coop29Count;i++){
                ref var t=ref coop29Things[i];
                if(kind==0?!Coop29Car(t):t.kind!=kind)continue;
                if(kind==4?(Coop29At(t)-at).sqrMagnitude<.01f:Coop16CarKey(Coop29At(t))==Coop16CarKey(at))return i;
            }
            return -1;
        }
        // Each grant needs one slot when its driver gets out.
        int CarSpace124(){
            int free=coop29Things.Length-coop29Count;
            foreach(int held in coop29HeldCar)if(held!=0)free--;
            return free;
        }
        bool Coop29Room(){
            if(CarSpace124()>0)return true;
            for(int pass=0;pass<2;pass++)for(int i=0;i<coop29Count;i++){
                var t=coop29Things[i];
                if(pass==0?t.kind==3||t.kind==4&&!Coop29Post(t.data):
                    (t.kind==8||t.kind==9||t.garage==0&&Coop29Car(t))&&Coop16Nearest2(Coop29At(t))>350*350){
                    Coop29ThingGone(t.number);return true;
                }
            }
            return false;
        }
        partial void Coop29ReadThings(ref Coop29Item[] items,ref int count){
            items=coop29Things;count=coop29Count;
        }
        partial void Coop29AddDrop(in Coop29Item item,ref int number){
            number=Coop29ThingAdd(item.kind,Coop29At(item),item.lift,item.yaw,item.data);
        }
        partial void Coop29ExpireDrop(int number)=>Coop29ThingGone(number);
        int Coop29ThingAdd(int kind,Vector2 at,float lift,float yaw,int data,int build=0,int garage=0,int cars128Id=0){
            if(!Coop29Host||kind<1||kind==6||kind>9||!Coop29Room())return 0;
            do{coop29Number=coop29Number%65535+1;}while(Coop29Index(coop29Number)>=0);
            var t=new Coop29Item{cars128Id=cars128Id,number=coop29Number,kind=kind,x=at.x,y=at.y,lift=lift,yaw=Coop29Yaw(yaw),data=data&65535,build=build,garage=garage};
            Coop29Put(t);return t.number;
        }
        void Coop29Put(Coop29Item t,bool impact76=true){
            int i=Coop29Index(t.number);
            if(i<0){
                if(coop29Count>=coop29Things.Length)return;
                i=coop29Count++;
            }else Coop29Apply(coop29Things[i],false);
            coop29Things[i]=t;Coop29Apply(t,true,impact76);
            if(Coop29Host){coop29Batch.items[0]=t;Coop29Publish(0,1);}
        }
        void Coop29ThingGone(int number){
            int i=Coop29Index(number);if(i<0)return;
            var t=coop29Things[i];
            Coop29Apply(t,false);
            --coop29Count;
            Array.Copy(coop29Things,i+1,coop29Things,i,coop29Count-i);
            if(Coop29Host){coop29Batch.items[0]=t;Coop29Publish(1,1);}
        }
        void Coop29Publish(int op,int count,int to=-1){
            var batch=coop29Batch;batch.op=op;batch.n=count;
            var w=Coop16Begin16(C29Thing);batch.Write(w);
            if(to<0)Coop16Send(w);else coop16.Send(to,w.Data,w.Length,true);
        }
        partial void Coop29HearThing(in Coop29Thing thing){
            if(thing.op==2)while(coop29Count>0)Coop29ThingGone(coop29Things[0].number);
            for(int i=0;i<thing.n;i++){
                var t=thing.items[i];
                if(thing.op==1)Coop29ThingGone(t.number);else Coop29Put(t,thing.op==0);
            }
#if AMHERST_TESTS
            if(thing.op==2||thing.op==3)Coop29CheckReplay();
#endif
        }
        void Coop29Apply(in Coop29Item t,bool add,bool impact76=false){
            Vector2 at=Coop29At(t);
            if(Coop29Car(t)){
                if(add){
                    int type=t.data&255;
                    Coop29ParkBuild(t);
                    var slot=new ParkedSlot{cars128Id=t.cars128Id,garage=t.garage,build=t.build,map=at,forward=Direction(t.yaw),type=type,paint=Coop29Colour(t.data),bus30=t.data==Bus30Appearance,
                        length=Valley.CarLength[type],width=Valley.CarWidth[type],
                        pose=Matrix4x4.TRS(data.World(at,t.lift),data.Orientation(at,t.yaw),Vector3.one)};
                    street13Left.Add(slot);
                }else{
                    for(int i=street13Left.Count-1;i>=0;i--)if(Coop16CarKey(street13Left[i].map)==Coop16CarKey(at))street13Left.RemoveAt(i);
                    Coop29Unpark(at);
                }
            }else if(t.kind==2)Coop29ApplyMount(t,add);
            else if(t.kind==8){
                if(add){coop29Kerb.Add(Coop16CarKey(at));Coop29Unpark(at);}
                else coop29Kerb.Remove(Coop16CarKey(at));
            }
            else if(t.kind==9){
                town.Coop29Lot(at,t.data,add||coop29PrivateLots.Contains(t.data));
                if(add)Street13Unsolid(at);
            }else if(t.kind==4){
                if(Coop29Post(t.data))Coop29ApplyPost(t,add);
                else Coop29Broken(t,add,impact76);
            }
        }
        void Coop29Unpark(Vector2 at){
            for(int i=parkedNear.Count-1;i>=0;i--)if(Coop16CarKey(parkedNear[i].map)==Coop16CarKey(at))parkedNear.RemoveAt(i);
            town?.KerbHide316(at);
            Street13Unsolid(at);
        }
        partial void Coop29SeenBegin(bool client){
            RareClear78();
            coop29Count=coop29Number=0;
            coop29PrivateCars.Clear();coop29PrivateLots.Clear();coop29PrivateBreaks.Clear();
            if(client){
                town.Coop29KeepMap();coop29PrivateCars.AddRange(street13Left);
                if(town.lots10!=null)coop29PrivateLots.UnionWith(town.lots10.gone);
                // A visitor's own broken hydrant must not override the host's street.
                coop29PrivatePosts.AddRange(gone30);
                for(int i=gone30.Count-1;i>=0;i--)Stand30(i);
                if(solid8!=null)coop29PrivateBreaks.UnionWith(solid8.broken);
            }
            for(int i=street13Left.Count-1;i>=0;i--)Street13Unlist(street13Left[i].map);
            if(!client)coop29PrivateCars.AddRange(street13Left);
            street13Left.Clear();
            // Keep private positions out of parkedCells until the session ends.
            // Publish even saved cars whose cell has not streamed in yet.
            upgrades20Waiting.Clear();
            upgrades20Placed=true;
            var cars=Upgrades20Cars;
            for(int i=0;i<cars.Count;i++){
                var c=cars[i];if(c.own>=0||!Coop29Fleet(Coop29Paint(c.type,c.paint)))continue;
                var at=new Vector2(c.x,c.y);
                float lift=.012f;
                for(int j=coop29PrivateCars.Count-1;j>=0;j--){
                    var slot=coop29PrivateCars[j];
                    if(slot.type!=c.type||slot.paint!=c.paint||(slot.map-at).sqrMagnitude>=.01f)continue;
                    lift=slot.pose.m13-data.Height(slot.map);coop29PrivateCars.RemoveAt(j);break;
                }
                if(c==upgrades20Taken&&street13Other){
                    if(client)Coop29OfferCar(c,true);
                    else coop29Loans[Coop16Me]=new Coop29Item{cars128Id=cars128Taken,build=Coop29Pack(c),garage=Coop29Garage(c)};
                    continue;
                }
                if(client)Coop29OfferCar(c);
                else Coop29ThingAdd(1,at,lift,c.heading,Coop29Paint(c.type,c.paint),Coop29Pack(c),Coop29Garage(c),c.cars128Id);
            }
            if(!client){
                foreach(var slot in coop29PrivateCars)
                    Coop29ThingAdd(1,slot.map,slot.pose.m13-data.Height(slot.map),Heading(slot.forward),Coop29Paint(slot.type,slot.paint,slot.bus30),cars128Id:slot.cars128Id);
                coop29PrivateCars.Clear();
                foreach(var post in gone30)
                    Coop29ThingAdd(4,post.map,-Post30WaterLeft(post),0,(int)post.source|(post.give<<8));
            }
            Coop29StartMounts(client);
        }
        readonly uint[] coop29GarageOwners=new uint[Net16Session.MaxPeers];
        partial void Coop29SeenJoined(int seat){
            // A reconnect retains the same garage. Reusing a seat for someone else
            // leaves the old cars in the session, without making their parts saleable.
            uint who=coop16.Peers[seat].who;
            if(who==0||coop29GarageOwners[seat]!=who){
                Coop29DetachGarage(seat);
                Wreck31ReleaseSeat(seat);
            }
            coop29GarageOwners[seat]=who;
            int first=0;
            do{
                int n=Math.Min(39,coop29Count-first); // A car uses up to 25 bytes.
                Array.Copy(coop29Things,first,coop29Batch.items,0,n);
                // A snapshot carries seconds of water left, never a second impact.
                for(int i=0;i<n;i++){
                    ref var t=ref coop29Batch.items[i];
                    if(t.kind!=4||!Coop29Post(t.data))continue;
                    t.lift=0;
                    foreach(var post in gone30)if(post.key==Key30(Coop29At(t),(Solid8Source)(t.data&255))){
                        t.lift=-Post30WaterLeft(post);break;
                    }
                }
                Coop29Publish(first==0?2:3,n,seat);first+=n;
            }while(first<coop29Count);
            for(int i=0;i<coop16Guests.Length;i++)if(coop29Dressed[i])Coop29SendLook(coop29Looks[i],seat);
        }
        partial void Coop29SeenGone(int seat){
            Wreck128Left(seat);
            var g=coop16Guests[seat];
            var pending=coop29Imports[seat];
            coop29Imports[seat]=default;
            if(pending.garage!=0){
                // An unfinished offer must be imported again on reconnect.
                int i=Coop29Index(pending.number);
                if(i>=0&&coop29Things[i].garage==pending.garage)Coop29ThingGone(pending.number);
                if(pending.number==0&&coop29Loans[seat].garage==pending.garage)coop29HeldCar[seat]=0;
            }
            int held=coop29HeldCar[seat];coop29HeldCar[seat]=0;
            var loan=coop29Loans[seat];
            if(held!=0&&g.heard&&Coop29Find(0,g.map)<0&&
               Coop29ThingAdd(1,g.map,.012f,g.heading,held-1,loan.build,loan.garage,loan.cars128Id)!=0){
                Wreck31Move(Wreck31Taken(seat),Wreck31Park(g.map));
            }else if(held!=0&&loan.kind==1&&Coop29Find(0,Coop29At(loan))<0&&Coop29RestorePickup(loan))
                Wreck31Move(Wreck31Taken(seat),Wreck31Park(Coop29At(loan)));
            Wreck31Reuse(Wreck31Taken(seat));Wreck31Reuse(Wreck31Phone(seat));
            coop29Loans[seat]=coop29Picks[seat]=default;
            Coop29ReleaseMounts(seat,g);
        }
        void Coop29DetachGarage(int seat){
            for(int j=0;j<coop29Count;j++){
                var car=coop29Things[j];
                if(car.garage!=0&&car.garage>>13==seat){car.garage=65535;Coop29Put(car);}
            }
            for(int j=0;j<coop29Loans.Length;j++)
                if(coop29Loans[j].garage!=0&&coop29Loans[j].garage>>13==seat)coop29Loans[j].garage=65535;
        }
        partial void Coop29SeenEnd(bool guest){
            parking128Retry=null;
            if(!guest)RareClear78();
            if(guest){
                for(int i=0;i<coop29Count;i++)Coop29Apply(coop29Things[i],false);
                street13Left.Clear();street13Left.AddRange(coop29PrivateCars);
                town.Coop29RestoreMap();
                Post30Timeout(true);
                foreach(var post in coop29PrivatePosts){
                    Coop29ApplyPost(new Coop29Item{x=post.map.x,y=post.map.y,lift=-Post30WaterLeft(post),
                        data=(int)post.source|(post.give<<8)},true);
                    if(gone30.Count>0&&gone30[^1].key==post.key)gone30[^1].away=post.away;
                }
                coop29PrivatePosts.Clear();
            }else{
                for(int i=0;i<coop29Count;i++)if(coop29Things[i].kind==8)Street13Unlist(Coop29At(coop29Things[i]));
            }
            // Restore just this player's kept cars at their latest locations, including new purchases.
            street13Left.RemoveAll(slot=>slot.garage!=0);
            foreach(var slot in street13Left)Coop29List(slot);
            upgrades20Placed=false;
            Upgrades20Place();
            coop29Count=0;coop29PrivateCars.Clear();coop29PrivateLots.Clear();coop29PrivateBreaks.Clear();
            Array.Clear(coop29Dressed,0,coop29Dressed.Length);
            Array.Clear(coop29Loans,0,coop29Loans.Length);Array.Clear(coop29Picks,0,coop29Picks.Length);
            Array.Clear(coop29HeldCar,0,coop29HeldCar.Length);
            coop29Kerb.Clear();coop29Returns.Clear();carRetry124=0;Coop29StopMounts(guest);Coop29ClearVisuals();
        }
        partial void Coop29SeenTick(float dt){
            Coop29RefreshBoxes();
            if(coop16ServerOn)return;
            Coop29UpdateLook();Coop29Flights(dt);Coop29FlushReturns();
            if(parking128Retry!=null&&Coop16Now>=parking128Next)Parking128Retry();
        }

        Action<bool,int> parking128Retry;
        double parking128Next,parking128Until;
        Vector2 parking128At;
        int parking128Code;
        void Parking128Retry(){
            var reply=parking128Retry;
            parking128Retry=null;
            if(!Feet13||Move10Limp||street13Outcome!=0||coop16Asked>=0||coop29Pending[Coop29TakeCar].open||
                Coop16Riding||aboard14||rooms19Room!=null||Lake27Mounted||Move10Busy||(player-parking128At).sqrMagnitude>64)return;
            if(Coop16Now>=parking128Until){Tell("Could not reach that car",2);return;}
            // Use a fresh sequence because the host remembers each reply.
            if(!Coop29Ask(Coop29TakeCar,4,parking128Code,parking128At,0,reply)){
                parking128Retry=reply;parking128Next=Coop16Now+.2;
            }
        }

        // Only the host determines the appearance of the claimed car.
        // The full lot id (or a numbered left car) travels in value.
        static int Coop29CarCode(int type,int paint,float yaw)=>
            Cars124Code(type,(paint%12+12)%12)|((Mathf.RoundToInt(yaw*128/Mathf.PI)&255)<<8);
        static float Coop29CarYaw(int code)=>(code>>8)*(Mathf.PI/128);
        bool Coop29Claim(Street13Find found,Vector2 at,float yaw,int type,int paint){
            if(coop16Asked>=0)return true;
            if(coop29Pending[Coop29TakeCar].open){
                Coop29Ask(Coop29TakeCar,0,0,default,0,null);return true;
            }
            int i=Coop29Find(0,at);
            int kind=i>=0?1:found.kind==3?9:found.kind==4?4:8;
            int garage=i>=0?coop29Things[i].garage:0;
            int cars128Id=i>=0?coop29Things[i].cars128Id:found.slot.cars128Id;
            int value=i>=0?coop29Things[i].number:kind==9?found.lot.id:kind==8?found.slot.roadKey:0;
            parking128Retry=null;
            int code=Coop29CarCode(type,paint,yaw);
            if(kind==4)parking128Until=Coop16Now+8;
            Action<bool,int> reply=null;
            reply=(yes,result)=>{
                if(!yes&&kind==4&&result==Parking128Wait){
                    parking128At=at;parking128Code=code;parking128Retry=reply;parking128Next=Coop16Now+.2;
                    return;
                }
                if(!yes){Tell("That car is gone",2);return;}
                if(Coop16Riding||aboard14||rooms19Room!=null||Lake27Mounted||Move10Busy||(player-at).sqrMagnitude>64){
                    Coop29ReturnCar(at,yaw,result&65535);return;
                }
                Street13Enter(at,yaw,found.kind==2?Park126Deck(found.slot):data.spans.Enter(at,Direction(yaw)),result&255,Coop29Colour(result&65535),cars128Id);
                // Only the garage owner uses a saved record. Everyone else fits a session copy.
                var saved=Coop29LocalCar(garage,result&65535);
                upgrades20Taken=saved??Coop29Unpack(result>>16,street13Type,street13Paint);
                Upgrades20Refit();
                bus30Taken=(result&65535)==Bus30Appearance;
                Physics.SyncTransforms();
            };
            Coop29Ask(Coop29TakeCar,kind,code,at,value,reply);
            return true;
        }
        bool Coop29MapAt(Vector2 at,out Vector2 centre,out int paint){
            centre=default;paint=0;
            float gap=.1f;
            if(!town.Street13MapCar(at,Valley.CarLength,Valley.CarWidth,ref gap,out var type,out var colour,out var pose))return false;
            centre=new Vector2(pose.m03,-pose.m23);
            if(Coop16CarKey(centre)!=Coop16CarKey(at)||coop16MapCars.Contains(Coop16CarKey(centre)))return false;
            paint=Coop29Paint(type,colour);return true;
        }
        partial void Wreck128Left(int seat);
        partial void Garage128Confirm(int seat,in Coop29Item item);
        const int Parking128Wait=-2;
        partial void Parking128Fetch(Vector2 at,ref bool ready,ref Vector2 centre,ref int type,ref int colour);
        bool Parking128Claim(in Coop29Request q,Vector2 at,out Vector2 centre,out int paint,ref int value){
            centre=default;paint=0;
            var key=Coop16CarKey(at);
            if(coop16MapCars.Contains(key)||Coop29Find(0,at)>=0)return false;
            if(Coop29MapAt(at,out centre,out paint))return true;
            if(q.sub!=Coop29TakeCar)return false;
            bool ready=true;int type=-1,colour=0;
            Parking128Fetch(at,ref ready,ref centre,ref type,ref colour);
            if(!ready){value=Parking128Wait;return false;}
            if((uint)type>=Cars18.Loaded||Coop16CarKey(centre)!=key)return false;
            paint=Coop29Paint(type,colour);return true;
        }
        readonly List<ParkedSlot> coop29Candidate=new List<ParkedSlot>(1);
        bool Coop29KerbAt(Vector2 at,out ParkedSlot found,int roadKey=0){
            found=default;
            var key=Coop16CarKey(at);
            if(coop29Kerb.Contains(key)||Coop29Find(0,at)>=0)return false;
            var cell=WorldData.Cell(at);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                if(!parkedCells.TryGetValue(cell+new Vector2Int(x,y),out var slots))continue;
                foreach(var slot in slots)if(Coop16CarKey(slot.map)==key){found=slot;return true;}
            }
            if(roadKey==0&&Rally21.CarsReady){
                for(int y=0;y<yard21.Length;y++)for(int b=0;b<3;b++){
                    var p=Bay21At(y,b);
                    if(Coop16CarKey(p)!=key)continue;
                    found=Slot21(p,WorldData.Heading(yard21[y].face),Rally21.Pippin+b,0);return true;
                }
            }
            if(roadKey<=0||roadKey>data.roads.Length)return false;
            coop29Candidate.Clear();
            var build=ParkedBuild(cell,coop29Candidate,roadKey-1,at);
            while(build.MoveNext()){}
            if(coop29Candidate.Count==0)return false;
            found=coop29Candidate[0];return true;
        }
        bool Coop29StandingAt(Vector2 at,out Vector2 centre){
            int i=Coop29Find(0,at);
            if(i>=0){centre=Coop29At(coop29Things[i]);return true;}
            if(Coop29KerbAt(at,out var slot)){centre=slot.map;return true;}
            foreach(var car in town.lots10Near)if(!car.gone&&Coop16CarKey(car.map)==Coop16CarKey(at)){centre=car.map;return true;}
            return Coop29MapAt(at,out centre,out _);
        }
        bool Coop29RemoveStanding(in Coop29Request q,Vector2 at,out int paint,out Coop29Item car,ref int value){
            paint=0;car=default;
            if(q.kind==(q.sub==Coop29TakeCar?1:2)){
                int i=Coop29Index(q.value);
                if(i<0||!Coop29Car(coop29Things[i])||Coop16CarKey(Coop29At(coop29Things[i]))!=Coop16CarKey(at))return false;
                // The grant and its saved damage are one round trip apart.
                int owner=coop29Things[i].garage>>13;
                if(owner>0&&owner<coop29Imports.Length&&coop29Imports[owner].number==q.value)return false;
                car=coop29Things[i];paint=car.data;Coop29ThingGone(q.value);return true;
            }
            if(q.kind==4){
                if(!Parking128Claim(q,at,out var centre,out paint,ref value))return false;
                Coop16TookMap(new Vector3(centre.x,0,-centre.y));return true;
            }
            if(q.kind==8){
                if(!Coop29KerbAt(at,out var slot,q.value))return false;
                paint=Coop29Paint(slot.type,slot.paint);
                return Coop29ThingAdd(8,slot.map,0,0,0)!=0;
            }
            return q.kind==9&&town.Coop29LotExists(at,q.value,out paint)&&Coop29ThingAdd(9,at,0,0,q.value)!=0;
        }
        partial void Coop29AskSeen(in Coop29Request request,ref bool yes,ref int value){
            if(!Coop29Host||!Coop29PlayerSeat(request.seat))return;
            var q=request;int seat=q.seat;var g=coop16Guests[seat];
            // Reliable garage offers can precede the first unreliable movement update.
            if(seat!=Coop16Me&&(!g.here||!g.heard)&&!(q.sub==Coop29LeaveCar&&q.kind==3))return;
            var at=new Vector2(q.x,q.y);var here=seat==Coop16Me?Coop29Home:g.map;
            float distance=(at-here).sqrMagnitude;
            if(q.sub==Coop29LeaveCar&&(q.kind==5||q.kind==7)){
                yes=Coop29KeeperDrop(q);return;
            }
            if(q.sub==Coop29LeaveCar&&q.kind==0){
                ref var picked=ref coop29Picks[seat];
                if(picked.number==0||picked.number!=q.index)return;
                yes=Coop29RestorePickup(picked);if(yes)picked=default;return;
            }
            if(q.sub==Coop29Pickup){
                int i=Coop29Index(q.index);
                if(i<0||distance>25)return;
                var t=coop29Things[i];
                if((t.kind!=5&&t.kind!=7)||t.kind!=q.kind||(at-Coop29At(t)).sqrMagnitude>.01f)return;
                coop29Picks[seat]=t;value=t.data;Coop29ThingGone(t.number);yes=true;return;
            }
            if(q.sub==Coop29Tyre||q.sub==Coop29Break){
                if(distance>(q.sub==Coop29Tyre?5*5:25*25))return;
                if(q.sub==Coop29Break){
                    var shape=Coop29Breakable(at,q.value);
                    if(shape==null)Coop29RemoteBin(q,at,distance,ref yes);
                    else if(shape.give==Give30None&&Coop29Find(4,shape.c)<0)
                        yes=Coop29ThingAdd(4,shape.c,0,(short)q.index*.0001f,(int)shape.source)!=0;
                    return;
                }
                if(!Coop29StandingAt(at,out var centre)){
                    if((q.value&15)!=0&&((seat==Coop16Me&&walking&&(parked-at).sqrMagnitude<.04f)||
                       (seat!=Coop16Me&&(coop16Guests[seat].parkedMap-at).sqrMagnitude<.04f))){
                        Wreck31Slash(at,q.value);yes=true;
                    }
                    return;
                }
                Wreck31Slash(centre,q.value);
                int i=Coop29Find(3,centre);
                if(i<0)yes=Coop29ThingAdd(3,centre,0,0,q.value)!=0;
                else{
                    var t=coop29Things[i];
                    if((t.data|q.value)!=t.data){t.data|=q.value;Coop29Put(t);}
                    yes=true;
                }
                return;
            }
            // LeaveCar 3 publishes a kept car, 6 fits a numbered standing car.
            // A garage id is a session seat and a stable local number. Only its owner
            // can change a build. A car in use has no standing number and cannot be sold.
            if(q.sub==Coop29LeaveCar&&(q.kind==3||q.kind==6)){
                if(coop29Imports[seat].garage!=0)return;
                int garage=q.value&65535,build=(q.value>>16)&32767;
                if((garage>>13)!=seat||(garage&8191)==0||(uint)build>=Coop29Item.BuildCount)return;
                int existing=-1;
                for(int j=0;j<coop29Count;j++)if(coop29Things[j].garage==garage)existing=j;
                for(int j=0;j<coop29Loans.Length;j++)if(coop29Loans[j].garage==garage)return;
                if(q.kind==3){
                    int paint=Cars124Appearance(q.index);
                    if(!Coop29Fleet(paint))return;
                    if(q.value<0&&(coop29Loans[seat].kind!=0||(g.heard||coop29HeldCar[seat]!=0)&&coop29HeldCar[seat]!=paint+1))return;
                    if(existing>=0){
                        var saved=coop29Things[existing];
                        if(saved.data!=paint)return;
                        if(q.value>=0){Garage128Confirm(seat,saved);yes=true;value=garage;return;}
                        // The offer can name an old parking spot now occupied by another car.
                        at=Coop29At(saved);
                        Wreck31Move(Wreck31Park(at),Wreck31Taken(seat));
                        Coop29ThingGone(saved.number);
                    }
                    if(q.value<0){ // joining at the wheel of a kept car
                        coop29Loans[seat]=new Coop29Item{cars128Id=q.cars128Id,kind=1,data=paint,x=at.x,y=at.y,lift=.012f,yaw=Coop29CarYaw(q.index),build=build,garage=garage};
                        if(existing<0&&seat!=Coop16Me)coop29Imports[seat]=coop29Loans[seat];
                        else if(existing>=0){Garage128Confirm(seat,coop29Loans[seat]);value=garage;}
                        coop29HeldCar[seat]=paint+1;yes=true;return;
                    }
                    if(Coop29StandingAt(at,out _))return;
                    int number=Coop29ThingAdd(1,at,.012f,Coop29CarYaw(q.index),paint,build,garage,q.cars128Id);
                    yes=number!=0;
                    if(yes&&seat!=Coop16Me)coop29Imports[seat]=coop29Things[Coop29Index(number)];
                }else{
                    int j=Coop29Index(q.index);
                    if(j<0||!Coop29Car(coop29Things[j])||existing>=0&&existing!=j)return;
                    var t=coop29Things[j];
                    if(t.garage!=garage&&(t.garage!=0||distance>100*100))return;
                    if((Coop29At(t)-at).sqrMagnitude>.01f)return;
                    t.garage=garage;t.build=build;Coop29Put(t);yes=true;
                }
                return;
            }
            if(q.kind>=10){Coop29MountAsk(q,at,distance,ref yes,ref value);return;}
            if(q.sub==Coop29LeaveCar&&q.kind==1){
                if(coop29Imports[seat].garage!=0&&coop29Imports[seat].number==0)return;
                int carData=coop29HeldCar[seat]-1;
                if(carData<0&&seat==Coop16Me)carData=q.value&65535;
                if(carData<0||carData!=(q.value&65535))return;
                float lift=(q.value>>16)*.01f;
                if(distance>225&&(Coop29At(coop29Loans[seat])-at).sqrMagnitude>1&&!Coop29LoanSpot(at)){
                    // The reliable exit can overtake the first pose after a grid move.
                    // Only surrender an existing grant, at the host's known position.
                    if(coop29HeldCar[seat]==0)return;
                    at=here;lift=.012f;
                }
                int held=coop29HeldCar[seat];coop29HeldCar[seat]=0;
                yes=Coop29ThingAdd(1,at,lift,(short)q.index*.0001f,carData,coop29Loans[seat].build,coop29Loans[seat].garage,coop29Loans[seat].cars128Id)!=0;
                if(!yes){coop29HeldCar[seat]=held;value=-1;return;}
                Wreck31Move(Wreck31Taken(seat),Wreck31Park(at));coop29Loans[seat]=default;return;
            }
            if(distance>81||Wreck31Dead(Wreck31Park(at)))return;
            if(q.sub==Coop29TakeCar){
                // Numbered cars free their own slot. A curb or lot also needs a removal marker.
                if(q.kind!=1&&CarSpace124()<(q.kind==4?1:2))return;
                if(coop29HeldCar[seat]!=0||!Coop29RemoveStanding(q,at,out int appearance,out var car,ref value))return;
                Wreck31Move(Wreck31Park(at),Wreck31Taken(seat));
                coop29Loans[seat]=car.number!=0?car:new Coop29Item{kind=1,x=at.x,y=at.y,lift=.012f,yaw=Coop29CarYaw(q.index),data=appearance};
                coop29Loans[seat].kind=1;
                if(coop29Loans[seat].cars128Id==0)coop29Loans[seat].cars128Id=Cars128Park(at);
                coop29HeldCar[seat]=appearance+1;yes=true;value=appearance|(car.build<<16);
            }else if(q.sub==Coop29LeaveCar){
                // Don't evict a real Thing for a claim before verifying it.
                if(q.kind!=2&&CarSpace124()<(q.kind==4?1:2))return;
                if(!Coop29RemoveStanding(q,at,out int appearance,out var car,ref value))return;
                Vector2 to=at+(at-here).normalized*1.2f;
                yes=Coop29ThingAdd(2,to,.012f,Coop29CarYaw(q.index),appearance,car.build,car.garage,car.cars128Id!=0?car.cars128Id:Cars128Park(at))!=0;
                if(yes)Wreck31Move(Wreck31Park(at),Wreck31Park(to));
            }
        }
        bool Coop29RestorePickup(Coop29Item t)=>Coop29ThingAdd(t.kind,Coop29At(t),t.lift,t.yaw,t.data,t.build,t.garage,t.cars128Id)!=0;
        partial void Coop29ReturnSeen(in Coop29Request request,int value){
            if(request.kind>=10){Coop29ReturnMount(request);return;}
            if(request.sub==Coop29Pickup){
                if(Coop29Host){
                    ref var t=ref coop29Picks[request.seat];
                    if(t.number==request.index&&Coop29RestorePickup(t))t=default;
                }else Coop29QueueReturn(0,request.index,default,0);
            }else if(Coop29Host){
                int seat=request.seat;
                var t=coop29Loans[seat];
                int held=coop29HeldCar[seat];
                if(t.kind!=1||held!=t.data+1)return;
                coop29HeldCar[seat]=0;
                if(!Coop29RestorePickup(t)){coop29HeldCar[seat]=held;return;}
                Wreck31Move(Wreck31Taken(seat),Wreck31Park(Coop29At(t)));
                coop29Loans[seat]=default;
            }else Coop29ReturnCar(new Vector2(request.x,request.y),Coop29CarYaw(request.index),value&65535);
        }
        readonly Queue<Coop29Request> coop29Returns=new Queue<Coop29Request>(8);
        void Coop29ReturnCar(Vector2 at,float yaw,int paint,float lift=.012f){
            int h=Mathf.Clamp(Mathf.RoundToInt(lift*100),-32768,32767);
            Coop29QueueReturn(1,Mathf.RoundToInt(Coop29Yaw(yaw)*10000)&65535,at,paint|(h<<16));
        }
        void Coop29QueueReturn(int kind,int index,Vector2 at,int value,int cars128Id=0){
            coop29Returns.Enqueue(new Coop29Request{cars128Id=cars128Id,kind=kind,index=index,x=at.x,y=at.y,value=value});
            Coop29FlushReturns();
        }
        double carRetry124;
        Action<bool,int> carReceipt124;
        void CarReturned124(bool yes,int value){
            // Only a full table leaves a valid grant to retry.
            if(!yes&&value==-1)carRetry124=Coop16Now+1;
            else coop29Returns.Dequeue();
        }
        void Coop29FlushReturns(){
            if(coop29Returns.Count==0||coop29Pending[Coop29LeaveCar].open||Coop16Now<carRetry124)return;
            var q=coop29Returns.Peek();
            if(q.kind==1){
                Coop29Ask(Coop29LeaveCar,1,q.index,new Vector2(q.x,q.y),q.value,carReceipt124??=CarReturned124);
                return;
            }
            if(Coop29Ask(Coop29LeaveCar,q.kind,q.index,new Vector2(q.x,q.y),q.value,
                coop16Client&&q.kind==3?Wreck31GarageGrant(q):null,q.cars128Id))coop29Returns.Dequeue();
        }
    }
}
