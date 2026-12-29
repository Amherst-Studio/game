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
            internal string name,who,line,shortfall;
            internal Market124 kind;
            internal Row124(string name,float x,float y,float degrees,int count,Market124 kind,string who,string line,string shortfall=null){
                this.name=name;center=new(x,y);this.kind=kind;this.count=count;
                this.who=who;this.line=line;this.shortfall=shortfall;yaw=degrees*Mathf.Deg2Rad;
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
        internal static readonly Row124[] dealers124={
            new(DealerName78,-1615,2745,0,4,Market124.Sport,"Max","The windows are free. Everything behind them costs extra."),
            new(Tuning20Name,-417f,1454f,90,4,Market124.Manual,"Kit","The third pedal is free. Lessons cost a sandwich.","Let me find you a smaller payment. Try first gear."),
            new("Bay Street Motors",-416f,1478f,90,4,Market124.Used,"June","The last owner was a little old lady with a very heavy foot.","My calculator says walk. It can be blunt."),
            new("Mill Bend Auto",1320.9f,1957.9f,135,4,Market124.Used,"Otis","The paint has seen better days. So have I.","I can knock off the pine tree air freshener."),
            new("Eastbound Trucks",1268f,2015f,-45,4,Market124.Work,"Fern","Bring a tape measure. Everyone lies about their couch.","That budget gets you the tailgate."),
            new("North Fork Motors",-1380.1f,-2618.5f,-80,5,Market124.Work,"Bo","That bed takes a ton of mulch or half a dorm room.","Even the short bed comes up short."),
            new("Orchard Row",-452f,5326f,90,5,Market124.Used,"Sal","The dent was there when I met it.","We take cash. Apples are out of season."),
            new("Switchback Motors",-3654.7f,4122.2f,-34,6,Market124.Rally,"Pip","We wash the mud off. You get to put it back.","You have the speed. You need the funding."),
            new("Riverbank Auto",-7500.5f,5542f,165,6,Market124.New,"Flo","That new car smell lasts until your first drive through.","Want to check under the couch cushions?"),
            new("East Street Exchange",-5549f,4726f,90,4,Market124.Used,"Lou","One careful owner. We have no idea about the other two.","That offer needs a little more zero."),
            new("Pine Notch Auto",3615f,4313f,45,4,Market124.Rally,"Dex","If you hear gravel, you picked the right road.","The gravel is free. The rest adds up."),
            new("Granary Trucks",7526f,9856f,0,4,Market124.Work,"Bea","The van fits a whole band if the drummer walks.","At that price I can lend you a wheelbarrow."),
            new("Kingsway Motors",-9960.7f,6017.5f,-20,6,Market124.New,"Cal","We include a spare. The tire, not the car.","My pencil is sharp. It cannot print money."),
            new("High Bank Trucks",-9867.5f,6359.8f,160,5,Market124.Work,"Jo","You buy a truck, your friends all move the same week.","Have the friends with the couch chip in."),
            new("Summit Auto",-9892.7f,6420.4f,-20,6,Market124.New,"Rae","Our cup holders passed the big iced coffee test.","We can skip the coffee. Still a little short."),
            new("Millrace Motor Co",-9746f,5751f,0,5,Market124.New,"Gus","Go ahead and kick a tire. The tires know the drill.","A tire kick is free. The second one too."),
            new("Canal Auto",-9460.7f,7536.5f,45,4,Market124.Used,"Nell","The radio works. That covers most of the squeaks.","That covers the radio and one speaker."),
            new("Quabbin Exchange",8640f,12950f,145,4,Market124.Used,"Vic","That color used to be two shades more confident.","We should try something with more miles."),
        };
        static bool Salable124(int id){
            if((uint)id<3)return true;
            int s=id-100;
            return (uint)s<Cars18.Loaded&&s!=Cars18.Hatchback&&s!=Cars18.Muscle&&s!=Cars18.Police&&
                s!=Cars18.Taxi&&s!=Cars18.Ambulance&&s!=Cars18.WhiteSedan;
        }
        static string StreetName124(int s)=>s switch {
            Cars18.Sedan=>"Touring sedan",Cars18.Sedan2=>"City sedan",Cars18.Wagon=>"Sport wagon",
            Cars18.Suv=>"Trail SUV",Cars18.Pickup=>"Ranch pickup",Cars18.Van=>"Cargo van",
            Cars18.BoxTruck=>"Box truck",_=>Rally21.Name(s)??Cars18.Body(s).name
        };
        static int List124(int model)=>model<3?Prices78[model]: (model-100) switch {
            Cars18.Sedan=>850,Cars18.Sedan2=>980,Cars18.Wagon=>1250,Cars18.Suv=>1550,
            Cars18.Pickup=>1650,Cars18.Van=>1450,Cars18.BoxTruck=>2100,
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
            internal int built;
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

        // Fill the specialty first. Newly loaded civilian shapes join the rotation.
        Lot124 Stock124(int index){
            if(lots124[index]!=null)return lots124[index];
            var shop=dealers124[index];
            var lot=lots124[index]=new Lot124{stock=new Offer124[shop.count]};
            int at=0;
            for(int pass=0;pass<2;pass++)for(int i=0;i<Cars18.Loaded&&at<shop.count;i++){
                int s=(i+index*5)%Cars18.Loaded;
                if(!Salable124(100+s))continue;
                bool rally=Rally21.Is(s),work=s==Cars18.Van||s==Cars18.BoxTruck||s==Cars18.Pickup;
                bool special=shop.kind switch {
                    Market124.Work=>work||s==Cars18.Suv,Market124.Rally or Market124.Sport=>rally,
                    Market124.Manual=>!rally&&!work&&Manual20.Trimmable(Lean20Kind(s)),
                    _=>!work&&!rally
                };
                if(special!=(pass==0)||rally&&!special)continue;
                int wear=shop.kind==Market124.Used?UsedWear124(index,s):0;
                int list=List124(100+s);
                int price=shop.kind==Market124.Manual?Skills16.ShopPrice(420):wear==0?list:list*(85-wear)/1000*10;
                lot.stock[at++]=new Offer124{id=100+s,paint=(index+s)%6,wear=wear,price=price};
            }
            return lot;
        }

        internal static bool Reserve124(Vector2 p){
            foreach(var shop in dealers124)if((shop.center-p).sqrMagnitude<900&&shop.InRow(p,2.6f))return true;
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
        void BuildSpot124(Row124 shop,Lot124 lot){
            int i=lot.built++;
            var offer=lot.stock[i];
            var shell=Cars18.Body(offer.id-100);
            var p=shop.Spot(i);
            var t=offer.body=Node78(lot.root,NameOf78(offer.id),Vector3.zero);
            t.SetPositionAndRotation(data.World(p,.012f),data.Orientation(p,shop.yaw));
            Collider78(t,2*shell.width,2*shell.length);
            var board=new Live23.Shape();
            board.Box(Vector3.zero,new(.96f,.32f,.022f),Live23.Ink.Black);
            board.Words("$"+offer.price,new(0,.05f,-.014f),.88f,.126f,Live23.Ink.White);
            board.Words(offer.wear>0?$"USED  {offer.wear}% WEAR":shop.kind==Market124.Manual?"MANUAL":"NEW",
                new(0,-.09f,-.014f),.86f,.066f,Live23.Ink.Yellow);
            var tag=Surface78(board,"Price sticker",t);
            tag.localPosition=new Vector3(0,Mathf.Min(.75f,shell.height*.39f),shell.length+.015f);
            tag.localRotation=Quaternion.Euler(0,180,0);
        }
        void Seller124(int index,Row124 shop,Lot124 lot){
            var board=new Live23.Shape();
            board.Box(new(0,.66f,0),new(.065f,1.32f,.065f),Live23.Ink.Grey);
            board.Box(new(0,1.58f,0),new(2.85f,.68f,.065f),Live23.Ink.Black);
            board.Words(shop.name.ToUpperInvariant(),new(0,1.68f,-.036f),2.7f,.18f,Live23.Ink.White);
            board.Words("SALES   9 AM - 6 PM",new(0,1.42f,-.036f),2.48f,.13f,Live23.Ink.Yellow);
            var sign=Surface78(board,shop.name,lot.root);
            sign.SetPositionAndRotation(data.World(shop.Desk-shop.across*2,.01f),Quaternion.Euler(0,shop.yaw*Mathf.Rad2Deg+180,0));
            if(!folk9On||folk9Library==null)return;
            // Pick different cast members in site order, even when friends visit in another order.
            int body=(People20Body(78,false)+index)%folk9Prefabs.Length;
            lot.clerk=new CastRig(folk9Prefabs[body],lot.root,body);
            lot.clerk.person.Wear(index%4);
            lot.clips=folk9Library.sets[folk9Female[body]];
        }
        void LotsTick124(){
            if(town==null||Valley.Headless||coop16ServerOn)return;
            town.sales124=this;
            bool built=false;
            for(int index=0;index<dealers124.Length;index++){
                var shop=dealers124[index];
                bool near=(player-shop.center).sqrMagnitude<185*185;
                var lot=lots124[index];
                if(lot?.root&&lot.root.gameObject.activeSelf!=near)lot.root.gameObject.SetActive(near);
                if(!near)continue;
                lot??=Stock124(index);
                if(!built){
                    if(!lot.root){
                        if(!atlas78)atlas78=Resources.Load<Material>(Props32Path+"Circuit");
                        lot.root=Node78(transform,shop.name,Vector3.zero);
                        if(index!=0)Seller124(index,shop,lot);
                        built=true;
                    }else if(lot.built<shop.count){BuildSpot124(shop,lot);built=true;}
                }
                if(lot.clerk==null)continue;
                float d=(player-shop.Desk).sqrMagnitude;
                bool serve=DealerOpen78&&d<60*60;
                if(lot.clerk.body.gameObject.activeSelf!=serve)lot.clerk.body.gameObject.SetActive(serve);
                if(serve)RaceSteps59(lot.clerk,data.World(shop.Desk,.015f),d<16?Heading(player-shop.Desk):shop.yaw,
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
