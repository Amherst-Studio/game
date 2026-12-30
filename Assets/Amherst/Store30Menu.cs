using UnityEngine;
using UnityEngine.UIElements;

// The gun counter's screen, in the look of the shop windows and shut the same ways (Shops15.cs).
namespace Amherst
{
    public sealed partial class Shops15Host
    {
        readonly I3Menu store30Menu=new I3Menu();
        bool store30Up;
        string store30Said="";
        internal static bool Store30Ready=>shops15Live!=null&&shops15Live.shops15Ready;
        internal static bool Store30Up=>shops15Live!=null&&shops15Live.store30Up;
        internal static string Store30Said=>shops15Live!=null?shops15Live.store30Said:"";
#if AMHERST_TESTS
        internal static void Store30Submit(string name)=>shops15Live.store30Menu.ProbeSubmit(name);
#endif
        internal static VisualElement Store30Root=>shops15Live?.store30Menu.Root;

        // The clerk is spoken to. False, with the reason said, where no screen comes up.
        internal static bool Store30Open(string title){
            var host=shops15Live;
            if(host==null||!host.shops15Ready||host.shops15Open||Valley.Failed("shops"))return false;
            var game=host.shops15Game;
            game.Hint132Counter();
            var no=game.Store30Refuses();
            if(no!=null){game.Shops15Tell(no);return false;}
            host.rooms19Title=title;host.shops15Near=-1;host.shops15Kind=Shops15Places.Food;
            game.Window16Open(host.Shops15Close);
            host.shops15Open=host.store30Up=true;
            host.store30Said="";
            host.Store30Build();
            return true;
        }

        void Store30Close(){
            if(!store30Up)return;
            store30Up=false;
            store30Menu.Close();
        }

        void Store30Build(){
            if(!store30Menu.Open(transform,"Store30Menu")){Shops15Close();return;}
            var game=shops15Game;
            var root=store30Menu.Root;
            store30Menu.Bind("close",Shops15Close);
            var rows=root.Q("rows");
            rows.Clear();
            var buys=new Button[Arms29.Count];
            var boxes=new Button[Arms29.Count];
            var prices=new Label[Arms29.Count];
            var rounds=new Label[Arms29.Count];
            bool redeem=Events16Host.Live?.SlipTown84==true&&!game.HasTown84;
            for(int i=1;i<Arms29.Count;i++){
                int row=i;
                if(row>=Store30.Price.Length&&row!=Arms29.SpecialTown84)continue;
                var line=new VisualElement();
                line.AddToClassList("weapon");
                var picture=new VisualElement{pickingMode=PickingMode.Ignore};
                picture.AddToClassList("picture");
                picture.generateVisualContent+=context=>Store30Draw(context.painter2D,row);
                line.Add(picture);
                void Column(string kind,string text){var label=new Label(text);label.AddToClassList(kind);line.Add(label);}
                Column("name",Arms29.Rows[row].name);
                Column("harm",row==Arms29.SpecialTown84?redeem?"Hand over the slip":"Heavy recoil":Store30.Damage(row));
                var held=rounds[row]=new Label();held.AddToClassList("magazine");line.Add(held);
                prices[row]=new Label();prices[row].AddToClassList("price");line.Add(prices[row]);
                var buy=buys[row]=new Button{name="buy-"+row};
                buy.AddToClassList("primary");line.Add(buy);
                store30Menu.Bind(buy,()=>Store30Deal(row,false));
                var box=boxes[row]=new Button{name="ammo-"+row};
                box.AddToClassList("ammo");line.Add(box);
                box.style.display=Store30.Gun(row)?DisplayStyle.Flex:DisplayStyle.None;
                if(Store30.Gun(row))store30Menu.Bind(box,()=>Store30Deal(row,true));
                line.RegisterCallback<FocusInEvent>(_=>{
                    foreach(var other in rows.Children())other.EnableInClassList("selected",other==line);
                });
                if(redeem&&row==Arms29.SpecialTown84)rows.Insert(0,line);
                else rows.Add(line);
            }
            var cash=root.Q<Label>("cash");
            var said=root.Q<Label>("said");
            var note=root.Q<Label>("note");
            var keys=root.Q<Label>("keys");
            int lastCash=-1,lastOwned=-1,lastRounds=-1;bool lastHolstered=false;
            string lastSaid=null;
            store30Menu.Refresh=()=>{
                int money=game.StreetCash,owned=game.Store30Owned;
                bool holstered=game.Store30Holstered;
                if(lastSaid!=store30Said)I3Menu.Text(said,lastSaid=store30Said);
                int held=0;
                for(int row=Arms29.FirstGun;row<Arms29.Count;row++)held=held*131+game.Store30Rounds(row);
                I3Menu.Text(keys,Pad16.Text(Pad16Hints.Either("{<Keyboard>/enter} BUY     ARROWS  CHOOSE",
                    "{<Gamepad>/buttonSouth} BUY     {<Gamepad>/dpad} CHOOSE")));
                if(money==lastCash&&owned==lastOwned&&holstered==lastHolstered&&held==lastRounds)return;
                lastCash=money;lastOwned=owned;lastHolstered=holstered;lastRounds=held;
                cash.text="Cash $"+money;
                note.text=holstered?"Guns stay holstered while a friend is in the game.":"Ammunition is sold by the box.";
                for(int row=1;row<Arms29.Count;row++){
                    if(buys[row]==null)continue;
                    bool special=row==Arms29.SpecialTown84;
                    bool has=(owned&1<<row)!=0;
                    if(special)buys[row].parent.style.display=has||Events16Host.Live?.SlipTown84==true?DisplayStyle.Flex:DisplayStyle.None;
                    prices[row].text=special?"":"$"+Skills16.ShopPrice(Store30.Price[row]);
                    buys[row].text=has?"OWNED":special?"GIVE":"BUY";
                    // Flat text where there is nothing to press for.
                    buys[row].EnableInClassList("primary",!has);buys[row].EnableInClassList("owned",has);
                    if(!Store30.Gun(row))continue;
                    I3Menu.Text(rounds[row],has?"you have "+game.Store30Rounds(row):"holds "+Arms29.Rows[row].magazine);
                    bool fits=game.Store30Fits(row);
                    boxes[row].text=has&&!fits?"FULL":Arms29.Rows[row].pickup+" ROUNDS  $"+Skills16.ShopPrice(special?55:Store30.Ammo[row]);
                    // Grey without the gun. A full one can still be pressed and says why.
                    if(special&&!has)boxes[row].style.display=DisplayStyle.None;
                    boxes[row].SetEnabled(has);
                }
            };
            I3Menu.FocusShown(buys[redeem?Arms29.SpecialTown84:1]);
            store30Menu.Sync();
        }

