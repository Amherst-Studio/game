using UnityEngine;

// Homes and small businesses the player can buy. Every door is a coordinate
// already written in the game: Downtown.cs fronts, places.json house doors,
// PlayCheck.cs campus and Hadley views, PineCheck.cs north views, CollegeRow.cs.
// Names here are invented. Posts stand beside the entrance, never on the building.
namespace Amherst
{
    static class Homes16Places
    {
        internal const int Home=0,Business=1;
        internal const int Count=14,Homes=6,Shops=8;
        internal const int Wash=0,Bike=1,Bakery=2,Records=3,Stand=4,Laundry=5,School=6,Yard=7;
        internal const int Late=1,Rush=2,Broken=3;
        internal const float PaybackDays=1.875f;

        internal struct Place
        {
            public string name,kindName,area;
            public Vector2 door,park;
            public byte kind,trade;
            public int price,slots;
        }

        // HadleyViews in PlayCheck.cs: origin (-2739,3668), angle -.595.
        internal static Vector2 Homes16Mall(float u,float v)
        {
            const float a=-.595f;
            float c=Mathf.Cos(a),s=Mathf.Sin(a);
            return new Vector2(-2739f+u*c-v*s,3668f+v*c+u*s);
        }

        internal static readonly Place[] All={
            // Homes. $1,500 rented room to $180,000 farmhouse.
            new Place{name="Kettle Rooms",kindName="Rented room",area="Campus edge",
                door=new Vector2(-561.8f,1094.9f),park=new Vector2(-548f,1090f),kind=Home,price=1500,slots=2},
            new Place{name="Churchill Loft",kindName="Town rooms",area="Town centre",
                door=new Vector2(-158f,1644.9f),park=new Vector2(-158f,1632f),kind=Home,price=8000,slots=2},
            new Place{name="Mill Porch",kindName="North house",area="North Amherst",
                door=new Vector2(-1237f,-2707f),park=new Vector2(-1234.6f,-2695.3f),kind=Home,price=22000,slots=3},
            new Place{name="Russell Cottage",kindName="Hadley house",area="Hadley",
                door=new Vector2(-2011.8f,2786.6f),park=new Vector2(-2004f,2778f),kind=Home,price=48000,slots=4},
            new Place{name="Triangle House",kindName="Street house",area="Town centre",
                door=new Vector2(-64.2f,1221.5f),park=new Vector2(-58f,1214f),kind=Home,price=95000,slots=5},
            new Place{name="East Field Farmhouse",kindName="Farmhouse",area="South Amherst",
                door=new Vector2(964f,5574.6f),park=new Vector2(952f,5566f),kind=Home,price=180000,slots=6},
            // Businesses. $8,000 car wash to $250,000 repair yard.
            new Place{name="Basin Street Wash",kindName="Car wash",area="Town centre",
                door=new Vector2(-390.6f,1301.76f),park=new Vector2(-406.51f,1300f),kind=Business,trade=Wash,price=8000},
            new Place{name="Spoke and Bell",kindName="Bike shop",area="Campus edge",
                door=new Vector2(-924f,160f),park=new Vector2(-913f,154f),kind=Business,trade=Bike,price=18000},
            new Place{name="Willow Oven",kindName="Bakery",area="Town centre",
                door=new Vector2(-413.12f,1645.3f),park=new Vector2(-398.08f,1639.99f),kind=Business,trade=Bakery,price=28000},
            new Place{name="Needle and Sleeve",kindName="Record shop",area="Town centre",
                door=new Vector2(-413.34f,1676.5f),park=new Vector2(-397.92f,1673.99f),kind=Business,trade=Records,price=42000},
            new Place{name="South Acre Stand",kindName="Farm stand",area="South Amherst",
                door=new Vector2(918f,5078f),park=new Vector2(889.6f,5079.1f),kind=Business,trade=Stand,price=65000},
            new Place{name="Pine Drum Laundry",kindName="Laundry",area="North Amherst",
                door=new Vector2(-518f,-2329f),park=new Vector2(-545f,-2322f),kind=Business,trade=Laundry,price=95000},
            new Place{name="Hadley Wheel School",kindName="Driving school",area="Hadley",
                door=Homes16Mall(60f,80f),park=Homes16Mall(68f,72f),kind=Business,trade=School,price=150000},
            new Place{name="Bolt Yard",kindName="Repair yard",area="Hadley",
                door=Homes16Mall(-40f,120f),park=Homes16Mall(-32f,112f),kind=Business,trade=Yard,price=250000}
        };

