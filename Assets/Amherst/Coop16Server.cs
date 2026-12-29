using System;
using System.Collections;
using System.IO;
using System.Net;
using UnityEngine;
using Amherst.Net16;
using A13=Amherst.Activities;

// Dedicated co-op server: -coop16Server (with -batchmode -nographics). Settings from AMHERST_PORT,
// AMHERST_CODE, AMHERST_PLAYERS, AMHERST_NAME, and AMHERST_BIND (an address to listen on; all by
// default). The process hosts the session and is not a player: it runs its own small loop below
// instead of the game's frame, so nothing is drawn or sounded and no player is saved.
// -coop16ServerProbe runs for 60 s and logs PROBE PASS or FAIL.
// A file amherst.stop beside the alive file stops it cleanly where there are no signals.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool coop16ServerOn,coop16ServerProbe,coop16ServerFailed,coop16ServerStopped,coop16ServerIdleSeen,coop16ServerStreamed,coop16ServerSaved;
        int coop16ServerPort,coop16ServerSlots,coop16ServerCentreId=-1,coop16ServerFaults,coop16ServerFrames;
        uint coop16Bind;
        Vector2 coop16ServerSpawn,coop16ServerFilled;float coop16ServerSpawnHeading;
        float coop16ServerAlive,coop16ServerPoll,coop16ServerSave=60,coop16ServerLog=60,coop16ServerBadLog,coop16ServerSum,coop16ServerWorst;
        long coop16ServerWasIn,coop16ServerWasOut;
        readonly Vector2[] coop16ServerAt=new Vector2[Net16Session.MaxPeers];

        static bool Coop16ServerArgs()=>Valley.Has("-coop16Server")||Valley.Probe("-coop16ServerProbe");
        static string Coop16ServerEnv(string name,string fallback){
            string v=Environment.GetEnvironmentVariable(name);
            return string.IsNullOrEmpty(v)?fallback:v.Trim();
        }
        void Coop16ServerFail(string line,int exit){
            Debug.Log(line);
            coop16ServerFailed=true;
            Application.Quit(exit);
        }
        // Never a whole address in the log.
        static string Coop16ServerShort(Net16Address a)=>(a.Ip>>24)+"."+(a.Ip>>16&255)+".x.x";
        static string Coop16ServerTemp(string name)=>
            Application.platform==RuntimePlatform.LinuxPlayer||Application.platform==RuntimePlatform.LinuxServer?"/tmp/"+name:Path.Combine(Path.GetTempPath(),name);
        static string Coop16ServerSavePath()=>Valley.Probe("-amherstTest")?Coop16ServerTemp("amherst-test-world.txt"):
            Path.Combine(Application.persistentDataPath,"amherst-world.txt");

        // ------------------------------------------------------------ start and stop
        void Coop16ServerBoot(){
            coop16ServerProbe=Valley.Probe("-coop16ServerProbe");
            mute=true;page=0;
            Application.runInBackground=true;
            QualitySettings.vSyncCount=0;paceDisplay=false;
            Valley.Quality=1;                       // full streets for the guests, whatever this machine would draw
            Application.targetFrameRate=5;
            string portText=Coop16ServerEnv("AMHERST_PORT",Net16Session.DefaultPort.ToString());
            string code=Coop16ServerEnv("AMHERST_CODE",coop16ServerProbe?"ABC234":"").ToUpperInvariant();
            string slotsText=Coop16ServerEnv("AMHERST_PLAYERS","4");
            string name=Net16Session.CleanName(Coop16ServerEnv("AMHERST_NAME","Amherst"));
            string bindText=Coop16ServerEnv("AMHERST_BIND","");
            if(!int.TryParse(portText,out coop16ServerPort)||coop16ServerPort<1024||coop16ServerPort>65535){
                Coop16ServerFail("AMHERST server: AMHERST_PORT must be 1024 to 65535",64);return;
            }
            if(!int.TryParse(slotsText,out coop16ServerSlots)||coop16ServerSlots<1||coop16ServerSlots>Net16Session.MaxPlayers){
                Coop16ServerFail("AMHERST server: AMHERST_PLAYERS must be 1 to 4",64);return;
            }
            if(!Net16Session.GoodCode(code)){
                Coop16ServerFail("AMHERST server: AMHERST_CODE must be six characters, A to Z and 0 to 9",64);return;
            }
            coop16Bind=0;
            if(bindText.Length>0){
                if(!IPAddress.TryParse(bindText,out var ip)||ip.AddressFamily!=System.Net.Sockets.AddressFamily.InterNetwork){
                    Coop16ServerFail("AMHERST server: AMHERST_BIND must be an IPv4 address",64);return;
                }
                coop16Bind=Net16Address.From(ip,0).Ip;
            }
            Application.logMessageReceived+=Coop16ServerHeard;
            Application.quitting+=Coop16ServerShutdown;
            File.Delete(Coop16ServerTemp("amherst.stop"));
            coop16ServerSpawn=coop16ServerFilled=walking?parked:player;coop16ServerSpawnHeading=heading;
            try{
                Coop16ServerLoad();
                world126Writable=true;
            }catch(Exception e){
                Coop16ServerFail("AMHERST server save unreadable, leaving world untouched: "+e.Message,1);
                return;
            }
            var args=Environment.GetCommandLineArgs();
            string Option(string name){
                int i=Array.IndexOf(args,name);
                return i>=0&&i+1<args.Length?args[i+1]:null;
            }
            coop29KickPath=Valley.Probe("-amherstTest")?Coop16ServerTemp("amherst-test-kick.txt"):
                Path.Combine(Application.persistentDataPath,"kick.txt");
            coop29Kick=Option("-coop16Kick");
            if(float.TryParse(Option("-coop16Hour"),System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,out float hour)&&hour>=0&&hour<24)Valley.RequestHour(hour,true);
            if(int.TryParse(Option("-coop16Weather"),out int sky)&&sky>=0&&sky<=3)Valley.RequestWeather(sky,true);
            // Nobody sits here: no body, no car, no camera, no sound.
            walking=true;speed=pace=0;cruise=false;floor=parkFloor=null;
            ParkPhysics();
            if(car)car.gameObject.SetActive(false);
            if(walker)walker.gameObject.SetActive(false);
            if(lens)lens.enabled=false;
            if(sound)sound.enabled=false;
            AudioListener.volume=0;AudioListener.pause=true;
            if(Valley.Probe("-coop16Haste"))missions13Haste=2;       // for tests: actors hurry
            coop16MyName=name;
            var s=Coop16Session();
            s.Dedicated=true;s.Limit=coop16ServerSlots;
            if(!s.Host(coop16ServerPort,name,Coop16Hash(),code,out string error)){
                Coop16ServerFail("AMHERST server: could not host: "+error,1);return;
            }
            Coop16Begin(false);
            Debug.Log($"AMHERST server start port {coop16ServerPort} players {coop16ServerSlots} name {name}");
#if AMHERST_TESTS
            coop16ReportMission=Valley.Probe("-coop16Probe")&&!Coop29ProbeSelected;
            // Match the hosted pair's actor speed on the machine that moves them.
            if(coop16ReportMission)missions13Haste=2;
            if(coop16ServerProbe)StartCoroutine(Coop16ServerProbeRun());
            else if(testing&&Coop29ProbeSelected)Coop16ProbeStart();
#endif
        }
        void Coop16ServerHeard(string text,string stack,LogType type){
            if(type==LogType.Exception)coop16ServerFaults++;
        }
        // SIGTERM reaches Unity as quitting: save, say goodbye, close.
        void Coop16ServerShutdown(){
            if(coop16ServerStopped||coop16ServerFailed)return;
            coop16ServerStopped=true;
            try{Coop16ServerWrite();}
            finally{                                   // the guests are told even when the disk is full
                Coop16Stop();
                Debug.Log("AMHERST server stopped");
            }
        }

        // ------------------------------------------------------------ who is here
        bool Coop16ServerPresent(int id,out Vector2 map){
            var g=coop16Guests[id];map=default;
            if(id<=0||g==null||!g.here||!g.heard)return false;
            map=g.map;return true;
        }
        int Coop16ServerFirst(){
            for(int id=1;id<coop16Guests.Length;id++)if(Coop16ServerPresent(id,out _))return id;
            return 0;
        }
        // The game's one "player" point stands where one of the players is; it stays with them while they are here.
        int Coop16ServerCentre(){
            int n=0;
            for(int id=1;id<coop16Guests.Length;id++)if(Coop16ServerPresent(id,out var map))coop16ServerAt[n++]=map;
            Valley.Watch(coop16ServerAt,n);
            if(n==0){coop16ServerCentreId=-1;return 0;}
            if(coop16ServerCentreId<0||!Coop16ServerPresent(coop16ServerCentreId,out _))coop16ServerCentreId=Coop16ServerFirst();
            var g=coop16Guests[coop16ServerCentreId];
            player=parked=lastPose=g.map;heading=parkedHeading=bodyAngle=g.heading;
            walking=true;speed=pace=0;floor=parkFloor=null;
            Valley.PlayerMap=g.map;Valley.CamPos=data.World(g.map,2);
            return n;
        }

        // ------------------------------------------------------------ each frame, in place of the game's
        void Coop16ServerUpdate(float elapsed){
            if(coop16ServerFailed||coop16ServerStopped)return;
            if(coop16ServerOff<0)Coop16ServerBroke();        // what was off before the first step
            float dt=Mathf.Min(.066f,elapsed);
            Coop16Pre(dt);
            if(coop16==null){Coop16ServerFail("AMHERST server: the session ended",1);return;}
            int players=Coop16ServerCentre();
            Application.targetFrameRate=players>0?30:5;
            Coop16ServerClock(players>0?dt:0);
            Valley.Paused=false;Valley.RealDt=elapsed;Valley.Dt=players>0?dt:0;
            if(players>0){
                Valley.Time+=dt;Valley.Frame++;
                Coop29Tick(dt);Wreck31Tick(dt);
                FillClimate();
                // TrafficReset filters by Coop29Keeps before refilling around the new centre.
                if((player-coop16ServerFilled).sqrMagnitude>200*200){coop16ServerFilled=player;if(On(Valley.Sys.Traffic))TrafficReset();}
                if((player-coop16ServerFilled).sqrMagnitude>100*100)coop16ServerFilled=player;
                if(On(Valley.Sys.Traffic))try{TrafficTick(dt);}catch(Exception e){Fault(Valley.Sys.Traffic,e);}
                if(On(Valley.Sys.Folk))try{FolkTick(dt);}catch(Exception e){Fault(Valley.Sys.Folk,e);}
                if(crash8Cars[0]!=null)Crash8CarsTick(dt);
                if(street13On)Factions28Tick(dt);
                if(On(Valley.Sys.Play))try{Coop16ServerPolice(dt);}catch(Exception e){Fault(Valley.Sys.Play,e);}
                if(On(Valley.Sys.Missions))try{Coop16ServerMissions(dt);}catch(Exception e){Fault(Valley.Sys.Missions,e);}
                if(On(Valley.Sys.Play))try{Shelter28ServerTick(dt);}catch(Exception e){Fault(Valley.Sys.Play,e);}
                SeasonFrame22(dt);
                town.TickRoads(dt);
            }
            if(Coop16ServerBroke())return;
            rain=Mathf.MoveTowards(rain,weather==2?1:0,dt*.66f);
            town.Stream(player);
            Coop16ServerSend();
            Coop16ServerChores(elapsed);
        }
        // A system that throws is switched off for the rest of the run (Fault). Nobody watches a server, so it
        // saves, says goodbye and exits with an error, and Docker starts it again. One that never started stays off.
        int coop16ServerOff=-1;
        bool Coop16ServerBroke(){
            int off=(Valley.Failed(Valley.Sys.Traffic)?1:0)|(Valley.Failed(Valley.Sys.Folk)?2:0)|
                (Valley.Failed(Valley.Sys.Play)?4:0)|(Valley.Failed(Valley.Sys.Missions)?8:0);
            if(coop16ServerOff<0)coop16ServerOff=off;
            if(off==coop16ServerOff)return false;
            try{Coop16ServerShutdown();}
            finally{Coop16ServerFail("AMHERST server: a part of the game failed; exiting so that it starts again",1);}
            return true;
        }
        void Coop16ServerClock(float dt){
            if(Valley.TakeHour(out float hour,out _)){dayHour=hour;hourBlend=1;hourChoice=hour;}
            if(Valley.TakeWeather(out int wanted,out bool jump)){weather=wanted;if(jump)rain=weather==2?1:0;}
            if(!dayReady){FillClimate();return;}
            dayHour=Mathf.Repeat(dayHour+dt*dayRate,24);
            Valley.Hour=dayHour;Valley.Night=Valley.NightAt(dayHour);Valley.Dusk=Valley.DuskAt(dayHour);
        }
        void Coop16ServerPolice(float dt){
            if(!street13On)return;
            street13Stars=0;street13Heat=0;
            Guns27Corpses();Fight30HealTick(dt);
            // Each guest has a separate chase.
            Coop16Police(dt);
            CabinTick76();
        }
        void Coop16ServerMissions(float dt){
            var e=missions13;
            if(e==null)return;
            var w=e.In;
            float hour=Valley.Hour;
            if(missions13ClockWait>0){missions13ClockWait--;hour=missions13AskedHour;}
            else if(hour<missions13Hour-12)missions13Day++;
            missions13Hour=hour;
            // Coop16Fill puts the player who best fits the step over these.
            w.X=player.x;w.Y=player.y;w.Heading=heading*Mathf.Rad2Deg;w.Speed=0;w.Vehicle=-1;w.Car=-1;w.Driving=false;w.Lean=0;
            w.Clock=missions13Day*24.0+hour;w.Weather=weather;
            Missions13Sense(dt);
            Coop16Fill(e);
            Heist29Sense();
            Missions13Report();
            Calls46(dt);
            e.Step(dt);
#if AMHERST_TESTS
            Coop16ServerProgress();
#endif
            Missions13Drain();
            Missions13ActorsTick(dt);
            Heist29Tick(dt);
            Missions13World(dt);
            Missions13Stars();
        }
        void Coop16ServerSend(){
            coop16SendClock-=Time.unscaledDeltaTime;
            if(coop16SendClock<=0){
                coop16SendClock=Mathf.Max(0,coop16SendClock+.05f);coop16Tick++;
                Coop16SendRoster();Coop16SendWorld();Factions28Send();Coop16SendMission();
            }
            for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(g.here&&g.heard)g.track.Sample(Coop16Now,out g.at,out g.yaw);
            }
            coop16.Flush();
        }

        string coop29Kick;
        string coop29KickPath;
        void Coop29ServerKick(){
            try{
                if(File.Exists(coop29KickPath)){
                    coop29Kick=File.ReadAllText(coop29KickPath).Trim();
                    File.Delete(coop29KickPath);
                }
            }catch(Exception e)when(e is IOException||e is UnauthorizedAccessException){return;}
            if(string.IsNullOrWhiteSpace(coop29Kick))return;
            for(int i=1;i<coop16Guests.Length;i++){
                if(!coop16Guests[i].here||!string.Equals(coop16.Peers[i].Name,coop29Kick,StringComparison.OrdinalIgnoreCase))continue;
                coop29Kick=null;coop16.Kick(i);break;
            }
        }
        void Coop16ServerChores(float elapsed){
            coop16ServerFrames++;coop16ServerSum+=elapsed;coop16ServerWorst=Mathf.Max(coop16ServerWorst,elapsed);
            float real=Time.unscaledDeltaTime;
            if((coop16ServerAlive-=real)<=0){coop16ServerAlive=5;File.WriteAllText(Coop16ServerTemp("amherst.alive"),DateTime.UtcNow.Ticks.ToString());}
            if((coop16ServerPoll-=real)<=0){
                coop16ServerPoll=1;Coop29ServerKick();
                if(File.Exists(Coop16ServerTemp("amherst.stop"))){File.Delete(Coop16ServerTemp("amherst.stop"));Application.Quit(0);}
            }
            if((coop16ServerSave-=real)<=0){coop16ServerSave=60;Coop16ServerWrite();}
            if((coop16ServerLog-=real)<=0){coop16ServerLog=60;Coop16ServerMinute();}
        }
        void Coop16ServerMinute(){
            long inn=coop16.TotalIn,outt=coop16.TotalOut;
            Debug.Log($"AMHERST server players {coop16.Count-1} frame mean {coop16ServerSum/Mathf.Max(1,coop16ServerFrames)*1000:F1} worst {coop16ServerWorst*1000:F1} ms "+
                $"memory {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong()>>20} MB "+
                $"net in {(inn-coop16ServerWasIn)/60000f:F1} out {(outt-coop16ServerWasOut)/60000f:F1} kB/s");
            coop16ServerWasIn=inn;coop16ServerWasOut=outt;
            coop16ServerFrames=0;coop16ServerSum=coop16ServerWorst=0;
        }
        void Coop16ServerBad(int from){
            if(Time.unscaledTime<coop16ServerBadLog)return;
            coop16ServerBadLog=Time.unscaledTime+60;
            Debug.Log("AMHERST server bad packets from "+Coop16ServerShort(coop16.Peers[from].Address));
        }
        void Coop16ServerJoined(int id){
            var peer=coop16.Peers[id];
            Debug.Log($"AMHERST server join {peer.Name} {Coop16ServerShort(peer.Address)}");
        }
        void Coop16ServerLeft(int id,Net16Reason why){
            var peer=coop16.Peers[id];
            if(why==Net16Reason.BadPackets)Coop16ServerBad(id);
            Debug.Log($"AMHERST server {(why==Net16Reason.Kicked?"kick":"leave")} {peer.Name} {Coop16ServerShort(peer.Address)} ({why})");
            for(int k=0;k<coop16Drove.Length;k++)if(coop16Drove[k]==id)coop16Drove[k]=0;       // a newcomer may get this number
        }

        // ------------------------------------------------------------ the world on disk
        bool world126Writable;
        void Coop16ServerWrite(){
            // Mission saves and shutdown can run outside the minute timer.
            if(!world126Writable)return;
            var store=new Valley.Store();
            store.SetFloat("hour",Valley.Hour);
            store.SetInt("weather",weather);
            store.SetInt("day",missions13Day);
            store.SetInt("first46",(int)stage46);store.SetFloat("elapsed46",elapsed46);
            store.SetBool("clear",clearDay);
            if(missions13!=null)store.SetString("missions",missions13.Save());
            Shelter28ServerWrite(store);
            string path=Coop16ServerSavePath(),next=path+".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(next,store.ToJson());
            if(File.Exists(path))File.Replace(next,path,null);else File.Move(next,path);
            coop16ServerSaved=true;
        }
        void Coop16ServerLoad(){
            string path=Coop16ServerSavePath();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string json;
            try{json=File.ReadAllText(path);}
            catch(FileNotFoundException){Debug.Log("AMHERST server world new");return;}
            var store=new Valley.Store();
            store.FromJson(json);
            float hour=store.GetFloat("hour",float.NaN);
            if(!float.IsFinite(hour)||hour<0||hour>24)throw new InvalidDataException("Missing or invalid world hour");
            stage46=(Start46)store.GetInt("first46",0);elapsed46=store.GetFloat("elapsed46",0);
            if(stage46==Start46.Free)missions13?.Still(240);
            Valley.RequestHour(hour,true);
            weather=Mathf.Clamp(store.GetInt("weather",weather),0,3);
            rain=weather==2?1:0;clearDay=store.GetBool("clear",clearDay);
            missions13Day=store.GetInt("day",missions13Day);
            // The shelter reader can reject a page without throwing.
            var previous=shelter28State;
            Shelter28ServerRead(store);
            if(store.Has("shelter28")&&ReferenceEquals(previous,shelter28State))
                throw new InvalidDataException("Could not restore saved construction");
            if(store.Has("missions")){
                if(missions13==null)throw new InvalidDataException("Missions unavailable");
                string trouble=missions13.Load(store.GetString("missions"));
                if(trouble!=null){
                    // An old checkpoint may be gone even though the history loaded.
                    if(!trouble.StartsWith("the running activity could not be taken up again",StringComparison.Ordinal))
                        throw new InvalidDataException(trouble);
                    Debug.LogWarning("AMHERST server save: "+trouble);
                }
            }
            Debug.Log($"AMHERST server world loaded hour {store.GetFloat("hour",0):F2} weather {weather} finished {Coop16ServerFinished()}");
        }
        string Coop16ServerFinished(){
            var list="";
            for(int i=0;missions13!=null&&i<missions13Book.Activities.Length;i++)
                if(missions13.Times[i]>0)list+=(list.Length>0?",":"")+missions13Book.Activities[i].Id+"x"+missions13.Times[i];
            return list.Length>0?list:"none";
        }

