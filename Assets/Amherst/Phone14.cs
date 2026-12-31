using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst
{
    // The phone in the player's pocket. O takes it out and puts it away (the arrows are the second set of
    // driving and walking keys, so Up stays with those); while it is up, the arrows, Enter and Backspace belong to it,
    // and the mouse works too. The town goes on behind it.
    //   Phone14.cs         keys, screens, calls and messages
    //   Phone14Screens.cs  the drawing
    //   Phone14Ride.cs     the ride as a state machine
    //   Phone14Road.cs     ways through the streets;  Phone14Car.cs  the car among the traffic
    //   Phone14Cabin.cs    getting in and out, the view from the seat, skipping
    //   Phone14Friends.cs  friends.json;  Phone14Body.cs  what depends on the shape of a car
    // Message threads with answers and meeting up are to come: Say14 is where a line enters a thread,
    // and Friends14 already reads the answers and the places of a friend.
    public sealed partial class Homecoming
    {
        public const Key PhoneKey14=Key.O;
        enum Screen14 {Home,Contacts,Friend,Call,Where,Map,Messages,Thread,Settings,Vehicles,Market,Feed,Giver,Journal,Friends132,Talk132}
        bool live14,up14;
        float lift14;                       // 0 in the pocket, 1 up
        readonly Screen14[] stack14=new Screen14[8];int depth14;
        readonly int[] focus14=new int[(int)Screen14.Talk132+1];
        readonly float[] scroll14=new float[(int)Screen14.Talk132+1];
        int chosen14;                       // friend on the Friend, Call and Thread screens
        bool asking14;                      // the call is about a ride from the start
        Goal14 wish14;bool wished14;        // where to, chosen before he picked up
        int ring14Kind,paper14;bool silent14;
        string callLine14="";bool callOver14;float callEnd14;
        // Several choices are offered in the call: 0 none, 1 ride or chat.
        int offer14;
        sealed class Message14 {public int friend;public string text,when;public bool mine,read;public float made;}
        readonly List<Message14> messages14=new List<Message14>(64);
        Message14 banner14;float bannerTime14=99;
        // The three phone apps share one corner. Drain it in arrival order after the fade.
        readonly Queue<(Message14 text,string body,string heading,int author)> banners36=
            new Queue<(Message14,string,string,int)>(16);
        bool replayBanner36;
        bool QueueBanners36=>QuestOn84||HoldNotices36||replayBanner36||banners36.Count>0;
        void NextBanner36(){
            if(up14||lift14>0||page!=0||Talk16BannerUp||market15BannerLeft<=6.2f||feedBannerLeft21<=6.2f)return;
            replayBanner36=banners36.Count>0;
            if(!replayBanner36)return;
            var item=banners36.Dequeue();
            if(item.text!=null){
                banner14=item.text;
                bannerTime14=0;
                if(!silent14)voice14?.Chime();
            }else if(item.heading!=null){
                feedBannerHead21=item.heading;
                feedBannerAuthor21=item.author;
                feedBannerBody21=item.body;
                feedBannerLeft21=0;
                if(!silent14)voice14?.Chime();
            }else{
                market15BannerShown=item.body;
                market15BannerLeft=0;
                if(!silent14)voice14?.Chime();
            }
        }
        string say14="",sayWho14="";float sayTime14=99,sayLong14;
        int sayDraw14;
        Phone14Sound voice14;

        Screen14 Showing14=>stack14[depth14];
        bool Raw14(Key k)=>I1Phone(Actions.Command(k),k);
        bool I1Phone(Cmd action)=>I1Phone(action,Actions.Legacy(action));
        bool I1Phone(Cmd action,Key k)=>!Window16InSession&&((testing?castTaps.Contains(k):Actions.Tap(action))||Pad16.Tap(k));
        bool RawHeld14(Key k)=>!Window16InSession&&((testing?castHeld.Contains(k):Actions.Held(Actions.Command(k)))||Pad16.Held(k));
        // Keys the rest of the game must not hear: the phone's own while it is up, and what makes no sense from a passenger seat.
        bool Mask14(Key k){
            if(talk132AnswerFrame==Time.frameCount&&(k==Actions.Legacy(Cmd.Answer1)||k==Actions.Legacy(Cmd.Answer2)))return true;
            if(up14&&Showing14==Screen14.Journal&&(k==Actions.Legacy(Cmd.Activities)||k==Actions.Legacy(Cmd.Answer4)))return true;
            if(Mask23(k))return true;         // the circuit card's keys (Live23.cs)
            if(Mask21(k))return true;         // the rally card's own keys (Rally21Event.cs)
            if(!live14)return false;
            if(summon124Active&&(k==Actions.Legacy(Cmd.SwapCar)||k==Actions.Legacy(Cmd.Paint)))return true;
            if(up14&&(k==Key.UpArrow||k==Key.DownArrow||k==Key.LeftArrow||k==Key.RightArrow||k==Key.Enter||k==Key.Backspace||k==Key.Escape))return true;
            return aboard14&&(k==Key.C||k==Key.G||k==Key.N||k==Key.B||k==Key.K||k==Key.R||k==Key.X||k==Key.H||k==Key.Tab||k==Key.Space);
        }
        bool CanHold14=>!Move10Busy&&!Move10Limp&&(walking||Mathf.Abs(speed)<8);

        partial void ErrandsStart(){
            live14=Living;
            if(!live14)return;
            body14=Body14.Named("highlander");
            Icons14.Make();
            if(Friends14.All.Count>0)Pick14(0);
            if(Friends14.trouble!=null){
                // The line and the mistake, never what stands in the file.
                Debug.LogWarning("AMHERST phone14: a friends file was not read. "+(testing?Friends14.trouble:"See the note in the game."));
                Tell("Phone: "+Friends14.trouble,12);
            }
            RoadsStart14();ModelStart14();
            if(GetComponent<AudioSource>()!=null)voice14=gameObject.AddComponent<Phone14Sound>();
            HandStart14();
            gameObject.AddComponent<Phone14View>().game=this;
            FeedStart21();
        }
        partial void ErrandsDispose(){Summon124Dispose();if(voice14!=null)Destroy(voice14);CabinDispose14();I5bDispose();HandDispose14();ModelDispose14();Market15DropArt();FeedDispose21();}
        partial void ErrandsSave(Valley.Store store){
            if(!live14)return;
            store.SetInt("errands.ring14",ring14Kind);store.SetInt("errands.paper14",paper14);store.SetBool("errands.silent14",silent14);
            SaveQuest74(store);FeedSave21(store);
        }
        partial void ErrandsLoad(Valley.Store store){
            ring14Kind=Mathf.Clamp(store.GetInt("errands.ring14"),0,2);paper14=Mathf.Clamp(store.GetInt("errands.paper14",1),0,2);silent14=store.GetBool("errands.silent14");
            LoadQuest74(store);FeedLoad21(store);
        }
        partial void ErrandsReset(){
            if(!live14)return;
            if(aboard14&&!skipping14)Eject14();
            if(summon124Active)Summon124End("Delivery canceled.",false);
            CarReset14();
        }

        void Pick14(int friend){
            chosen14=Mathf.Clamp(friend,0,Friends14.All.Count-1);
        }
        void Caller14(int friend){
            Pick14(friend);friend14=Friends14.All[chosen14];
            if(rideCar14==null)body14=Body14.Named(friend14.drives.car)??body14;
        }

        // ------------------------------------------------------------ in and out of the pocket
        void Raise14(){
            if(up14)return;
            if(!CanHold14){PhoneCue76("error");Tell(walking?"Not now":"Slow down to use the phone");return;}
            up14=true;PhoneCue76("open");
            if(talk132Call!=0||talk132Outgoing>=0)Go14(Screen14.Talk132,true);
            else if(ride14.OnCall)Go14(Screen14.Call,true);
            else if(HasQuest74)Go14(Screen14.Home,true);
            else if(banner14!=null&&bannerTime14<9){Pick14(banner14.friend);Go14(Screen14.Thread,true);banner14=null;}
            else Go14(Screen14.Home,true);
        }
        void Lower14(bool sound76=true){if(!up14)return;up14=false;if(sound76)PhoneCue76("close");}
        void Go14(Screen14 to,bool fresh=false){
            if(fresh){depth14=0;focus14[0]=HasQuest74?9:0;}
            if(to==Screen14.Home){depth14=0;stack14[0]=to;return;}
            if(fresh){stack14[0]=Screen14.Home;}
            if(stack14[depth14]!=to){if(depth14<stack14.Length-1)depth14++;stack14[depth14]=to;}
            if(to==Screen14.Journal)Tab74(HasQuest74||Running74||SideRunning74||QuestOn84?0:1);
            else if(to!=Screen14.Contacts&&to!=Screen14.Messages&&to!=Screen14.Settings&&to!=Screen14.Vehicles){
                focus14[(int)to]=0;scroll14[(int)to]=0;
            }
            if(to==Screen14.Thread)foreach(var m in messages14)if(m.friend==chosen14)m.read=true;
            if(to==Screen14.Feed)FeedOpened21();
        }
        void Back14(){
            if(depth14>0)PhoneCue76("back");
            if(Showing14==Screen14.Talk132){Lower14();return;}
            if(Showing14==Screen14.Call&&ride14.OnCall){HangUp14();return;}
            if(Showing14==Screen14.Market&&Market15Back())return;
            if(Showing14==Screen14.Feed&&FeedBack21())return;
            if(fromPause74&&Showing14==Screen14.Journal){Lower14();page=3;}
            else if(depth14>0)depth14--;else Lower14();
        }

        // ------------------------------------------------------------ keys
        partial void ErrandsInput(float dt,ref float gas,ref float turn,ref bool handbrake,ref bool run){
            if(!live14)return;
            if(aboard14){gas=turn=0;handbrake=run=false;if(bus30Seat==null)SeatKeys14(dt);}
            if(talk132AnswerFrame==Time.frameCount||returnFrame74==Time.frameCount||Summon124Shortcut(dt))return;
            if(!InTalk36&&I1Phone(Cmd.Phone)){if(up14)Lower14();else Raise14();return;}
            if(!up14)return;
            if(!CanHold14){up14=false;return;}
            if(I1Phone(Cmd.Pause)){if(Pad16.On&&Pad16.Host.PadTap(Cmd.Pause))Lower14();else Back14();return;}
            if(I1Phone(Cmd.Back)){Back14();return;}
            int n=Rows14();
            ref int f=ref focus14[(int)Showing14];
            int was=f;
            bool home=Showing14==Screen14.Home;
            if(I1Phone(Cmd.Down))f+=home?4:1;
            if(I1Phone(Cmd.Up))f-=home?4:1;
            if(home&&I1Phone(Cmd.Next))f++;
            if(home&&I1Phone(Cmd.Previous))f=f==0?n-1:f-1;
            bool market=Showing14==Screen14.Market&&market15Page==0;
            bool feed=Showing14==Screen14.Feed&&feedPage21==0;
            if(market||feed){
                int step=I1Phone(Cmd.Next)?1:I1Phone(Cmd.Previous)?-1:0;
                if(step!=0){
                    f=market?(market15Tab+3+step)%3:(feedTab21+1)%2;
                    Press14(f);PhoneCue76("move");return;
                }
            }
            if(Showing14==Screen14.Journal){
                int dir=I1Phone(Cmd.Next)?1:I1Phone(Cmd.Previous)?-1:0;
                if(dir!=0){int tabs=JournalTabs88;Tab74((tab74+tabs+dir)%tabs);PhoneCue76("move");return;}
                if(I1Phone(Cmd.Activities)){PressJob47(-4);return;}
                if(I1Phone(Cmd.Answer4)){PressJob47(-5);return;}
            }
            if(!home&&I1Phone(Cmd.Previous)){Back14();return;}
            f=n==0?0:home?f<0||f>=n?was:f:Mathf.Clamp(f,0,n-1);
            if(f!=was)PhoneCue76("move");
            if(I1Phone(Cmd.Select)||!home&&I1Phone(Cmd.Next)&&Showing14!=Screen14.Settings&&Showing14!=Screen14.Market&&Showing14!=Screen14.Feed){ChoosePhone76(f);return;}
            if(!testing)Point14();
        }
        // Where the pointer is on the glass. The overlay and the model share one panel.
        bool Over14(){
            if(!up14||testing||i5bApp==null)return false;
            var p=Actions.Vector(Cmd.Pointer);
            return glass14.Contains(new Vector2(p.x,Screen.height-p.y));
        }
        void Point14(){
            var at=Actions.Vector(Cmd.Pointer);at.y=Screen.height-at.y;
            if(!glass14.Contains(at))return;
            float wheel=Actions.Vector(Cmd.Scroll).y;
            if(Mathf.Abs(wheel)>.1f&&Showing14!=Screen14.Home){
                ref int row76=ref focus14[(int)Showing14];
                int previous76=row76;
                row76=Mathf.Clamp(row76-(wheel>0?1:-1),0,Mathf.Max(0,Rows14()-1));
                if(row76!=previous76)PhoneCue76("move");
            }
            if(Actions.Tap(Cmd.Primary))I5bClick(at);
        }

        // ------------------------------------------------------------ what the rows of a screen do
        const int Apps14=10;
        bool Mine14=>friend14!=null&&Friends14.All.IndexOf(friend14)==chosen14;
        bool Riding14=>ride14.state==Ride14.Riding||ride14.state==Ride14.Arriving;
        int Rows14(){
            switch(Showing14){
                case Screen14.Home:return Apps14+(coop16On?1:0);
                case Screen14.Contacts:return Friends14.All.Count+(coop16On?1:0);
                case Screen14.Friends132:return Talk132Friends()*2;
                case Screen14.Talk132:return talk132Call!=0?6:1;
                case Screen14.Messages:return Calls47()+Friends14.All.Count;
                case Screen14.Giver:return GiverCall74||Available47(giver47)?1:0;
                case Screen14.Friend:return Friends14.All[chosen14].rides?3:2;
                case Screen14.Call:return callOver14?0:offer14==1?3:ride14.OnCall?1:0;
                case Screen14.Where:return WhereRows14;
                case Screen14.Map:return ride14.Wanted?1:0;
                case Screen14.Settings:return 4;
                case Screen14.Journal:return JournalCount31();
                case Screen14.Vehicles:return OwnCount78+1;
                case Screen14.Market:return Market15Rows();
                case Screen14.Feed:return FeedRows21();
                default:return 0;
            }
        }
        int WhereRows14=>data.stops.Length+3+dealers124.Length+(Riding14?1:0);
        // Row of the Where list: -1 let me out, 0 the pin, 1 drive around, 2.. the places of the town.
        int WhereRow14(int row)=>Riding14?row-1:row;
        string AskLabel14=>!Mine14||!ride14.Wanted?"Ask for a ride":Riding14?"Go somewhere else":"Never mind";
        void Press14(int row){
            switch(Showing14){
                case Screen14.Home:
                    switch(row){
                        case 0:Go14(Screen14.Contacts);break;
                        case 1:Go14(Screen14.Messages);break;
                        case 2:
                            // The phone's map cannot be moved with a stick: a pad gets the large one.
                            if(Pad16.UsingPad&&!ride14.Wanted){Lower14(false);fromPhoneMap74=true;OpenMap();}
                            else{Go14(Screen14.Map);PhoneCue76("map");}
                            break;
                        case 3:up14=false;lift14=0;StartCoroutine(Postcard());break;
                        case 4:Go14(Screen14.Vehicles);break;
                        case 5:Go14(Screen14.Settings);break;
                        case 6:Go14(Screen14.Market);break;
                        case 7:Lower14();Switch30Show(true);break;
                        case 8:Go14(Screen14.Feed);break;
                        case 9:Go14(Screen14.Journal);break;
                        case 10:Go14(Screen14.Friends132);break;
                    }
                    break;
                case Screen14.Friends132:Talk132Dial(row);break;
                case Screen14.Talk132:Talk132Press(row);break;
                case Screen14.Contacts:
                    if(coop16On&&row==0){Go14(Screen14.Friends132);break;}
                    Pick14(row-(coop16On?1:0));Go14(Screen14.Friend);break;
                case Screen14.Messages:
                    int calls=Calls47();
                    if(row>=calls+Friends14.All.Count)break;
                    if(row<calls){giver47=CallAt47(row);Go14(Screen14.Giver);}
                    else{Pick14(row-calls);Go14(Screen14.Thread);}
                    break;
                case Screen14.Giver:if(GiverCall74)Back14();else if(Available47(giver47))Track47(giver47);break;
                case Screen14.Friend:
                    if(row==0)Dial14(false);
                    else if(row==1&&Friends14.All[chosen14].rides){
                        if(Mine14&&(ride14.state==Ride14.OnTheWay||ride14.state==Ride14.Waiting)){CallOff14();break;}
                        if(ride14.Wanted&&!Mine14){PhoneCue76("error");Tell("One ride at a time");break;}
                        asking14=true;Go14(Screen14.Where);
                    }else Go14(Screen14.Thread);
                    break;
                case Screen14.Call:
                    if(offer14==1){
                        if(row==0){asking14=true;offer14=0;Line14(L=>L.whereTo);Go14(Screen14.Where);}
                        else if(row==1){Line14(L=>L.chat);Finish14(2.4f);}
                        else HangUp14();
                    }else HangUp14();
                    break;
                case Screen14.Where:Where14(WhereRow14(row));break;
                case Screen14.Map:if(Riding14)Go14(Screen14.Where);else if(ride14.Wanted)CallOff14();break;
                case Screen14.Vehicles:Summon124Press(row);break;
                case Screen14.Journal:PressJob47(row);break;
                case Screen14.Settings:
                    if(row==0){ring14Kind=(ring14Kind+1)%3;voice14?.Ring(ring14Kind);}
                    else if(row==1)paper14=(paper14+1)%Icons14.Papers.Length;
                    else if(row==2)silent14=!silent14;
                    else{mode31=(mode31+1)%3;U4Save.Set(Mode31,mode31.ToString());U4Save.Flush();}
                    break;
                case Screen14.Market:Market15Press(row);break;
                case Screen14.Feed:FeedPress21(row);break;
            }
        }
        void Where14(int row){
            if(row==-1){LetOut14();Go14(Screen14.Map,true);return;}
            var goal=new Goal14();
            if(row==0){
                if(target<0){PhoneCue76("error");Tell(Pad16Hints.Either("Put a pin on the map first: {Map} opens it","Put a pin on the map first: {OpenMap} opens it"));return;}
                var stop=Destination(target);goal.at=stop.position;goal.name=stop.name;
            }else if(row==1){goal.roam=true;goal.name="Just driving around";}
            else if(row>=data.stops.Length+3){
                var shop=dealers124[row-data.stops.Length-3];
                pin=data.Pin(shop.Pin,shop.name);Navigate(PinId);
                goal.at=pin.position;goal.name=shop.name;
            }
            else if(row==data.stops.Length+2){
                // The store is not a stop of the town: a pin on its pavement, so the way shows on foot and at the wheel.
                pin=data.Pin(Store30.Approach,Store30.Title);Navigate(PinId);
                goal.at=pin.position;goal.name=Store30.Title;
            }
            else{var stop=data.stops[row-2];goal.at=stop.position;goal.name=stop.name;}
            if(!goal.roam&&(goal.at-player).sqrMagnitude<60*60){PhoneCue76("error");Tell("You are already there");return;}
            if(Riding14){Change14(goal);Go14(Screen14.Map,true);return;}
            wish14=goal;wished14=true;
            if(ride14.state==Ride14.Talking){Agree14();return;}
            Dial14(true);
        }

        // ------------------------------------------------------------ the call
        void Dial14(bool ride){
            if(Talk132Busy){Tell("Finish your call first.");return;}
            if(summon124Active){Tell("Wait for your car first.");return;}
            if(RefuseOdd84(LaneOdd84.Ride))return;
            if(bus30Seat!=null){PhoneCue76("error");Tell("Get off the bus before calling a ride");return;}
            if(ride14.Wanted||ride14.OnCall){
                if(ride14.OnCall)return;
                if(Mine14&&aboard14){Speak14(L=>L.chat);return;}
                // Already on the way: a short word is all there is to say.
                callOver14=true;Voice133Call(Mine14?Pickline14(friend14.lines.busy,null):"No answer.");callEnd14=Mathf.Max(2.6f,voice133CallTime);offer14=0;Go14(Screen14.Call);
                return;
            }
            Caller14(chosen14);
            asking14=ride;if(!ride)wished14=false;
            callOver14=false;callLine14="";offer14=0;
            if(ride14.Call()){Go14(Screen14.Call);if(!silent14)voice14?.Ringback(true);}
        }
        void HangUp14(){
            if(missions13SaidLeft<=0&&!Cine132Active&&friend14!=null&&callLine14.Length>0){
                var take=Voice76.Find76(callLine14,Caller76(friend14.nickname));
                if(take!=null&&Voice76.Playing76(Voice133Channel,take))Voice76.Hush76(Voice133Channel);
            }
            voice14?.Ringback(false);
            ride14.End();callOver14=true;offer14=0;callEnd14=0;wished14=false;
            if(Showing14==Screen14.Call&&depth14>0)depth14--;
        }
        float voice133CallTime;
        void Voice133Call(string text){
            callLine14=text;
            voice133CallTime=Activities.Engine.Reading(text);
            if(text!="No answer."&&!silent14&&missions13SaidLeft<=0&&!Cine132Active)
                voice133CallTime=Voice133Line(friend14.nickname,text,voice133CallTime);
        }
        void Finish14(float after){callOver14=true;offer14=0;callEnd14=Mathf.Max(after,voice133CallTime);ride14.End();}
        void Line14(Func<Friends14.Lines14,string[]> pick)=>Voice133Call(Pickline14(pick(friend14.lines),null));
        void Answer14(){
            voice14?.Ringback(false);
            if(!friend14.Awake(Valley.Hour)){Line14(L=>L.asleep);Finish14(2.8f);wished14=false;return;}
            if(Heist29NoRide is string no){Voice133Call(no);Finish14(4);wished14=false;return;}
            if(!walking&&!aboard14){Line14(L=>L.inCar);Finish14(4);wished14=false;return;}
            if(wished14){Agree14();return;}
            bool late=Valley.Hour<5.5f||Valley.Hour>22.5f;
            Line14(L=>Valley.Rain>.4f?L.greetingRain:late?L.greetingLate:L.greeting);
            offer14=friend14.rides?1:0;
        }
        void Agree14(){
            wished14=false;goalOf14=wish14;
            Line14(L=>wish14.roam?L.cruise:L.onTheWay);
            callOver14=true;offer14=0;callEnd14=Mathf.Max(2.6f,voice133CallTime);
            if(Showing14!=Screen14.Call)Go14(Screen14.Call);
            ride14.Ask(Ride14Machine.Patience);
        }
        void CallOff14(){
            if(!ride14.Cancel())return;
            Say14(L=>L.cancelled,true);meetAt14=null;run14++;replanning14=false;
            if(rideCar14!=null&&track14!=null)StartCoroutine(Way14(new Goal14{roam=true},true));
        }

        // ------------------------------------------------------------ what a friend says
        string Pickline14(string[] lines,string place){
            if(lines==null||lines.Length==0)return "";
            string line=lines[Mathf.Min(lines.Length-1,(int)(Valley.Hash01(++sayDraw14,4211)*lines.Length))];
            if(line.IndexOf('{')>=0)line=line.Replace("{place}",place??"the next stop").Replace("{street}",place??"the corner").Replace("{car}",friend14.drives.looks);
            return line;
        }
        // A line as a message in the phone, or spoken when the friend sits beside the player.
        void Say14(Func<Friends14.Lines14,string[]> pick,bool message,string place=null){
            if(friend14==null)return;
            if(!message&&aboard14){Speak14(pick,place);return;}
            var text=Pickline14(pick(friend14.lines),place);
            if(text.Length==0)return;
            if(friend14.writes.lowercase)text=text.ToLowerInvariant();
            text+=friend14.writes.ending;
            int friend=Mathf.Max(0,Friends14.All.IndexOf(friend14));
            AddMessage78(friend,text);
        }
        void PhoneNote78(string text){
            if(Friends14.All.Count>0)AddMessage78(0,text);
            else Tell(text,6);
        }
        void AddMessage78(int friend,string text){
            bool open=up14&&Showing14==Screen14.Thread&&chosen14==friend;
            if(messages14.Count>=60)messages14.RemoveAt(0);
            var m=new Message14{friend=friend,text=text,when=Clock14(),read=open,made=Time.unscaledTime};
            messages14.Add(m);
            // Save the thread immediately. Only the banner and its chime wait.
            if(!open&&QueueBanners36){
                banners36.Enqueue((m,null,null,0));
                return;
            }
            if(!open){banner14=m;bannerTime14=0;}
            if(!silent14)voice14?.Chime();
        }
        void Speak14(Func<Friends14.Lines14,string[]> pick,string place=null){
            if(friend14==null)return;
            var text=Pickline14(pick(friend14.lines),place);
            if(text.Length==0)return;
            say14=text;sayWho14=friend14.nickname;sayTime14=0;sayLong14=Activities.Engine.Reading(text);
        }
        string clock14="";int clockMinute14=-1;
        string Clock14(){
            int m=Mathf.FloorToInt(Valley.Hour*60)%1440;if(m<0)m+=1440;
            if(m!=clockMinute14){
                clockMinute14=m;int h=m/60;
                clock14=(h%12==0?12:h%12)+":"+(m%60).ToString("00")+(h<12?" AM":" PM");
            }
            return clock14;
        }
        void PhoneCue76(string key){if(!silent14)MenuCue76(key);}
        void ChoosePhone76(int row){
            bool preview76=Showing14==Screen14.Settings&&row==0;
            Press14(row);
            if(up14&&!preview76&&Showing14!=Screen14.Call&&Time.unscaledTime>=ringUntil74)PhoneCue76("choose");
        }

        // ------------------------------------------------------------ once a frame
        double cost14;long heap14;      // milliseconds and bytes of the last tick, read by the probe
        partial void ErrandsTick(float dt){
            if(!live14)return;
            long began=System.Diagnostics.Stopwatch.GetTimestamp(),bytes=testing?GC.GetAllocatedBytesForCurrentThread():0;
            if(voice14!=null)voice14.master=Valley.Muted?0:.9f;
            lift14=Mathf.MoveTowards(lift14,up14?1:0,dt*4.2f);
            if(!QuestOn84&&!HoldNotices36){
                bannerTime14+=dt;
                if(replayBanner36||banners36.Count>0)NextBanner36();
            }
            sayTime14+=dt;
            // A heist he stays out of: a car on the way is called off, and whoever sits in it is let out.
            if(Heist29NoRide!=null){if(ride14.state==Ride14.OnTheWay||ride14.state==Ride14.Waiting)CallOff14();else if(Riding14)LetOut14();}
            if(summon124Active)Summon124Tick(dt);else CarTick14(dt);
            FeedTick21(dt);
            var facts=new Ride14Machine.Facts{standing=stand14&&!pending14&&!roam14&&rideCar14!=null&&rideCar14.crash8==0,
                gone=rideCar14==null,broken=rideCar14!=null&&rideCar14.crash8!=0&&crash8Cars[rideCar14.crash8-1].wreck};
            ride14.Tick(dt,in facts);
            while(ride14.Next(out var e))Event14(e);
            if(callOver14&&callEnd14>0&&(callEnd14-=dt)<=0){
                // The call is over: on to the map, or back to where it was started.
                PhoneCue76("back");
                if(Showing14==Screen14.Call)if(ride14.Wanted)Go14(Screen14.Map,true);else if(depth14>0)depth14--;
            }
            Bus30Tick(dt);
            if(bus30Seat==null)Aboard14(dt);
            if(testing)heap14=GC.GetAllocatedBytesForCurrentThread()-bytes;
            cost14=(System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        }
        void Event14(Ride14Event e){
            switch(e){
                case Ride14Event.PickedUp:Answer14();break;
                case Ride14Event.Dispatch:
                    shutAt14.Clear();
                    if(rideCar14!=null&&track14!=null&&rideCar14.crash8==0&&rideCar14.type==Body14.Named(friend14.drives.car).shape&&rideCar14.color==FriendPaint14(friend14)
                        &&(rideCar14.lane-player).sqrMagnitude<500*500){pending14=true;Detour14(-1);}   // it has not even left yet
                    else StartCoroutine(Fetch14(false));
                    break;
                case Ride14Event.Outside:
                    meetAt14=(rideCar14.lane-player).sqrMagnitude>60*60?meetAt14:null;
                    Say14(L=>L.outside,true);Sound(rideCar14,2,.55f);hazard14=Valley.Time;break;
                case Ride14Event.StillHere:Say14(L=>L.stillHere,true);break;
                case Ride14Event.GaveUp:Say14(L=>L.gaveUp,true);meetAt14=null;break;
                case Ride14Event.Boarded:
                    meetAt14=null;pending14=true;talk14=14;shutRiding14=0;Speak14(L=>L.hopIn);
                    StartCoroutine(Way14(goalOf14,false));break;
                case Ride14Event.Arrived:Speak14(L=>Valley.Hash01(ride14.turns,991)<.3f?L.gas:L.arrived);break;
                case Ride14Event.SteppedOut:Speak14(L=>L.goodbye);break;
                case Ride14Event.Failed:
                    meetAt14=null;run14++;replanning14=false;
                    if(aboard14)Eject14();
                    if(ride14.why=="crash")Say14(L=>L.crash,true);else if(ride14.why=="stuck")Say14(L=>L.stuck,true);else Say14(L=>L.noRoad,true);
                    break;
            }
        }
    }
}
