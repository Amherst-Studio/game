using UnityEngine;
using UnityEngine.UIElements;

// Shop menu in the look of Menus.cs, on the 1280x720 canvas of Dashboard.cs.
namespace Amherst
{
    public sealed partial class Shops15Host
    {
        static readonly Color Shops15Milk=new Color(1f,.956f,.838f),
            Shops15Gold=new Color(1f,.745f,.234f),Shops15Mint=new Color(.34f,.906f,.814f),
            Shops15Muted=new Color(.68f,.765f,.77f);

        readonly I3Menu i3Shop=new I3Menu();
        int shops15HourPick=8,shops15BankPick=20;
        byte shops15Kind;

        int meal74,look74;
        void Shops15MenuOpen(int index)
        {
            if(!i3Shop.Open(transform,"Shops15Menu")){Shops15Close();return;}
            i3Shop.Bind("close",Shops15Close);
            var place=Shops15Places.All[index];
            shops15Kind=place.kind;
            shops15HourPick=Mathf.Clamp(Mathf.RoundToInt(Valley.Hour)+1,0,23);
            var root=i3Shop.Root;
            I3Menu.Show(root.Q("tune"),false);
            root.Q<Label>("place").text=rooms19Title??place.name;
            root.Q("shade").EnableInClassList("preview",shops15Kind==Shops15Places.Look);
            I3Menu.Show(root.Q("food"),shops15Kind==Shops15Places.Food);
            I3Menu.Show(root.Q("look"),shops15Kind==Shops15Places.Look);
            I3Menu.Show(root.Q("garage"),shops15Kind==Shops15Places.Garage);
            I3Menu.Show(root.Q("lodging"),shops15Kind==Shops15Places.Home);
            I3Menu.Show(root.Q("bank"),shops15Kind==Shops15Places.Bank);
            var cash=root.Q<Label>("cash");
            i3Shop.Refresh=()=>{
                cash.text=shops15CashLabel;
            };
            switch(shops15Kind)
            {
                case Shops15Places.Food: Shops15FoodMenu();break;
                case Shops15Places.Look: Shops15LookMenu();break;
                case Shops15Places.Garage: Shops15GarageMenu();
                    try{Upgrades20Menu(place.name==Homecoming.Tuning20Name);}
                    catch(System.Exception e){Debug.LogException(e);Valley.Disable(Upgrades20.Fault,e.Message);}
                    break;
                case Shops15Places.Home: Shops15HomeMenu();break;
                case Shops15Places.Bank: Shops15BankMenu();break;
            }
            i3Shop.Sync();
        }

        void Shops15FoodMenu()
        {
            int place=0;
            for(int i=0;i<shops15Near;i++)if(Shops15Places.All[i].kind==Shops15Places.Food)place++;
            var meals=i3Shop.Root.Q("meals");
            for(int n=0;n<Shops15Places.FoodItems;n++)
            {
                int slot=Shops15Places.Shops15FoodSlot(place,n);
                var row=new VisualElement();
                row.AddToClassList("meal");
                row.EnableInClassList("selected",n==0);
                meals.Add(row);
                row.Add(new Label(Shops15Places.FoodName[slot]));
                string fx=Shops15Places.FoodFx[slot]==1?"Walk faster":Shops15Places.FoodFx[slot]==2?"Stay calm":"";
                var effect=new Label(fx);
                effect.AddToClassList("effect");
                row.Add(effect);
                var price=new Label();
                price.AddToClassList("price");
                row.Add(price);
                var buy=new Button{name="meal-"+n,text="BUY"};
                buy.AddToClassList("primary");
                row.Add(buy);
                i3Shop.Bind(buy,()=>Shops15BuyFood(slot));
                int choice74=n;
                buy.RegisterCallback<FocusInEvent>(_=>{
                    meal74=choice74;
                    for(int i=0;i<meals.childCount;i++)meals[i].EnableInClassList("selected",meals[i]==row);
                });
                if(n==meal74)I3Menu.FocusShown(buy);
                int last=-1;
                i3Shop.Refresh+=()=>{
                    int dollars=Skills16.ShopPrice(Shops15Places.FoodPrice[slot]);
                    if(dollars!=last){last=dollars;price.text="$"+dollars;}
                };
            }
        }

