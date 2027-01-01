using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // What people do besides walking: pairs, talk in small groups, a phone, a
    // bench, the bus stop; what they wear; and keeping them out of the street
    // furniture. Switch it all off with -nostreetlife.
    public sealed partial class Homecoming
    {
        enum Doing {None,Phone,Talk,Sit,SitPhone,Bus,Park=Coop29Person.Lawn}
        static bool? streetLife;
        static bool StreetLife=>streetLife??=!Valley.Off("streetlife");

        sealed partial class Folk {
            public Doing act;
            public int lead=-1,leadId,group;
            public float wide=1,beside;
            public Vector2 face;
            public int wear,coat,trim;
        }
        StreetKit streetKit;
        // Joint places for each body and pose, body at the origin: chest, head, right hand.
        readonly Vector3[,] wearChest=new Vector3[12,FolkLooks.Frames],wearHead=new Vector3[12,FolkLooks.Frames],wearHand=new Vector3[12,FolkLooks.Frames];
        readonly int[] folkTaken=new int[36];
        readonly List<KerbsideProps.Placed> benchScratch=new List<KerbsideProps.Placed>(32);
        readonly List<Vector2> trunkScratch=new List<Vector2>(256);
        readonly List<KerbsideProps.Hit> propScratch=new List<KerbsideProps.Hit>(512);
        float anchorClock;
        int groupSerial,furnished;
        double furnishWorst;

        static bool Has(Folk f,StreetKit.Item item)=>(f.wear&(1<<(int)item))!=0;
        static void ArmTo(BodySide side,Vector3 goal,Vector3 bend)=>Reach(side.upper,side.lower,side.wrist,goal,bend);

        // ------------------------------------------------------------ poses
        // Arm, leg and head changes laid over the idle or walk clip.
        void StreetPose(CastRig person,Transform body,int frame,float scale,float sit=1){
            Vector3 o=body.position,f=body.forward,r=body.right,u=Vector3.up;
            var right=person.right;
            if(frame>=FolkLooks.FirstSit&&frame<FolkLooks.FirstUmbrella){
                person.pelvis.position+=(u*(.57f*scale-(person.pelvis.position.y-o.y))-f*(.05f*scale))*sit;
                person.spine.rotation=Quaternion.AngleAxis(-4*sit,r)*person.spine.rotation;
                for(int i=0;i<2;i++){
                    var side=i==0?person.left:person.right;
                    var foot=o+f*(.40f*scale)+r*(side.sign*.12f*scale)+u*(side.heelHeight*scale);
                    var turn=Quaternion.Slerp(side.ankle.rotation,body.rotation*side.restFoot,sit);
                    Reach(side.thigh,side.knee,side.ankle,Vector3.Lerp(side.ankle.position,foot,sit),Vector3.Lerp(f+r*(side.sign*.084f),f+u,sit));
                    side.ankle.rotation=turn;
                }
                return;
            }
            // Phone and talk are clips of their own.
            if(frame>=FolkLooks.FirstUmbrella){
                ArmTo(right,o+u*(1.19f*scale)+f*(.21f*scale)+r*(.17f*scale),r-u-f*.3f);
            }
        }
        void WearAnchor(CastRig person,int rig,int frame){
            wearChest[rig,frame]=person.spine.position;
            wearHead[rig,frame]=person.head.position;
            wearHand[rig,frame]=person.right.wrist.position;
        }
        // Which baked pose a person shows now.
        int StreetFrame(Folk f){
            if(f.life21!=0){int k21=Life21Frame(f);if(k21>=0)return k21;}
            if(f.state==FolkState.Sitting)return FolkLooks.FirstSit+(f.act==Doing.SitPhone?1:0);
            bool still=f.pace<.3f;
            if(RainHolding501(f))
                return still?FolkLooks.FirstUmbrella+FolkLooks.WalkFrames:FolkLooks.FirstUmbrella+(int)(f.phase*FolkLooks.WalkFrames)%FolkLooks.WalkFrames;
            if(still){
                if(f.act==Doing.Phone)return FolkLooks.FirstPhone;
                if(f.act==Doing.Talk&&Speaking(f))return FolkLooks.FirstTalk+(int)Mathf.Repeat(f.look2*1.6f,3);
            }
            return -1;
        }
        static bool Speaking(Folk f)=>Valley.Hash01(f.group,(int)(Valley.Time/2.6f)+f.id*3)<.38f;

        // ------------------------------------------------------------ wardrobe
        int outfitCursor99;
        void CrowdOutfits99(){
            // Walkers from separate blocks can converge. Only change an unseen outfit.
            for(int k=0;k<8;k++){
                int slot=outfitCursor99;
                outfitCursor99=(slot+1)%FolkCapacity;
                var f=folks[slot];
                if(!f.alive||f.near>=0||f.faction28!=0||f.park100==null&&f.state!=FolkState.Walking||
                    Interrupted22(f)||Protected22(slot,f)||Coop29Keeps(f.map,120)||CrowdSeen99(f.map))continue;
                // Leave room for walkers approaching a stationary group.
                for(int look=0;look<FolkLooks.PerRig;look++)outfitRoom100[look]=38*38;
                foreach(int j in NearPeople22(f.map,40)){
                    var g=folks[j];
                    if(g==f||!g.alive||g.rig!=f.rig||g.faction28!=0)continue;
                    outfitRoom100[g.look]=Mathf.Min(outfitRoom100[g.look],(g.map-f.map).sqrMagnitude);
                }
                if(outfitRoom100[f.look]>=32*32)continue;
                for(int look=0;look<FolkLooks.PerRig;look++)
                    if(outfitRoom100[look]>outfitRoom100[f.look])f.look=look;
            }
        }
        void StreetDress(Folk f){
            // Never a twin in sight if another choice exists.
            System.Array.Clear(folkTaken,0,folkTaken.Length);
            for(int i=0;i<folks.Length;i++){
                var g=folks[i];
                if(!g.alive||g==f)continue;
                float distance=(g.map-f.map).sqrMagnitude;
                int near=distance<30*30?100000:distance<48*48?400:1;
                folkTaken[g.rig*FolkLooks.PerRig+g.look]+=near;
            }
            int count=FolkLooks.Rigs*FolkLooks.PerRig,start=Valley.HashInt(f.id*31+5,count),best=start;
            for(int k=1;k<count;k++){
                int at=(start+k)%count;
                if(folkTaken[at]<folkTaken[best])best=at;
            }
            f.rig=best/FolkLooks.PerRig;f.look=best%FolkLooks.PerRig;
            f.scale=Mathf.Lerp(.91f,1.075f,Valley.Hash01(f.id,2));
            // As wide as tall: a body scaled differently in height and width walks on deeply bent knees, because
            // Unity's humanoid poses are made for limbs whose length does not change with their direction.
            f.wide=f.scale;
            f.coat=Valley.HashInt(f.id*13+1,StreetKit.Colours);
            f.trim=Valley.HashInt(f.id*17+9,StreetKit.Colours);
            f.wear=0;
            var district=DistrictOf(f.map);
            bool campus=district==Valley.District.Campus||district==Valley.District.College;
            float Roll(int salt)=>Valley.Hash01(f.id,salt);
            void Put(StreetKit.Item item)=>f.wear|=1<<(int)item;
            if(f.jogger)return;
            if(Roll(23)<(campus?.55f:district==Valley.District.Downtown?.25f:.12f))Put(StreetKit.Item.Backpack);
            else if(Roll(24)<.2f)Put(StreetKit.Item.Shoulder);
            else if(Roll(25)<(district==Valley.District.Commercial?.45f:.13f))Put(StreetKit.Item.Tote);
            // New arrivals can already be dressed for the weather.
            if(Valley.Rain>.15f)f.wear|=RainGear501(f);
        }
        void StreetWear(Folk f,Vector3 at,int frame,Quaternion facing,CastRig rig){
            var size=new Vector3(f.wide,f.scale,f.wide);
            Vector3 chest,head,hand;
            if(rig!=null){chest=rig.spine.position;head=rig.head.position;hand=rig.right.wrist.position;}
            else{
                chest=at+facing*Vector3.Scale(wearChest[f.rig,frame],size);
                head=at+facing*Vector3.Scale(wearHead[f.rig,frame],size);
                hand=at+facing*Vector3.Scale(wearHand[f.rig,frame],size);
            }
            void Put(StreetKit.Item item,Vector3 p,int colour)=>streetKit.Add(item,colour,Matrix4x4.TRS(p,facing,size));
            bool sitting=f.state==FolkState.Sitting;
            if(Has(f,StreetKit.Item.Backpack)&&!sitting){
                // On the back and shoulders of this very body; the straps go round to the chest.
                var who=people20.source.people[f.rig];
                // Bodies measured before the straps existed have no shoulder yet: take an ordinary one.
                bool known=who.shoulder>.05f&&who.shoulder<.5f;float shoulder=known?who.shoulder:.19f,chestward=known?who.front:.11f;
                Vector3 top=chest+Vector3.up*(shoulder*f.scale),ahead=facing*Vector3.forward;
                Put(StreetKit.Item.Backpack,top-ahead*(who.back*f.wide),f.trim);
                float deep=who.back+chestward+.03f;
                streetKit.Add(StreetKit.Item.Straps,f.trim,Matrix4x4.TRS(top+Vector3.up*.012f+ahead*((chestward-who.back)*.5f*f.wide),facing,new Vector3(f.wide,.36f*f.scale,deep*f.wide)));
            }
            if(Has(f,StreetKit.Item.Shoulder)&&!sitting)Put(StreetKit.Item.Shoulder,chest,f.trim);
            bool umbrella=RainHolding501(f);
            bool tote=Has(f,StreetKit.Item.Tote)&&!sitting&&!umbrella&&frame!=FolkLooks.FirstPhone;
            if(rig!=null&&(umbrella||tote)){
                ref readonly var grip=ref grips77[umbrella?15:16];
                float radius=grip.radius77*f.wide;
                var goal=hand+(umbrella?facing*Vector3.forward*.07f:Vector3.down*.07f+facing*Vector3.right*.055f)*f.scale;
                var along=umbrella?facing*Vector3.forward:Vector3.down;
                Grip77(rig.right,goal,facing*Vector3.right-Vector3.up,along,facing*grip.axis77,radius);
                hand=Center77(rig.right,radius)-facing*Vector3.Scale(grip.right77,size);
            }
            if(tote)Put(StreetKit.Item.Tote,hand,f.coat+3);
            if(rig!=null&&!tote&&!umbrella&&!f.jogger&&f.act==Doing.None&&f.life21==0&&
                f.faction28==0&&(f.wear&(Dog22|Parcel22|Child22|Worker22))==0&&f.id%7==2){
                var forward=facing*Vector3.forward;
                var right=facing*Vector3.right;
                var cup=rig.right.upper.position+(right*.13f-Vector3.up*.31f+forward*.32f)*f.scale;
                Grip77(rig.right,cup,right-Vector3.up,forward,Vector3.up,.042f*f.scale);
                Put(StreetKit.Item.Coffee,cup,7);
                Put(StreetKit.Item.Lid,cup,0);
            }
            if(Has(f,StreetKit.Item.Scarf))Put(StreetKit.Item.Scarf,head+Vector3.down*.015f,f.coat);
            if(Has(f,StreetKit.Item.Beanie))Put(StreetKit.Item.Beanie,head,f.coat+5);
            if(f.rainHood501>0){
                float up=Mathf.SmoothStep(0,1,f.rainHood501);
                var crown=head-facing*new Vector3(0,.18f,.14f)*((1-up)*f.scale);
                var cloth=Vector3.Scale(size,new Vector3(1.18f,.36f+.76f*up,1.2f));
                streetKit.Add(StreetKit.Item.Hood,f.coat,Matrix4x4.TRS(crown,facing,cloth));
                if(rig!=null&&up<1&&(f.wear&RainSoaked501)==0){
                    var goal=crown+facing*new Vector3(-.14f,.16f,.04f)*f.scale;
                    ArmTo(rig.left,Vector3.Lerp(rig.left.wrist.position,goal,Mathf.Sin(up*Mathf.PI)),-rig.body.right);
                }
            }
            if(umbrella){
                Put(StreetKit.Item.Umbrella,hand,0);
                float spread=Mathf.SmoothStep(.09f,1,f.rainOpen501);
                var hub=hand+facing*Vector3.Scale(StreetKit.RainHub501,size);
                var fabric=Vector3.Scale(size,new Vector3(spread,2.3f-1.3f*spread,spread));
                streetKit.Add(StreetKit.Item.Canopy,f.trim,Matrix4x4.TRS(hub,facing,fabric));
            }
            else {
                // Held in the fingers and turned with the hand; too small to matter further off.
                if(rig!=null&&f.act==Doing.Phone&&f.pace<.3f){
                    var phone=PhonePose77(rig.right,.0055f);
                    streetKit.Add(StreetKit.Item.Phone,0,Matrix4x4.TRS(phone.position-phone.rotation*new Vector3(0,.035f,.035f),phone.rotation,Vector3.one));
                }
            }
        }

        // ------------------------------------------------------------ groups
        bool StreetRoom(Vector2 p)=>StreetClear(p)&&FolkFree(p,.6f);
        // The same place without asking who stands there at this moment.
        bool StreetClear(Vector2 p){
            if(data.boltwood?.Opening(p,.65f)==true)return false;
            if(folkWalks.Kind(p)==FolkWalks.None||FolkOnRoad(p)&&folkWalks.Kind(p)!=FolkWalks.Walk||town.Blocked(p,.25f))return false;
            propScratch.Clear();KerbsideProps.Near(p,.25f,propScratch);
            benchScratch.Clear();KerbsideProps.Benches(p,1.3f,benchScratch);
            foreach(var bench in benchScratch)
                if(Mathf.Abs(Vector2.Dot(p-bench.position,new Vector2(-bench.forward.y,bench.forward.x)))<1.15f&&Mathf.Abs(Vector2.Dot(p-bench.position,bench.forward))<.75f)return false;
            return propScratch.Count==0&&!town.KerbsideTrunk(p,.45f)&&!ParkedAt(p,.3f);
        }
        // Someone just made: maybe they have company, or have stopped.
        void StreetCompany(int slot,Folk f,Vector2 p,float bearing,int room){
            if(f.jogger)return;
            float roll=Valley.Hash01(f.id,31);
            bool rain=Valley.Weather==2,dark=Valley.Hour<6||Valley.Hour>=21;
            bool downtown=Crowd71&&DistrictOf(p)==Valley.District.Downtown;
            if(roll<(downtown?.32f:.24f)){
                var ahead=Direction(bearing);
                var right=new Vector2(-ahead.y,ahead.x);
                int companions=downtown&&roll<.12f?2:1;
                for(int way=1;way>=-1&&companions>0&&room>0;way-=2){
                    var q=p+right*(way*.75f);
                    if(!StreetRoom(q)||FolkOnRoad(q)||downtown&&town.Paving(q)==1)continue;
                    int other=FolkSlot();if(other<0)return;
                    var g=FolkMake(other,q,bearing);
                    g.jogger=false;g.lead=slot;g.leadId=f.id;g.beside=way*.75f;g.speed=f.speed;
                    g.phase=Mathf.Repeat(f.phase+(way>0?.37f:.69f),1);
                    if(f.group==0)f.group=++groupSerial;
                    g.group=f.group;room--;companions--;
                }
            }else if(roll<(downtown?.41f:.31f)){
                // Leave room for passersby at the corners.
                float pick=Valley.Hash01(f.id,32);
                int size=Mathf.Min(pick<(downtown?.6f:.8f)?2:3,room+1);
                if(size<2)return;
                float radius=(size==2?.52f:.66f)*1.18f,turn=bearing;
                var centre=p+Direction(turn)*radius;
                for(int k=1;k<size;k++){
                    var q=centre+Direction(turn+Mathf.PI+k*2*Mathf.PI/size)*radius;
                    if(!StreetRoom(q)||FolkOnRoad(q)||downtown&&town.Paving(q)==1)return;
                }
                int group=++groupSerial;
                float stay=30+100*Valley.Hash01(f.id,33);
                void Join(Folk g){
                    g.state=FolkState.Standing;g.act=Doing.Talk;g.group=group;g.face=centre;g.clock=stay;g.pace=0;g.jogger=false;g.speed=1.3f;
                    g.heading=g.want=Heading(centre-g.map);
                    g.wear&=~(1<<(int)StreetKit.Item.Tote);
                }
                Join(f);
                for(int k=1;k<size;k++){
                    int other=FolkSlot();if(other<0)return;
                    Join(FolkMake(other,centre+Direction(turn+Mathf.PI+k*2*Mathf.PI/size)*radius,turn));
                }
            }else if(roll<(rain?.31f:dark?.45f:.49f)){
                // Stopped to look at a phone, turned to where the walk is open.
                FolkBestRun(p,out float open);
                if(FolkRun(p,Direction(open),3)<2)return;
                f.state=FolkState.Standing;f.act=Doing.Phone;f.pace=0;f.clock=12+50*Valley.Hash01(f.id,34);
                f.heading=f.want=open;f.face=p+Direction(open);
            }
        }

        // ------------------------------------------------------------ anchors
        int StreetNewAt(Vector2 p,float bearing){
            if(folkAlive>=FolkCapacity-2)return -1;
            int slot=FolkSlot();
            if(slot<0)return -1;
            var f=FolkMake(slot,p,bearing);
            f.jogger=false;f.pace=0;f.speed=1.3f;
            return slot;
        }
        bool StreetTaken(Vector2 p,float reach){
            for(int i=0;i<folks.Length;i++)if(folks[i].alive&&(folks[i].map-p).sqrMagnitude<reach*reach)return true;
            return (p-player).sqrMagnitude<2.5f*2.5f;
        }
        // Benches and bus stops fill when they are out of sight, or at once after a move.
        // Late foot traffic stays by the food counters, away from closed shops.
        static bool ShopOpen71(int i)=>Valley.Hour>=21?i==2||i==3||i==10:i!=5&&i!=6;
        void StreetAnchors(Vector2 eye,bool all){
            Shelter28Sitters(all);
            float h=Valley.Hour;
            bool downtown=Crowd71&&DistrictOf(eye)==Valley.District.Downtown;
            int ceiling=folkAlive+CrowdRoom99;
            if(downtown)ceiling=Mathf.Min(ceiling,folkTarget+Factions28Bodies+coop16FarFolk+(coop16On?0:folkTarget/24));
            if(folkAlive>=ceiling)return;
            bool rain=Valley.Weather==2||Valley.Rain>.08f;
            float day=h<7||h>=22?.04f:h<9?.2f:h<18?.45f:h<20?.25f:.1f;
            if(Valley.Weather==1)day*=.8f;
            bool Hidden(Vector2 p)=>all||!CrowdSeen99(p);
            // Let a shopper join the walk from an unseen door.
            if(downtown&&h>=8&&h<24){
                int start=Valley.HashInt(folkSpawnSerial,fronts.Length);
                for(int k=0;k<fronts.Length;k++){
                    int i=(start+k)%fronts.Length;
                    if(!ShopOpen71(i))continue;
                    var front=fronts[i];
                    if((front.door-eye).sqrMagnitude>85*85||StreetTaken(front.door,4))continue;
                    var outwards=(front.lane-front.door).normalized;
                    for(float step=.5f;step<=3;step+=.5f){
                        var p=front.door+outwards*step;
                        if(folkWalks.Kind(p)!=FolkWalks.Walk||!Hidden(p)||!StreetRoom(p)||!Clear22(p,.25f))continue;
                        if(StreetNewAt(p,Heading(outwards))<0)return;
                        if(folkAlive>=ceiling)return;
                        break;
                    }
                    break;
                }
            }
            if(!rain){
                benchScratch.Clear();
                KerbsideProps.Benches(eye,75,benchScratch);
                foreach(var bench in benchScratch){
                    var along=new Vector2(-bench.forward.y,bench.forward.x);
                    for(int seat=-1;seat<=1;seat+=2){
                        var p=bench.position+along*(seat*.45f)-bench.forward*.02f;
                        float roll=Valley.Hash01(p.x,p.y,(int)h+11);
                        if(roll>day*(seat<0?1:.55f)||StreetTaken(p,.6f)||!Hidden(p)||ParkedAt(p+bench.forward*.45f,.2f))continue;
                        int slot=StreetNewAt(p,Heading(bench.forward));
                        if(slot<0)return;
                        var f=folks[slot];
                        f.state=FolkState.Sitting;f.act=Valley.Hash01(f.id,41)<.45f?Doing.SitPhone:Doing.Sit;
                        f.lift=bench.lift;f.clock=1e6f;f.face=p+bench.forward;
                        f.wear&=~((1<<(int)StreetKit.Item.Umbrella)|(1<<(int)StreetKit.Item.Hood));
                        if(folkAlive>=ceiling)return;
                    }
                }
            }
            if(lifeStops.Count==0)town.LifeStopList(lifeStops);
            float busy=h<6||h>=23?0:h<7?.4f:h<10?1:h<15?.6f:h<19?.9f:.3f;
            foreach(var stop in lifeStops){
                if((stop.pole-eye).sqrMagnitude>85*85||busy<=0)continue;
                if(!RoadNear(stop.pole,out var road))continue;
                var away=stop.pole-road.point;
                if(away.sqrMagnitude<.01f)continue;
                away.Normalize();
                var along=new Vector2(-away.y,away.x);
                int want=Mathf.RoundToInt(busy*(1+3*Valley.Hash01(stop.pole.x,stop.pole.y,(int)h+5)));
                want=Mathf.Min(want,2);
                int here=0;
                for(int i=0;i<folks.Length;i++)if(folks[i].alive&&folks[i].act==Doing.Bus&&!Assigned22(folks[i])&&(folks[i].map-stop.pole).sqrMagnitude<30)here++;
                for(int k=0;k<9&&here<want;k++){
                    var p=stop.pole+away*(.55f+k/3*.7f)+along*((k%3-1)*(1.4f)+(Valley.Hash01(stop.pole.x,stop.pole.y,k)-.5f)*.3f);
                    if(!Hidden(p)||!StreetRoom(p)||FolkOnRoad(p))continue;
                    int slot=StreetNewAt(p,Heading(-away));
                    if(slot<0)return;
                    var f=folks[slot];
                    f.state=FolkState.Standing;f.act=Doing.Bus;f.clock=1e6f;
                    if(rain){
                        f.wear=(f.wear&~RainKit501)|RainHood501;
                        RainArrive501(f,f.wear);
                    }
                    float turn=(Valley.Hash01(f.id,42)-.5f)*1.9f;
                    f.heading=f.want=Heading(-away)+turn;f.face=p+Direction(f.heading);
                    if(Valley.Hash01(f.id,43)<.35f)f.act=Doing.Bus;
                    here++;
                    if(folkAlive>=ceiling)return;
                }
            }
        }

        // ------------------------------------------------------------ furniture
        // Cut what stands on the pavement out of the walk raster, one cell a tick,
        // once the street furniture of that cell has been placed.
        // Static helper keeps StreetFurnish free of per-iteration closure allocations.
        static void StreetCut(FolkWalks.Cell walk,Vector2 origin,Vector2 p,float r){
            const int side=FolkWalks.Side;
            int x0=Mathf.Max(0,Mathf.FloorToInt((p.x-r-origin.x)*2)),x1=Mathf.Min(side-1,Mathf.FloorToInt((p.x+r-origin.x)*2));
            int y0=Mathf.Max(0,Mathf.FloorToInt((p.y-r-origin.y)*2)),y1=Mathf.Min(side-1,Mathf.FloorToInt((p.y+r-origin.y)*2));
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
                if((origin+new Vector2(x+.5f,y+.5f)*.5f-p).sqrMagnitude<r*r)walk.kind[y*side+x]=FolkWalks.None;
        }
        void StreetFurnish(Vector2 eye){
            if(kerbside==null)return;
            var mid=Cell(eye);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var key=mid+new Vector2Int(i,j);
                var walk=folkWalks.Get(key);
                if(walk==null||!kerbside.cells.TryGetValue(key,out var built)||!built.done)continue;
                // Again whenever a neighbour has since been furnished: its things reach over the edge.
                int around=0;
                for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)
                    if(kerbside.cells.TryGetValue(key+new Vector2Int(x,y),out var next)&&next.done)around++;
                if(walk.furnished>=around)continue;
                float began=Time.realtimeSinceStartup;
                int collections=System.GC.CollectionCount(0);
                walk.furnished=around;
                var origin=WorldData.Origin(key);
                const int side=FolkWalks.Side;
                if(built.solid!=null)for(int y=0;y<side;y++)for(int x=0;x<side;x++)
                    if(built.solid[(y+6)*300+x+6]!=0)walk.kind[y*side+x]=FolkWalks.None;
                propScratch.Clear();KerbsideProps.Near(origin+Vector2.one*72,104,propScratch);
                foreach(var prop in propScratch)StreetCut(walk,origin,prop.position,prop.radius+.22f);
                // A bench is longer than its footprint circle.
                benchScratch.Clear();KerbsideProps.Benches(origin+Vector2.one*72,104,benchScratch);
                foreach(var bench in benchScratch){
                    var along=new Vector2(-bench.forward.y,bench.forward.x);
                    StreetCut(walk,origin,bench.position+along*.65f,.55f);StreetCut(walk,origin,bench.position-along*.65f,.55f);
                }
                float cut=Time.realtimeSinceStartup;
                trunkScratch.Clear();town.LifeTrunks(key,trunkScratch);
                float listed=Time.realtimeSinceStartup;
                foreach(var trunk in trunkScratch)StreetCut(walk,origin,trunk,.55f);
                // Compact in place instead of RemoveAll with a capturing lambda that allocates 9 closures per frame.
                int kept=0;
                for(int k=0;k<walk.spots.Count;k++){
                    var p=walk.spots[k];
                    if(walk.kind[Mathf.FloorToInt((p.y-origin.y)*2)*side+Mathf.FloorToInt((p.x-origin.x)*2)]!=FolkWalks.None)
                        walk.spots[kept++]=p;
                }
                if(kept<walk.spots.Count)walk.spots.RemoveRange(kept,walk.spots.Count-kept);
                furnished++;
                float took=(Time.realtimeSinceStartup-began)*1000;
                if(took>6)Debug.Log($"AMHERST life furnish {key} {took:F1} ms: props {(cut-began)*1000:F1} trunks {(listed-cut)*1000:F1} ({trunkScratch.Count}) gc {System.GC.CollectionCount(0)-collections}");
                furnishWorst=System.Math.Max(furnishWorst,(Time.realtimeSinceStartup-began)*1000);
                // Anyone standing where something turned out to be steps off it.
                for(int k=0;k<folks.Length;k++){
                    var f=folks[k];
                    if(!f.alive||f.park100!=null||f.state!=FolkState.Standing||folkWalks.Kind(f.map)!=FolkWalks.None||Cell(f.map)!=key)continue;
                    if(Protected22(k,f))continue;
                    if(!CrowdSeen99(f.map)&&!Coop29Keeps(f.map,90))FolkRemove(k);
                    else{f.state=FolkState.Walking;f.act=Doing.None;f.pace=0;f.think=0;}
                }
                return;
            }
        }
        void StreetTick(Vector2 eye,float dt,bool filled){
            long h17=Load13.Begin();StreetFurnish(eye);Load13.End(Load13.FolkFurnish,h17);
            if((anchorClock-=dt)>0&&!filled)return;
            anchorClock=.6f;
            h17=Load13.Begin();StreetAnchors(eye,filled);Load13.End(Load13.FolkAnchors,h17);
        }

        // ------------------------------------------------------------ side by side
        // True when this walker is keeping beside another and has been moved for this frame.
        bool StreetFollow(Folk f,ref float wanted,ref float nudge,float dt){
            if(f.lead<0)return false;
            var g=folks[f.lead];
            if(!g.alive||g.id!=f.leadId||(g.map-f.map).sqrMagnitude>9*9){f.lead=-1;f.think=0;return false;}
            // Strayed into the carriageway off a crossing: go their own way.
            if(g.state!=FolkState.Crossing&&f.state!=FolkState.Crossing&&folkWalks.Kind(f.map)==FolkWalks.None&&FolkOnRoad(f.map)){f.lead=-1;f.think=0;return false;}
            var ahead=Direction(g.heading);var right=new Vector2(-ahead.y,ahead.x);
            // Someone still crossing finishes first, even when the other one waits for a conversation shot.
            if(g.state==FolkState.Waiting||g.cine132Wait&&f.state!=FolkState.Crossing){
                f.state=FolkState.Walking;wanted=(g.map-f.map).sqrMagnitude>1.2f*1.2f&&!g.cine132Wait?.7f:0;
                if(!g.cine132Wait)f.heading=FolkTurn(f.heading,wanted>0?Heading(g.map-f.map):Heading(g.goal-f.map),4*dt);
                return true;
            }
            if(g.state==FolkState.Crossing){
                if(f.state!=FolkState.Crossing){f.state=FolkState.Crossing;folkCrossings++;}
                f.goal=g.goal+right*f.beside;
                if(folkWalks.Kind(f.goal)!=FolkWalks.Walk||town.Paving(f.goal)==1)f.goal=g.goal;
                f.heading=FolkTurn(f.heading,Heading(f.goal-f.map),5*dt);wanted=1.14f;
                if((f.goal-f.map).sqrMagnitude<.3f)f.state=FolkState.Walking;
                return true;
            }
            if(f.state==FolkState.Crossing){
                if((f.goal-f.map).sqrMagnitude<.3f||folkWalks.Kind(f.map)==FolkWalks.Walk&&(f.goal-f.map).sqrMagnitude<2)f.state=FolkState.Walking;
                else{f.heading=FolkTurn(f.heading,Heading(f.goal-f.map),5*dt);wanted=1.12f;return true;}
            }
            var target=g.map+right*f.beside;
            // Where the walk narrows, fall in behind.
            if(folkWalks.Kind(target)==FolkWalks.None)target=g.map-ahead*(f.beside>0?.95f:1.85f);
            var gap=target-f.map;
            float along=Vector2.Dot(gap,ahead),across=Vector2.Dot(gap,right);
            f.heading=FolkTurn(f.heading,g.heading+Mathf.Clamp(across*.45f,-.6f,.6f),4*dt);
            wanted=g.pace<.2f&&gap.sqrMagnitude<.5f?0:Mathf.Clamp(g.pace+along*.55f,0,1.3f);
            return true;
        }
    }
    public sealed partial class Neighborhood
    {
        internal void LifeTrunks(Vector2Int key,List<Vector2> into){
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                if(!active.TryGetValue(key+new Vector2Int(x,y),out var block)||block.grove==null)continue;
                var grove=block.grove;
                for(int i=0;i<grove.Count;i++){
                    var p=new Vector2(grove[i].pose.m03,-grove[i].pose.m23);
                    if(WorldData.Cell(p)==key)into.Add(p);
                }
            }
        }
    }
}
