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

        // What the clerk says of each: what it is worth the money for.
        static readonly string[] Says={"",
            "two blows, quick and quiet","three blows, long reach","five blows, quick","four blows, opens boxes",
            "two blows, slow swing","two blows, floors anybody",
            "three shots, or one to the head","two shots, long range","devastating close, weak far",
            "one hit, scope, very long range","30 rounds, fires while held"};
        internal static string Damage(int row)=>Says[row];

        // The front stands before the mall's wall: the walking camera stays on the street's side of its doors.
        // 'back' from the player to the camera; returns how far it may go.
        internal static float CameraRange(Vector2 pivot,Vector2 back,float range){
            var off=pivot-Door;
            if(off.sqrMagnitude>100)return range;
            float a=Heading*Mathf.Deg2Rad;
            var outward=-new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
            var along=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            float out_=Vector2.Dot(off,outward),toward=-Vector2.Dot(back,outward);
            if(toward<=1e-4f)return range;
            float most=Mathf.Max(0,(out_-1.2f)/toward);
            if(most>=range||Mathf.Abs(Vector2.Dot(off+back*most,along))>8)return range;
            return most;
        }

        // Backed against the doors the arm cannot get shorter than the head: the lens goes out over it instead.
        internal static void CameraOut(Vector2 player,ref Vector3 eye){
            var off=new Vector2(eye.x,-eye.z)-Door;
            if(off.sqrMagnitude>100)return;
            float a=Heading*Mathf.Deg2Rad;
            var outward=-new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
            float out_=Vector2.Dot(off,outward);
            if(out_>=1.25f||Vector2.Dot(player-Door,outward)<.2f||Mathf.Abs(Vector2.Dot(off,new Vector2(Mathf.Cos(a),Mathf.Sin(a))))>8)return;
            eye.x+=outward.x*(1.25f-out_);eye.z-=outward.y*(1.25f-out_);
        }

        // Where each weapon lies, in the room's frame (x along the back wall, y into the building, z up).
        // Rows 1, 3, 7 and 8 lie flat in the case; the long ones hang on the board.
        internal static readonly Vector3[] Spot={default,
            new(.9f,15.25f,.86f),new(-4.6f,18.08f,1.55f),new(-.9f,15.25f,.86f),new(-3,18.08f,1.55f),new(.1f,18.08f,1.55f),
            new(1.9f,18.08f,1.55f),new(-4.5f,15.25f,.86f),new(-2.8f,15.25f,.86f),
            new(-4,18.08f,2.3f),new(-1.5f,18.08f,2.3f),new(1,18.08f,2.3f)};
        internal static bool Flat(int row)=>row==1||row==3||row==7||row==8;
    }

    public sealed partial class Homecoming
    {
        readonly Street20Props store30Props=new();

        // The real weapon models of Arms29, placed once on going in. 'root' is the room's.
        internal int Store30Rack(Transform root){
            int placed=0;
            for(int row=1;row<Store30.Price.Length;row++){
                var at=Store30.Spot[row];
                Vector3 along=root.right,up=Vector3.up,into=root.forward;
                var turn=Quaternion.LookRotation(along,Store30.Flat(row)?into:up);
                float size=Store30.Flat(row)?1:1.5f;          // shown larger on the board
                var pos=root.TransformPoint(at.x,at.z,at.y)-along*arms29Centre[row]*size;
                if(Store30.Flat(row))pos+=Vector3.up*arms29Width[row]*.5f;
                Arms29ArtPut(store30Props,row,Matrix4x4.TRS(pos,turn,Vector3.one*size),0,false);
                placed++;
            }
            store30Props.Finish();
            return placed;
        }
        internal void Store30RackAway()=>store30Props.Finish();

        internal void Hint132Counter(){
            if(StreetStars==0&&arms29Held!=0)Arms29Draw(0);
        }
        // Why the clerk will not serve just now, or null.
        internal string Store30Refuses()
            =>StreetStars>0?"The clerk will not serve you while the police are after you":
              guns27Out||arms29Held>=Arms29.FirstGun?"Put the gun away first":null;
        internal int Store30Owned{get{int mask=0;for(int i=1;i<Arms29.Count;i++)if(Arms29Owns(i))mask|=1<<i;return mask;}}
        internal bool Store30Holstered=>!Guns27Live;
        internal int Store30Rounds(int row)=>arms29Rounds[row];
        internal bool Store30Fits(int row)=>arms29Rounds[row]+Arms29.Rows[row].pickup<=Arms29.Rows[row].most;

        // A weapon, or a box for a gun already owned. Returns what the clerk says; 'sold' when money changed hands.
        internal string Store30Buy(int row,bool ammo,out bool sold){
            sold=false;
            if(row<=0||(row>=Store30.Price.Length&&row!=Arms29.SpecialTown84)||ammo&&!Store30.Gun(row))return "";
            var no=Store30Refuses();
            if(no!=null)return no;
            if(!ammo&&Arms29Owns(row))return "You own that one already";
            if(ammo&&!Arms29Owns(row))return "Buy the gun first";
            if(row==Arms29.SpecialTown84&&!ammo){
                if(Events16Host.Live?.RedeemTown84(this)!=true)return "Bring the special order slip";
                sold=true;return "Give me a minute.";
            }
            ref readonly var r=ref Arms29.Rows[row];
            // A box is sold whole or not at all.
            if(ammo&&!Store30Fits(row))return "You cannot carry more";
            int price=Skills16.ShopPrice(row==Arms29.SpecialTown84?55:ammo?Store30.Ammo[row]:Store30.Price[row]);
            if(price>StreetWallet.Cash)return "Not enough cash";
            if(!Arms29Give(row,Store30.Gun(row)?r.pickup:0))return "You cannot carry more";
            StreetWallet.TrySpend(price,ammo?r.name+" ammunition":r.name);
            sold=true;
            LifeFx82("fx.register",StandingPoint(player,1),.28f);
            return ammo?$"Bought: {r.pickup} {r.hud.ToLowerInvariant()} rounds, ${price}":$"Bought: {r.name}, ${price}";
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