        // The barber hides clothing rows. Display and charge the price of the selected item.
        int LookPrice57(int slot)=>Skills16.ShopPrice(Shops15Places.LookPrice[slot]);

        int Look124Outfits(){
            var body=shops15Game.Shops15Person();
            if(body==null)return -1;
            var rig=body.GetComponentInChildren<People20Rig>(true);
            return rig==null||rig.looks==null?0:Mathf.Min(People20Rig.Outfits,rig.looks.Length);
        }

        internal bool Shops15LookAdvance(int who,int row,bool charge)
        {
            who=Shops15WhoIndex(who);
            if(row<0||row>=Shops15Places.LookPrice.Length)return false;
            int outfits=Look124Outfits();
            if(charge&&(who!=shops15Game.Shops15Traveler||outfits<0||
                (outfits>0?row!=1||outfits==1:rooms19Barber&&(row==1||row==2))))return false;
            if(charge&&!Shops15Pay(LookPrice57(row),"look",false))return false;
            if(row==0)shops15Hair[who]=(byte)((shops15Hair[who]+1)%Shops15Places.Hair.Length);
            else if(row==1)shops15Coat[who]=(byte)((shops15Coat[who]+1)%(outfits>0?outfits:Shops15Places.Cloth.Length));
            else if(row==2)shops15Leg[who]=(byte)((shops15Leg[who]+1)%Shops15Places.Cloth.Length);
            else if(row==3)shops15Band[who]=(byte)((shops15Band[who]+1)%Shops15Places.Cloth.Length);
            else if(row==4)shops15Pin[who]=(byte)((shops15Pin[who]+1)%2);
            else return false;
            shops15Styled=true;
            Shops15ApplyLook(who);
            if(charge){
                Shops15Store();
                string cue=row switch{
                    0=>(shops15Hair[who]&1)==0?"fx.shears82":"fx.clipper82",
                    1=>"fx.rackslide82",2=>"fx.curtain82",_=>"fx.clothes"
                };
                Homecoming.LifeFx82(cue,shops15Game.StandingPoint(shops15Game.Shops15Player,1),.28f);
            }
            return true;
        }

        void Shops15LookMenu()
        {
            Shops15ApplyLook(shops15Game.Shops15Traveler);
            var traveler=i3Shop.Root.Q<Label>("traveler");
            int shown=-1;
            i3Shop.Refresh+=()=>{
                int who=Shops15WhoIndex(shops15Game.Shops15Traveler);
                if(who==shown)return;
                shown=who;
                traveler.text="Traveler  "+(who+1)+" / "+Shops15TravelerCount()+"     drag is the turn-table";
            };
            var rows=i3Shop.Root.Q("looks");
            int outfits=Look124Outfits();
            if(outfits>1){
                look74=1;
                Shops15LookRow(rows,1,"Outfit",shops15Coat,outfits);
            }else if(outfits==0){
                Shops15LookRow(rows,0,"Hair",shops15Hair,Shops15Places.Hair.Length);
                if(!rooms19Barber)Shops15LookRow(rows,1,"Coat",shops15Coat,Shops15Places.Cloth.Length);
                if(!rooms19Barber)Shops15LookRow(rows,2,"Trousers",shops15Leg,Shops15Places.Cloth.Length);
                Shops15LookRow(rows,3,"Band",shops15Band,Shops15Places.Cloth.Length);
                Shops15LookRow(rows,4,"Pin",shops15Pin,2);
            }else rows.Add(new Label("No other outfits available."));
            if(outfits>=0&&shops15Game.Lord124Owned)Shops15LookRow(rows,5,"Tricorn",null,2);
            i3Shop.Bind("wear",()=>{
                shops15Styled=true;
                Shops15ApplyLook(shops15Game.Shops15Traveler);
                Shops15Store();
                shops15Game.Shops15Tell("Look saved");
            });
        }

