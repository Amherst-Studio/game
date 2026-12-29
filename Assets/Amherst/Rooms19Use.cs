using System.Text;
using UnityEngine;

// What can be done: the prompt at a door and at the things inside, the card with what is read there, the shop windows of
// Shops15 opened at a room's counter, and the fade between street and room.
namespace Amherst
{
    sealed partial class Rooms19Host
    {
        // Which window of Shops15Places a room's counter opens. A shop whose own door is this room's door is the same shop;
        // the others are matched by kind and keep their own street window.
        static int ShopOf(Rooms19Room r,Rooms19Action a){
            if(a.service=="looks")return 8;                        // Comb and Collar
            if(a.service=="car")return 11;                         // Bay Street Motors
            if(a.verb!="buy")return -1;
            switch(r.name){
                case "antonios":return 2;                          // Lantern Slice: the same door
                case "lookout":return 0;                           // Hearth and Kettle: its door is the bookshop's
                case "diner":return 1;                             // Millstone Bowl: bun, broth, cocoa, stew, hash, roast
                case "franklin":return 4;                          // Quad Oven
                case "store":return 7;                             // West Counter: bagel, ramen, fizz, curry, steak, spread
                default:return -1;
            }
        }

        public string Prompt { get; private set; }="";
        public string Card { get; private set; }="";
        int offerRoom=-1,offerDoor,offerAction=-1;
        enum Offer{None,GoIn,Closed,GoOut,Act}
        Offer offer;
        string cardTitle="";
        Vector2 cardAt;
        float cardClock;

        // The street door a map point stands before, or -1. Metres from the door's middle come back in 'near'.
        // For Events16: is E the room's just now? Not at a closed door, where it does nothing.
        internal static bool WantsE=>Live!=null&&!Live.failed&&(Live.inside!=null||Live.Fading||Live.offer==Offer.GoIn);
        public int AtDoor(Vector2 map,out int door,out float near){
            door=0;near=float.MaxValue;int best=-1;
            for(int i=0;i<book.rooms.Length;i++){
                var r=book.rooms[i];
                for(int d=0;d<doors[i].Length;d++){
                    var rel=map-doors[i][d];
                    if(rel.sqrMagnitude>16)continue;
                    float a=doorHeadings[i][d]*Mathf.Deg2Rad;
                    float y=Vector2.Dot(rel,new Vector2(Mathf.Sin(a),-Mathf.Cos(a))),x=Vector2.Dot(rel,new Vector2(Mathf.Cos(a),Mathf.Sin(a)));
                    if(y<-3.2f||y>.6f||Mathf.Abs(x)>(r.lift?1.1f:r.doorWidth*.5f+.7f))continue;
                    float far=rel.magnitude;
                    if(far<near){near=far;best=i;door=d;}
                }
            }
            return best;
        }

        // Does the door of this shop of the street lead into a room, open or closed? The probes of Shops15 and Pad16 ask.
        internal static bool LeadsIn(int shop){
            if(Live==null||Live.book==null)return false;
            var door=Shops15Places.All[shop].door;
            foreach(var room in Live.doors)foreach(var d in room)if((d-door).sqrMagnitude<36)return true;
            return false;
        }

        // Shops15 asks before it offers a window: not inside a room, not on top of a room's door.
        public int ShopFilter(int found){
            if(found<0||book==null||game==null)return found;
            if(inside!=null)return -1;
            if(RoomOver(found)>=0)return -1;
            // A machine beside a door stays: from anywhere but straight before the door. A closed room takes no window.
            int at=game.Rooms19Walking?AtDoor(game.Rooms19Player,out _,out _):-1;
            return at>=0&&book.rooms[at].Open(Valley.Hour)?-1:found;
        }
        // The open room whose door a shop of the street stands at, or -1. Closed, the street keeps its window.
        int RoomOver(int shop){
            var place=Shops15Places.All[shop];
            if(place.kind==Shops15Places.Bank)return -1;
            for(int i=0;i<book.rooms.Length;i++)
                foreach(var d in doors[i])if((d-place.door).sqrMagnitude<36&&book.rooms[i].Open(Valley.Hour))return i;
            return -1;
        }
        // No light over a window that is not there. Where the room's own counter is that shop, the light leads to it.
        internal bool NoLight(int shop){
            if(failed||book==null||game==null)return false;
            int i=RoomOver(shop);
            if(i<0)return false;
            foreach(var a in book.rooms[i].actions)if(ShopOf(book.rooms[i],a)==shop)return false;
            return true;
        }
        // Somebody to answer, within reach of where one would speak to them.
        bool Somebody(Rooms19Action a){
            foreach(var g in inside.guests)if((new Vector2(g.spot.x,g.spot.y)-new Vector2(a.x,a.y)).sqrMagnitude<1.7f*1.7f)return true;
            return false;
        }

