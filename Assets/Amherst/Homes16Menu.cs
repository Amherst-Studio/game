using UnityEngine;
using UnityEngine.UIElements;

// Homes menu in the look of Menus.cs, on the 1280x720 canvas of Dashboard.cs.
namespace Amherst
{
    public sealed partial class Homes16Host
    {
        static readonly Color Homes16Ink=new Color(.045f,.092f,.136f,.95f),Homes16Milk=new Color(1f,.956f,.838f),
            Homes16Gold=new Color(1f,.745f,.234f),Homes16Mint=new Color(.34f,.906f,.814f),
            Homes16Muted=new Color(.68f,.765f,.77f);

        readonly I3Menu i3Home=new I3Menu();

        void Homes16MenuOpen(int index)
        {
            homes16SleepPick=0;
            if(!i3Home.Open(transform,"Homes16Menu")){Homes16Close();return;}
            i3Home.Bind("close",Homes16Close);
            var root=i3Home.Root;
            var place=Homes16Places.All[index];
            bool home=place.kind==Homes16Places.Home;
            root.Q<Label>("place").text=place.name;
            root.Q<Label>("area").text=place.kindName+"    "+place.area;
            var cash=root.Q<Label>("cash");
            var totals=root.Q<Label>("owned");
            var income=root.Q<Label>("income");
            var status=root.Q<Label>("status");
            var purchase=root.Q("purchase");
            var residence=root.Q("home");
            var business=root.Q("business");
            var buy=i3Home.Bind("buy",()=>homes16Ask=true);
            buy.text="BUY   $"+place.price;
            var confirm=i3Home.Bind("confirm",()=>Homes16Buy(index));
            confirm.text="CONFIRM   $"+place.price;
            i3Home.Bind("decline",()=>homes16Ask=false);

            var hours=new Button[Homes16Places.SleepHour.Length];
            for(int i=0;i<hours.Length;i++)
            {
                int pick=i;
                hours[i]=i3Home.Bind("hour-"+i,()=>homes16SleepPick=pick);
                hours[i].text=Homes16Places.SleepName[i];
            }
            i3Home.Bind("sleep",()=>Homes16BeginSleep(Homes16Places.SleepHour[homes16SleepPick]));
            root.Q<Label>("bays").text="Garage bays  "+place.slots+"    cars stay with the motor pool.";

            var till=root.Q<Label>("till");
            var slow=root.Q("slow");
            var fitted=root.Q("fitted");
            var visit=root.Q("visit");
            var offer=root.Q("event");
            var title=root.Q<Label>("event-title");
            var question=root.Q<Label>("event-text");
            var collect=i3Home.Bind("collect",()=>Homes16Collect(index));
            var upgrade=i3Home.Bind("upgrade",()=>Homes16Upgrade(index));
            var repair=i3Home.Bind("repair",()=>I3Repair(index));
            var yes=i3Home.Bind("yes",()=>Homes16Resolve(true));
            var no=i3Home.Bind("no",()=>Homes16Resolve(false));

            int lastCash=-1,lastOwned=-1,lastDay=-1,lastTill=-1,lastPick=-1,lastOffer=-1,lastUp=-1,lastLocal=-1;
            bool asking=false,wasSlow=false;
            i3Home.Refresh=()=>{
                int money=homes16Game.StreetCash;
                if(lastCash!=money){lastCash=money;cash.text="Cash  $"+money;}
                int homes=0,shops=0,waiting=0,day=0,spent=0;
                for(int i=0;i<Homes16Places.All.Length;i++)
                {
                    if((homes16Owned&(1<<i))==0)continue;
                    spent+=Homes16Places.All[i].price;
                    if(Homes16Places.All[i].kind==Homes16Places.Home)homes++;
                    else
                    {
                        shops++;
                        waiting+=homes16Till[i];
                        day+=Homes16Places.Homes16DayPay(i,homes16Up[i],homes16Limp[i]!=0);
                    }
                }
                if(lastDay!=day||lastTill!=waiting)
                {
                    lastDay=day;lastTill=waiting;
                    income.text="Till waiting  $"+waiting+"    daily  $"+day;
                }
                bool owned=(homes16Owned&(1<<index))!=0;
                if(lastOwned!=homes16Owned||asking!=homes16Ask)
                {
                    if(lastOwned!=homes16Owned)
                    {
                        lastOwned=homes16Owned;
                        totals.text="Owned  "+homes+" homes, "+shops+" businesses    spent $"+spent;
                        status.text=owned?"This place is yours.":"For sale    $"+place.price;
                    }
                    asking=homes16Ask;
                    I3Menu.Show(buy,!owned&&!asking);
                    I3Menu.Show(purchase,!owned&&asking);
                    I3Menu.Show(residence,owned&&home);
                    I3Menu.Show(business,owned&&!home);
                    I3Menu.FocusShown(owned?(home?hours[0]:collect):(asking?confirm:buy));
                }
                if(!owned)return;
                if(home)
                {
                    if(lastPick==homes16SleepPick)return;
                    lastPick=homes16SleepPick;
                    for(int i=0;i<hours.Length;i++)hours[i].EnableInClassList("primary",i==lastPick);
                    return;
                }

                int up=homes16Up[index],local=homes16Till[index];
                bool broken=homes16Limp[index]!=0;
                if(lastUp!=up||lastLocal!=local||wasSlow!=broken)
                {
                    int cap=Homes16Places.Homes16TillCap(index,up);
                    int pay=Homes16Places.Homes16DayPay(index,up,broken);
                    I3Menu.Text(till,"Till  $"+local+"  /  $"+cap+"     day  $"+pay);
                    I3Menu.Show(slow,broken);
                    I3Menu.Show(repair,broken);
                    I3Menu.Show(upgrade,up<3);
                    I3Menu.Show(fitted,up>=3);
                    if(broken)I3Menu.Text(repair,"REPAIR   $"+Homes16Places.Homes16RepairFee(index));
                    if(up<3)I3Menu.Text(upgrade,Homes16Places.UpgradeName[up]+"   $"+Homes16Places.Homes16UpgradePrice(index,up));
                    if((wasSlow&&!broken)||(lastUp>=0&&lastUp<3&&up>=3))collect.Focus();
                    lastUp=up;lastLocal=local;wasSlow=broken;
                }
                int kind=homes16EventPlace==index?homes16EventKind:0;
                if(kind==lastOffer)return;
                I3Menu.Show(offer,kind>0);
                I3Menu.Show(visit,kind==0);
                if(kind>0)
                {
                    title.text=Homes16Places.EventTitle[kind];
                    question.text=Homes16Places.EventAsk[kind];
                    yes.text=Homes16Places.EventYes[kind];
                    no.text=Homes16Places.EventNo[kind];
                }
                else if(lastOffer>0)collect.Focus();
                lastOffer=kind;
            };
            i3Home.Sync();
        }

        void I3Repair(int index)
        {
            if(!Homes16Pay(Homes16Places.Homes16RepairFee(index),"repair"))return;
            homes16Limp[index]=0;
            Homes16RefreshLimp();
            Homes16Store();
            homes16Game.Homes16Tell("Machine running");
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
    }
}