        internal static void Order126Reply(bool accepted){
            if(!Store30Up)return;
            if(accepted)shops15Live.Shops15Close();
            else shops15Live.store30Said="The counter is busy. Keep your slip and try again.";
        }

        void Store30Deal(int row,bool ammo){
            // A host can answer inside Store30Buy. A guest waits for the same reply.
            bool request=row==Arms29.SpecialTown84&&!ammo&&shops15Game.Coop16Runs&&
                Events16Host.Live?.Events16Active==false;
            if(request)store30Said="Checking your slip...";
            string reply=shops15Game.Store30Buy(row,ammo,out bool sold);
            if(request&&sold)return;
            store30Said=reply;
            if(!sold)return;
            if(row==Arms29.SpecialTown84&&!ammo){Shops15Close();return;}
            Shops15Store();
            shops15Game.Shops15SaveGame();
            Debug.Log("AMHERST store30 sold row "+row+(ammo?" ammunition":"")+", cash "+shops15Game.StreetCash);
        }

        // Our own silhouettes in a box of 126 by 41, all pointing right.
        static readonly Color Store30Steel=new(.74f,.78f,.8f),Store30Wood=new(.62f,.42f,.24f),Store30Dark=new(.42f,.46f,.5f);
        static void Store30Shape(Painter2D p,Color color,params float[] at){
            p.fillColor=color;
            p.BeginPath();
            p.MoveTo(new Vector2(at[0],at[1]));
            for(int i=2;i<at.Length;i+=2)p.LineTo(new Vector2(at[i],at[i+1]));
            p.ClosePath();
            p.Fill();
        }
        static void Store30Draw(Painter2D p,int row){
            var s=Store30Steel;var w=Store30Wood;var d=Store30Dark;
            if(row==Arms29.SpecialTown84){
                Store30Shape(p,w,4,14,38,13,41,20,4,26);
                Store30Shape(p,s,36,11,119,11,119,15,64,15,63,19,36,19);
                Store30Shape(p,d,51,18,60,18,62,27,69,34,61,37,54,29);
                Store30Shape(p,w,66,10,88,10,88,18,66,18);return;
            }
            switch(row){
                case 1:Store30Shape(p,w,22,17,50,17,50,25,22,25);Store30Shape(p,d,50,13,54,13,54,29,50,29);
                    Store30Shape(p,s,54,16,96,16,108,19,94,26,54,26);break;
                case 2:Store30Shape(p,w,8,17,12,17,12,19,48,18,86,13,112,13,117,17,117,24,112,28,86,28,48,23,12,22,12,24,8,24);break;
                case 3:Store30Shape(p,w,20,19,84,18,84,23,20,24);
                    Store30Shape(p,s,84,8,98,8,98,32,88,32,88,24,84,24,84,16,74,12,76,8);break;
                case 4:Store30Shape(p,d,10,23,100,18,108,10,116,8,112,14,108,18,112,26,104,28,100,23,10,28);break;
                case 5:Store30Shape(p,w,12,22,96,17,96,23,12,28);Store30Shape(p,s,90,9,106,11,110,32,96,36,90,24);break;
                case 6:Store30Shape(p,w,10,19,92,18,92,24,10,23);Store30Shape(p,d,92,6,114,6,114,36,92,36);break;
                case 7:Store30Shape(p,s,34,10,96,10,96,19,34,19);Store30Shape(p,d,36,19,72,19,70,23,58,23,52,37,38,37,44,21,36,21);break;
                case 8:Store30Shape(p,s,58,11,104,11,104,17,58,17);Store30Shape(p,d,36,9,58,9,62,11,62,24,42,24,36,18);
                    Store30Shape(p,w,36,18,48,22,38,38,26,36);break;
                case 9:Store30Shape(p,w,6,18,30,14,44,15,44,23,30,22,10,33,6,31);Store30Shape(p,d,44,14,62,14,62,24,44,24);
                    Store30Shape(p,s,62,14,122,14,122,21,62,21);Store30Shape(p,w,62,21,90,21,88,26,62,26);break;
                case 10:Store30Shape(p,w,4,21,28,17,48,18,84,18,86,23,50,24,44,28,36,25,8,34,4,32);
                    Store30Shape(p,s,48,14,122,15,122,18,48,18);Store30Shape(p,d,46,6,86,6,86,11,74,11,72,14,62,14,60,11,46,11);break;
                default:Store30Shape(p,w,8,14,34,14,34,21,14,28,8,28);Store30Shape(p,d,34,12,88,12,88,22,34,22);
                    Store30Shape(p,s,88,15,112,15,112,19,88,19);Store30Shape(p,d,44,22,54,22,48,34,39,32);
                    Store30Shape(p,s,66,22,76,22,78,39,68,39);break;
            }
        }
    }
}