        void Use(){
            offer=Offer.None;Prompt="";
            cardClock-=Time.unscaledDeltaTime;
            if(Card.Length>0&&(cardClock<=0||(game.Rooms19Player-cardAt).sqrMagnitude>1.5f*1.5f))CloseCard();
            if(Fading||Shops15Host.Pad16MenuUp||!game.Rooms19Free)return;
            if(inside==null){
                int i=AtDoor(game.Rooms19Player,out int d,out _);
                if(i<0)return;
                if(game.QuestOn84){
                    if(game.I3MenuTap(Cmd.Interact))game.RefuseOdd84(Homecoming.LaneOdd84.Shop);
                    return;
                }
                var r=book.rooms[i];
                offerRoom=i;offerDoor=d;
                if(r.Open(Valley.Hour)){
                    offer=Offer.GoIn;
                    Prompt=(r.lift?"Go up  ":"Go in  ")+r.title;
                }else{
                    offer=Offer.Closed;
                    float at=r.OpensAt(Valley.Hour);
                    Prompt=r.title+"  closed, opens "+(int)at+":"+((int)(at%1*60)).ToString("00");
                }
            }else{
                var r=inside.room;
                var p=r.Local(game.Rooms19Player);
                float best=1f;
                for(int i=0;i<r.actions.Length;i++){
                    if(r.actions[i].verb=="talk"&&!Somebody(r.actions[i]))continue;
                    float far=Vector2.Distance(p,new Vector2(r.actions[i].x,r.actions[i].y));
                    // The gun counter is spoken to from anywhere along the front of its case.
                    if(r.actions[i].service=="guns"&&p.x>-6&&p.x<3&&p.y>12.6f&&p.y<15)far=Mathf.Min(far,.9f);
                    if(far<best){best=far;offer=Offer.Act;offerAction=i;}
                }
                if(!r.lift&&Mathf.Abs(p.x)<r.doorWidth*.5f+.5f&&p.y<Mathf.Max(r.spawnY,.9f)+.3f&&(offer!=Offer.Act||Vector2.Distance(p,new Vector2(r.spawnX,r.spawnY))<.35f||Mathf.Abs(p.y-.5f)<best)){
                    offer=Offer.GoOut;Prompt="Go out";
                }else if(offer==Offer.Act)Prompt=Capital(r.actions[offerAction].label);
            }
            // E held also turns the view on the street: given back where it does something here.
            if(offer!=Offer.None&&offer!=Offer.Closed&&game.Rooms19Held)game.Events16UndoTurn(Valley.Dt);
            if(offer==Offer.None||offer==Offer.Closed||!game.I3MenuTap(Cmd.Interact))return;
            if(offer==Offer.GoIn)Enter(offerRoom,offerDoor);
            else if(offer==Offer.GoOut)Leave();
            else Act(offerAction);
        }

        public void Act(int index){
            if(inside==null)return;
            var r=inside.room;
            var a=r.actions[index];
            var point80=r.Map(a.x,a.y);
            var at80=new Vector3(point80.x,inside.floorY+1,-point80.y);
            if(a.verb=="ride"){Homecoming.Fx76("lift",at80,.58f);Leave();return;}
            if(a.verb=="read")Homecoming.Fx76("page",at80,.32f);
            if(a.service=="looks")Homecoming.Fx76("scissors",at80,.34f);
            // The gun counter: a screen of its own, and a clerk who may say no.
            if(a.service=="guns"){CloseCard();Shops15Host.Store30Open(r.title);return;}
            int shop=ShopOf(r,a);
            if(shop>=0&&Shops15Host.Rooms19Open(shop,r.title,a.service=="looks")){CloseCard();return;}
            if(Card.Length>0){CloseCard();return;}
            Show(r.title,Words(r,a));
            // Reading a while, or an hour of study: time passes. A guest in another's town does not move its clock.
            if(a.label.Contains("time passes")&&!game.Rooms19Guest_)Valley.RequestHour(Mathf.Repeat(Valley.Hour+1,24),true);
        }
        static string Capital(string s)=>s.Length==0?s:char.ToUpperInvariant(s[0])+s.Substring(1);
        static string Words(Rooms19Room r,Rooms19Action a){
            if(a.goods!=null&&a.goods.Length>0){
                var list=new StringBuilder(Capital(a.label));
                foreach(var g in a.goods)list.Append('\n').Append(g.name).Append("    $").Append(g.price.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture));
                return list.ToString();
            }
            if(a.verb=="talk")return Said[Valley.HashInt(Mathf.RoundToInt(Valley.Hour*3)+r.name.Length*17,Said.Length)];
            if(a.verb=="take")return "You take "+a.label+".";
            if(a.verb=="read"||a.verb=="look"){
                float best=2.2f*2.2f;string found=null;
                foreach(var s in r.stories){
                    float far=(new Vector2(s.x,s.y)-new Vector2(a.x,a.y)).sqrMagnitude;
                    if(far<best){best=far;found=s.text;}
                }
                if(found!=null)return found;
            }
            return Capital(a.label)+".";
        }
        static readonly string[] Said={
            "\"Stay as long as you like. The chair has had worse.\"",
            "\"You drove here? Somebody still has to.\"",
            "\"It was quieter this morning. It is always quieter this morning.\"",
            "\"If you see a glove, it is probably not yours.\"",
            "\"The hills turned early this year. Or I looked late.\""};

