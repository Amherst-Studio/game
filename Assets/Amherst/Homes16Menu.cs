using UnityEngine;
using UnityEngine.InputSystem;

// Homes menu in the look of Menus.cs, on the 1280x720 canvas of Dashboard.cs.
namespace Amherst
{
    public sealed partial class Homes16Host
    {
        static readonly Color Homes16Ink=new Color(.045f,.092f,.136f,.95f),Homes16Milk=new Color(1f,.956f,.838f),
            Homes16Gold=new Color(1f,.745f,.234f),Homes16Mint=new Color(.34f,.906f,.814f),
            Homes16Muted=new Color(.68f,.765f,.77f),Homes16Glass=new Color(.025f,.055f,.082f,.82f);
        byte homes16Kind;
        int homes16MenuCash=-1,homes16MenuTill=-1,homes16MenuOwn=-1;
        string homes16MenuCashText="Cash  $0",homes16MenuOwnText="",homes16MenuTillText="",homes16MenuBuy="",homes16MenuConfirm="",homes16MenuShopTill="";

        void Homes16MenuOpen(int index)
        {
            homes16Kind=Homes16Places.All[index].kind;
            homes16Ask=false;
            homes16SleepPick=0;
            homes16MenuCash=-1;homes16MenuTill=-1;homes16MenuOwn=-1;
            int price=Homes16Places.All[index].price;
            homes16MenuBuy="BUY   $"+price;
            homes16MenuConfirm="CONFIRM   $"+price;
        }

        void Homes16DrawHud()
        {
            if(Valley.Page!=0)return;
            var shade=new Color(.018f,.03f,.044f,.88f);
            if(homes16Near>=0)
            {
                Homes16Fill(26f,132f,280f,36f,shade);
                Homes16Fill(26f,132f,3f,36f,Homes16Gold);
                homes16Prompt=homes16NameLine[homes16Near];
                Homes16Text(homes16Prompt,40f,132f,200f,36f,16,Homes16Milk,homes16Bold,TextAnchor.MiddleLeft);
                Homes16Text(Pad16.Text("E"),194f,132f,100f,36f,16,Homes16Gold,homes16Bold,TextAnchor.MiddleRight);
            }
            int till=Homes16TillSum();
            if(till>0)
            {
                if(homes16TillShown!=till){homes16TillShown=till;homes16TillText="Till  $"+till;}
                Homes16Fill(26f,172f,280f,22f,shade);
                Homes16Text(homes16TillText,40f,172f,250f,22f,13,Homes16Mint,homes16Bold,TextAnchor.MiddleLeft);
            }
            if(homes16Banner!=null&&homes16BannerWait<6.2f)
            {
                float t=Mathf.Clamp01(homes16BannerWait*4f)*Mathf.Clamp01((6.2f-homes16BannerWait)*4f);
                t=t*t*(3f-2f*t);
                Homes16Fill(26f,198f,280f*t,48f,Homes16Ink);
                Homes16Fill(26f,198f,3f,48f,Homes16Gold);
                Homes16Text("Homes",40f,200f,160f,18f,12,Homes16Gold,homes16Bold,TextAnchor.MiddleLeft);
                Homes16Text(homes16Banner,40f,218f,250f,24f,13,Homes16Milk,homes16Normal,TextAnchor.MiddleLeft);
            }
            if(homes16LimpAny)
            {
                Homes16Fill(26f,250f,280f,22f,shade);
                Homes16Text("A machine is still slow",40f,250f,250f,22f,13,Homes16Muted,homes16Normal,TextAnchor.MiddleLeft);
            }
            int cash=homes16Game.StreetCash;
            if(homes16CashShown!=cash){homes16CashShown=cash;homes16CashText="$"+cash;}
        }

        void Homes16DrawFade()
        {
            if(Event.current.type!=EventType.Repaint)return;
            float t=homes16Fade;
            float dark=Mathf.Clamp01(t/1.2f)*Mathf.Clamp01((Homes16FadeTime-t)/1.2f);
            Homes16Fill(0f,0f,homes16W,homes16H,new Color(0f,0f,0f,dark));
            var tone=Homes16Milk;
            tone.a=Mathf.Clamp01(t*2f)*Mathf.Clamp01((Homes16FadeTime-t)*2f);
            Homes16Text("RESTED",0f,homes16H*.5f-40f,homes16W,80f,42,tone,homes16Bold,TextAnchor.MiddleCenter);
        }