        void Shops15LookRow(VisualElement rows,int index,string label,byte[] values,int count)
        {
            var row=new VisualElement();
            row.AddToClassList("look-row");
            rows.Add(row);
            row.Add(new Label(label));
            var number=new Label();
            number.AddToClassList("count");
            row.Add(number);
            var cost=new Label();
            cost.AddToClassList("price");
            row.Add(cost);
            var next=new Button{name="look-"+index,text="NEXT"};
            row.Add(next);
            i3Shop.Bind(next,()=>{
                if(index==5)shops15Game.Lord124Toggle();
                else Shops15LookAdvance(shops15Game.Shops15Traveler,index,true);
            });
            next.RegisterCallback<FocusInEvent>(_=>look74=index);
            if(index==look74)I3Menu.FocusShown(next);
            int last=-1,lastPrice=-1;
            i3Shop.Refresh+=()=>{
                if(index==5){number.text=shops15Game.Lord124Wearing?"On":"Off";return;}
                int value=values[Shops15WhoIndex(shops15Game.Shops15Traveler)];
                value%=count;
                int price=LookPrice57(index);
                if(value!=last){last=value;number.text=(value+1)+" / "+count;}
                if(price!=lastPrice){lastPrice=price;cost.text="$"+price;}
            };
        }

        // Fleet models only expose a body color.
        bool Garage124Trim=>shops15Game.Shops15BodyPaint()!=null;
        int garage124Finish;
        void Garage124Buy(bool glass){
            if(!Garage124Trim||coatSlot78<0||coatSlot78!=shops15Game.GarageSlot78)return;
            if(!Shops15Pay(glass?Shops15Places.GlassPrice:Shops15Places.WheelPrice,glass?"glass":"wheels",false))return;
            if(glass)shops15Glass=(shops15Glass+1)%4;
            else shops15Wheel=(shops15Wheel+1)%Shops15Places.Cloth.Length;
            SaveCoat78();
            Shops15ApplyCar();
        }

        void Shops15GarageMenu()
        {
            var repair=i3Shop.Bind("repair",()=>{
                if(shops15Game.Repair128Pending){shops15Game.Shops15Tell("Waiting for the garage");return;}
                if(!shops15Game.Shops15CanRepair){shops15Game.Shops15Tell("This car cannot be repaired");return;}
                int price=Skills16.RepairPrice(Shops15Places.RepairPrice);
                if(Shops15Pay(price,"repair",false))shops15Game.Repair128Order(price);
            });
            I3Menu.FocusShown(repair);
            shops15Paint=Mathf.Max(0,shops15Game.spray78-1);
            garage124Finish=shops15Finish;
            var paint=i3Shop.Root.Q<Label>("paint-name");
            var paints=i3Shop.Root.Q("paints");
            for(int i=0;i<Shops15Places.Paints;i++)
            {
                int pick=i;
                var swatch=new Button{name="paint-"+i};
                swatch.style.backgroundColor=Shops15Places.Paint[i];
                paints.Add(swatch);
                i3Shop.Bind(swatch,()=>shops15Paint=pick);
            }
            var finish=i3Shop.Bind("finish",()=>garage124Finish=(garage124Finish+1)%3);
            i3Shop.Bind("respray",Shops15Respray).text="RESPRAY   $"+Shops15Places.ResprayPrice;
            var glass=i3Shop.Bind("glass",()=>Garage124Buy(true));
            glass.text="GLASS   $"+Shops15Places.GlassPrice;
            var tint=i3Shop.Root.Q<Label>("tint");
            var wheels=i3Shop.Bind("wheels",()=>Garage124Buy(false));
            wheels.text="WHEELS   $"+Shops15Places.WheelPrice;
            bool trim=Garage124Trim;
            I3Menu.Show(finish,trim);I3Menu.Show(glass,trim);I3Menu.Show(tint,trim);I3Menu.Show(wheels,trim);
            int lastPaint=-1,lastFinish=-1,lastGlass=-1,lastPrice=-1;
            i3Shop.Refresh+=()=>{
                int price=Skills16.RepairPrice(Shops15Places.RepairPrice);
                if(lastPrice!=price){lastPrice=price;repair.text="REPAIR   $"+price;}
                if(lastGlass!=shops15Glass){lastGlass=shops15Glass;tint.text="Tint  "+shops15Glass;}
                if(lastPaint==shops15Paint&&lastFinish==garage124Finish)return;
                if(lastPaint>=0)paints[lastPaint].RemoveFromClassList("selected");
                lastPaint=shops15Paint;
                lastFinish=garage124Finish;
                paints[lastPaint].AddToClassList("selected");
                I3Menu.Text(finish,Shops15Places.FinishName[lastFinish]);
                paint.text=Shops15Places.PaintName[lastPaint]+(trim?"   "+finish.text:"");
            };
        }