#if AMHERST_TESTS
        // ------------------------------------------------------------ self-test without players
        IEnumerator Coop16ServerProbeRun(){
            float end=Time.realtimeSinceStartup+60;
            while(Time.realtimeSinceStartup<end){
                coop16ServerStreamed|=town.LiveCount>0;
                coop16ServerIdleSeen|=Application.targetFrameRate==5;
                yield return null;
            }
            Coop16ServerWrite();
            var store=new Valley.Store();store.FromJson(File.ReadAllText(Coop16ServerSavePath()));
            bool back=store.Has("hour")&&Mathf.Abs(store.GetFloat("hour",-99)-Valley.Hour)<.1f;
            string alive=Coop16ServerTemp("amherst.alive");
            bool fresh=File.Exists(alive)&&(DateTime.UtcNow-File.GetLastWriteTimeUtc(alive)).TotalSeconds<15;
            int failed=0;
            void Line(bool ok,string what){if(!ok)failed++;Debug.Log((ok?"PROBE PASS server ":"PROBE FAIL server ")+what);}
            Line(coop16On&&coop16.State==Net16State.Hosting,"started");
            Line(coop16ServerStreamed,"streaming runs without a player");
            Line(coop16ServerSaved&&back,"save written and read back");
            Line(fresh,"alive file fresh");
            Line(coop16ServerIdleSeen,"idle rate reached");
            Line(coop16ServerFaults==0,"no exceptions");
            Application.Quit(failed==0?0:3);
        }
#endif
    }
}
