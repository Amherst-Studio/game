using UnityEngine;
using UnityEngine.InputSystem;

// Shop menu in the look of Menus.cs, on the 1280x720 canvas of Dashboard.cs.
namespace Amherst
{
    public sealed partial class Shops15Host
    {
        static readonly Color Shops15Ink=new Color(.045f,.092f,.136f,.95f),Shops15Milk=new Color(1f,.956f,.838f),
            Shops15Gold=new Color(1f,.745f,.234f),Shops15Mint=new Color(.34f,.906f,.814f),
            Shops15Muted=new Color(.68f,.765f,.77f),Shops15Glass=new Color(.025f,.055f,.082f,.82f);
        int shops15Pick,shops15HourPick=8,shops15BankPick=20;
        byte shops15Kind;
        readonly Color[] shops15WheelTint=new Color[Shops15Places.Cloth.Length];

        void Shops15MenuOpen(int index)
        {
            shops15Pick=0;
            shops15Kind=Shops15Places.All[index].kind;
            shops15HourPick=Mathf.Clamp(Mathf.RoundToInt(Valley.Hour)+1,0,23);
            if(shops15Kind==Shops15Places.Look)Shops15ApplyLook(shops15Game.Shops15Traveler);
        }

        void Shops15DrawHud()
        {
            if(!Shops15HintOn())return;
            var shade=new Color(.018f,.03f,.044f,.88f);
            Shops15Fill(26f,92f,280f,36f,shade);
            Shops15Fill(26f,92f,3f,36f,Shops15Gold);
            shops15Prompt=Shops15Places.All[shops15Near].name;
            Shops15Text(shops15Prompt,40f,92f,156f,36f,16,Shops15Milk,shops15Bold,TextAnchor.MiddleLeft);
            Shops15Text(Pad16.Text("E"),174f,92f,120f,36f,16,Shops15Gold,shops15Bold,TextAnchor.MiddleRight);
            if(shops15Sprint>0f||shops15Calm>0f)
            {
                Shops15Fill(26f,132f,280f,22f,shade);
                Shops15Text(shops15Sprint>0f?"Longer stride":"Search slows",40f,132f,250f,22f,13,Shops15Mint,shops15Bold,TextAnchor.MiddleLeft);
            }
            if(shops15Bank>0)
            {
                if(shops15CashShown!=shops15Bank){shops15CashShown=shops15Bank;shops15CashText="$"+shops15Bank;}
                Shops15Text(shops15CashText,40f,shops15Sprint>0f||shops15Calm>0f?156f:132f,160f,18f,13,Shops15Muted,shops15Normal,TextAnchor.MiddleLeft);
            }
        }

        void Shops15DrawMenu()
        {
            if(shops15Game.Window16Tap(Key.Escape)||shops15Game.Window16Tap(Key.E)&&shops15Kind!=Shops15Places.Look)
            {
                Shops15Close();
                return;
            }
            bool preview=shops15Kind==Shops15Places.Look;
            if(!preview)Shops15Fill(0f,0f,shops15W,shops15H,Shops15Glass);
            float left=preview?36f:(shops15W-788f)*.5f;
            float top=preview?48f:(shops15H-594f)*.5f;
            float wide=preview?520f:788f;
            float tall=preview?624f:594f;
            Shops15Fill(left,top,wide,tall,Shops15Ink);
            var place=Shops15Places.All[shops15Near];
            Shops15Text(place.name,left+28f,top+8f,wide-160f,64f,42,Shops15Gold,shops15Script,TextAnchor.MiddleLeft);
            Shops15Text(Pad16.Text("ESC   CLOSE"),left+wide-150f,top+28f,122f,28f,14,Shops15Muted,shops15Bold,TextAnchor.MiddleRight);
            Shops15Fill(left+28f,top+78f,wide-56f,1f,Shops15Muted);
            int cash=shops15Game.StreetCash;
            Shops15Text("Cash  $"+cash,left+28f,top+86f,240f,28f,16,Shops15Milk,shops15Bold,TextAnchor.MiddleLeft);
            if(shops15Kind==Shops15Places.Bank)Shops15Text("Stored  $"+shops15Bank,left+280f,top+86f,220f,28f,16,Shops15Mint,shops15Bold,TextAnchor.MiddleLeft);
            if(shops15Kind==Shops15Places.Food)Shops15FoodMenu(left,top,wide);
            else if(shops15Kind==Shops15Places.Look)Shops15LookMenu(left,top,wide);
            else if(shops15Kind==Shops15Places.Garage)Shops15GarageMenu(left,top,wide);
            else if(shops15Kind==Shops15Places.Home)Shops15HomeMenu(left,top,wide);
            else Shops15BankMenu(left,top,wide);
            if(Shops15Button("CLOSE",new Rect(left+wide-168f,top+tall-58f,140f,40f),false))Shops15Close();
        }

