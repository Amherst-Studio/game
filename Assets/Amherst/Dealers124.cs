using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal enum Market124 { Sport, Manual, Used, Work, New, Rally }
        internal sealed class Row124 {
            internal Vector2 center,across,front;
            internal float yaw;
            internal int count;
            internal string name,who;
            internal Market124 kind;
            internal readonly bool dealer127Counter;
            internal readonly int stockSeed;
            internal Row124(int stockSeed,string name,float x,float y,float degrees,int count,Market124 kind,string who,bool dealer127Counter=false){
                this.stockSeed=stockSeed;this.dealer127Counter=dealer127Counter;
                this.name=name;center=new(x,y);this.kind=kind;this.count=count;
                this.who=who;yaw=degrees*Mathf.Deg2Rad;
                front=Direction(yaw);across=new(-front.y,front.x);
            }
            internal bool Sport=>kind==Market124.Sport;
            internal Vector2 Spot(int i)=>center+across*((i-(count+(Sport?-1:2))*.5f)*3.3f);
            internal Vector2 Desk=>Sport?Desk78:Spot(1)+front*4.65f+across*1.65f;
            internal Vector2 Pin=>Sport?DealerPin78:Desk;
            internal bool InRow(Vector2 p,float pad){
                var d=p-center;
                return Mathf.Abs(Vector2.Dot(d,across))<3.3f*(count+(Sport?0:3))*.5f+pad&&
                    Mathf.Abs(Vector2.Dot(d,front))<3.2f+pad;
            }
        }
        // Keep stock stable when the list changes.
        internal static readonly Row124[] dealers124={
            new(0,DealerName78,-1615,2745,0,4,Market124.Sport,"Max"),
            new(3,"Mill Bend Auto",1320.9f,1957.9f,135,4,Market124.Used,"Otis"),
            // Keep the entire row north of the driveway apron, including the counter and delivery bays.
            new(5,"North Fork Motors",-1378.9f,-2631f,-80,5,Market124.Work,"Bo",true),
            new(7,"Switchback Motors",-3654.7f,4122.2f,-34,6,Market124.Rally,"Pip"),
            new(8,"Riverbank Auto",-7500.5f,5542f,165,6,Market124.New,"Flo"),
            new(9,"East Street Exchange",-5549f,4726f,90,4,Market124.Used,"Lou"),
            new(1,"Pine Notch Auto",3615f,4313f,45,4,Market124.Manual,"Kit"),
            new(12,"Kingsway Motors",-9960.7f,6017.5f,-20,6,Market124.New,"Cal"),
            new(13,"High Bank Trucks",-9867.5f,6359.8f,160,5,Market124.Work,"Jo"),
            new(14,"Summit Auto",-9892.7f,6420.4f,-20,6,Market124.New,"Rae"),
            new(17,"Quabbin Exchange",8640f,12950f,145,4,Market124.Used,"Vic"),
        };
        static bool Salable124(int id)=>Dealer126Model(id)&&(id<100||Cars18.Have21(id-100)==id-100);
        // A peer may have the optional rally file even when this machine doesn't.
        static bool Dealer126Model(int id){
            if((uint)id<3)return true;
            int s=id-100;
            return (uint)s<Cars18.Count&&s!=Cars18.Hatchback&&s!=Cars18.Muscle&&s!=Cars18.Police&&
                s!=Cars18.Taxi&&s!=Cars18.Ambulance&&s!=Cars18.WhiteSedan;
        }
        static string StreetName124(int s)=>s switch {
            Cars18.Sedan=>"Touring sedan",Cars18.Sedan2=>"City sedan",Cars18.Wagon=>"Sport wagon",
            Cars18.Suv=>"Trail SUV",Cars18.Pickup=>"Ranch pickup",Cars18.Van=>"Cargo van",
            Cars18.BoxTruck=>"Box truck",Cars18.Juniper124=>"Juniper",Cars18.Granite124=>"Granite",
            Cars18.Orchard124=>"Orchard",_=>Rally21.Name(s)??Cars18.Body(s).name
        };
        static int List124(int model)=>model<3?Prices78[model]: (model-100) switch {
            Cars18.Sedan=>850,Cars18.Sedan2=>980,Cars18.Wagon=>1250,Cars18.Suv=>1550,
            Cars18.Pickup=>1650,Cars18.Van=>1450,Cars18.BoxTruck=>2100,
            Cars18.Juniper124 or Cars18.Granite124 or Cars18.Orchard124=>Cars18.Body(model-100).price124,
            _=>Rally21.Is(model-100)?4800+900*(model-100-Cars18.Town):1350
        };
        sealed class Offer124 {
            internal int id,paint,wear,price;
            internal Transform body;
            internal int Tint=>paint+(wear>0?Faded124:0);
        }
        sealed class Lot124 {
            internal Offer124[] stock;
            internal Transform root;
            internal CastRig clerk;
            internal Folk9Library.Set clips;
            internal int built,dealer126Step,dealer126Tags;
            internal readonly System.Collections.Generic.List<Transform> dealer126Props=new(32);
            internal Transform dealer126Sign,dealer126Flags;
            internal Vector2 dealer127Serve;
            internal void Dealer126Clear(){
                for(int i=dealer126Props.Count-1;i>=0;i--)Props124.Remove(dealer126Props[i]);
                dealer126Props.Clear();dealer126Step=dealer126Tags=0;
                dealer126Sign=dealer126Flags=null;dealer127Serve=default;
            }
        }
        readonly Lot124[] lots124=new Lot124[dealers124.Length];
        int dealer124;
        Row124 Shop124=>dealers124[dealer124];
        int Count124=>Shop124.count+(dealer124==0?3:0);
        bool Original124(int i)=>dealer124==0&&i<3;
        Offer124 OfferAt124(int i)=>lots124[dealer124].stock[i-(dealer124==0?3:0)];
        int Id124(int i)=>Original124(i)?i:OfferAt124(i).id;
        int Price124(int i)=>Original124(i)?Prices78[i]:OfferAt124(i).price;
        int PaintAt124(int i)=>Original124(i)?stockPaint78[i]:OfferAt124(i).paint;
        int WearAt124(int i)=>Original124(i)?0:OfferAt124(i).wear;

        static int UsedWear124(int index,int shape)=>28+(index*11+shape*7)%35;

        // Reserve the featured models before filling the remaining stalls.
        Lot124 Stock124(int index)=>lots124[index]??=new Lot124{stock=Lineup124(index,Cars18.Rally21Head!=null)};
        // Players with and without the optional rally file see different rows, so both can be worked out anywhere.
        static Offer124[] Lineup124(int index,bool rallies){
            var shop=dealers124[index];
            var stock=new Offer124[shop.count];
            int at=0;
            void Add(int shape){
                int wear=shop.kind==Market124.Used?UsedWear124(shop.stockSeed,shape):0;
                int list=List124(100+shape);
                // Orchard's model price already reflects its used condition.
                int price=shop.kind==Market124.Manual?Skills16.ShopPrice(420):
                    wear==0||shape==Cars18.Orchard124?list:list*(85-wear)/1000*10;
                stock[at++]=new Offer124{id=100+shape,paint=(shop.stockSeed+shape)%6,wear=wear,price=price};
            }
            if(shop.kind==Market124.New){
                Add(Cars18.Juniper124);Add(Cars18.Granite124);
            }else if(shop.kind==Market124.Used)Add(Cars18.Orchard124);
            else if(shop.kind==Market124.Work)Add(Cars18.Granite124);
            for(int pass=0;pass<2;pass++)for(int i=0;i<Cars18.Loaded&&at<shop.count;i++){
                int s=(i+shop.stockSeed*5)%Cars18.Loaded;
                if(s>=Cars18.Juniper124||!Dealer126Model(100+s)||!rallies&&Rally21.Is(s))continue;
                bool rally=Rally21.Is(s),work=s==Cars18.Van||s==Cars18.BoxTruck||s==Cars18.Pickup;
                bool special=shop.kind switch {
                    Market124.Work=>work||s==Cars18.Suv,Market124.Rally or Market124.Sport=>rally,
                    Market124.Manual=>!rally&&!work&&Manual20.Trimmable(Lean20Kind(s)),
                    _=>!work&&!rally
                };
                if(special!=(pass==0)||rally&&!special)continue;
                Add(s);
            }
            return stock;
        }

        internal static bool Reserve124(Vector2 p,float pad=2.6f){
            foreach(var shop in dealers124)if((shop.center-p).sqrMagnitude<900&&shop.InRow(p,pad))return true;
            return false;
        }
        internal static bool Block124(Vector2 p,float pad){
            foreach(var shop in dealers124){
                if((shop.center-p).sqrMagnitude>900||!shop.InRow(p,pad))continue;
                for(int i=0;i<shop.count;i++){
                    var d=p-shop.Spot(i);
                    if(Mathf.Abs(Vector2.Dot(d,shop.across))<1.02f+pad&&Mathf.Abs(Vector2.Dot(d,shop.front))<2.53f+pad)return true;
                }
            }
            return false;
        }
        // Precomputed lot boxes for worker-thread grass and plant queries.
        const float CarHalfU330=1.02f,CarHalfV330=2.53f,DeskHalfU330=.93f,DeskHalfV330=.42f,LotPad330=2.5f;
        readonly struct LotBox330 {
            internal readonly Vector2 center,across,front;
            internal readonly float minX,maxX,minY,maxY,minU,maxU,minV,maxV;
            internal readonly int stalls;
            internal readonly float stallBias,counterU,counterMinV,counterMaxV;
            internal readonly bool hasCounter,forecourt;
            internal LotBox330(Vector2 center,Vector2 across,Vector2 front,float minU,float maxU,float minV,float maxV,
                int stalls,float stallBias,bool hasCounter,float counterU,float counterMinV,float counterMaxV,bool forecourt){
                this.center=center;this.across=across;this.front=front;
                this.minU=minU;this.maxU=maxU;this.minV=minV;this.maxV=maxV;
                this.stalls=stalls;this.stallBias=stallBias;
                this.hasCounter=hasCounter;this.counterU=counterU;this.counterMinV=counterMinV;this.counterMaxV=counterMaxV;
                this.forecourt=forecourt;
                float midU=(minU+maxU)*.5f,halfU=(maxU-minU)*.5f,midV=(minV+maxV)*.5f,halfV=(maxV-minV)*.5f;
                var mid=center+across*midU+front*midV;
                float ex=Mathf.Abs(across.x)*halfU+Mathf.Abs(front.x)*halfV+1e-4f;
                float ey=Mathf.Abs(across.y)*halfU+Mathf.Abs(front.y)*halfV+1e-4f;
                minX=mid.x-ex;maxX=mid.x+ex;minY=mid.y-ey;maxY=mid.y+ey;
            }
            internal int Test(Vector2 p,float margin){
                if(p.x<minX||p.x>maxX||p.y<minY||p.y>maxY)return 0;
                var d=p-center;
                float u=d.x*across.x+d.y*across.y,v=d.x*front.x+d.y*front.y;
                if(u<minU||u>maxU||v<minV||v>maxV)return 0;
                // Nothing grows directly under a display car, delivery bay or counter.
                if(stalls>0&&Mathf.Abs(v)<CarHalfV330+margin){
                    int i=Mathf.Clamp(Mathf.RoundToInt(u*(1f/3.3f)+stallBias),0,stalls-1);
                    if(Mathf.Abs(u-(i-stallBias)*3.3f)<CarHalfU330+margin)return 2;
                }
                if(hasCounter&&Mathf.Abs(u-counterU)<DeskHalfU330+margin&&v>counterMinV-margin&&v<counterMaxV+margin)return 2;
                if(forecourt&&Mathf.Abs(v)<CarHalfV330+margin&&(Mathf.Abs(u)<CarHalfU330+margin||
                    Mathf.Abs(u-5.6f)<CarHalfU330+margin||Mathf.Abs(u-8.35f)<CarHalfU330+margin||Mathf.Abs(u-12f)<CarHalfU330+margin))return 2;
                return 1;
            }
        }
        // Built once before the first query so grass workers only do lock-free reads.
        static class LotTable330 {
            internal static readonly LotBox330[] lots;
            internal static readonly System.Collections.Generic.Dictionary<long,int> cells;
            internal static long Key(Vector2 p)=>Key(Mathf.FloorToInt(p.x*.03125f),Mathf.FloorToInt(p.y*.03125f));
            static long Key(int cx,int cy)=>((long)cx<<32)|(uint)cy;
            static LotTable330(){
                int extra=0;
                for(int idx=0;idx<dealers124.Length;idx++)if(dealers124[idx].Sport)extra++;
                lots=new LotBox330[dealers124.Length+extra];
                cells=new System.Collections.Generic.Dictionary<long,int>(64);
                int at=0;
                void Add(LotBox330 box){
                    int bit=1<<at;
                    lots[at++]=box;
                    int x0=Mathf.FloorToInt((box.minX-.5f)*.03125f),x1=Mathf.FloorToInt((box.maxX+.5f)*.03125f);
                    int y0=Mathf.FloorToInt((box.minY-.5f)*.03125f),y1=Mathf.FloorToInt((box.maxY+.5f)*.03125f);
                    for(int cy=y0;cy<=y1;cy++)for(int cx=x0;cx<=x1;cx++){
                        long k=Key(cx,cy);
                        cells[k]=(cells.TryGetValue(k,out int m)?m:0)|bit;
                    }
                }
                for(int idx=0;idx<dealers124.Length;idx++){
                    var shop=dealers124[idx];
                    int stalls=shop.Sport?shop.count:shop.count+3;
                    float bias=(shop.count+(shop.Sport?-1:2))*.5f;
                    var first=shop.Spot(0)-shop.center;
                    var last=shop.Spot(stalls-1)-shop.center;
                    float minU=Mathf.Min(Vector2.Dot(first,shop.across),Vector2.Dot(last,shop.across))-CarHalfU330;
                    float maxU=Mathf.Max(Vector2.Dot(first,shop.across),Vector2.Dot(last,shop.across))+CarHalfU330;
                    float minV=-CarHalfV330,maxV=CarHalfV330;
                    bool hasCounter=!shop.Sport;
                    float counterU=0,cMinV=0,cMaxV=0;
                    if(hasCounter){
                        var desk=shop.Desk-shop.center;
                        counterU=Vector2.Dot(desk,shop.across);
                        float deskV=Vector2.Dot(desk,shop.front);
                        cMinV=deskV-DeskHalfV330;
                        cMaxV=deskV+(shop.dealer127Counter?.98f+DeskHalfV330:DeskHalfV330);
                        minU=Mathf.Min(minU,counterU-DeskHalfU330);maxU=Mathf.Max(maxU,counterU+DeskHalfU330);
                        minV=Mathf.Min(minV,cMinV);maxV=Mathf.Max(maxV,cMaxV);
                    }
                    Add(new LotBox330(shop.center,shop.across,shop.front,
                        minU-LotPad330,maxU+LotPad330,minV-LotPad330,maxV+LotPad330,
                        stalls,bias,hasCounter,counterU,cMinV,cMaxV,false));
                    if(shop.Sport){
                        // Cover Zbylut's separate forecourt delivery bays and outdoor display car.
                        float showU=Vector2.Dot(DisplayAt78(2)-Delivery78,shop.across);
                        Add(new LotBox330(Delivery78,shop.across,shop.front,
                            -CarHalfU330-LotPad330,Mathf.Max(8.35f,showU)+CarHalfU330+LotPad330,
                            -CarHalfV330-LotPad330,CarHalfV330+LotPad330,0,0,false,0,0,0,true));
                    }
                }
            }
        }
        // Returns 0 outside dealer lots, 1 on mown lot/aisle/+2.5 m pad, 2 under a display car, bay or counter.
        internal static int DealerLot330(Vector2 p,float margin=0){
            if(!LotTable330.cells.TryGetValue(LotTable330.Key(p),out int mask))return 0;
            int hit=0;
            for(int i=0;mask!=0;i++,mask>>=1){
                if((mask&1)==0)continue;
                int state=LotTable330.lots[i].Test(p,margin);
                if(state==2)return 2;
                if(state>hit)hit=state;
            }
            return hit;
        }
        void BuildSpot124(Row124 shop,Lot124 lot){
            int i=lot.built++;
            var offer=lot.stock[i];
            var shell=Cars18.Body(offer.id-100);
            var p=shop.Spot(i);
            var t=offer.body=Node78(lot.root,NameOf78(offer.id),Vector3.zero);
            t.SetPositionAndRotation(data.World(p,.012f),data.Orientation(p,shop.yaw));
            Collider78(t,2*shell.width,2*shell.length);
        }
        // Match the recording even when the installed body order changes.
        internal static bool Clerk124Female(int index)=>index is 1 or 2 or 4 or 7 or 8 or 11 or 13 or 14 or 16;
        static int Clerk135Body(int index,Row124 shop)=>People20Body(78+index,Clerk124Female(shop.stockSeed));
        void Seller124(int index,Row124 shop,Lot124 lot){
            if(!folk9On||folk9Library==null)return;
            int body=Clerk135Body(index,shop);
            lot.clerk=new CastRig(folk9Prefabs[body],lot.root,body);
            lot.clerk.person.Wear(index%4);
            lot.clips=folk9Library.sets[folk9Female[body]];
        }
        bool Dealer126Nearby(Vector2 center,bool server){
            if(!server&&(player-center).sqrMagnitude<185*185)return true;
            if(coop16On)foreach(var g in coop16Guests)
                if(g!=null&&g.here&&g.heard&&(g.map-center).sqrMagnitude<185*185)return true;
            return false;
        }
        bool Dealer126ClearAt(Vector2 p,float margin)=>!town.InBuilding(p)&&!town.KerbsideDriveway(p)&&
            (!RoadNear(p,out var road)||road.distance>road.width+margin);
        bool Dealer127Clear(int index,Vector2 p,float margin){
            for(int i=0;i<3;i++)if((p-BayAt85(i,index)).sqrMagnitude<=1.44f)return false;
            return Dealer126ClearAt(p,margin);
        }
        void Dealer127Desk(int index,Row124 shop,Lot124 lot){
            // Keep the clerk, desk and customer within the existing talk radius.
            for(int n=0;n<7;n++){
                float yaw=shop.yaw+Mathf.Deg2Rad*((n+1)/2*30*(n%2==0?-1:1));
                var face=Direction(yaw);var side=new Vector2(-face.y,face.x);
                var p=shop.Desk+face*.98f;
                if(!Dealer127Clear(index,p,.55f)||!Dealer127Clear(index,shop.Desk+face*1.96f,.4f))continue;
                bool clear=true;
                for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2)
                    clear&=Dealer127Clear(index,p+side*(.93f*j)+face*(.42f*k),.2f);
                if(!clear)continue;
                lot.dealer127Serve=face;
                lot.dealer126Props.Add(Props124.Place(Props124.Kind.Desk,data.World(p),yaw*Mathf.Rad2Deg+180));
                return;
            }
        }
        // North Fork has little room behind the cars. Try both edges.
        void Dealer126Banner(int index,Row124 shop,Lot124 lot){
            float yaw=shop.yaw*Mathf.Rad2Deg+180;
            var first=shop.Spot(0);var last=shop.Spot(shop.count-1);
            var middle=(first+last)*.5f;
            var ink=Color.HSVToRGB(Mathf.Repeat(index*.381966f,.999f),.42f,.98f);
            Vector2 lampA=default,lampB=default;
            for(int n=0;n<(shop.dealer127Counter?32:8);n++){
                float back=n<8?2.7f+(n%4)*.42f:-3.65f-((n-8)%6)*.5f;
                float edge=n<8?(n<4?1.27f:.68f):1.45f-((n-8)/6)*.75f;
                var left=first-shop.across*edge-shop.front*back;
                var right=last+shop.across*edge-shop.front*back;
                if(!Dealer127Clear(index,left,.45f)||!Dealer127Clear(index,right,.45f))continue;
                var a=data.World(left);var b=data.World(right);
                lampA=left;lampB=right;
                lot.dealer126Props.Add(Props124.Place(Props124.Kind.Lamp,a,yaw,ink));
                lot.dealer126Props.Add(Props124.Place(Props124.Kind.Lamp,b,yaw,ink));
                var flags=lot.dealer126Flags=Props124.Place(Props124.Kind.Flags,(a+b)*.5f+Vector3.up*6,yaw,ink);
                flags.rotation=Quaternion.FromToRotation(Vector3.right,(b-a).normalized);
                flags.localScale=new Vector3((b-a).magnitude/12,1,1);
                lot.dealer126Props.Add(flags);
                break;
            }
            bool low=shop.kind==Market124.Used||shop.kind==Market124.Manual;
            for(int n=0;n<(shop.dealer127Counter?36:12);n++){
                float side=((n+index)%3-1)*2.15f;
                var p=low&&n<3?last-shop.across*(.45f+n*.5f)+shop.front*3.55f:
                    middle+shop.across*side-shop.front*(3.54f+.38f*(n/3));
                if(n>=12){
                    p=last-shop.across*((n%3+1)*1.12f)+shop.front*(3.78f+.45f*((n-12)/3));
                    if((p-shop.Desk).sqrMagnitude<10)continue;
                }
                if(shop.dealer127Counter&&lot.dealer126Flags&&
                    ((p-lampA).sqrMagnitude<4||(p-lampB).sqrMagnitude<4))continue;
                if(!Dealer127Clear(index,p,.55f)||!Dealer127Clear(index,p-shop.across*1.5f,.55f)||
                    !Dealer127Clear(index,p+shop.across*1.5f,.55f))continue;
                lot.dealer126Sign=Props124.Place(low?Props124.Kind.Monument:Props124.Kind.PoleSign,
                    data.World(p),yaw,shop.name.ToUpperInvariant());
                lot.dealer126Props.Add(lot.dealer126Sign);
                break;
            }
        }
        void Dealer126Price(Lot124 lot,Transform body,int price,float length,float height){
            var sticker=Props124.Place(Props124.Kind.Sticker,body.position,0,"$"+price);
            sticker.SetParent(body,false);
            sticker.SetLocalPositionAndRotation(new Vector3(0,Mathf.Min(.74f,height*.4f),length+.024f),Quaternion.Euler(0,180,0));
            lot.dealer126Props.Add(sticker);
        }
        void Dealer126Dress(int index,Row124 shop,Lot124 lot,bool server){
            int step=lot.dealer126Step++;
            if(step<shop.count){
                var offer=lot.stock[step];
                var shell=Cars18.Body(offer.id-100);
                if(!server)Dealer126Price(lot,offer.body,offer.price,shell.length,shell.height);
                for(int n=0;n<(shop.dealer127Counter?16:4);n++){
                    float end=n%8<4?shell.back-shell.radius-.09f-.24f*(n%4):shell.front+shell.radius+.09f+.24f*(n%4);
                    var p=shop.Spot(step)+shop.front*end;
                    if(n>=8)p+=shop.across*((n%2==0?1:-1)*.28f);
                    if(!Dealer127Clear(index,p,.25f)||!Dealer127Clear(index,p+shop.across*.88f,.2f)||
                        !Dealer127Clear(index,p-shop.across*.88f,.2f))continue;
                    lot.dealer126Props.Add(Props124.Place(Props124.Kind.WheelStop,data.World(p),shop.yaw*Mathf.Rad2Deg));
                    break;
                }
            }else if(step==shop.count)Dealer126Banner(index,shop,lot);
            else if(shop.dealer127Counter)Dealer127Desk(index,shop,lot);
            else Dealer126Showroom(lot,step-shop.count-1);
        }
        void LotsTick124(){
            if(town==null)return;
            bool server=Valley.Headless||coop16ServerOn;
            if(!server)town.sales124=this;
            bool built=false;
            for(int index=0;index<dealers124.Length;index++){
                var shop=dealers124[index];
                bool near=Dealer126Nearby(shop.center,server);
                var lot=lots124[index];
                if(lot?.root&&lot.root.gameObject.activeSelf!=near)lot.root.gameObject.SetActive(near);
                if(!near){
                    if(lot!=null&&(lot.dealer126Step>0||lot.dealer126Tags>0))lot.Dealer126Clear();
                    continue;
                }
                lot??=Stock124(index);
                if(!built){
                    if(!server&&!lot.root){
                        lot.root=Node78(transform,shop.name,Vector3.zero);
                        if(index!=0)Seller124(index,shop,lot);
                        built=true;
                    }else if(!server&&lot.built<shop.count){BuildSpot124(shop,lot);built=true;}
                    else if(!server&&shop.Sport&&lot.dealer126Tags<3&&show78[lot.dealer126Tags]){
                        int i=lot.dealer126Tags++;
                        Dealer126Price(lot,show78[i],Prices78[i],i==0?2.4f:i==1?2.19f:Cars18.Body(Cars18.Muscle).length,1.45f);
                        built=true;
                    }else if(lot.dealer126Step<shop.count+1+(shop.Sport&&town.DealerFound78?13:shop.dealer127Counter?1:0)){
                        Dealer126Dress(index,shop,lot,server);built=true;
                    }
                }
                if(lot.clerk==null)continue;
                float d=(player-shop.Desk).sqrMagnitude;
                bool serve=DealerOpen78&&d<60*60;
                if(lot.clerk.body.gameObject.activeSelf!=serve)lot.clerk.body.gameObject.SetActive(serve);
                if(serve)RaceSteps59(lot.clerk,data.World(shop.Desk,.015f),d<16?Heading(player-shop.Desk):
                    lot.dealer127Serve!=default?Heading(lot.dealer127Serve):shop.yaw,
                    Valley.Time,Time.deltaTime,lot.clips[d<16?"gestic_talk_relaxed_01":"idle_neutral_01"],0);
            }
        }
        int preview124=-1;
        internal void SubmitLots124(Neighborhood scene,Vector3 eye,Plane[] planes){
            foreach(var lot in lots124){
                if(lot==null||!lot.root||!lot.root.gameObject.activeSelf)continue;
                for(int i=0;i<lot.built;i++){
                    var offer=lot.stock[i];
                    int tint=DealerUp78&&lot==lots124[dealer124]&&preview124==i?finish78+(offer.wear>0?Faded124:0):offer.Tint;
                    scene.Show124(offer.id-100,offer.body.localToWorldMatrix,BodyPaint78(tint),eye,planes);
                }
            }
        }
    }

    public sealed partial class Neighborhood
    {
        internal Homecoming sales124;
        internal void Show124(int shape,Matrix4x4 pose,int color,Vector3 eye,Plane[] planes)=>
            fleet.Add(shape,pose,color,false,false,0,eye,planes);
    }
}
