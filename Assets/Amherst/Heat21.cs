using UnityEngine;
using static Amherst.WorldData;

// What the police know, on top of the wanted level (Street13*.cs):
//  - an officer who only has the report knows you from 70 m, not from 90;
//  - with no officer watching, a witness phones it in; reach them first and there is no star;
//  - a report holds two clues, LOOK and CAR, which go out when they stop being true;
//  - on foot the CAR only gives you away beside it;
//  - two stars or more that run out with a clue still true leave a red circle where you were last seen, for two
//    minutes; a patrol that has a good look at you in it brings back two stars fewer;
//  - hold the context button (E, D-pad right) beside an officer to give up for half the fine.
// Stars set by anything else (StreetSetStars) have no clues and behave as before.
// In co-op the host keeps one record per player. Probe: -heat21Probe.
// Heat21Hud.cs draws it, Heat21Probe.cs plays it.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Heat21CallTime=6,Heat21TalkReach=2.2f,Heat21CircleRadius=150,Heat21CircleTime=120,Heat21Stare=1,Heat21PatrolSight=70,Heat21CarReach=15;
        const float Heat21GiveReach=8,Heat21GiveHold=.7f,Heat21CuffTime=2,Heat21NoPunch=3;
        const int Heat21Mashes=5;
        const string Heat21Key="amherst.heat21.v1";

        struct Heat21Call { public bool on;public int slot,id;public Vector2 map;public float clock; }
        readonly Heat21Call[] heat21Calls=new Heat21Call[2];
        bool heat21On,heat21Probing;
        // what is being said on the phone
        float heat21PendWeight,heat21PendLeast;
        int heat21PendCar;
        readonly int[] heat21PendLook=new int[3];
        string heat21PendCarName;
        Vector2 heat21PendAt;
        // what the police have
        bool heat21Tracked,heat21Sighted,heat21LookKnown,heat21CarKnown,heat21LookTrue,heat21CarTrue;
        readonly int[] heat21LookWas=new int[3];
        int heat21CarWas,heat21CarLast,heat21Peak,heat21Told;
        Vector2 heat21CarAt;                    // where the vehicle last used stands
        // the circle
        bool heat21Circle;
        Vector2 heat21CircleAt;
        float heat21CircleLeft,heat21PatrolWait,heat21LookClock,heat21Stared;
        int heat21CircleLevel;
        // giving up
        int heat21Give,heat21Mash;
        float heat21GiveClock,heat21Grace;
        bool heat21Gave,heat21HadBat;
        // prompt: 0 none, 1 caller, 2 give up
        int heat21Prompt,heat21Near=-1,heat21Claim=-9;

        bool Heat21Live=>heat21On;
        // The context button is ours this frame: doors (Homes16.cs) and street events (Events16.cs) leave it.
        internal bool Heat21HoldsE=>Time.frameCount-heat21Claim<=1;
        bool Heat21Unknown=>Heat21Live&&heat21Tracked&&street13Stars>0&&!Heat21Known;
        // Whether what is still true can be seen on you now.
        bool Heat21Known=>heat21LookTrue||heat21CarTrue&&(!PoliceFoot86||(heat21CarAt-player).sqrMagnitude<Heat21CarReach*Heat21CarReach);
        bool Heat21Hollow=>Heat21Live&&heat21Tracked&&!heat21Sighted;
        bool Heat21Calling=>heat21Calls[0].on||heat21Calls[1].on;

        internal bool Heat21CircleOn=>Heat21Live&&heat21Circle&&street13Stars==0;
        internal Vector2 Heat21CircleCentre=>heat21CircleAt;
        internal bool Heat21Patrol(out Vector2 at){
            foreach(var c in street13Cops)if(c!=null&&c.on&&c.who==Coop29Quarry){at=c.map;return Heat21CircleOn;}
            at=default;return false;
        }

        // ------------------------------------------------------------ life
        void Heat21Start(){
            heat21On=!street13Probing;
            if(!heat21On)return;
#if AMHERST_TESTS
            heat21Probing=Valley.Has("-heat21Probe");
#endif
            Heat21ArtStart();
            if(!Valley.Testing&&!coop16ServerOn)Heat21Load();
            Debug.Log("AMHERST heat21 ready: callers, clues, the circle and giving up");
#if AMHERST_TESTS
            if(heat21Probing){
                // The swap check needs a second title in a fresh garage.
                if(OwnCount78==1&&!Owned78(0))Grant124(0,0,0);
                gameObject.AddComponent<Heat21Runner>().Begin(this);
            }
#endif
        }
        void Heat21Dispose(){
            if(!heat21On)return;
            Heat21DropCalls();
            Heat21ArtDispose();
            heat21On=false;
        }
        void Heat21Save(){
            if(!heat21On||Valley.Testing||coop16Client||coop16ServerOn)return;
            var c=System.Globalization.CultureInfo.InvariantCulture;
            U4Save.Set(Heat21Key,!heat21Circle?null:string.Join("|",
                heat21CircleAt.x.ToString(c),heat21CircleAt.y.ToString(c),heat21CircleLeft.ToString(c),heat21CircleLevel.ToString(c),
                heat21LookKnown?"1":"0",heat21LookWas[0].ToString(c),heat21LookWas[1].ToString(c),heat21LookWas[2].ToString(c),
                heat21CarKnown?"1":"0",heat21CarWas.ToString(c),heat21CarLast.ToString(c)));
        }
        void Heat21Load(){
            var bits=(U4Save.Get(Heat21Key)??"").Split('|');
            if(bits.Length!=11)return;
            var c=System.Globalization.CultureInfo.InvariantCulture;
            const System.Globalization.NumberStyles f=System.Globalization.NumberStyles.Float;
            if(!float.TryParse(bits[0],f,c,out float x)||!float.TryParse(bits[1],f,c,out float y)||!float.TryParse(bits[2],f,c,out float left)
                ||!int.TryParse(bits[3],out int level)||!(left>0))return;
            for(int i=0;i<3;i++)int.TryParse(bits[5+i],out heat21LookWas[i]);
            int.TryParse(bits[9],out heat21CarWas);int.TryParse(bits[10],out heat21CarLast);
            heat21LookKnown=bits[4]=="1";heat21CarKnown=bits[8]=="1";
            heat21CircleAt=new Vector2(x,y);heat21CircleLeft=Mathf.Min(left,RareMemory78);
            heat21CircleLevel=Mathf.Clamp(level,1,5);heat21Circle=heat21Tracked=true;
            // Judged once the shops have read the looks (Heat21Clues).
            heat21LookTrue=heat21LookKnown;heat21CarTrue=heat21CarKnown&&heat21CarLast==heat21CarWas;
        }
        // The stars were put to a number from outside: arrest, clinic, respray, a mission or a show.
        void Heat21Set(int stars){
            if(!heat21On)return;
            Heat21DropCalls();
            Heat21Forget();
            if(stars>0){heat21Sighted=true;heat21Peak=stars;}
        }
        void Heat21Forget(){
            if(heat21Circle&&street13Stars==0)Street13PoliceClear();       // the patrol goes home
            heat21Circle=heat21Tracked=heat21Sighted=heat21LookKnown=heat21CarKnown=heat21LookTrue=heat21CarTrue=false;
            heat21Peak=heat21Give=0;heat21CircleLeft=0;
        }
        // A teleport: a call already being made still gets through.
        void Heat21Reset(){
            if(!heat21On)return;
            heat21Give=0;heat21Prompt=0;
            if(!Heat21Calling||coop16Client)return;
            if(street13Outcome==0&&Heat21Live)Heat21Deliver();else Heat21DropCalls();
        }
        void Heat21Woke(){
            if(!heat21Gave)return;
            heat21Gave=false;
            street13Bat=heat21HadBat;           // giving up keeps everything but the money
        }
        int Heat21Fine(int full)=>heat21Gave?full/2:full;

        // ------------------------------------------------------------ the two clues
        static readonly string[] heat21TypeNames={"sedan","wagon","hatchback","pickup","muscle car","SUV","van","taxi","police car","sedan","ambulance","box truck","sedan","rally car","rally car","pickup","crossover","crew cab","station wagon"};
        static readonly string[] heat21PaintNames={"white","dark green","blue","silver","black","red","silver","navy","gray","white","maroon","charcoal"};
        // Taxi, police car, ambulance and the white sedan are drawn in their own colours whatever the paint says.
        static bool Heat21Livery(int type)=>type==7||type==8||type==10||type==12;
        // The vehicle under the player now: one number. Below 3000: the player's own two cars, without their
        // paint, so the free paint key changes nothing (only a garage respray does, Heat21Resprayed).
        int Heat21CarNow(){
            if(TriumphRiding)return 3000;
            if(coop29Away?Coop29Guest.pose.pose==Lake27BoatPose:lake27Riding)return 3001;
            if(street13Other)return (10+street13Type)*1000+(Heat21Livery(street13Type)?0:street13Paint);
            int shape78=coop29Away?Coop29Guest.shape78:ShapeOf78(OwnModel78);
            return shape78>=0?500+shape78:touring?1000:2000;
        }
        // The car they describe, or another one. Changed under an officer's eye, they simply have the new one.
        void Heat21CarWatch(){
            if(PoliceFoot86||!coop29Away&&aboard14)return;
            int now=Heat21CarNow();
            if(now!=heat21CarLast&&heat21CarKnown&&heat21CarLast==heat21CarWas&&street13Stars>0&&street13Seen)heat21CarWas=now;
            heat21CarLast=now;heat21CarAt=player;
        }
        string Heat21CarName(){
            if(TriumphRiding)return "a motorcycle";
            if(coop29Away?Coop29Guest.pose.pose==Lake27BoatPose:lake27Riding)return "a boat";
            if(street13Other){
                string type=street13Type>=0&&street13Type<heat21TypeNames.Length?heat21TypeNames[street13Type]:"car";
                if(street13Type==10)return "an ambulance";
                if(street13Type==12)return "a white sedan";
                if(Heat21Livery(street13Type))return "a "+type;
                string paint=street13Paint>=0&&street13Paint<heat21PaintNames.Length?heat21PaintNames[street13Paint]:"loud";
                return "a "+paint+" "+type;
            }
            if(coop29Away){
                int slot=Fix127GuestSlot(Coop29Guest);
                if(slot<2)return slot==0?"a coupe":"a GT";
                return "a "+NameOf78(ModelOfSlot124(slot));
            }
            if(FleetOwn78)return "a "+OwnName78;
            var sprayed=Shops15Host.Heat21Sprayed();
            return "a "+(sprayed??paintNames[enamel]).ToLowerInvariant()+(touring?" coupe":" GT");
        }
        // The host runs this with the buyer's police record loaded.
        internal int Respray124Apply(){
            int clue=Heat21Resprayed();
            if(clue!=0||street13Stars==0||street13Seen)return clue;
            StreetSetStars(0);
            return 3;
        }
        internal static string Respray124Text(int result)=>result switch{
            1=>"New paint, same face. They noticed.",
            2=>"Nice paint. They want the other car.",
            3=>"New color, and they lost you",
            _=>null
        };
        int Heat21Resprayed(){
            if(!Heat21Live)return 0;
            int car=Heat21CarNow();
            if(car<3000&&heat21PendCar==car)heat21PendCar=0;
            if(heat21Tracked)Heat21Clues();
            if(car<3000&&heat21CarWas==car)heat21CarKnown=heat21CarTrue=false;
            if(!heat21Tracked)return 0;
            return heat21LookTrue?1:heat21CarTrue?2:0;
        }
        readonly int[] coop29Description=new int[Net16.Net16Session.MaxPeers];
        bool Coop29Description(int who,out int look){
            if(!coop29Away)return Shops15Host.Heat21Look(who,out look);
            look=who==0?coop29Description[coop16PoliceFor]:-1;
            return look>=0;
        }
        void Heat21ReadLooks(int[] into){
            for(int i=0;i<3;i++)if(!Coop29Description(i,out into[i]))into[i]=-1;
        }
        // What is still true. Only a shop changes a look, so another traveler does not count.
        void Heat21Clues(){
            Heat21CarWatch();
            bool look=heat21LookKnown;
            for(int i=0;i<3&&look;i++){
                if(!Coop29Description(i,out int now))continue;
                if(heat21LookWas[i]<0)heat21LookWas[i]=now;
                else if(now!=heat21LookWas[i])look=false;
            }
            if(!look){
                if(heat21LookKnown&&street13Stars>0&&!street13Seen)street13Changed=true;      // other clothes, unseen: as another car
                heat21LookKnown=false;                // once changed it stays changed
            }
            heat21LookTrue=look;
            heat21CarTrue=heat21CarKnown&&heat21CarLast==heat21CarWas;
        }
        // An officer has had a look: the description is what they see now.
        void Heat21SeeNow(){
            heat21Tracked=heat21Sighted=true;
            Heat21ReadLooks(heat21LookWas);heat21LookKnown=heat21LookTrue=!coop29Away||heat21LookWas[0]>=0;
            if(!PoliceFoot86){heat21CarKnown=heat21CarTrue=true;heat21CarWas=heat21CarLast=Heat21CarNow();}
        }
        bool Heat21OfficerSees(Vector2 at){
            if(Inside73())return false;
            if(Witness73()&&(at-player).sqrMagnitude<9)return true;
            const float near=Street13WitnessPolice*Street13WitnessPolice;
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(c!=null&&c.on&&!Collide16Wrecked(i)&&!Police30Empty(i)&&Police30.Looks(c.map,c.forward,at,Street13WitnessPolice)&&Coop29PoliceLine(3,i,c.map))return true;
            }
            // One who has just been floored by it saw it too.
            foreach(var o in street13Officers)if(o!=null&&o.on&&!o.guns27Dead&&o.rag==null&&o.coop29Down<=0&&(o.map-at).sqrMagnitude<near&&Coop29PoliceLine(2,System.Array.IndexOf(street13Officers,o),o.map))return true;
            return false;
        }

        // ------------------------------------------------------------ the call
        // A witnessed crime. True: the star does not come now.
        bool Heat21Report(float weight,float least,int victim){
            if(!Heat21Live)return false;
            if(Heat21OfficerSees(player)||street13Stars>0&&street13Seen&&!Heat21Unknown){
                heat21Circle=false;
                Heat21SeeNow();
                return false;
            }
            if(!folkReady){          // nobody who could hold a phone: as before
                heat21Circle=false;heat21Tracked=true;
                Heat21ReadLooks(heat21LookWas);heat21LookKnown=heat21LookTrue=!coop29Away||heat21LookWas[0]>=0;
                return false;
            }
            Heat21Purge();
            for(int c=0;c<heat21Calls.Length;c++){
                if(heat21Calls[c].on)continue;
                int best=-1;float near=Street13WitnessPerson*Street13WitnessPerson;
                for(int i=0;i<folks.Length;i++){
                    var f=folks[i];
                    if(!f.alive||(f.id&65535)==victim||f.rag!=null||f.coop29Down>0||Guns27Dead(f)||Factions28Member(f)||Heat21OnPhone(f)||Coop29Held(i)||f.life21!=0&&!Life21Onlooker(i))continue;
                    float d=(f.map-player).sqrMagnitude;
                    if(d>=near||Heat21Busy(i,f.id)||!Street13Line(f.map,player))continue;
                    near=d;best=i;
                }
                if(best<0)break;
                Heat21Dial(c,best);
            }
            if(!Heat21Calling)return true;
            Coop29RememberCall(weight,least);
            return true;
        }
        void Coop29RememberCall(float weight,float least){
            heat21PendWeight+=weight;heat21PendLeast=Mathf.Max(heat21PendLeast,least);
            heat21PendAt=player;
            Heat21ReadLooks(heat21PendLook);
            if(!PoliceFoot86){heat21PendCar=heat21CarLast=Heat21CarNow();heat21PendCarName=Heat21CarName();}
        }
        // Outside the host's cells the keeper supplies caller identities. The
        // clock, clues and final decision still belong to the host.
        readonly Heat21Call[] coop29Phones=new Heat21Call[Net16.Net16Session.MaxPeers*2];
        void Coop29FindCallers(ref Coop29Crime crime){
            crime.serial=coop29Serial;
            for(int i=0;i<2;i++){
                ref var call=ref coop29Phones[crime.seat*2+i];
                if(!call.on){
                    float near=Street13WitnessPerson*Street13WitnessPerson;int best=-1;
                    if(folkReady)for(int j=0;j<folks.Length;j++){
                        var f=folks[j];
                        if(!f.alive||f.rag!=null||f.pinned||f.coop29Down>0||Guns27Dead(f)||Factions28Member(f)||
                            (f.id&65535)==crime.victim||f.life21!=0&&!Life21Onlooker(j)||Coop29Held(j))continue;
                        float d=(f.map-player).sqrMagnitude;
                        if(d>=near||!Street13Line(f.map,player))continue;
                        near=d;best=j;
                    }
                    if(best<0)continue;
                    call=Coop29Dial(best);
                }
                if(crime.callers++==0)crime.id0=call.id&65535;else crime.id1=call.id&65535;
            }
        }
        void Coop29PhoneReport(in Coop29Crime crime){
            for(int i=0;i<crime.callers;i++){
                int id=i==0?crime.id0:crime.id1;
                if(Heat21Dialling(id))continue;
                for(int j=0;j<2;j++)if(!heat21Calls[j].on){
                    heat21Calls[j]=new Heat21Call{on=true,id=id,slot=-1,map=player};break;
                }
            }
            Coop29RememberCall(crime.weight,crime.least);
        }
        void Coop29PhoneTick(float dt){
            for(int i=0;i<coop29Phones.Length;i++){
                ref var call=ref coop29Phones[i];
                if(!call.on)continue;
                var f=Heat21Caller(call);
                if(f!=null&&f.pinned&&f.rag==null&&!Guns27Dead(f)&&(call.clock+=dt)<Heat21CallTime+.5f)continue;
                if(call.clock<Heat21CallTime&&Coop29InGroup(i/2)){
                    var w=Coop16Begin16(C29Ask);
                    new Coop29Request{seat=i/2,serial=coop29Serial,sub=Coop29Call,answer=true,yes=true,value=1+(call.id&65535)}.Write(w);
                    Coop16Send(w);
                }
                Coop29Unpin(call);call=default;
            }
        }
        bool Coop29RemoteCall(int seat,int id){
            for(int j=seat*2;j<seat*2+2;j++){
                ref var call=ref coop29Phones[j];
                if(!call.on||(call.id&65535)!=id||call.clock>=Heat21CallTime)continue;
                Coop29Unpin(call);call=default;return true;
            }
            return false;
        }
        void Coop29StopCalling(int seat,int id){
            var k=Coop29As(seat);
            try{
                if(!k.active)return;
                for(int i=0;i<2;i++)if(heat21Calls[i].on&&heat21Calls[i].slot<0&&heat21Calls[i].id==id)Heat21HangUp(i);
            }finally{Coop29Back(k);}
        }
        // Already on the phone, or busy swinging.
        bool Heat21Busy(int slot,int id){
            foreach(var call in heat21Calls)if(call.on&&call.slot==slot&&call.id==id)return true;
            foreach(var p in street13People)if(p.mode==3&&p.slot==slot&&p.id==id)return true;
            return false;
        }
        void Heat21Dial(int call,int slot)=>heat21Calls[call]=Coop29Dial(slot);
        Heat21Call Coop29Dial(int slot){
            var f=folks[slot];
            Life21StopWatching(slot);
            Rag10Free(f);
            f.jogger=false;f.flee=f.gawk=f.bump=f.flinch=0;
            f.pinned=true;f.pace=0;f.vel=default;
            f.state=FolkState.Standing;f.act=Doing.Phone;f.clock=Heat21CallTime+30;f.face=player;
            React76(slot,Call76);
            return new Heat21Call{on=true,slot=slot,id=f.id,map=f.map};
        }
        Folk Heat21Caller(in Heat21Call call){
            var f=folkReady&&(uint)call.slot<folks.Length?folks[call.slot]:null;
            return f!=null&&f.alive&&f.id==call.id?f:null;
        }
        void Heat21HangUp(int i){
            if(!heat21Calls[i].on)return;
            var f=Heat21Caller(heat21Calls[i]);
            if(!coop16Client&&f!=null&&f.rag==null&&f.pinned&&f.act==Doing.Phone){f.pinned=false;Rag10Free(f);}
            heat21Calls[i]=default;
            if(!Heat21Calling){heat21PendWeight=heat21PendLeast=0;heat21PendCar=0;}
        }
        void Heat21DropCalls(){
            for(int i=0;i<heat21Calls.Length;i++)Heat21HangUp(i);
        }
        // Knocked down or chased off: that call is over.
        void Heat21Purge(){
            for(int i=0;i<heat21Calls.Length;i++){
                if(!heat21Calls[i].on)continue;
                var f=Heat21Caller(heat21Calls[i]);
                if(heat21Calls[i].slot>=0&&(f==null||f.rag!=null||!f.pinned||Guns27Dead(f)))Heat21HangUp(i);
            }
        }
        // No small talk in the middle of a call (Talk16.cs).
        internal bool Heat21Dialling(int id){
            foreach(var call in heat21Calls)if(call.on&&call.id==id)return true;
            return false;
        }
        // The crowd does not trim somebody in the middle of a call (Townsfolk.cs).
        bool Heat21OnPhone(Folk f){
            foreach(var call in heat21Calls)if(call.on&&call.id==f.id&&Heat21Caller(call)==f)return true;
            if(coop16On){
                foreach(var call in coop29Phones)if(call.on&&Heat21Caller(call)==f)return true;
                if(Coop29Host)for(int i=coop29Away&&!coop16ServerOn?0:1;i<coop29Records.Length;i++){
                    if(i==coop16PoliceFor)continue;
                    ref var r=ref coop29Records[i];
                    if(r.call0.on&&Heat21Caller(r.call0)==f||r.call1.on&&Heat21Caller(r.call1)==f)return true;
                }
            }
            return false;
        }
        void Heat21CallsTick(float dt){
            Heat21Purge();
            bool done=false;
            for(int i=0;i<heat21Calls.Length;i++){
                if(!heat21Calls[i].on)continue;
                var f=Heat21Caller(heat21Calls[i]);
                if(f!=null){
                    if(f.state!=FolkState.Sitting)f.state=FolkState.Standing;
                    f.act=f.state==FolkState.Sitting?Doing.SitPhone:Doing.Phone;
                    heat21Calls[i].map=f.map;
                }
                heat21Calls[i].clock+=dt;
                done|=heat21Calls[i].clock>=Heat21CallTime;
            }
            if(done)Heat21Deliver();
        }
        void Heat21Deliver(){
            float heat=Mathf.Min(5.5f,Mathf.Max(street13Heat+heat21PendWeight,heat21PendLeast));
            int stars=Mathf.Min(5,Mathf.FloorToInt(heat)),car=heat21PendCar;
            var where=heat21PendAt;
            Heat21DropCalls();
            if(stars<=0){street13Heat=heat;return;}
            if(street13Stars==0){
                // A patrol already out keeps driving; the rest of an old chase is long gone.
                if(!heat21Circle)Heat21Forget();
                heat21Sighted=false;street13Seen=false;
            }
            heat21Circle=false;
            if(coop16On)Coop16Raise(Coop29Quarry,0,heat);
            street13Heat=Mathf.Max(street13Heat,heat);
            street13Stars=Mathf.Max(street13Stars,stars);
            street13Hidden=0;street13Changed=false;street13LastSeen=where;street13Searching=false;
            heat21Tracked=true;
            heat21LookKnown=!coop29Away||heat21PendLook[0]>=0;
            for(int i=0;i<3;i++)heat21LookWas[i]=heat21PendLook[i];
            if(car!=0){heat21CarKnown=true;heat21CarWas=car;}
            Heat21Clues();
            heat21Told++;
            Tell(car!=0?"Caller: \"Same hair, same jacket, left in "+heat21PendCarName+".\"":
                heat21Told%2==1?"Caller: \"That jacket. That hair. On foot.\"":"Caller: \"I got a great look at the haircut and the whole outfit.\"",6);
        }
        static readonly string[] heat21Lines={
            "\"Ma'am, it's a prank. For class.\"  \"Is it graded?\"",
            "\"Sir, it's a prank. For class.\"  \"Is it graded?\"",
            "You take the phone. \"Ma'am, it's for class.\"  \"Which class?!\"",
            "You take the phone. \"Sir, it's for class.\"  \"Which class?!\"",
        };
        void Heat21TalkOut(int i){
            var f=Heat21Caller(heat21Calls[i]);
            if(f==null)return;
            int sir=folk9Female!=null&&f.rig<folk9Female.Length&&folk9Female[f.rig]==1?0:1;
            int way=(f.id&1)*2;
            f.heading=Heading(player-f.map);
            Heat21HangUp(i);
            Tell(heat21Lines[way+sir],4);
        }

        // ------------------------------------------------------------ police hooks
        // Evasion has looked (Street13Police.cs). With no clue left they look straight past.
        bool Heat21Seen(bool seen){
            if(!Heat21Live||!heat21Tracked)return seen;
            Heat21Clues();
            if(Heat21Unknown){
                street13Searching=true;street13Alert=0;heat21Sighted=false;
                return false;
            }
            // A report has been read out, not a face seen: they have to come nearer to know who it was.
            if(seen&&!heat21Sighted&&!Coop29PatrolClose())seen=false;
            return seen;
        }
        bool Coop29PatrolClose(){
            const float reach=Heat21PatrolSight*Heat21PatrolSight;
            foreach(var c in street13Cops)
                if(c!=null&&c.on&&c.who==Coop29Quarry&&(c.map-player).sqrMagnitude<reach)return true;
            foreach(var o in street13Officers)
                if(o!=null&&o.on&&street13Cops[o.cop].who==Coop29Quarry&&!o.guns27Dead&&o.rag==null&&o.coop29Down<=0&&(o.map-player).sqrMagnitude<reach)return true;
            return false;
        }
        // They had a proper look, not a glimpse.
        void Heat21Met(){if(Heat21Live&&heat21Tracked)Heat21SeeNow();}
        // An officer on foot. True: nothing more for them to do this frame.
        bool Heat21Walk(Street13Officer o,float dt){
            if(!Heat21Live)return false;
            if(heat21Give==2||heat21Grace>0){o.arrest=0;o.cool=Mathf.Max(o.cool,.5f);}
            else if(heat21Give==1)o.arrest=Mathf.Min(o.arrest,Street13ArrestTime-.2f);   // hearing you out, not restarting
            if(!Heat21Unknown)return false;
            o.arrest=0;
            // Back to the car, which then drives on looking for somebody else.
            var c=street13Cops[o.cop];
            if(c==null||!c.on||Collide16Wrecked(o.cop)||(o.map-player).sqrMagnitude>40*40){Street13Dismiss(o);return true;}
            var to=c.map-o.map;
            float d=to.magnitude;
            if(d<2.4f){Street13Dismiss(o);return true;}
            var dir=to/d;
            float step=Mathf.Min(d,Police30.Run[street13Stars]*dt);
            var next=o.map+dir*step;
            for(int k=1;k<4&&town.InBuilding(next);k++)next=o.map+Direction(Heading(dir)+(k==1?1.1f:k==2?-1.1f:1.9f))*step;
            if(town.InBuilding(next)){Street13Dismiss(o);return true;}
            o.heading=FolkTurn(o.heading,Heading(to),8*dt);
            float moved=(next-o.map).magnitude;
            o.map=next;
            Street13Stand(o,moved);
            return true;
        }
        // The stars ran out on their own.
        void Heat21Lost(){
            if(!Heat21Live||!heat21Tracked)return;
            Heat21Clues();
            // A small matter is over when it is over.
            if(heat21Peak<=1&&!RareClue78||!heat21LookTrue&&!heat21CarTrue){Heat21Forget();return;}
            heat21Circle=true;heat21Stared=0;heat21CircleAt=street13LastSeen;heat21CircleLeft=RareMemory78;
            heat21CircleLevel=Mathf.Max(1,heat21Peak-2);heat21PatrolWait=2;heat21Peak=0;
            Tell("They lost you. They have not forgotten you.",4);
        }
        // One car goes round the circle while you are anywhere near it.
        void Heat21CircleTick(float dt){
            heat21CircleLeft-=dt;
            if(heat21CircleLeft<=0){Heat21Forget();Tell("The description goes in a drawer",3);return;}
            if(!heat21LookTrue&&!heat21CarTrue){Heat21Forget();Tell("That description is no longer you",3);return;}
            if(coop16On&&coop29Quota[Coop29Quarry]==0)return;
            int index=-1;
            for(int j=0;j<street13Cops.Length;j++)if(street13Cops[j].on&&street13Cops[j].who==Coop29Quarry){index=j;break;}
            var c=index>=0?street13Cops[index]:null;
            street13LastSeen=heat21CircleAt;street13Searching=true;street13Seen=false;
            bool away=(player-heat21CircleAt).sqrMagnitude>320*320;
            // Left far behind, or a wreck a long way off: out of the world until it is wanted again.
            if(c!=null&&c.on&&(away||(c.map-player).sqrMagnitude>(Collide16Wrecked(index)?200*200:330*330))&&!Valley.Visible(c.at,3))Street13PoliceClear();
            if((c==null||!c.on)&&away)return;
            if(c==null||!c.on){
                if((heat21PatrolWait-=dt)>0)return;
                heat21PatrolWait=Street13SpawnCop()?3:.5f;
                return;
            }
            bool planned=false;
            Street13Drive(c,index,dt,ref planned);
            if(!c.on)return;
            if(!coop16On)Street13PoliceSubmit();
            if(c.go.activeSelf)Physics.SyncTransforms();
            bool look=Heat21Known&&!Collide16Wrecked(index)&&(player-heat21CircleAt).sqrMagnitude<Heat21CircleRadius*Heat21CircleRadius
                &&Police30.Looks(c.map,c.forward,player,Mathf.Min(Heat21PatrolSight,Police30Range))&&Coop29PoliceLine(3,index,c.map);
            heat21Stared=look?heat21Stared+dt:Mathf.Max(0,heat21Stared-dt);
            if(heat21Stared>=Heat21Stare)Heat21Recognised();
        }
        void Heat21Recognised(){
            int level=heat21CircleLevel;
            heat21Circle=false;
            street13Stars=level;street13Heat=level;heat21Peak=level;
            street13Hidden=0;street13Changed=false;street13Searching=false;street13Seen=true;street13LastSeen=player;street13Alert=0;
            Heat21SeeNow();
            Tell("Officer: \"Hey. I know that description.\"",4);
        }

        // ------------------------------------------------------------ giving up
        bool Heat21OfficerNear(){
            foreach(var o in street13Officers)
                if(o!=null&&o.on&&street13Cops[o.cop].who==Coop29Quarry&&!o.guns27Dead&&o.coop29Down<=0&&o.rag==null&&(o.map-player).sqrMagnitude<Heat21GiveReach*Heat21GiveReach&&Coop29PoliceLine(2,System.Array.IndexOf(street13Officers,o),o.map))return true;
            return false;
        }
        bool Heat21Attacked=>Valley.Time-guns27FiredAt<Heat21NoPunch||(coop29Away
            ?Valley.Time-coop29SwungAt[coop16PoliceFor]<Heat21NoPunch
            :street13Swing>=0||fight30Stomp>=0||street13SinceSwing<Heat21NoPunch);
        bool Heat21MayGive=>street13Stars>0&&!Heat21Unknown&&street13Outcome==0&&PoliceFoot86&&!Move10Limp&&!Move10Busy&&!Heat21Attacked;
        void Heat21BreakFree(){
            heat21Give=0;heat21Grace=2.5f;
            street13Stars=Mathf.Min(5,street13Stars+1);street13Heat=Mathf.Max(street13Heat,street13Stars);
            street13Hidden=0;street13Changed=false;
            foreach(var o in street13Officers)if(o!=null&&o.on&&street13Cops[o.cop].who==Coop29Quarry){o.arrest=0;o.cool=1.5f;}
            if(heat21Tracked)Heat21SeeNow();
            Tell("Officer: \"Oh, so we're doing this.\"",3);
        }
        void Heat21CuffTick(float dt,bool tap){
            if(street13Outcome!=0||street13Stars==0||Move10Limp){heat21Give=0;return;}
            // Swinging, or getting into something, is breaking free too.
            if(!PoliceFoot86||Heat21Attacked){Heat21BreakFree();return;}
            if(tap&&++heat21Mash>=Heat21Mashes){Heat21BreakFree();return;}
            bool officer=false;
            foreach(var o in street13Officers)if(o!=null&&o.on&&street13Cops[o.cop].who==Coop29Quarry&&!o.guns27Dead&&o.coop29Down<=0&&o.rag==null)officer=true;
            if(!officer){heat21Give=0;return;}
            if((heat21GiveClock+=dt)<Heat21CuffTime)return;
            heat21Give=0;heat21Gave=true;heat21HadBat=street13Bat;
            Street13Begin(2);
            if(street13Outcome!=2)heat21Gave=false;
        }
        // Held still while the cuffs go on.
        void Heat21Input(ref float gas,ref float turn,ref bool run){
            if(Heat21Live&&heat21Give==2){gas=turn=0;run=false;}
        }

        // ------------------------------------------------------------ each frame
        // Somebody else at this door wants the key.
        // Shops and mission givers keep it; home doors and street events give way (Heat21HoldsE).
        bool Heat21KeyTaken()=>Events16MissionWantsE||Shops15Host.Events16ShopWantsE;
        void Heat21Tick(float dt){
            heat21Prompt=0;heat21Near=-1;
            if(!heat21On)return;
            heat21Grace-=dt;
            if((heat21LookClock-=dt)<=0){heat21LookClock=.2f;if(heat21Tracked)Heat21Clues();}
            else Heat21CarWatch();
            if(Heat21Calling)Heat21CallsTick(dt);
            if(street13Stars>0){heat21Circle=false;heat21Peak=Mathf.Max(heat21Peak,street13Stars);}
            else if(heat21Circle)Heat21CircleTick(dt);
            else if(heat21Tracked)Heat21Forget();
            if(coop29Away){
                if(heat21Give==2)Heat21CuffTick(dt,false);
            }else Heat21Keys(dt);
        }
        void Heat21Keys(float dt){
            heat21Near=-1;heat21Prompt=0;
            if(Scene94||event81!=null){heat21Claim=Time.frameCount;return;}
            bool input=GameOwnsInput,tap=input&&I1Tap(Cmd.Interact),held=input&&I1Held(Cmd.Interact);
            if(heat21Give==2){
                heat21Prompt=2;heat21Claim=Time.frameCount;
                if(coop16Client){
                    heat21GiveClock+=dt;
                    if(tap&&++heat21Mash>=Heat21Mashes)Coop29Ask(Coop29Escape,0,0,player,0,null);
                }else Heat21CuffTick(dt,tap);
            }else{
                if(PoliceFoot86&&!Move10Limp&&!Move10Busy&&!inspecting&&!Heat21KeyTaken()){
                    float near=Heat21TalkReach*Heat21TalkReach;
                    for(int i=0;i<heat21Calls.Length;i++){
                        if(!heat21Calls[i].on)continue;
                        var f=Heat21Caller(heat21Calls[i]);
                        if(f==null||(f.map-player).sqrMagnitude>=near)continue;
                        near=(f.map-player).sqrMagnitude;heat21Near=i;
                    }
                    if(heat21Near>=0)heat21Prompt=1;
                    else if(Heat21MayGive&&Heat21OfficerNear())heat21Prompt=2;
                }
                if(heat21Prompt!=0)heat21Claim=Time.frameCount;
                if(heat21Prompt==1){
                    heat21Give=0;
                    if(tap){
                        if(coop16On)Coop29Ask(Coop29Call,1,heat21Calls[heat21Near].id&65535,player,0,null);
                        else Heat21TalkOut(heat21Near);
                        heat21Prompt=0;
                    }
                }else if(heat21Prompt==2){
                    if(tap){heat21Give=1;heat21GiveClock=0;}
                    else if(!held)heat21Give=0;
                    else if(heat21Give==1&&(heat21GiveClock+=dt)>=Heat21GiveHold){
                        if(coop16On){heat21Give=0;Coop29Ask(Coop29GiveUp,0,0,player,0,null);}
                        else{heat21Give=2;heat21GiveClock=0;heat21Mash=0;}
                    }
                }else heat21Give=0;
            }
            // E also turns the view on foot: give that turn back while it means something here.
            if(heat21Prompt!=0&&held&&walking&&!inspecting)heading-=dt*2;
        }

#if AMHERST_TESTS
        // The probe runs on its own object, as Street13Runner does.
        sealed class Heat21Runner:MonoBehaviour{
            public void Begin(Homecoming game)=>StartCoroutine(game.Heat21Probe());
        }
#endif
    }

    public sealed partial class Shops15Host
    {
        // Hair and clothes of one traveler as one number. False until the shops have read their save.
        internal static bool Heat21Look(int who,out int look){
            look=0;
            var h=shops15Live;
            if(h==null)return true;
            if(!h.shops15Ready)return false;
            look=h.shops15Hair[who]|h.shops15Coat[who]<<6|h.shops15Leg[who]<<12|h.shops15Band[who]<<18|h.shops15Pin[who]<<24;
            return true;
        }
        // The colour a garage put on the player's own car, if one did.
        internal static string Heat21Sprayed()=>shops15Live!=null&&shops15Live.shops15Game!=null&&shops15Live.shops15Game.spray78>0?
            Shops15Places.PaintName[shops15Live.shops15Game.spray78-1]:null;
    }
}
