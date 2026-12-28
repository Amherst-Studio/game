using UnityEngine;

// Places to spend money. Every door is a coordinate already written in the game:
// Downtown.cs fronts and libraries, PlayCheck.cs campus and Hadley views,
// PineCheck.cs north views, CollegeRow.cs, places named in Hooks.cs, and the
// house doors in StreamingAssets/Activities/places.json. Names here are invented.
namespace Amherst
{
    static class Shops15Places
    {
        internal const int Food=0,Look=1,Garage=2,Home=3,Bank=4;
        internal const int Count=25;
        // The tuning shop (Upgrades20.cs). Last in the list, so that the homes keep their numbers.
        internal static readonly Vector2 Tuning=new Vector2(-422.6f,1447f),TuningStreet=new Vector2(-402.8f,1449f);
        internal const int FoodPlaces=8,FoodItems=6,Paints=24,Looks=3,Homes=4;

        internal struct Place
        {
            public string name;
            public Vector2 door,park;
            public byte kind;
            public int price,income;
        }

        // HadleyViews in PlayCheck.cs: origin (-2739,3668), angle -.595.
        internal static Vector2 Shops15Mall(float u,float v)
        {
            const float a=-.595f;
            float c=Mathf.Cos(a),s=Mathf.Sin(a);
            return new Vector2(-2739f+u*c-v*s,3668f+v*c+u*s);
        }

        internal static readonly Place[] All={
            // Food. Doors from Downtown.cs, PlayCheck.cs, PineCheck.cs.
            new Place{name="Hearth and Kettle",door=new Vector2(-374.7f,1580.4f),park=new Vector2(-361.99f,1593.16f),kind=Food},
            new Place{name="Millstone Bowl",door=new Vector2(-352.33f,1578.4f),park=new Vector2(-345.97f,1592.34f),kind=Food},
            new Place{name="Lantern Slice",door=new Vector2(-387.2f,1532.3f),park=new Vector2(-401.32f,1532.1f),kind=Food},
            new Place{name="Copper Pot",door=new Vector2(-418.3f,1506.1f),park=new Vector2(-402.33f,1500.03f),kind=Food},
            new Place{name="Quad Oven",door=new Vector2(-1064f,114f),park=new Vector2(-1032f,111f),kind=Food},
            new Place{name="Pond Spoon",door=new Vector2(-1087f,17f),park=new Vector2(-1066f,93f),kind=Food},
            new Place{name="North Loaf",door=new Vector2(-1320.9f,-2309.1f),park=new Vector2(-1308.7f,-2292f),kind=Food},
            new Place{name="West Counter",door=Shops15Mall(10f,-89f),park=Shops15Mall(10f,-89f),kind=Food},
            // Barber and clothes.
            new Place{name="Comb and Collar",door=new Vector2(-413.37f,1664.1f),park=new Vector2(-397.97f,1663.99f),kind=Look},
            new Place{name="Portico Cloth",door=new Vector2(-1070f,117f),park=new Vector2(-1087f,125f),kind=Look},
            new Place{name="Arcade Fitting",door=Shops15Mall(-90f,-5f),park=Shops15Mall(-90f,-5f),kind=Look},
            // Garages.
            new Place{name="Bay Street Motors",door=new Vector2(-426.2f,1473.4f),park=new Vector2(-402.82f,1475.02f),kind=Garage},
            new Place{name="Campus Bay",door=new Vector2(-1065f,67f),park=new Vector2(-913f,104f),kind=Garage},
            new Place{name="Mall Bay",door=Shops15Mall(187.8f,-164f),park=Shops15Mall(187.8f,-164f),kind=Garage},
            // Homes. House doors from places.json; Cherry Lane from Hooks.cs; Wildwood doors from PlayCheck.cs.
            new Place{name="Lincoln rooms",door=new Vector2(-881.9f,1034.2f),park=new Vector2(-878.0f,1041.8f),kind=Home,price=2500,income=0},
            new Place{name="Fearing porch",door=new Vector2(-795f,875f),park=new Vector2(-800.4f,867.0f),kind=Home,price=8000,income=0},
            new Place{name="Hobart house",door=new Vector2(-1030f,-1662f),park=new Vector2(-1040.1f,-1665.8f),kind=Home,price=18000,income=40},
            new Place{name="Cherry rooms",door=new Vector2(662f,-1016f),park=new Vector2(662f,-1000f),kind=Home,price=45000,income=90},
            // Bank machines.
            new Place{name="Common machine",door=new Vector2(-484.35f,1550.35f),park=new Vector2(-483.5f,1575.55f),kind=Bank},
            new Place{name="Pleasant machine",door=new Vector2(-414.98f,1696.6f),park=new Vector2(-398.01f,1690.01f),kind=Bank},
            new Place{name="Campus machine",door=new Vector2(-1079f,16f),park=new Vector2(-1105f,48f),kind=Bank},
            new Place{name="North machine",door=new Vector2(-719f,-2302f),park=new Vector2(-713f,-2309f),kind=Bank},
            new Place{name="Mall machine",door=Shops15Mall(-5f,224f),park=Shops15Mall(-5f,224f),kind=Bank},
            new Place{name="College machine",door=new Vector2(-171.1f,2034f),park=new Vector2(-169.6f,2053f),kind=Bank},
            new Place{name=Homecoming.Tuning20Name,door=Tuning,park=TuningStreet,kind=Garage}
        };