        void Shops15HomeMenu()
        {
            var place=Shops15Places.All[shops15Near];
            var status=i3Shop.Root.Q<Label>("status");
            if(place.income>0)i3Shop.Root.Q<Label>("rent").text="Daily income  $"+place.income;
            var buy=i3Shop.Bind("buy-home",()=>{
                if((shops15Owned&(1<<shops15Near))!=0||!Shops15Pay(place.price,"home",false))return;
                shops15Owned|=1<<shops15Near;
                Shops15Store();
                shops15Game.Shops15Tell(place.name);
            });
            buy.text="BUY   $"+place.price;
            var ownedHome=i3Shop.Root.Q("owned-home");
            var earlier=i3Shop.Bind("earlier",()=>shops15HourPick=(shops15HourPick+23)%24);
            var hour=i3Shop.Root.Q<Label>("hour");
            i3Shop.Bind("later",()=>shops15HourPick=(shops15HourPick+1)%24);
            i3Shop.Bind("sleep",Shops15DoSleep);
            i3Shop.Bind("save",()=>{
                shops15Game.Shops15SaveGame();
                Shops15Store();
                shops15Game.Shops15Tell("Saved");
            });
            i3Shop.Bind("bring",()=>Shops15BringCar(place));
            int lastOwned=-1,lastHour=-1;
            i3Shop.Refresh+=()=>{
                if(lastOwned!=shops15Owned)
                {
                    lastOwned=shops15Owned;
                    bool owned=(shops15Owned&(1<<shops15Near))!=0;
                    status.text=owned?"This place is yours.":"For sale    $"+place.price;
                    I3Menu.Show(ownedHome,owned);
                    I3Menu.Show(buy,!owned);
                    I3Menu.FocusShown(owned?earlier:buy);
                }
                if(lastHour!=shops15HourPick){lastHour=shops15HourPick;hour.text=lastHour.ToString("00")+":00";}
            };
        }

        void Shops15BankMenu()
        {
            var stored=i3Shop.Root.Q<Label>("stored");
            var amount=i3Shop.Root.Q<Label>("amount");
            I3Menu.FocusShown(i3Shop.Bind("less",()=>shops15BankPick=Mathf.Max(5,shops15BankPick-5)));
            i3Shop.Bind("more",()=>shops15BankPick=Mathf.Min(500,shops15BankPick+5));
            i3Shop.Bind("store",()=>Shops15Transfer(shops15BankPick,true));
            i3Shop.Bind("take",()=>Shops15Transfer(shops15BankPick,false));
            i3Shop.Bind("store-all",()=>Shops15Transfer(int.MaxValue,true));
            int lastAmount=-1;
            i3Shop.Refresh+=()=>{
                stored.text=shops15StoredLabel;
                if(lastAmount!=shops15BankPick){lastAmount=shops15BankPick;amount.text="$"+lastAmount;}
            };
        }

        void Shops15BuyFood(int slot)
        {
            if(!Shops15Pay(Skills16.ShopPrice(Shops15Places.FoodPrice[slot]),"meal"))return;
            Homecoming.Fx76("till",shops15Game.StandingPoint(shops15Game.Shops15Player,1),.38f);
            shops15Game.Shops15Health=shops15Game.Shops15Health+Shops15Places.FoodHeal[slot];
            if(Shops15Places.FoodFx[slot]==1)shops15Sprint=60f;
            if(Shops15Places.FoodFx[slot]==2)shops15Calm=60f;
            string cue=Shops15Places.FoodName[slot] switch{
                "Mocha"=>"fx.coffee82","Juice"=>"fx.ice82","Fizz"=>"fx.fizz82",
                "Tea" or "Cocoa" or "Cider" or "Shake" or "Malt" or "Soup" or "Broth"=>"fx.sip82",
                _=>"fx.bite82"
            };
            Homecoming.LifeFx82(cue,shops15Game.StandingPoint(shops15Game.Shops15Player,1.5f),.28f);
            shops15Game.Shops15Tell(Shops15Places.FoodName[slot]);
        }