        void Homes16DrawMenu()
        {
            if(homes16Game.Homes16Tap(Key.Escape)||homes16Game.Homes16Tap(Key.E)&&Time.frameCount!=homes16OpenFrame)
            {
                Homes16Close();
                return;
            }
            Homes16Fill(0f,0f,homes16W,homes16H,Homes16Glass);
            float left=(homes16W-788f)*.5f;
            float top=(homes16H-594f)*.5f;
            float wide=788f,tall=594f;
            Homes16Fill(left,top,wide,tall,Homes16Ink);
            var place=Homes16Places.All[homes16Near];
            Homes16Text(place.name,left+28f,top+8f,wide-160f,64f,42,Homes16Gold,homes16Script,TextAnchor.MiddleLeft);
            Homes16Text(Pad16.Text("ESC   CLOSE"),left+wide-150f,top+28f,122f,28f,14,Homes16Muted,homes16Bold,TextAnchor.MiddleRight);
            Homes16Fill(left+28f,top+78f,wide-56f,1f,Homes16Muted);
            int cash=homes16Game.StreetCash;
            if(homes16MenuCash!=cash){homes16MenuCash=cash;homes16MenuCashText="Cash  $"+cash;}
            Homes16Text(homes16MenuCashText,left+28f,top+86f,240f,28f,16,Homes16Milk,homes16Bold,TextAnchor.MiddleLeft);
            Homes16Totals(left,top,wide);
            if(homes16Kind==Homes16Places.Home)Homes16HomeMenu(left,top,wide);
            else Homes16ShopMenu(left,top,wide);
            if(Homes16Button("CLOSE",new Rect(left+wide-168f,top+tall-58f,140f,40f),false))Homes16Close();
        }

        void Homes16Totals(float left,float top,float wide)
        {
            int homes=0,shops=0,till=0,day=0,spent=0;
            for(int i=0;i<Homes16Places.All.Length;i++)
            {
                if((homes16Owned&(1<<i))==0)continue;
                spent+=Homes16Places.All[i].price;
                if(Homes16Places.All[i].kind==Homes16Places.Home)homes++;
                else
                {
                    shops++;
                    till+=homes16Till[i];
                    day+=Homes16Places.Homes16DayPay(i,homes16Up[i],homes16Limp[i]!=0);
                }
            }
            int stamp=homes16Owned^(till*397)^(day*17)^(spent*3);
            if(homes16MenuOwn!=stamp)
            {
                homes16MenuOwn=stamp;
                homes16MenuOwnText="Owned  "+homes+" homes, "+shops+" businesses    spent $"+spent;
                homes16MenuTillText="Till waiting  $"+till+"    daily  $"+day;
            }
            Homes16Text(homes16MenuOwnText,left+280f,top+86f,480f,28f,14,Homes16Mint,homes16Bold,TextAnchor.MiddleLeft);
            Homes16Text(homes16MenuTillText,left+28f,top+114f,wide-56f,22f,14,Homes16Muted,homes16Normal,TextAnchor.MiddleLeft);
        }

        void Homes16HomeMenu(float left,float top,float wide)
        {
            var place=Homes16Places.All[homes16Near];
            bool owned=(homes16Owned&(1<<homes16Near))!=0;
            Homes16Text(place.kindName+"    "+place.area,left+28f,top+140f,wide-56f,24f,15,Homes16Muted,homes16Normal,TextAnchor.MiddleLeft);
            Homes16Text(owned?"This place is yours.":"For sale    $"+place.price,left+28f,top+168f,wide-56f,28f,18,Homes16Milk,homes16Bold,TextAnchor.MiddleLeft);
            if(!owned)
            {
                Homes16BuyRow(left,top,wide,place.price);
                return;
            }
            Homes16Text("Sleep until",left+28f,top+214f,140f,36f,16,Homes16Muted,homes16Normal,TextAnchor.MiddleLeft);
            for(int i=0;i<4;i++)
            {
                float x=left+28f+i*150f;
                if(Homes16Button(Homes16Places.SleepName[i],new Rect(x,top+256f,140f,40f),i==homes16SleepPick))
                    homes16SleepPick=i;
            }
            if(Homes16Button("SLEEP",new Rect(left+28f,top+312f,160f,44f),true))
                Homes16BeginSleep(Homes16Places.SleepHour[homes16SleepPick]);
            Homes16Text("Health returns, and the clock moves to that hour.",left+204f,top+312f,400f,44f,14,Homes16Muted,homes16Normal,TextAnchor.MiddleLeft);
            Homes16Text("Garage bays  "+place.slots+"    cars stay with the motor pool.",left+28f,top+368f,wide-56f,24f,14,Homes16Muted,homes16Normal,TextAnchor.MiddleLeft);
        }

