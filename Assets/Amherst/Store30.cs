using System;
using UnityEngine;

// The sporting goods store at the Hampshire Mall: the street front, the weapons on the board and in the case of its
// gun counter, and what the clerk sells. The room itself is one of Rooms19 ('dicks', tools/rooms19/dicks.py);
// the buying screen is Store30Menu.cs. Purchases are this player's own, host and guest alike.
namespace Amherst
{
    static class Store30
    {
        internal const string Room="dicks",Title="Dick's Sporting Goods";
        internal static readonly Vector2 Door=new(-2797.674f,3705.037f);
        internal const float Heading=145.88f;
        // Three metres out on the pavement: where the phone and a ride lead.
        internal static Vector2 Approach{
            get{float a=Heading*Mathf.Deg2Rad;return Door-new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*3;}
        }
        // By row of Arms29.Rows. A day's work pays 40 to 200: a pistol is two early missions, the rifle about ten.
        internal static readonly int[] Price={0,30,45,25,40,70,90,150,320,550,900,1400};
        internal static readonly int[] Ammo={0,0,0,0,0,0,0,20,30,30,40,80};
        internal static bool Gun(int row)=>row>=Arms29.FirstGun;

        // What the clerk says of each, without numbers.
        internal static string Damage(int row){
            ref readonly var r=ref Arms29.Rows[row];
            if(r.pellets>1)return "devastating close, weak far";
            if(r.harm>=100)return "one hit is enough";
            int hits=Mathf.CeilToInt(100f/Mathf.Max(1,r.harm));
            string word=hits<=2?"two":hits==3?"three":hits==4?"four":"five or more";
            return word+(Gun(row)?" shots":" blows")+(Gun(row)&&r.head>=100?", one to the head":"");
        }

        // Where each weapon lies, in the room's frame (x along the back wall, y into the building, z up).
        // Rows 1, 3, 7 and 8 lie flat in the case; the long ones hang on the board.
        internal static readonly Vector3[] Spot={default,
            new(.9f,15.25f,.86f),new(-4.6f,18.12f,1.95f),new(-.9f,15.25f,.86f),new(-2.6f,18.12f,1.95f),new(-.6f,18.12f,1.95f),
            new(1.5f,18.12f,1.95f),new(-4.5f,15.25f,.86f),new(-2.8f,15.25f,.86f),
            new(-4,18.12f,2.55f),new(-1.5f,18.12f,2.55f),new(1,18.12f,2.55f)};
        internal static bool Flat(int row)=>row==1||row==3||row==7||row==8;
    }

    public sealed partial class Homecoming
    {
        readonly Street20Props store30Props=new();

        // The real weapon models of Arms29, placed once on going in. 'root' is the room's.
        internal int Store30Rack(Transform root){
            int placed=0;
            for(int row=1;row<Arms29.Count;row++){
                var at=Store30.Spot[row];
                Vector3 along=root.right,up=Vector3.up,into=root.forward;
                var turn=Quaternion.LookRotation(along,Store30.Flat(row)?into:up);
                var pos=root.TransformPoint(at.x,at.z,at.y)-along*arms29Centre[row];
                if(Store30.Flat(row))pos+=Vector3.up*arms29Width[row]*.5f;
                Arms29ArtPut(store30Props,row,Matrix4x4.TRS(pos,turn,Vector3.one),0,false);
                placed++;
            }
            store30Props.Finish();
            return placed;
        }
        internal void Store30RackAway()=>store30Props.Finish();

        // Why the clerk will not serve just now, or null.
        internal string Store30Refuses()
            =>StreetStars>0?"The clerk will not serve you while the police are after you":
              guns27Out||arms29Held>=Arms29.FirstGun?"Put the gun away first":null;
        internal int Store30Owned{get{int mask=0;for(int i=1;i<Arms29.Count;i++)if(Arms29Owns(i))mask|=1<<i;return mask;}}
        internal bool Store30Holstered=>!Guns27Live;

        // A weapon, or a box for a gun already owned. Returns what the clerk says; 'sold' when money changed hands.
        internal string Store30Buy(int row,bool ammo,out bool sold){
            sold=false;
            if(row<=0||row>=Arms29.Count||ammo&&!Store30.Gun(row))return "";
            var no=Store30Refuses();
            if(no!=null)return no;
            if(!ammo&&Arms29Owns(row))return "You own that one already";
            if(ammo&&!Arms29Owns(row))return "Buy the gun first";
            int price=Skills16.ShopPrice(ammo?Store30.Ammo[row]:Store30.Price[row]);
            if(price>StreetWallet.Cash)return "Not enough cash";
            ref readonly var r=ref Arms29.Rows[row];
            if(!Arms29Give(row,Store30.Gun(row)?r.pickup:0))return "You cannot carry more";
            StreetWallet.TrySpend(price,ammo?r.name+" ammunition":r.name);
            sold=true;
            return ammo?"A box for the "+r.name.ToLowerInvariant():"The "+r.name.ToLowerInvariant()+" is yours";
        }
    }

    sealed partial class Rooms19Host
    {
        Rooms19Live store30Front;
        bool store30Racked;
        internal bool Store30FrontUp=>store30Front!=null&&store30Front.ready;

        // Once a frame from Tick. The front is one mesh, up while the mall is near; the rack while inside.
        void Store30Tick(){
            float far=(game.Rooms19Player-Store30.Door).sqrMagnitude;
            if(store30Front==null){
                if(far<250*250&&game.Rooms19Resident(Store30.Door)){
                    var room=new Rooms19Room{name=Store30.Room+"_front",x=Store30.Door.x,y=Store30.Door.y,heading=Store30.Heading,floor=.05f};
                    // At the height of the room's floor: the front has no outline of its own.
                    int inside30=Array.FindIndex(book.rooms,r=>r.name==Store30.Room);
                    if(inside30>=0)store30Front=Rooms19Look.Start(room,game.Rooms19FloorY(book.rooms[inside30]),transform);
                }
            }else if(far>320*320){
                Rooms19Look.Drop(store30Front);store30Front=null;
            }else if(!store30Front.ready){
                if(!store30Front.failed)
                    try{Rooms19Look.Stand(store30Front);}
                    catch(Exception e){store30Front.failed=true;Debug.LogWarning("AMHERST store30 front disabled: "+e.Message);Debug.LogException(e);}
            }else Rooms19Look.Lit(store30Front);
            bool here=inside!=null&&inside.room.name==Store30.Room;
            if(here==store30Racked)return;
            store30Racked=here;
            if(here)game.Store30Rack(inside.root);
            else game.Store30RackAway();
        }
    }
}