        void Shops15FoodMenu(float left,float top,float wide)
        {
            int place=0;
            for(int i=0;i<Shops15Places.All.Length;i++)if(Shops15Places.All[i].kind==Shops15Places.Food){if(i==shops15Near)break;place++;}
            Shops15Text("A meal puts health back. Some plates last a minute.",left+28f,top+118f,wide-56f,24f,15,Shops15Muted,shops15Normal,TextAnchor.MiddleLeft);
            for(int n=0;n<Shops15Places.FoodItems;n++)
            {
                int slot=Shops15Places.Shops15FoodSlot(place,n);
                float y=top+156f+n*58f;
                Shops15Fill(left+28f,y,wide-56f,52f,n==shops15Pick?new Color(.16f,.232f,.26f):new Color(.08f,.12f,.16f,.9f));
                Shops15Text(Shops15Places.FoodName[slot],left+44f,y,240f,52f,20,Shops15Milk,shops15Bold,TextAnchor.MiddleLeft);
                string fx=Shops15Places.FoodFx[slot]==1?"stride":Shops15Places.FoodFx[slot]==2?"calm":"";
                Shops15Text(fx,left+280f,y,120f,52f,14,Shops15Mint,shops15Normal,TextAnchor.MiddleLeft);
                Shops15Text("$"+Skills16.ShopPrice(Shops15Places.FoodPrice[slot]),left+wide-200f,y,70f,52f,18,Shops15Gold,shops15Bold,TextAnchor.MiddleRight);
                if(Shops15Button("BUY",new Rect(left+wide-118f,y+8f,74f,36f),true))Shops15BuyFood(slot);
            }
        }

        internal void Shops15BuyFood(int slot)
        {
            if(shops15Game==null)return;
            if(shops15Game.Shops15Health>=100f&&Shops15Places.FoodFx[slot]==0)
            {
                shops15Game.Shops15Tell("Not hungry");
                return;
            }
            if(!Shops15Pay(Skills16.ShopPrice(Shops15Places.FoodPrice[slot]),"meal"))return;
            shops15Game.Shops15Health=shops15Game.Shops15Health+Shops15Places.FoodHeal[slot];
            if(Shops15Places.FoodFx[slot]==1)shops15Sprint=60f;
            if(Shops15Places.FoodFx[slot]==2)shops15Calm=60f;
            shops15Game.Shops15Tell(Shops15Places.FoodName[slot]);
        }

        internal bool Shops15LookAdvance(int who,int row,bool charge)
        {
            who=Shops15WhoIndex(who);
            if(row<0||row>=Shops15Places.LookPrice.Length)return false;
            int price=Skills16.ShopPrice(Shops15Places.LookPrice[row]);
            if(charge&&!Shops15Pay(price,"look"))return false;
            if(row==0)shops15Hair[who]=(byte)((shops15Hair[who]+1)%Shops15Places.Hair.Length);
            else if(row==1)shops15Coat[who]=(byte)((shops15Coat[who]+1)%Shops15Places.Cloth.Length);
            else if(row==2)shops15Leg[who]=(byte)((shops15Leg[who]+1)%Shops15Places.Cloth.Length);
            else if(row==3)shops15Band[who]=(byte)((shops15Band[who]+1)%Shops15Places.Cloth.Length);
            else if(row==4)shops15Pin[who]=(byte)((shops15Pin[who]+1)%2);
            else return false;
            shops15Styled=true;
            Shops15ApplyLook(who);
            return true;
        }

        void Shops15LookMenu(float left,float top,float wide)
        {
            int count=Shops15TravelerCount();
            int who=Shops15WhoIndex(shops15Game.Shops15Traveler);
            Shops15Text("Traveler  "+(who+1)+" / "+count+"     drag is the turn-table",left+28f,top+118f,wide-56f,24f,15,Shops15Muted,shops15Normal,TextAnchor.MiddleLeft);
            Shops15LookRow(left,top,wide,0,"Hair",who,shops15Hair[who],Shops15Places.Hair.Length);
            Shops15LookRow(left,top,wide,1,"Coat",who,shops15Coat[who],Shops15Places.Cloth.Length);
            Shops15LookRow(left,top,wide,2,"Trousers",who,shops15Leg[who],Shops15Places.Cloth.Length);
            Shops15LookRow(left,top,wide,3,"Band",who,shops15Band[who],Shops15Places.Cloth.Length);
            Shops15LookRow(left,top,wide,4,"Pin",who,shops15Pin[who],2);
            if(Shops15Button("WEAR",new Rect(left+28f,top+500f,160f,40f),true))
            {
                shops15Styled=true;
                Shops15ApplyLook(who);
                Shops15Store();
                shops15Game.Shops15Tell("Look saved");
            }
        }

