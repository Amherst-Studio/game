using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using Amherst.Net16;
using static Amherst.WorldData;

// Co-op for two to four players (transport: Net16*.cs). The host has authority over the shared
// world, each player over their own body and vehicle. This file: the session, what it sends and
// hears, and the few questions the rest of the game asks. Coop16Players/World/Missions/Menu/Probe
// hold the rest. Nothing here runs, and no socket is open, until somebody
// hosts, searches or joins.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Message kinds. S: from the host only. C: from a guest only.
        const byte C16Player=1,C16Start=2,C16Roster=3,C16Clock=4,C16Cars=5,C16Folk=6,C16Police=7,C16Mission=8,C16Event=9,
            C16Faction=10,C16FactionSay=11,C16FactionHit=12,C16FactionAsk=13,C16FactionMe=14,
            C16Punch=20,C16Crime=21,C16Outcome=22,C16TookCar=23,C16MapCar=24,C16Act=25,C16Hit=26,C16Hurt=27,C16Arrest=28,C16Race=30,C16Probe=31,C16Broke30=42;
        const byte C16Shelter=43;
        const float Coop16Edge=40000,Coop16Full=350;

        Net16Session coop16;
        bool coop16On,coop16Client,coop16Menu;
        readonly Net16Writer coop16Out=new Net16Writer(Net16Session.MaxMessage);
        float coop16SendClock;int coop16Tick;
        string coop16Line="",coop16Why="";float coop16LineUntil;
        bool coop16Background,coop16Awake;     // the old setting, and whether it is ours to put back

        internal bool Coop16Runs=>coop16On;
        // Until the host has answered, a joining player still plays alone: number 0, as without a session.
        int Coop16Me=>coop16==null||coop16.MyId<0?0:coop16.MyId;
        static double Coop16Now=>Time.realtimeSinceStartupAsDouble;
        static int Coop16Stamp=>(int)((long)(Time.realtimeSinceStartupAsDouble*1000)&0x7fffffff);

        // ------------------------------------------------------------ what the rest of the game asks
        // Keys that must not reach the game: everything typed into the menu, everything while a
        // menu is open over a running world, and the clock and weather keys of a guest.
        bool Coop16Mask(Key key){
            if(coop16==null)return false;
            if(Window16InSession)return true;       // the window reads its own keys (Window16Tap)
            if(key==Key.Escape||key==Key.Enter&&page!=Coop16PageId)return false;
            if(page==Coop16PageId||coop16On&&typing||coop16Menu)return true;
            return coop16Client&&(key==Key.T||key==Key.Y);
        }

        // ------------------------------------------------------------ windows (shops, homes, later ones)
        // A window calls Window16Open when it opens and Window16Close when it closes. Alone it stops
        // the world (cleanFrame). In a session the world goes on and only the player's input is held,
        // as for a page. 'shut' is the window's own close, for when the game takes it away.
        bool window16,window16WasClean,window16Walking;
        Action window16Shut;
        int window16Frame,window16Knocks,window16Staggers;
        Vector2 window16At;
        internal void Window16Open(Action shut){
            Window16Shut();                         // one at a time
            window16=true;window16Shut=shut;window16WasClean=cleanFrame;cleanFrame=true;
            window16Frame=Time.frameCount;window16Walking=walking;window16At=player;
            window16Knocks=m10Knocks;window16Staggers=m10Staggers;
        }
        internal void Window16Close(){
            if(!window16)return;
            window16=false;window16Shut=null;cleanFrame=window16WasClean;
            closedFrame78=Time.frameCount;         // the press that closed it is used up
        }
        void Window16Shut(){
            var shut=window16Shut;
            Window16Close();
            shut?.Invoke();
        }
        // A key meant for the open window. Not on the frame it opened: that E is still down.
        internal bool Window16Tap(Key key)=>window16&&Time.frameCount!=window16Frame&&!Mask14(key)&&
            ((testing?castTaps.Contains(key):Keys!=null&&Keys[key].wasPressedThisFrame)||ExtraTap(key));
        bool Window16InSession=>window16&&coop16On;
        // The one place that says whether the world stands still behind a clean frame.
        bool World16Frozen=>cleanFrame&&!Window16InSession;
        // Alone nothing can happen to a player behind a window. In a session it can.
        void Window16Watch(){
            if(Window16InSession&&(Move10Limp||street13Outcome!=0||m10Knocks!=window16Knocks||m10Staggers!=window16Staggers||
               walking!=window16Walking||(player-window16At).sqrMagnitude>6*6))Window16Shut();
        }

        // ------------------------------------------------------------ starting and stopping
        uint coop16Content;
        uint Coop16Hash(){
            if(coop16Content!=0)return coop16Content;
            uint h=2166136261u;
            void Mix(string s){foreach(char c in s){if(c=='\r')continue;h=(h^c)*16777619u;}}
            Mix(Application.version);Mix("coop16/2 cars20 roads "+data.roads.Length+" stops "+data.stops.Length);
            try{
                string stamp=Coop16Build();
                if(stamp.Length!=16||!ulong.TryParse(stamp,System.Globalization.NumberStyles.AllowHexSpecifier,
                    System.Globalization.CultureInfo.InvariantCulture,out _))throw new InvalidDataException();
                Mix(stamp);
            }
            catch(Exception e){if(coop16ServerOn)throw;Debug.LogWarning("AMHERST coop build stamp: "+e.Message);}
            try{
                string folder=Path.Combine(Application.streamingAssetsPath,"Activities");
                var files=Directory.GetFiles(folder,"*.json",SearchOption.AllDirectories);
                if(coop16ServerOn&&files.Length==0)throw new InvalidDataException();
                Array.Sort(files,StringComparer.Ordinal);
                foreach(var f in files){Mix(Path.GetFileName(f));Mix(File.ReadAllText(f));}
            }catch(Exception e){if(coop16ServerOn)throw;Debug.LogWarning("AMHERST coop content: "+e.Message);}
            return coop16Content=h==0?1u:h;
        }
        // A player reads the stamp its build was given; the Editor takes it from the scripts as they are.
        static string Coop16Build(){
#if UNITY_EDITOR
            return Net16Stamp.Of(Path.Combine(Application.dataPath,"Amherst"));
#else
            return File.ReadAllText(Path.Combine(Application.streamingAssetsPath,Net16Stamp.Name)).Trim();
#endif
        }
        static string Coop16UserName(){
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-coop16Name");
            if(at>=0&&at+1<args.Length)return Net16Session.CleanName(args[at+1]);
            return Net16Session.CleanName(PlayerPrefs.GetString("coop16.name","Player"));
        }
        // One for as long as the game runs: a host gives whoever comes back with it their old seat.
        static uint coop16Identity;
        Net16Address coop16To;string coop16ToCode="";
        bool coop16Lost,coop16Returning;          // the connection was lost: call again, once
        Net16Session Coop16Session(){
            Coop16Stop();
            var s=new Net16Session(new Net16Udp{Bind=coop16Bind});
#if AMHERST_TESTS
            if(testing&&int.TryParse(Missions13Value("-netDelay"),out int ms))s.Coop29DelayBy(ms);
#endif
            if(coop16Identity==0)coop16Identity=s.Identity;else s.Identity=coop16Identity;
            s.Message=Coop16Hear;s.Joined=Coop16Joined;s.Left=Coop16Left;
            return coop16=s;
        }
        bool Coop16Host(int port,string code=null){
            var s=Coop16Session();
            if(!s.Host(port,coop16MyName,Coop16Hash(),code,out string error)){coop16Why="Could not host: "+error;Coop16Stop();return false;}
            coop16Address=Net16Udp.LocalAddress();
            Coop16Begin(false);
            Debug.Log($"AMHERST coop hosting port {port}");
            return true;
        }
        bool Coop16Join(Net16Address address,string code){
            var s=Coop16Session();
            if(!s.Join(address,code,coop16MyName,Coop16Hash(),out string error)){coop16Why=error;Coop16Stop();return false;}
            coop16To=address;coop16ToCode=s.Code;
            coop16Why="Calling "+address.Host+" ...";
            return true;
        }
        // Shown as any join is, on the co-op page, where CANCEL stops it.
        void Coop16JoinAgain(){
            if(!Coop16Join(coop16To,coop16ToCode))return;
            coop16.Patience=20;coop16Returning=true;
            Coop16Awake();
            Coop16Open();coop16Why="Connection lost. Joining again ...";
        }
        void Coop16Search(){
            var s=Coop16Session();
            if(!s.Search(Net16Session.DefaultPort,Coop16Hash(),out string error)){coop16Why="Could not look: "+error;Coop16Stop();}
        }
        void Coop16Begin(bool client){
            if(client&&use72&&!active72)Begin72(false,true);
            if(client){Shelter28Join();Wreck31SaveKept();} // before publishing garage offers
            coop16On=true;coop16Client=client;coop16Why="";
            Coop16Awake();
            coop16SendClock=0;coop16Tick=0;
            ResetDogs81();Coop16PlayersBegin();Talk132Begin();Coop16WorldBegin();Coop16MissionBegin();Coop29Begin(client);if(client)Wreck31BeginGuest();
        }
        // A session, and the call back to a lost one, go on while the player is in another window.
        void Coop16Awake(){
            if(!coop16Awake){coop16Background=Application.runInBackground;coop16Awake=true;}
            Application.runInBackground=true;
        }
        void Coop16Asleep(){
            if(coop16Awake)Application.runInBackground=coop16Background;
            coop16Awake=false;
        }
        // Leaves the session, if any, and gives single player back its own world.
        void Coop16Stop(){
            if(active72&&joining72)joining72=false;
            coop16Lost=coop16Returning=false;
            Coop16Asleep();
            if(coop16==null)return;
            Talk132Clear();
            if(summon124Active)Summon124End("Delivery canceled.",false);
            bool was=coop16On,guest=coop16Client;
            if(was&&!guest)for(int i=1;i<coop16Guests.Length;i++)Coop29Reap(i,coop16.Peers[i],true);
            if(was&&guest)Wreck31SaveKept();
            var s=coop16;coop16=null;s.Message=null;s.Joined=null;s.Left=null;s.Close();
            coop16On=coop16Client=coop16Menu=false;
            Shelter28Home();
            if(!was)return;
            if(guest)Wreck31EndGuest(wreck31GuestSeat);
            Coop29End(guest);
            Window16Shut();
            Coop16MissionEnd(guest);
            ResetDogs81();Coop16WorldEnd(guest);
            Coop16PlayersEnd();
        }
        void Coop16Dispose(){
            if(coop16==null)return;
            Talk132Clear();
            var s=coop16;coop16=null;coop16On=coop16Client=false;s.Message=null;s.Left=null;s.Close();
        }
        void Coop16Say(string line){coop16Line=line;coop16LineUntil=Time.unscaledTime+4;Debug.Log("AMHERST coop: "+line);}

        static string Coop16ReasonText(Net16Reason why){
            switch(why){
                case Net16Reason.WrongCode:return "Wrong session code";
                case Net16Reason.Full:return "That game is full (four players)";
                case Net16Reason.Version:return "The other game speaks a different version";
                case Net16Reason.Content:return "The other game is a different build. Both need the same one";
                case Net16Reason.TooManyTries:return "Too many wrong codes; wait a minute";
                case Net16Reason.NoAnswer:return "No answer at that address";
                case Net16Reason.Kicked:return "The host removed you";
                case Net16Reason.HostClosed:return "The host ended the game";
                case Net16Reason.TimedOut:return "Connection lost";
                case Net16Reason.BadPackets:return "Connection dropped: bad packets";
                default:return "Left the game";
            }
        }

        // ------------------------------------------------------------ session events
        void Coop16Joined(int id){
            if(coop16.State==Net16State.Joined){
                if(coop16Returning&&page==Coop16PageId)Coop16ClosePage(0);
                coop16Returning=false;Coop16Begin(true);return;
            }
            var peer=coop16.Peers[id];coop16Gen[id]++;
            if(!coop16ServerOn)Coop16Say(peer.Name+" joined");
            var w=Coop16Begin16(C16Start);
            var at=walking?parked:player;
            float bearing=walking?bodyAngle:heading;
            if(walking)at=player;
            if(rooms19Room!=null){at=parked;bearing=parkedHeading;}     // not inside the building: beside the host's car
            if(coop16ServerOn){
                // Beside whoever is here already, else where the town begins.
                int first=Coop16ServerFirst();
                at=first>0?coop16Guests[first].map:coop16ServerSpawn;bearing=first>0?coop16Guests[first].heading:coop16ServerSpawnHeading;
                Coop16ServerJoined(id);
            }
            w.F32(at.x);w.F32(at.y);w.F32(Coop16Wrap(bearing));     // a walker's heading winds on; the reader refuses one far round
            w.F32(Valley.Hour);w.Byte(weather);w.F32(rain);
            coop16.Send(id,w.Data,w.Length,true);
            // Observers must retire the previous occupant before the first reliable look.
            coop16RosterClock=0;
            Coop16SendRoster();
            Coop16SendMapCars(id);Coop29Joined(id);Wreck31Joined(id);
        }
        void Coop16Left(int id,Net16Reason why){
            if(coop16Client){
                coop16Why=Coop16ReasonText(why);
                Coop16Stop();Coop16Say(coop16Why);Tell(coop16Why,6);
                coop16Lost=why==Net16Reason.TimedOut;
                if(coop16Lost)Coop16Awake();        // else the game stands still before it has called
                return;
            }
            Shelter28Left(id);
            if(coop16ServerOn)Coop16ServerLeft(id,why);
            var g=coop16Guests[id];
            if(!coop16ServerOn)Coop16Say((g.name.Length>0?g.name:"A player")+(why==Net16Reason.TimedOut?" lost the connection":why==Net16Reason.Kicked?" was removed":" left"));
            saleUntil85[id]=0;
            Heist29Left(id);
            Coop29Gone(id);
            Factions28Left(id);
            Coop16Forget(id);coop16RosterClock=0;
        }
        Net16Writer Coop16Begin16(byte kind){
            var w=coop16Out.Reset();w.Byte(kind);
#if AMHERST_TESTS
            if(kind==C16Probe)w.Byte(Coop16Me);
#endif
            return w;
        }
        // To the host from a guest, to everybody from the host.
        void Coop16Send(Net16Writer w,bool reliable=true){
            if(!coop16On||!w.Ok)return;
            if(coop16Client)coop16.Send(0,w.Data,w.Length,reliable);else coop16.SendAll(w.Data,w.Length,reliable);
        }

        static bool Server130GuestMessage(int kind,bool ordered,Net16Reader r){
            switch(kind){
                case C16Start:case C16Roster:case C16Clock:case C16Cars:case C16Police:case C16Mission:
                case C16Event:case C16MapCar:case C16Faction:case C16FactionSay:case C16Arrest:case C29Thing:
                    return false;
                case C16Dealer124:case C16Hit:case C16Race:case C16FactionAsk:case C16FactionHit:
                case C16Dogs81:case C16Outcome:case C29Ask:return ordered;
                case C16TookCar:return ordered&&r.Left==2;
                case C16Wilhelm20:return r.Left==12;
                case C16Act:
                    if(!ordered||r.Left<1)return false;
                    return r.Left==(r.Data[r.At] switch{
                        C16Talk or C16Begin or C16Retry or C16Quit=>2,C16Answer=>3,
                        C16Shot=>9,C16Air=>5,C16Paid=>1,_=>0
                    });
                default:return true;
            }
        }
        void Coop16Hear(int from,Net16Reader r){
            try{
                int kind=r.Byte();
                bool fromHost=coop16Client;
                if(!coop16On)return;
                // Only the authority publishes world state and awards.
                if(!fromHost&&(!Server130GuestMessage(kind,coop16.ReliableId>=0,r)||from<=0||
                   from>=Net16Session.MaxPeers||!coop16.Peers[from].Live))r.Ok=false;
                if(r.Ok)switch(kind){
                    case Talk132Voice:Talk132HearVoice(from,r);break;
                    case Talk132State:Talk132HearState(from,r);break;
                    case C16Dealer124:HearDealer124(from,r);break;
                    case C31Damage:Wreck31Hear(from,r);break;
                    case C16Deform124:Deform124Hear(from,r);break;
                    case C16Player:Coop16HearPlayer(from,r);break;
                    case C16Start:if(fromHost)Coop16HearStart(r);break;
                    case C16Roster:if(fromHost)Coop16HearRoster(r);break;
                    case C16Clock:if(fromHost)Coop16HearClock(r);break;
                    case C16Cars:if(fromHost)Coop16HearCars(r);break;
                    case C16Folk:Coop16HearFolk(from,r);break;
                    case C16Police:if(fromHost)Coop16HearPolice(r);break;
                    case C16Mission:if(fromHost)Coop16HearMission(r);break;
                    case C16Event:if(fromHost)Coop16HearEvent(r);break;
                    case C16Punch:case C16Crime:case C16Outcome:case C16Hurt:case C16Arrest:
                    case C29Shot:case C29Fired:case C29Ask:case C29Say:case C29Scene:
                    case C29Throw:case C29Thing:case C29Look:case C29Bump:Coop29Hear(kind,from,r);break;
                    case C16TookCar:if(fromHost)Coop16HearTaken(r);else Coop16HearTook(from,r);break;
                    case C16MapCar:Coop16HearMapCar(from,r);break;
                    case C16Act:if(!fromHost)Coop16HearAct(from,r);break;
                    case C16Hit:if(!fromHost){float h=r.F32(0,100);if(Coop29Done(r)&&Coop16Read(from,out var driver)&&driver.driving)coop16Guests[from].hit=Mathf.Max(coop16Guests[from].hit,h);}break;
                    case C16Wilhelm20:Wilhelm20Hear(from,r);break;
                    case C16Race:Coop16HearRace(from,r);break;
                    case C16Shelter:Shelter28Hear(from,r);break;
                    case Net124Street:Net124HearStreet(from,r);break;
                    case C16Faction:case C16FactionSay:if(fromHost)Factions28Hear(kind,from,r);break;
                    case C16FactionHit:case C16FactionMe:if(!fromHost)Factions28Hear(kind,from,r);break;
                    case C16FactionAsk:Factions28Hear(kind,from,r);break;
                    case C16Dogs81:HearDogs81(from,r);break;
                    case C16Lord124:Lord124Hear(from,r);break;
                    case C16Summon124:Summon124Hear(from,r);break;
                    case C16Broke30:Coop16HearBroke30(from,r);break;
#if AMHERST_TESTS
                    case C16Probe:{
                        int sender=r.Byte();
                        if(!Coop29Seat(sender)||!fromHost&&sender!=from){r.Ok=false;break;}
                        if(coop16ServerOn||!fromHost&&coop29Testing)Coop16Relay(sender,r);
                        if(!coop16ServerOn||coop29Testing)Coop16HearProbe(sender,r);
                    }break;
#endif
                    default:r.Ok=false;break;
                }
            }catch(Exception e){
                r.Ok=false;
                if(!coop16ServerOn)Debug.LogException(e);
            }
            if(!r.Ok&&coop16!=null&&coop16On){
                if(coop16ServerOn)Coop16ServerBad(from);
                coop16.Unreadable(from);
            }
        }