        void Shops15Respray()
        {
            if(coatSlot78<0||coatSlot78!=shops15Game.GarageSlot78)return;
            if(!Shops15Pay(Shops15Places.ResprayPrice,"respray",false))return;
            if(shops15Game.Shops15Guest&&!shops15Game.Respray124Request(shops15Near)){
                shops15Game.StreetPay(Shops15Places.ResprayPrice,"respray refund");
                shops15Game.Shops15Tell("Garage busy. Try again.");
                return;
            }
            shops15Game.spray78=shops15Paint+1;
            if(Garage124Trim)shops15Finish=garage124Finish;
            SaveCoat78();
            Shops15ApplyCar();
            if(!shops15Game.Shops15Guest)
                shops15Game.Shops15Tell(Homecoming.Respray124Text(shops15Game.Respray124Apply())??Shops15Places.PaintName[shops15Paint]);
        }

        internal void Shops15DoSleep()
        {
            if(shops15Game!=null&&shops15Game.Shops15Guest)
            {
                shops15Game.Shops15Health=100f;
                shops15Game.Shops15SaveGame();
                Shops15Store();
                shops15Game.Sleep85(0,shops15Near,shops15HourPick);
                Shops15Close();
                return;
            }
            if(Shops15SleepTo(shops15HourPick))
            {
                shops15Game.Shops15Health=100f;
                shops15Game.Shops15SaveGame();
                Shops15Store();
                shops15Game.Shops15Tell("Rested");
            }
            else if(shops15Game!=null)shops15Game.Shops15Tell("Already that hour");
            Shops15Close();
        }

        void Shops15BringCar(Shops15Places.Place place)
        {
            var at=place.park;
            if(!shops15Game.Shops15Clear(at))
            {
                if(shops15Game.SidewalkNear(place.door,out var walk))at=walk;
                else at=place.door;
            }
            shops15Game.Shops15Parked=at;
            shops15Game.Shops15Tell("Your car is outside");
        }

        internal void Shops15ApplyLook(int who)
        {
            if(shops15Game==null)return;
            who=Shops15WhoIndex(who);
            var body=shops15Game.Shops15Person();
            if(body==null)return;
            Coop29Wear(body,shops15Hair[who],shops15Coat[who],shops15Leg[who],shops15Band[who],shops15Pin[who],this);
        }