        void Shops15LookRow(float left,float top,float wide,int row,string label,int who,byte value,int count)
        {
            float y=top+154f+row*52f;
            int price=Skills16.ShopPrice(Shops15Places.LookPrice[Mathf.Min(row,Shops15Places.LookPrice.Length-1)]);
            Shops15Text(label,left+28f,y,140f,44f,18,Shops15Milk,shops15Bold,TextAnchor.MiddleLeft);
            Shops15Text((value+1)+" / "+count,left+170f,y,80f,44f,16,Shops15Muted,shops15Normal,TextAnchor.MiddleLeft);
            Shops15Text("$"+price,left+250f,y,60f,44f,16,Shops15Gold,shops15Bold,TextAnchor.MiddleLeft);
            if(Shops15Button("NEXT",new Rect(left+wide-200f,y+4f,80f,36f),false))
                Shops15LookAdvance(who,row,true);
        }

        void Shops15GarageMenu(float left,float top,float wide)
        {
            Shops15Text("Repair, color, glass and wheels. A respray out of sight clears the stars.",left+28f,top+118f,wide-56f,24f,15,Shops15Muted,shops15Normal,TextAnchor.MiddleLeft);
            if(Shops15Button("REPAIR   $"+Skills16.RepairPrice(Shops15Places.RepairPrice),new Rect(left+28f,top+156f,220f,40f),true))
                Shops15DoRepair();
            Shops15Text(Shops15Places.PaintName[shops15Paint]+"   "+Shops15Places.FinishName[shops15Finish],left+270f,top+156f,300f,40f,18,Shops15Milk,shops15Bold,TextAnchor.MiddleLeft);
            for(int i=0;i<Shops15Places.Paints;i++)
            {
                int col=i%8,row=i/8;
                var r=new Rect(left+28f+col*90f,top+214f+row*36f,82f,30f);
                Shops15Fill(r.x,r.y,r.width,r.height,Shops15Places.Paint[i]);
                if(i==shops15Paint)Shops15Fill(r.x,r.y+26f,r.width,4f,Shops15Gold);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)||Pad16.Press("paint "+i,r))shops15Paint=i;
            }
            if(Shops15Button(Shops15Places.FinishName[shops15Finish],new Rect(left+28f,top+332f,140f,40f),false))
                shops15Finish=(shops15Finish+1)%3;
            if(Shops15Button("RESPRAY   $"+Shops15Places.ResprayPrice,new Rect(left+184f,top+332f,200f,40f),true))Shops15Respray();
            if(Shops15Button("GLASS   $"+Shops15Places.GlassPrice,new Rect(left+28f,top+388f,180f,40f),false))
            {
                if(Shops15Pay(Shops15Places.GlassPrice,"glass")){shops15Glass=(shops15Glass+1)%4;shops15Painted=true;Shops15ApplyCar();}
            }
            Shops15Text("Tint  "+shops15Glass,left+220f,top+388f,100f,40f,16,Shops15Milk,shops15Normal,TextAnchor.MiddleLeft);
            if(Shops15Button("WHEELS   $"+Shops15Places.WheelPrice,new Rect(left+340f,top+388f,180f,40f),false))
            {
                if(Shops15Pay(Shops15Places.WheelPrice,"wheels")){shops15Wheel=(shops15Wheel+1)%Shops15Places.Cloth.Length;shops15Painted=true;Shops15ApplyCar();}
            }
        }

        internal void Shops15DoRepair()
        {
            if(shops15Game==null)return;
            if(!shops15Game.Shops15NeedsRepair()){shops15Game.Shops15Tell("Nothing to repair");return;}
            if(Shops15Pay(Skills16.RepairPrice(Shops15Places.RepairPrice),"repair")){shops15Game.Shops15Repair();shops15Game.Shops15Tell("Panels set");}
        }

        void Shops15Respray()
        {
            if(!Shops15Pay(Shops15Places.ResprayPrice,"respray"))return;
            shops15Painted=true;
            Shops15ApplyCar();
            if(shops15Game.StreetStars>0&&!shops15Game.Shops15SeenByPolice())
            {
                shops15Game.StreetSetStars(0);
                shops15Game.Shops15Tell("New color, and they lost you");
            }
            else shops15Game.Shops15Tell(Shops15Places.PaintName[shops15Paint]);
        }

        void Shops15HomeMenu(float left,float top,float wide)
        {
            var place=Shops15Places.All[shops15Near];
            bool owned=(shops15Owned&(1<<shops15Near))!=0;
            Shops15Text(owned?"This place is yours.":"For sale    $"+place.price,left+28f,top+118f,wide-56f,28f,18,Shops15Milk,shops15Bold,TextAnchor.MiddleLeft);
            if(place.income>0)Shops15Text("Daily income  $"+place.income,left+28f,top+148f,wide-56f,24f,15,Shops15Mint,shops15Normal,TextAnchor.MiddleLeft);
            if(!owned)
            {
                if(Shops15Button("BUY   $"+place.price,new Rect(left+28f,top+200f,200f,44f),true)&&Shops15Pay(place.price,"home"))
                {
                    shops15Owned|=1<<shops15Near;
                    Shops15Store();
                    shops15Game.Shops15Tell(place.name);
                }
                return;
            }
            Shops15Text("Sleep until",left+28f,top+196f,140f,36f,16,Shops15Muted,shops15Normal,TextAnchor.MiddleLeft);
            if(Shops15Button("-",new Rect(left+170f,top+196f,40f,36f),false))shops15HourPick=(shops15HourPick+23)%24;
            Shops15Text(shops15HourPick.ToString("00")+":00",left+218f,top+196f,80f,36f,20,Shops15Gold,shops15Bold,TextAnchor.MiddleCenter);
            if(Shops15Button("+",new Rect(left+306f,top+196f,40f,36f),false))shops15HourPick=(shops15HourPick+1)%24;
            if(Shops15Button("SLEEP",new Rect(left+360f,top+196f,120f,36f),true))Shops15DoSleep();
            if(Shops15Button("SAVE",new Rect(left+28f,top+256f,140f,40f),false))
            {
                shops15Game.Shops15SaveGame();
                Shops15Store();
                shops15Game.Shops15Tell("Saved");
            }
            if(Shops15Button("BRING CAR",new Rect(left+184f,top+256f,160f,40f),true))Shops15BringCar(place);
        }

        internal void Shops15DoSleep()
        {
            Shops15SleepTo(shops15HourPick);
            if(shops15Game!=null)
            {
                shops15Game.Shops15Health=100f;
                shops15Game.Shops15SaveGame();
                Shops15Store();
                shops15Game.Shops15Tell(shops15Game.Shops15Guest?"Rested. The host sets the clock":"Rested");
            }
            else Shops15Store();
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

        void Shops15BankMenu(float left,float top,float wide)
        {
            Shops15Text("Stored cash stays when you are knocked out or arrested.",left+28f,top+118f,wide-56f,24f,15,Shops15Muted,shops15Normal,TextAnchor.MiddleLeft);
            Shops15Text("$"+shops15BankPick,left+28f,top+170f,160f,44f,28,Shops15Gold,shops15Bold,TextAnchor.MiddleLeft);
            if(Shops15Button("-",new Rect(left+200f,top+174f,44f,40f),false))shops15BankPick=Mathf.Max(5,shops15BankPick-5);
            if(Shops15Button("+",new Rect(left+252f,top+174f,44f,40f),false))shops15BankPick=Mathf.Min(500,shops15BankPick+5);
            if(Shops15Button("STORE",new Rect(left+28f,top+240f,160f,44f),true))
            {
                int n=Mathf.Min(shops15BankPick,shops15Game.StreetCash);
                if(n<=0){shops15Game.Shops15Tell("No cash to store");return;}
                if(!Shops15Pay(n,"stored"))return;
                shops15Bank+=n;
                Shops15Store();
                shops15Game.Shops15SaveGame();
            }
            if(Shops15Button("TAKE",new Rect(left+204f,top+240f,160f,44f),false))
            {
                int n=Mathf.Min(shops15BankPick,shops15Bank);
                if(n<=0){shops15Game.Shops15Tell("Nothing stored");return;}
                shops15Bank-=n;
                shops15Game.StreetPay(n,"taken");
                Shops15Store();
                shops15Game.Shops15SaveGame();
            }
            if(Shops15Button("STORE ALL",new Rect(left+28f,top+300f,160f,40f),false))
            {
                int n=shops15Game.StreetCash;
                if(n<=0)return;
                if(!Shops15Pay(n,"stored"))return;
                shops15Bank+=n;
                Shops15Store();
                shops15Game.Shops15SaveGame();
            }
        }

        internal void Shops15ApplyLook(int who)
        {
            if(shops15Game==null)return;
            who=Shops15WhoIndex(who);
            var body=shops15Game.Shops15Person();
            if(body==null)return;
            var skins=body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for(int s=0;s<skins.Length;s++)
            {
                var skin=skins[s];
                var mats=skin.materials;
                for(int m=0;m<mats.Length;m++)
                {
                    var mat=mats[m];
                    if(mat==null||!mat.HasProperty(Shops15Base))continue;
                    Shops15KeepPerson(mat);
                    string name=mat.name;
                    bool hair=name.IndexOf("opacity",System.StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("hair",System.StringComparison.OrdinalIgnoreCase)>=0;
                    bool head=name.IndexOf("head",System.StringComparison.OrdinalIgnoreCase)>=0;
                    if(hair)mat.SetColor(Shops15Base,Shops15Places.Hair[shops15Hair[who]%Shops15Places.Hair.Length]);
                    else if(head&&(shops15Pin[who]!=0||shops15Band[who]!=0))mat.SetColor(Shops15Base,Color.Lerp(mat.GetColor(Shops15Base),Shops15Places.Cloth[shops15Band[who]%Shops15Places.Cloth.Length],shops15Pin[who]!=0?.5f:.35f));
                    else if(!head)
                    {
                        var coat=Shops15Places.Cloth[shops15Coat[who]%Shops15Places.Cloth.Length];
                        var leg=Shops15Places.Cloth[shops15Leg[who]%Shops15Places.Cloth.Length];
                        mat.SetColor(Shops15Base,Color.Lerp(coat,leg,.35f));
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
            if(body==null||!body.HasProperty(Shops15Base))return;
            var want=Shops15Places.Paint[shops15Paint];
            var have=body.GetColor(Shops15Base);
            if((have.r-want.r)*(have.r-want.r)+(have.g-want.g)*(have.g-want.g)+(have.b-want.b)*(have.b-want.b)>.0004f)Shops15ApplyCar();
        }

        internal void Shops15ApplyCar()
        {
            if(shops15Game==null)return;
            var body=shops15Game.Shops15BodyPaint();
            if(body!=null)
            {
                body.SetColor(Shops15Base,Shops15Places.Paint[shops15Paint]);
                if(shops15Finish==0){body.SetFloat(Shops15Smooth,.18f);body.SetFloat(Shops15Metal,.08f);}
                else if(shops15Finish==1){body.SetFloat(Shops15Smooth,.86f);body.SetFloat(Shops15Metal,.28f);}
                else{body.SetFloat(Shops15Smooth,.78f);body.SetFloat(Shops15Metal,.62f);}
            }
            var glass=shops15Game.Shops15Glass();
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

        void Shops15TintGlass(Material glass)
        {
            if(shops15Game==null)return;
            var car=Valley.CarBody;
            if(car==null)return;
            var rends=car.GetComponentsInChildren<MeshRenderer>(true);
            var current=shops15Game.Shops15Glass();
            for(int i=0;i<rends.Length;i++)
            {
                var shared=rends[i].sharedMaterial;
                if(shared==current||shared==shops15GlassCopy)rends[i].sharedMaterial=glass;
            }
        }

        static void Shops15Fill(float x,float y,float w,float h,Color c)
        {
            GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
        }

        void Shops15Text(string s,float x,float y,float w,float h,int size,Color color,Font font,TextAnchor align)
        {
            if(shops15Label==null)return;
            shops15Label.font=font!=null?font:shops15Normal;
            shops15Label.fontSize=size;shops15Label.alignment=align;shops15Label.normal.textColor=color;shops15Label.wordWrap=false;
            GUI.Label(new Rect(x,y,w,h),s,shops15Label);
        }

        bool Shops15Button(string s,Rect r,bool bright)
        {
            bool hover=r.Contains(Event.current.mousePosition);
            Shops15Fill(r.x,r.y,r.width,r.height,hover?Shops15Milk:bright?Shops15Gold:new Color(.16f,.232f,.26f));
            Shops15Text(s,r.x,r.y,r.width,r.height,16,hover||bright?Shops15Ink:Shops15Milk,shops15Bold,TextAnchor.MiddleCenter);
            return GUI.Button(r,GUIContent.none,GUIStyle.none)||Pad16.Press(s,r);
        }
    }
}
