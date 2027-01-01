#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

// -store30Probe   walks into the store, buys every weapon and box, is turned away, and walks out.
// Pictures go to AMHERST_OUTPUT.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal void Store30TestCash(int cash){
            if(StreetWallet.Cash>0)StreetWallet.TrySpend(StreetWallet.Cash,"test");
            if(cash>0)StreetPay(cash,"test");
        }
        internal void Store30TestStand(Vector2 at,float way){
            player=lastPose=at;floor=null;heading=bodyAngle=yaw=way;gaze=pitch=speed=0;footDistance=3.12f;ResetSlide();
        }
        internal void Store30TestEmpty(){arms29Own=0;arms29Held=0;for(int i=0;i<Store30.Price.Length;i++)arms29Mag[i]=arms29Rounds[i]=0;}
        internal void Store30TestHold(int row)=>arms29Held=row;
        internal void Store30TestGuide(){
            Where14(data.stops.Length+2);
        }
        internal string Store30TestPin=>target==PinId?pin.name+" "+Vector2.Distance(pin.position,Store30.Door).ToString("F0")+" m from the door, route "+route.Count:"";
    }

    sealed partial class Rooms19Host
    {
        Keyboard store30Keys;
        IEnumerator Store30Key(Key key){
            InputSystem.QueueStateEvent(store30Keys,new KeyboardState(key));yield return null;yield return null;
            InputSystem.QueueStateEvent(store30Keys,new KeyboardState());yield return Seconds(.25f);
        }
        // The tap stands for this frame only: left longer, the E that shuts the screen would open it again.
        IEnumerator Store30Tap(Key key){
            game.Rooms19Cast(key,true);
            yield return new WaitForEndOfFrame();
            game.Rooms19Cast(key,false);
            yield return null;
        }
        static string Store30Focus(){
            var root=Shops15Host.Store30Root;
            return root?.panel?.focusController.focusedElement is VisualElement e?e.name:"";
        }
        bool Store30Has(int row)=>(game.Store30Owned&1<<row)!=0;

        IEnumerator Store30Probe(){
            int i=Index(Store30.Room);
            Check(i>=0,"the room is in the book");
            float end=Time.realtimeSinceStartup+40;
            while(Time.realtimeSinceStartup<end&&(!Shops15Host.Store30Ready||!game.Rooms19Resident(game.Rooms19Player)))yield return null;
            if(i<0){Debug.Log("AMHERST store30 probe done");yield break;}
            yield return Seconds(2);
            System.IO.Directory.CreateDirectory(Folder);
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var r=book.rooms[i];
            int counter=System.Array.FindIndex(r.actions,a=>a.service=="guns");
            game.Store30TestEmpty();
            Valley.RequestHour(13,true);

            // The street: the sign and the door.
            yield return ToDoor(i,0);
            yield return Calls();
            Check(live[i]!=null&&live[i].ready,"room loaded");
            if(live[i]==null||!live[i].ready){Debug.Log("AMHERST store30 probe done");yield break;}
            end=Time.realtimeSinceStartup+15;
            while(Time.realtimeSinceStartup<end&&!Store30FrontUp)yield return null;
            Check(Store30FrontUp,"street front up");
            Check(Prompt.Contains(Store30.Title),"offered at the door",$"'{Prompt}'");
            float a=r.heading*Mathf.Deg2Rad;
            var into=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));var right=Vector3.Cross(Vector3.up,into);
            var door=game.StandingPoint(Store30.Door,0);
            game.HoldCamera(door-into*19-right*2+Vector3.up*3.5f,door+Vector3.up*3.6f-right*1.7f,62);
            yield return Seconds(2);
            yield return Shot("outside");
            game.HoldCamera(door-into*5-right*2.5f+Vector3.up*1.9f,door-into+Vector3.up*1.7f,60);
            yield return Seconds(1);
            yield return Shot("door");
            game.ReleaseCamera();
            yield return Seconds(.4f);

            // In on foot, over the floor to the counter.
            yield return Press(Key.E);
            yield return Settle();
            var room=live[i];
            Check(inside==room,"walked in");
            if(inside==null){Debug.Log("AMHERST store30 probe done");yield break;}
            yield return Seconds(2.5f);
            Check(room.guests.Count>=4&&room.guests.Count<=5,"cashier, clerk and two or three customers",room.guests.Count.ToString());
            game.HoldCamera(room.World(-13,1,3.6f),room.World(2,13,.8f),86);
            yield return Seconds(1);
            yield return Shot("floor");
            game.HoldCamera(room.World(-1,11.2f,2.1f),room.World(-1.5f,17.5f,1.4f),68);
            yield return Seconds(1);
            yield return Shot("counter");
            game.HoldCamera(room.World(-3.6f,14.2f,1.9f),room.World(-3.6f,15.4f,.85f),55);
            yield return Seconds(1);
            yield return Shot("case");
            game.ReleaseCamera();
            var way=Way(r,r.Local(game.Rooms19Player),new Vector2(r.actions[counter].x,r.actions[counter].y),.4f);
            Check(way!=null,"a way to the counter");
            if(way!=null)yield return WalkPath(room,way);
            yield return Calls();
            yield return Seconds(.4f);
            Check(Prompt.Contains("gun counter"),"gun counter offered",$"'{Prompt}'");

            // Too little money, with the keyboard's E.
            game.Store30TestCash(0);
            yield return Press(Key.E);
            yield return Seconds(.6f);
            Check(Shops15Host.Store30Up,"screen open");
            Shops15Host.Store30Submit("buy-7");
            yield return Seconds(.3f);
            Check(!Store30Has(7)&&Shops15Host.Store30Said=="Not enough cash","too little money",$"'{Shops15Host.Store30Said}'");

            // Every weapon, then a box for every gun.
            game.Store30TestCash(20000);
            for(int row=1;row<Store30.Price.Length;row++){
                int before=game.StreetCash,price=Skills16.ShopPrice(Store30.Price[row]);
                Shops15Host.Store30Submit("buy-"+row);
                yield return null;
                Check(Store30Has(row)&&before-game.StreetCash==price,"bought "+Arms29.Rows[row].name,$"${before-game.StreetCash} of ${price}, '{Shops15Host.Store30Said}'");
                before=game.StreetCash;
                Shops15Host.Store30Submit("buy-"+row);
                yield return null;
                Check(game.StreetCash==before,"not sold twice "+Arms29.Rows[row].name,$"'{Shops15Host.Store30Said}'");
                if(!Store30.Gun(row))continue;
                price=Skills16.ShopPrice(Store30.Ammo[row]);
                Shops15Host.Store30Submit("ammo-"+row);
                yield return null;
                Check(before-game.StreetCash==price,"ammunition "+Arms29.Rows[row].name,$"${before-game.StreetCash} of ${price}, '{Shops15Host.Store30Said}'");
                // Until no whole box fits: nothing is taken then.
                for(int k=0;k<8&&game.Store30Fits(row);k++){Shops15Host.Store30Submit("ammo-"+row);yield return null;}
                before=game.StreetCash;int have=game.Store30Rounds(row);
                Shops15Host.Store30Submit("ammo-"+row);
                yield return null;
                Check(game.StreetCash==before&&game.Store30Rounds(row)==have&&Shops15Host.Store30Said=="You cannot carry more",
                    "a box that does not fit is not sold "+Arms29.Rows[row].name,$"have {have}, '{Shops15Host.Store30Said}'");
            }
            yield return Seconds(.5f);
            yield return Shot("screen");
            yield return Store30Tap(Key.E);
            yield return Seconds(.6f);
            Check(!Shops15Host.Store30Up&&inside==room,"E shuts the screen, still inside");

            // Real keys: Enter buys what is in focus, the arrows move.
            game.Store30TestEmpty();
            store30Keys=InputSystem.AddDevice<Keyboard>();
            yield return Press(Key.E);
            yield return Seconds(.8f);
            string first=Store30Focus();
            var firstBuy=Shops15Host.Store30Root.Q<Button>("buy-1");
            foreach(var edge in new[]{NavigationMoveEvent.Direction.Up,NavigationMoveEvent.Direction.Right}){
                using var move=NavigationMoveEvent.GetPooled(edge,EventModifiers.None);
                move.target=firstBuy;
                firstBuy.SendEvent(move);
                Check(Store30Focus()=="buy-1","keyboard: no wrap or hidden ammunition "+edge,Store30Focus());
            }
            yield return Store30Key(Key.Enter);
            Check(first=="buy-1"&&Store30Has(1),"keyboard: Enter buys",$"focus '{first}'");
            yield return Store30Key(Key.DownArrow);
            string second=Store30Focus();
            yield return Store30Key(Key.Enter);
            Check(second=="buy-2"&&Store30Has(2),"keyboard: down and Enter",$"focus '{second}'");
            yield return Store30Tap(Key.Escape);
            yield return Seconds(.6f);
            Check(!Shops15Host.Store30Up,"keyboard: Escape shuts");
            InputSystem.RemoveDevice(store30Keys);

            // The controller: open with the pad, down, buy, right to the ammunition, shut.
            game.Store30TestEmpty();
            Pad16.Host.Rooms19Pad(true);
            yield return Seconds(.6f);
            yield return PadPush(right:1);
            yield return Seconds(.6f);
            Check(Shops15Host.Store30Up,"pad: opens at the clerk",$"'{Prompt}'");
            if(Shops15Host.Store30Up){
                for(int k=0;k<6;k++)yield return PadPush(down:1);
                string at=Store30Focus();
                yield return PadPush(GamepadButton.South);
                Check(at=="buy-7"&&Store30Has(7),"pad: down and A buys",$"focus '{at}'");
                int before=game.StreetCash;
                var ammo=Shops15Host.Store30Root.Q<Button>("ammo-7");
                Check(ammo.enabledInHierarchy&&ammo.canGrabFocus,"pad: ammo is focusable after purchase");
                yield return PadPush(right:1);
                at=Store30Focus();
                yield return PadPush(GamepadButton.South);
                Check(at=="ammo-7"&&game.StreetCash<before&&Shops15Host.Store30Up,"pad: right and A buys a box",$"focus '{at}'");
                yield return Shot("screen-pad");
                yield return PadPush(GamepadButton.DpadLeft);
                Check(Store30Focus()=="buy-7","pad: left returns to the same weapon",Store30Focus());
                yield return PadPush(GamepadButton.East);
                Check(!Shops15Host.Store30Up&&inside==room,"pad: B shuts");
            }
            Pad16.Host.Rooms19Pad(false);
            if(Shops15Host.Store30Up)Shops15Host.Rooms19Close();
            yield return Seconds(.5f);

            // Wanted, and a gun in hand.
            game.StreetSetStars(2);
            Act(counter);
            Check(!Shops15Host.Store30Up,"wanted: not served");
            game.StreetSetStars(0);
            game.Store30TestHold(Arms29.FirstGun);
            Act(counter);
            Check(!Shops15Host.Store30Up,"gun in hand: not served");
            game.Store30TestHold(0);
            yield return Seconds(.5f);

            // Out through the door.
            game.Mugger20DismissOffer();           // a job may ring meanwhile; unanswered it holds E
            way=Way(r,r.Local(game.Rooms19Player),new Vector2(r.spawnX,r.spawnY),.2f);
            if(way!=null)yield return WalkPath(room,way);
            yield return Calls();
            yield return Seconds(.4f);
            string outPrompt=Prompt,outState=game.Rooms19State();
            yield return Press(Key.E);
            yield return Settle();
            Check(inside==null,"walked out",$"way {way!=null}, prompt '{outPrompt}', {outState}");
            if(inside!=null){Leave();yield return Settle();}
            yield return Seconds(1);
            var eye=game.Rooms19Eye;var lies=new Vector2(eye.x,-eye.z)-Store30.Door;
            float clear=Vector2.Dot(lies,-new Vector2(Mathf.Sin(a),-Mathf.Cos(a)));
            Check(clear>1.1f,"the camera is before the doors",clear.ToString("F2")+" m");
            yield return Shot("out");
            // Back to the doors, the camera behind: it stops before them.
            game.Store30TestStand(Store30.Door-new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*1.4f,a+Mathf.PI);
            yield return Seconds(2);
            eye=game.Rooms19Eye;lies=new Vector2(eye.x,-eye.z)-Store30.Door;
            clear=Vector2.Dot(lies,-new Vector2(Mathf.Sin(a),-Mathf.Cos(a)));
            Check(clear>1,"backed against the doors the camera stays out of them",clear.ToString("F2")+" m, the player "+Vector2.Dot(game.Rooms19Player-Store30.Door,-new Vector2(Mathf.Sin(a),-Mathf.Cos(a))).ToString("F2")+" m out");
            yield return Shot("out-back");

            // Closed.
            Valley.RequestHour(3,true);
            yield return ToDoor(i,0);
            yield return Calls();
            yield return Seconds(.4f);
            Check(Prompt.Contains("closed")&&Prompt.Contains("9:00"),"closed at night",$"'{Prompt}'");
            yield return Press(Key.E);
            yield return Settle();
            Check(inside==null,"closed stays shut");
            yield return Seconds(1);
            game.HoldCamera(door-into*19-right*2+Vector3.up*3.5f,door+Vector3.up*3.6f-right*1.7f,62);
            yield return Seconds(1.5f);
            yield return Shot("outside-night");
            game.ReleaseCamera();
            Valley.RequestHour(13,true);

            // The phone leads there.
            game.Teleport(Store30.Door+new Vector2(-250,-180),0);
            yield return Seconds(3);
            game.Store30TestGuide();
            yield return Seconds(1);
            Check(game.Store30TestPin.StartsWith(Store30.Title),"phone guides to the store",game.Store30TestPin);
            yield return Shot("phone");
            game.Store30TestEmpty();
            Debug.Log($"AMHERST store30 probe done, {probeFails} failed");
        }
    }
}
#endif