        // One price table. Food is 8 places by 6 items, dollars.
        internal static readonly int[] FoodPrice={
            3,5,7,9,12,16,
            4,6,8,11,14,18,
            3,6,8,10,13,17,
            4,7,9,12,15,20,
            3,5,8,10,14,19,
            4,6,9,12,16,21,
            3,5,7,11,15,22,
            5,8,10,14,18,24
        };
        internal static readonly int[] FoodHeal={
            8,12,16,22,28,36,
            10,14,18,24,30,40,
            8,12,18,22,28,34,
            10,14,18,24,32,42,
            8,12,16,22,30,38,
            10,14,20,26,32,44,
            8,12,16,24,30,40,
            12,16,20,28,36,48
        };
        // 0 none, 1 longer sprint, 2 slower wanted search. Each lasts 60 s.
        internal static readonly byte[] FoodFx={
            0,0,1,0,0,2,
            0,0,0,1,0,0,
            0,1,0,0,2,0,
            0,0,0,0,1,0,
            0,0,2,0,0,1,
            0,0,0,1,0,2,
            0,1,0,0,0,0,
            0,0,0,0,1,2
        };
        internal static readonly string[] FoodName={
            "Roll","Soup","Tea","Pie","Plate","Supper",
            "Bun","Broth","Cocoa","Stew","Hash","Roast",
            "Slice","Salad","Cider","Pasta","Bake","Feast",
            "Toast","Chowder","Mocha","Bowl","Cutlet","Board",
            "Muffin","Noodle","Juice","Rice","Skillet","Tray",
            "Scone","Bisque","Shake","Grain","Fish","Platter",
            "Biscuit","Chow","Malt","Loaf","Bird","Table",
            "Bagel","Ramen","Fizz","Curry","Steak","Spread"
        };

        internal static readonly int[] LookPrice={18,22,16,14,20};
        internal static readonly string[] LookName={"Hair tint","Coat tint","Trouser tint","Band","Pin"};

        internal static readonly int RepairPrice=85,ResprayPrice=140,GlassPrice=45,WheelPrice=35;

        internal static readonly string[] PaintName={
            "Ink","Chalk","Brick","Moss","Clay","Wheat","Plum","Tide",
            "Rust","Fern","Slate","Honey","Wine","Fog","Pine","Sand",
            "Berry","Lake","Coal","Cream","Copper","Lilac","Olive","Snow"
        };
        internal static readonly Color[] Paint={
            new Color(.08f,.09f,.11f),new Color(.86f,.84f,.78f),new Color(.55f,.16f,.12f),new Color(.18f,.32f,.18f),
            new Color(.45f,.28f,.18f),new Color(.72f,.62f,.32f),new Color(.32f,.14f,.28f),new Color(.16f,.28f,.38f),
            new Color(.48f,.22f,.10f),new Color(.28f,.42f,.22f),new Color(.28f,.32f,.36f),new Color(.70f,.52f,.18f),
            new Color(.38f,.08f,.12f),new Color(.55f,.58f,.60f),new Color(.12f,.24f,.18f),new Color(.62f,.54f,.40f),
            new Color(.42f,.12f,.22f),new Color(.18f,.36f,.48f),new Color(.10f,.10f,.11f),new Color(.90f,.86f,.74f),
            new Color(.52f,.30f,.16f),new Color(.42f,.32f,.52f),new Color(.30f,.34f,.16f),new Color(.92f,.92f,.90f)
        };
        internal static readonly string[] FinishName={"Matte","Gloss","Pearl"};
        internal static readonly Color[] Hair={
            new Color(.12f,.08f,.05f),new Color(.35f,.22f,.10f),new Color(.55f,.42f,.22f),new Color(.72f,.62f,.40f),
            new Color(.45f,.45f,.46f),new Color(.62f,.28f,.16f),new Color(.18f,.16f,.22f),new Color(.28f,.18f,.12f)
        };
        internal static readonly Color[] Cloth={
            new Color(.20f,.22f,.28f),new Color(.42f,.16f,.14f),new Color(.16f,.28f,.22f),new Color(.50f,.42f,.28f),
            new Color(.22f,.24f,.40f),new Color(.55f,.50f,.42f),new Color(.12f,.12f,.14f),new Color(.36f,.28f,.18f)
        };

        internal static int Shops15FoodSlot(int place,int item)=>place*FoodItems+item;

        internal static bool Shops15PriceOk()
        {
            if(FoodPrice.Length!=FoodPlaces*FoodItems||FoodHeal.Length!=FoodPrice.Length||FoodFx.Length!=FoodPrice.Length||FoodName.Length!=FoodPrice.Length)return false;
            for(int i=0;i<FoodPrice.Length;i++)if(FoodPrice[i]<3||FoodPrice[i]>24)return false;
            if(Paint.Length!=Paints||PaintName.Length!=Paints)return false;
            if(LookPrice.Length!=LookName.Length||LookPrice.Length!=5)return false;
            int homes=0,food=0,look=0,garage=0,bank=0,lo=int.MaxValue,hi=0;
            for(int i=0;i<All.Length;i++)
            {
                if(All[i].kind==Food)food++;
                else if(All[i].kind==Look)look++;
                else if(All[i].kind==Garage)garage++;
                else if(All[i].kind==Bank)bank++;
                else if(All[i].kind==Home)
                {
                    homes++;
                    if(All[i].price<lo)lo=All[i].price;
                    if(All[i].price>hi)hi=All[i].price;
                }
            }
            return All.Length==Count&&food==8&&look==3&&garage==4&&homes==4&&bank==6&&lo==2500&&hi==45000;
        }
    }
}