        internal static readonly string[] UpgradeName={"Counter","Stock","Crew"};
        internal static readonly float[] UpgradeCostShare={.18f,.28f,.42f};
        internal static readonly float[] UpgradeGain={1.22f,1.48f,1.80f};

        internal static readonly float[] SleepHour={7f,12f,18f,0f};
        internal static readonly string[] SleepName={"Morning","Noon","Evening","Midnight"};

        internal static readonly string[] EventTitle={"","Delivery is late","A rush of customers","A machine is broken"};
        internal static readonly string[] EventAsk={
            "",
            "The morning load has not arrived.",
            "The pavement is full and the till is ringing.",
            "The main machine has stopped."
        };
        internal static readonly string[] EventYes={"","Pay the courier","Stay open","Call a repair"};
        internal static readonly string[] EventNo={"","Wait it out","Turn them away","Run slow"};

        internal static Vector2 Homes16Beside(int i)
        {
            var door=All[i].door;
            var d=All[i].park-door;
            if(d.sqrMagnitude<1f)d=new Vector2(1.8f,0f);
            else d=d.normalized*1.8f;
            return door+d;
        }

        internal static int Homes16DayPay(int index,int upgrades,bool limp)
        {
            int price=All[index].price;
            float pay=price/PaybackDays;
            int n=Mathf.Clamp(upgrades,0,3);
            if(n>0)pay*=UpgradeGain[n-1];
            if(limp)pay*=.5f;
            return Mathf.Max(1,Mathf.RoundToInt(pay));
        }

        internal static int Homes16TillCap(int index,int upgrades)
        {
            return Homes16DayPay(index,upgrades,false);
        }

        internal static int Homes16UpgradePrice(int index,int next)
        {
            if(next<0||next>=3)return 0;
            return Mathf.Max(1,Mathf.RoundToInt(All[index].price*UpgradeCostShare[next]));
        }

        internal static int Homes16CourierFee(int index)
        {
            return Mathf.Max(20,All[index].price/200);
        }

        internal static int Homes16RepairFee(int index)
        {
            return Mathf.Max(40,All[index].price/120);
        }

        internal static bool Homes16PriceOk()
        {
            if(All.Length!=Count)return false;
            int homes=0,shops=0,homeLo=int.MaxValue,homeHi=0,shopLo=int.MaxValue,shopHi=0;
            for(int i=0;i<All.Length;i++)
            {
                var p=All[i];
                if(float.IsNaN(p.door.x+p.door.y)||p.door.sqrMagnitude<.01f)return false;
                if(p.kind==Home)
                {
                    homes++;
                    if(p.price<homeLo)homeLo=p.price;
                    if(p.price>homeHi)homeHi=p.price;
                    if(p.slots<2||p.slots>6)return false;
                }
                else if(p.kind==Business)
                {
                    shops++;
                    if(p.price<shopLo)shopLo=p.price;
                    if(p.price>shopHi)shopHi=p.price;
                    int day=Homes16DayPay(i,0,false);
                    float minutes=p.price/(float)day*48f;
                    if(minutes<80f||minutes>100f)return false;
                }
                else return false;
            }
            return homes==Homes&&shops==Shops&&homeLo==1500&&homeHi==180000&&shopLo==8000&&shopHi==250000;
        }
    }
}