        internal static void Coop29Wear(Transform body,int hairIndex,int coatIndex,int legIndex,int bandIndex,int pin,Shops15Host owner=null)
        {
            var person=body.GetComponentInChildren<People20Rig>(true);
            if(person!=null&&person.looks!=null&&person.looks.Length>0)
            {
                person.Wear(coatIndex%Mathf.Min(People20Rig.Outfits,person.looks.Length));
                return;
            }
            var skins=body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for(int s=0;s<skins.Length;s++)
            {
                var skin=skins[s];
                var mats=skin.materials;
                for(int m=0;m<mats.Length;m++)
                {
                    var mat=mats[m];
                    if(mat==null||!mat.HasProperty(Shops15Base))continue;
                    owner?.Shops15KeepPerson(mat);
                    string name=mat.name;
                    bool hair=name.IndexOf("opacity",System.StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("hair",System.StringComparison.OrdinalIgnoreCase)>=0;
                    bool head=name.IndexOf("head",System.StringComparison.OrdinalIgnoreCase)>=0;
                    if(hair)mat.SetColor(Shops15Base,Shops15Places.Hair[hairIndex%Shops15Places.Hair.Length]);
                    else if(head&&(pin!=0||bandIndex!=0))mat.SetColor(Shops15Base,Color.Lerp(mat.GetColor(Shops15Base),Shops15Places.Cloth[bandIndex%Shops15Places.Cloth.Length],pin!=0?.5f:.35f));
                    else if(!head)
                    {
                        var coat=Shops15Places.Cloth[coatIndex%Shops15Places.Cloth.Length];
                        var leg=Shops15Places.Cloth[legIndex%Shops15Places.Cloth.Length];
                        mat.SetColor(Shops15Base,name.IndexOf("trousers",System.StringComparison.OrdinalIgnoreCase)>=0?leg:coat);
                    }
                }
                skin.materials=mats;
            }
        }

        void Shops15KeepPerson(Material mat)
        {
            for(int i=0;i<shops15PersonMatCount;i++)if(shops15PersonMats[i]==mat)return;
            if(shops15PersonMatCount<shops15PersonMats.Length)shops15PersonMats[shops15PersonMatCount++]=mat;
        }

        void Shops15KeepPaint()
        {
            var body=shops15Game.Shops15BodyPaint();
            if(body==null||shops15Game.spray78==0||!body.HasProperty(Shops15Base))return;
            var want=Shops15Places.Paint[shops15Game.spray78-1];
            var have=body.GetColor(Shops15Base);
            if((have.r-want.r)*(have.r-want.r)+(have.g-want.g)*(have.g-want.g)+(have.b-want.b)*(have.b-want.b)>.0004f)Shops15ApplyCar();
        }

        internal void Shops15ApplyCar()
        {
            if(shops15Game==null)return;
            var body=shops15Game.Shops15BodyPaint();
            if(body==null)return;
            if(shops15Game.spray78>0)Shops15Spray(body,shops15Game.spray78-1,shops15Finish);
            var glass=shops15Game.I3Windshield;
            if(glass!=null&&shops15Glass>0)
            {
                if(shops15GlassCopy==null)
                {
                    var lit=Valley.NewMaterial("LitTransparent");
                    shops15GlassCopy=lit!=null?lit:new Material(glass);
                }
                float a=.18f+shops15Glass*.18f;
                shops15GlassCopy.SetColor(Shops15Base,new Color(.04f,.05f,.06f,a));
                Shops15TintGlass(shops15GlassCopy);
            }
            else if(glass!=null)Shops15TintGlass(glass);
            var wheel=Shops15Places.Cloth[shops15Wheel%Shops15Places.Cloth.Length];
            for(int i=0;i<4;i++)
            {
                var hub=shops15Game.Shops15Wheel(i);
                if(hub==null)continue;
                var rends=hub.GetComponentsInChildren<MeshRenderer>(true);
                for(int r=0;r<rends.Length;r++)
                {
                    var mat=rends[r].material;
                    if(mat!=null&&mat.HasProperty(Shops15Base))mat.SetColor(Shops15Base,wheel);
                }
            }
        }

        static void Shops15Spray(Material body,int paint,int finish){
            body.SetColor(Shops15Base,Shops15Places.Paint[paint]);
            // Matte has no clear coat; metallic is a little metal under it.
            body.SetFloat(Shops15Coat,finish==0?0:1);
            body.SetFloat(Shops15Smooth,finish==0?.3f:.5f);body.SetFloat(Shops15Metal,finish==2?.25f:0);
        }
        void Shops15TintGlass(Material glass)
        {
            if(shops15Game==null)return;
            var car=Valley.CarBody;
            if(car==null)return;
            var rends=car.GetComponentsInChildren<MeshRenderer>(true);
            var current=shops15Game.I3Windshield;
            for(int i=0;i<rends.Length;i++)
            {
                var shared=rends[i].sharedMaterial;
                if(shared==current||shared==shops15GlassCopy)rends[i].sharedMaterial=glass;
            }
        }

        void Shops15DrawHud()
        {
            if(!Shops15HintOn())return;
            var shade=new Color(.018f,.03f,.044f,.88f);
            Shops15Fill(26f,92f,280f,36f,shade);
            Shops15Fill(26f,92f,3f,36f,Shops15Gold);
            Shops15Text(Shops15Places.All[shops15Near].name,40f,92f,156f,36f,16,Shops15Milk,true);
            Shops15Text(Pad16.Text("{Use}"),174f,92f,120f,36f,16,Shops15Gold,true,TextAnchor.MiddleRight);
            if(shops15Sprint>0f||shops15Calm>0f)
            {
                Shops15Fill(26f,132f,280f,22f,shade);
                Shops15Text(shops15Sprint>0f?"Longer stride":"Search slows",40f,132f,250f,22f,13,Shops15Mint,true);
            }
            if(shops15Bank>0)
            {
                Shops15Text(shops15CashText,40f,shops15Sprint>0f||shops15Calm>0f?156f:132f,160f,18f,13,Shops15Muted,false);
            }
        }

        static void Shops15Fill(float x,float y,float w,float h,Color c)=>Hud.Layer("doors").Block(x,y,w,h,0,c);
        static void Shops15Text(string s,float x,float y,float w,float h,int size,Color color,bool heavy,TextAnchor align=TextAnchor.MiddleLeft)=>
            Hud.Layer("doors").Word(s,x,y,w,h,size,color,heavy?"heavy":null,align);
    }
}