        void Homes16ShopMenu(float left,float top,float wide)
        {
            var place=Homes16Places.All[homes16Near];
            bool owned=(homes16Owned&(1<<homes16Near))!=0;
            int up=homes16Up[homes16Near];
            int day=Homes16Places.Homes16DayPay(homes16Near,up,homes16Limp[homes16Near]!=0);
            int cap=Homes16Places.Homes16TillCap(homes16Near,up);
            Homes16Text(place.kindName+"    "+place.area,left+28f,top+140f,wide-56f,24f,15,Homes16Muted,homes16Normal,TextAnchor.MiddleLeft);
            Homes16Text(owned?"This place is yours.":"For sale    $"+place.price,left+28f,top+168f,wide-56f,28f,18,Homes16Milk,homes16Bold,TextAnchor.MiddleLeft);
            if(!owned)
            {
                Homes16BuyRow(left,top,wide,place.price);
                return;
            }
            int tillNow=homes16Till[homes16Near];
            int shopStamp=tillNow^(cap*13)^(day*7)^(up*31);
            if(homes16MenuTill!=shopStamp)
            {
                homes16MenuTill=shopStamp;
                homes16MenuShopTill="Till  $"+tillNow+"  /  $"+cap+"     day  $"+day;
            }
            Homes16Text(homes16MenuShopTill,left+28f,top+204f,wide-56f,24f,16,Homes16Mint,homes16Bold,TextAnchor.MiddleLeft);
            if(homes16Limp[homes16Near]!=0)
                Homes16Text("Running slow until a repair.",left+28f,top+228f,wide-56f,22f,14,Homes16Gold,homes16Normal,TextAnchor.MiddleLeft);
            if(Homes16Button("COLLECT",new Rect(left+28f,top+256f,160f,40f),true))Homes16Collect(homes16Near);
            if(up<3)
            {
                int price=Homes16Places.Homes16UpgradePrice(homes16Near,up);
                if(Homes16Button(Homes16Places.UpgradeName[up]+"   $"+price,new Rect(left+204f,top+256f,200f,40f),false))
                    Homes16Upgrade(homes16Near);
            }
            else Homes16Text("Fully fitted",left+204f,top+256f,200f,40f,16,Homes16Muted,homes16Bold,TextAnchor.MiddleLeft);
            if(homes16Limp[homes16Near]!=0)
            {
                int fee=Homes16Places.Homes16RepairFee(homes16Near);
                if(Homes16Button("REPAIR   $"+fee,new Rect(left+420f,top+256f,180f,40f),true))
                {
                    if(Homes16Pay(fee,"repair"))
                    {
                        homes16Limp[homes16Near]=0;
                        Homes16RefreshLimp();
                        Homes16Store();
                        homes16Game.Homes16Tell("Machine running");
                    }
                }
            }
            if(homes16EventPlace==homes16Near&&homes16EventKind>0)
            {
                Homes16Fill(left+28f,top+312f,wide-56f,120f,new Color(.08f,.12f,.16f,.9f));
                Homes16Text(Homes16Places.EventTitle[homes16EventKind],left+44f,top+320f,wide-88f,28f,18,Homes16Gold,homes16Bold,TextAnchor.MiddleLeft);
                Homes16Text(Homes16Places.EventAsk[homes16EventKind],left+44f,top+348f,wide-88f,24f,14,Homes16Milk,homes16Normal,TextAnchor.MiddleLeft);
                if(Homes16Button(Homes16Places.EventYes[homes16EventKind],new Rect(left+44f,top+380f,220f,40f),true))
                    Homes16Resolve(true);
                if(Homes16Button(Homes16Places.EventNo[homes16EventKind],new Rect(left+280f,top+380f,220f,40f),false))
                    Homes16Resolve(false);
            }
            else Homes16Text("Come back in person to empty the till.",left+28f,top+320f,wide-56f,24f,14,Homes16Muted,homes16Normal,TextAnchor.MiddleLeft);
        }

        void Homes16BuyRow(float left,float top,float wide,int price)
        {
            if(!homes16Ask)
            {
                if(Homes16Button(homes16MenuBuy,new Rect(left+28f,top+214f,200f,44f),true))homes16Ask=true;
                return;
            }
            Homes16Text("Confirm the purchase of this place.",left+28f,top+214f,wide-56f,28f,16,Homes16Milk,homes16Normal,TextAnchor.MiddleLeft);
            if(Homes16Button(homes16MenuConfirm,new Rect(left+28f,top+256f,220f,44f),true))Homes16Buy(homes16Near);
            if(Homes16Button("NOT NOW",new Rect(left+264f,top+256f,140f,44f),false))homes16Ask=false;
        }

        int Homes16TillSum()
        {
            int n=0;
            for(int i=0;i<Homes16Places.Count;i++)n+=homes16Till[i];
            return n;
        }

        void Homes16RefreshLimp()
        {
            homes16LimpAny=false;
            for(int i=0;i<Homes16Places.Count;i++)if(homes16Limp[i]!=0)homes16LimpAny=true;
        }

        static void Homes16Fill(float x,float y,float w,float h,Color c)
        {
            GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
        }

        void Homes16Text(string s,float x,float y,float w,float h,int size,Color color,Font font,TextAnchor align)
        {
            if(homes16Label==null)return;
            homes16Label.font=font!=null?font:homes16Normal;
            homes16Label.fontSize=size;homes16Label.alignment=align;homes16Label.normal.textColor=color;homes16Label.wordWrap=false;
            GUI.Label(new Rect(x,y,w,h),s,homes16Label);
        }

        bool Homes16Button(string s,Rect r,bool bright)
        {
            bool hover=r.Contains(Event.current.mousePosition);
            Homes16Fill(r.x,r.y,r.width,r.height,hover?Homes16Milk:bright?Homes16Gold:new Color(.16f,.232f,.26f));
            Homes16Text(s,r.x,r.y,r.width,r.height,16,hover||bright?Homes16Ink:Homes16Milk,homes16Bold,TextAnchor.MiddleCenter);
            return GUI.Button(r,GUIContent.none,GUIStyle.none)||Pad16.Press(s,r);
        }
    }
}