        void Show(string title,string words){
            cardTitle=title;Card=words;cardAt=game.Rooms19Player;cardClock=14;
        }
        void CloseCard(){Card="";}

        void LateUpdate(){
            if(failed||inside==null||game==null||!Shops15Host.Rooms19Looking)return;
            // Shops15 circles the traveler at 2.3 m; in a room the same turn stays inside the walls.
            var r=inside.room;
            var at=r.Local(game.Rooms19Player);
            var aim=inside.World(at.x,at.y,1.15f);
            lookTurn+=Valley.RealDt*.7f;
            var way=new Vector2(Mathf.Sin(lookTurn),Mathf.Cos(lookTurn));
            float reach=0;
            for(float t=.1f;t<=2.3f;t+=.05f){
                if(!r.Airy(at.x+way.x*t,at.y+way.y*t,1.5f))break;
                reach=t;
            }
            reach=Mathf.Max(reach,.35f);
            game.Rooms19ShowPerson();
            game.HoldCamera(inside.World(at.x+way.x*reach,at.y+way.y*reach,1.5f),aim,Mathf.Lerp(66,42,Mathf.InverseLerp(.6f,2,reach)));
        }
        float lookTurn;

        // ---------------------------------------------------------------- on the screen
        // Its own layer of Hud.uxml, in front of everything but the controller and loading notices.
        void Paint(){
            if(failed||game==null)return;
            var layer=Hud.Layer("rooms");
            float w=Hud.W,h=Hud.H;
            var shade=new Color(.018f,.03f,.044f,.9f);
            var gold=new Color(1,.745f,.234f);var milk=new Color(1,.956f,.838f);
            bool quiet=Valley.Page!=0||Shops15Host.Pad16MenuUp||game.Rooms19Clean;
            float raised=game.Rooms19PromptHeight;
            if(!quiet&&Card.Length>0){
                float th=CardHeight(),tall=th+62,left=w*.5f-280,top=h-raised-40-tall;
                layer.Block(left,top,560,tall,0,shade);layer.Block(left,top,3,tall,0,gold);
                layer.Word(cardTitle,left+20,top+10,520,24,15,gold,"heavy");
                layer.Word(Card,left+20,top+42,520,th+4,17,milk,null,TextAnchor.UpperLeft,true);
            }
            if(!quiet&&Prompt.Length>0&&black<=0){
                string key=offer==Offer.Closed?"":Pad16.Text("{Use}");
                float text=Hud.Measure(Prompt,17,true).x,keyWide=key.Length>0?Hud.Measure(key,17,true).x+22:0;
                float wide=text+keyWide+36,left=w*.5f-wide*.5f,top=h-raised;
                layer.Block(left,top,wide,38,0,shade);layer.Block(left,top,3,38,0,gold);
                if(key.Length>0)layer.Word(key,left+16,top,keyWide,38,17,gold,"heavy");
                layer.Word(Prompt,left+16+keyWide,top,text+8,38,17,milk,"heavy");
            }
            if(black>0){
                layer.Block(0,0,w+2,h+2,0,new Color(0,0,0,black));
                if(blackWord.Length>0&&black>.9f)layer.Word(blackWord,0,h*.5f-20,w,40,22,milk,"heavy",TextAnchor.MiddleCenter);
            }
        }
        // Hud measures single lines; a line of the card wraps at 520, and a word may leave a little of it empty.
        float CardHeight(){
            float line=Hud.Measure("Ag",17).y;int lines=0;
            foreach(var part in Card.Split('\n'))lines+=Mathf.Max(1,Mathf.CeilToInt(Hud.Measure(part,17).x/480));
            return lines*line;
        }
    }

    public sealed partial class Shops15Host
    {
        // The one call in Shops15.cs: what it found at the player's feet, unless a room has the door.
        static int Rooms19ShopFilter(int found)=>Rooms19Host.Live!=null?Rooms19Host.Live.ShopFilter(found):found;
        // The counter of a room: the window of a shop of the street under the room's own name. A barber sells no clothes.
        internal static bool Rooms19Open(int index,string title,bool barber){
            if(shops15Live==null||!shops15Live.shops15Ready||Valley.Failed("shops"))return false;
            shops15Live.rooms19Title=title;shops15Live.rooms19Barber=barber;     // before the window is laid out
            shops15Live.Shops15Open(index);
            return true;
        }
        string rooms19Title;bool rooms19Barber;
        internal static string Rooms19Shown=>shops15Live!=null&&shops15Live.shops15Open?shops15Live.rooms19Title??Shops15Places.All[shops15Live.shops15Near].name:"";
        // For the probe: what the street itself finds at the player's feet.
        internal static int Rooms19Found=>shops15Live!=null?shops15Live.Shops15Find():-1;
        internal static bool Rooms19Looking=>shops15Live!=null&&shops15Live.shops15Open&&shops15Live.shops15Near>=0&&Shops15Places.All[shops15Live.shops15Near].kind==Shops15Places.Look;
        internal static void Rooms19Close(){if(shops15Live!=null)shops15Live.Shops15Close();}
    }
    public sealed partial class Homecoming
    {
        internal bool Rooms19Guest_=>coop16Client;
    }
}