#if AMHERST_TESTS
        // A server passes what the two-guest probe says on to the others.
        void Coop16Relay(int from,Net16Reader r){
            var w=coop16Out.Reset();w.Bytes(r.Data,r.At-2,r.End-r.At+2);
            coop16.SendAll(w.Data,w.Length,true,from);
        }
#endif

        enum Coop29Channel { Movement,Scene,Crowd,News }
        int coop29Dropped;
        bool Coop16MayPassOn(int from,Coop29Channel channel,bool defer=false){
            var g=coop16Guests[from];
            double now=Coop16Now;float since=(float)(now-g.passedAt);g.passedAt=now;
            g.moves=Mathf.Min(40,g.moves+since*30);g.news=Mathf.Min(30,g.news+since*10);
            g.scenes=Mathf.Min(15,g.scenes+since*15);g.crowds=Mathf.Min(15,g.crowds+since*15);
            ref float tokens=ref (channel==Coop29Channel.Movement?ref g.moves:
                ref (channel==Coop29Channel.Scene?ref g.scenes:ref (channel==Coop29Channel.Crowd?ref g.crowds:ref g.news)));
            if(tokens<1){if(!defer)coop29Dropped++;return false;}
            tokens--;return true;
        }

        // ------------------------------------------------------------ each frame
        // Before the play block: what arrived is taken in.
        void Coop16Pre(float dt){
            if(coop16Lost){coop16Lost=false;Coop16JoinAgain();}
            Coop28Days();
            if(coop16==null)return;
            coop16.Update(Coop16Now);
            if(coop16On)Talk132Tick(Time.unscaledDeltaTime);
            if(coop16==null)return;
            if(coop16.State==Net16State.Searching&&page!=Coop16PageId){Coop16Stop();return;}
            if(coop16.State==Net16State.Failed){
                coop16Why=Coop16ReasonText(coop16.Reason);Debug.Log("AMHERST coop: "+coop16Why);
                if(coop16Returning)Tell("Could not get back in: "+coop16Why,6);
                Coop16Stop();
            }
        }
        // After the camera: show the others, and send.
        void Coop16Frame(float dt){
            if(coop16==null)return;
            if(coop16On){
                Coop16PlayersFrame(dt);
                coop16SendClock-=Time.unscaledDeltaTime;
                if(coop16SendClock<=0){
                    coop16SendClock=Mathf.Max(0,coop16SendClock+.05f);coop16Tick++;
                    Coop16SendPlayers();
                    if(coop16Client&&coop16Tick%2==0&&coop29Keeper==Coop16Me&&(coop29Group&~(1<<Coop16Me))!=0)Coop16SendFolk(0,player);
                    if(!coop16Client){Coop16SendRoster();Coop16SendWorld();Coop16SendMission();}
                    Factions28Send();
                }
                Coop16ProbeFrame();
            }
            coop16?.Flush();                     // a full queue can end a guest's session while it sends
        }
    }
}
