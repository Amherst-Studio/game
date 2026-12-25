using System;
using System.IO;
using UnityEngine;
using Amherst.Net16;
using A13=Amherst.Activities;

// Dedicated co-op server: -coop16Server. Settings from AMHERST_PORT, AMHERST_CODE,
// AMHERST_PLAYERS, AMHERST_NAME. The process hosts the session and is not a player.
// -coop16ServerProbe runs for 60 s and logs PROBE PASS or FAIL.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool coop16ServerOn,coop16ServerProbe,coop16ServerIdle,coop16ServerQuiting;
        int coop16ServerPort,coop16ServerSlots,coop16ServerStarter=-1,coop16ServerFaults,coop16ServerFrames,coop16ServerLive;
        string coop16ServerName="Amherst";
        float coop16ServerAlive,coop16ServerSave,coop16ServerLog,coop16ServerBadLog,coop16ServerQuitAt;
        float coop16ServerDtSum,coop16ServerDtWorst,coop16ServerProbeAt;
        long coop16ServerBytesIn,coop16ServerBytesOut;
        bool coop16ServerSaved,coop16ServerStreamed,coop16ServerReadBack,coop16ServerIdleSeen;
        readonly Vector2[] coop16ServerFoci=new Vector2[4];

        internal bool Coop16ServerHost=>coop16ServerOn&&coop16On&&!coop16Client;
        internal int Coop16ServerPlayers{
            get{
                int n=0;
                if(coop16==null)return 0;
                for(int id=1;id<coop16.Peers.Length;id++)if(coop16.Peers[id].Live)n++;
                return n;
            }
        }

        static string Coop16ServerEnv(string name,string fallback){
            string v=Environment.GetEnvironmentVariable(name);
            return string.IsNullOrEmpty(v)?fallback:v;
        }
        static void Coop16ServerFail(string line){
            Debug.Log(line);
            Application.Quit(64);
        }
        static string Coop16ServerShort(Net16Address a)=>(a.Ip>>24)+"."+(a.Ip>>16&255);
        static string Coop16ServerAlivePath(){
            if(Application.platform==RuntimePlatform.LinuxPlayer||Application.platform==RuntimePlatform.LinuxEditor)
                return "/tmp/amherst.alive";
            return Path.Combine(Path.GetTempPath(),"amherst.alive");
        }
        static string Coop16ServerSavePath()=>Path.Combine(Application.persistentDataPath,"amherst-world.txt");

        void Coop16ServerBoot(){
            if(!Valley.Has("-coop16Server")&&!Valley.Has("-coop16ServerProbe"))return;
            coop16ServerProbe=Valley.Has("-coop16ServerProbe");
            coop16ServerOn=true;
            Valley.ReadHeadless();
            mute=true;page=0;
            Application.runInBackground=true;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=5;
            string portText=Coop16ServerEnv("AMHERST_PORT",coop16ServerProbe?"47616":"");
            string code=Coop16ServerEnv("AMHERST_CODE","");
            string slotsText=Coop16ServerEnv("AMHERST_PLAYERS",coop16ServerProbe?"4":"");
            coop16ServerName=Net16Session.CleanName(Coop16ServerEnv("AMHERST_NAME","Amherst"));
            if(!int.TryParse(portText,out coop16ServerPort)||coop16ServerPort<1024||coop16ServerPort>65535){
                Coop16ServerFail("AMHERST server: AMHERST_PORT must be 1024 to 65535");return;
            }
            if(!int.TryParse(slotsText,out coop16ServerSlots)||coop16ServerSlots<1||coop16ServerSlots>4){
                Coop16ServerFail("AMHERST server: AMHERST_PLAYERS must be 1 to 4");return;
            }
            if(code.Length==0&&coop16ServerProbe)code="ABC234";
            code=code.Trim().ToUpperInvariant();
            if(!Net16Session.GoodCode(code)){
                Coop16ServerFail("AMHERST server: AMHERST_CODE must be six characters, A to Z and 0 to 9");return;
            }
            Application.logMessageReceived+=Coop16ServerHeard;
            Application.quitting+=Coop16ServerQuitting;
            AppDomain.CurrentDomain.ProcessExit+=Coop16ServerProcessExit;
            Coop16ServerLoad();
            coop16MyName=coop16ServerName;
            var s=Coop16Session();
            s.Dedicated=true;
            if(!s.Host(coop16ServerPort,coop16ServerName,Coop16Hash(),code,out string error)){
                Coop16ServerFail("AMHERST server: could not host: "+error);return;
            }
            Coop16Begin(false);
            coop16ServerStarter=-1;
            for(int k=0;k<coop16Carrier.Length;k++)coop16Carrier[k]=-1;
            Coop16ServerHide();
            Coop16ServerIdleSet(true);
            Debug.Log($"AMHERST server start port {coop16ServerPort} players {coop16ServerSlots} name {coop16ServerName}");
            if(coop16ServerProbe){coop16ServerProbeAt=Time.realtimeSinceStartup+60;StartCoroutine(Coop16ServerProbeRun());}
        }

        void Coop16ServerHeard(string text,string stack,LogType type){
            if(type==LogType.Exception)coop16ServerFaults++;
        }
        void Coop16ServerProcessExit(object sender,EventArgs e){coop16ServerQuiting=true;}
        void Coop16ServerQuitting(){Coop16ServerStop(false);}

        void Coop16ServerHide(){
            walking=true;speed=0;cruise=false;
            ParkPhysics();
            if(car)car.gameObject.SetActive(false);
            if(walker)walker.gameObject.SetActive(false);
            street13Stars=0;street13Heat=0;street13Outcome=0;
        }

        int Coop16ServerFirst(){
            for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(g!=null&&g.here&&g.heard)return id;
            }
            return -1;
        }
        internal bool Coop16ServerRead(int id,out Vector2 map){
            map=default;
            if(id<=0||id>=coop16Guests.Length)return false;
            var g=coop16Guests[id];
            if(g==null||!g.here||!g.heard)return false;
            map=g.map;return true;
        }

        void Coop16ServerIdleSet(bool idle){
            coop16ServerIdle=idle;
            frozenTraffic=idle;
            if(dayReady)dayRate=idle||Valley.Testing?0:HoursPerSecond;
            Application.targetFrameRate=idle?5:30;
        }

        void Coop16ServerCentre(){
            int n=0,first=Coop16ServerFirst();
            for(int id=1;id<coop16Guests.Length&&n<coop16ServerFoci.Length;id++){
                if(!Coop16ServerRead(id,out var map))continue;
                coop16ServerFoci[n++]=map;
            }
            town.streamFocusCount=n;
            for(int i=0;i<n;i++)town.streamFoci[i]=coop16ServerFoci[i];
            if(first>0){
                var g=coop16Guests[first];
                player=parked=g.map;heading=parkedHeading=g.heading;
                walking=(g.flags&F16Walking)!=0;
                Valley.CamPos=data.World(g.map,2);Valley.PlayerMap=g.map;
            }
            coop16ServerLive=n;
            Coop16ServerIdleSet(n==0);
        }

        void Coop16ServerFrame(float dt,float elapsed){
            if(!coop16ServerOn)return;
            if(coop16ServerQuiting){Coop16ServerStop(true);return;}
            coop16ServerFrames++;
            coop16ServerDtSum+=elapsed;if(elapsed>coop16ServerDtWorst)coop16ServerDtWorst=elapsed;
            Coop16ServerCentre();
            coop16ServerAlive-=Time.unscaledDeltaTime;
            if(coop16ServerAlive<=0){coop16ServerAlive=5;Coop16ServerTouch();}
            if(!coop16ServerIdle){
                coop16ServerSave-=Time.unscaledDeltaTime;
                if(coop16ServerSave<=0){coop16ServerSave=60;Coop16ServerWrite();}
            }else if(!coop16ServerSaved){coop16ServerSave-=Time.unscaledDeltaTime;if(coop16ServerSave<=0){coop16ServerSave=60;Coop16ServerWrite();}}
            coop16ServerLog-=Time.unscaledDeltaTime;
            if(coop16ServerLog<=0){coop16ServerLog=60;Coop16ServerMinute();}
            if(coop16!=null){
                long inn=0,outt=0;
                foreach(var p in coop16.Peers)if(p.Live&&p.Id!=0){inn+=p.BytesIn;outt+=p.BytesOut;}
                coop16ServerBytesIn=inn;coop16ServerBytesOut=outt;
            }
        }

        void Coop16ServerTouch(){
            string path=Coop16ServerAlivePath();
            string dir=Path.GetDirectoryName(path);
            if(!string.IsNullOrEmpty(dir)&&!Directory.Exists(dir))Directory.CreateDirectory(dir);
            File.WriteAllText(path,DateTime.UtcNow.Ticks.ToString());
        }

        void Coop16ServerMinute(){
            float mean=coop16ServerFrames>0?coop16ServerDtSum/coop16ServerFrames*1000:0;
            float worst=coop16ServerDtWorst*1000;
            long mem=GC.GetTotalMemory(false)/1024;
            float span=60;
            float inn=0,outt=0;
            if(coop16!=null){
                long nowIn=0,nowOut=0;
                foreach(var p in coop16.Peers)if(p.Id!=0){nowIn+=p.BytesIn;nowOut+=p.BytesOut;}
                inn=(nowIn-coop16ServerBytesIn)/span/1000f;outt=(nowOut-coop16ServerBytesOut)/span/1000f;
                coop16ServerBytesIn=nowIn;coop16ServerBytesOut=nowOut;
            }
            Debug.Log($"AMHERST server players {Coop16ServerPlayers} frame {mean:F1}/{worst:F1} ms memory {mem} kB net {inn:F1}/{outt:F1} kB/s");
            coop16ServerFrames=0;coop16ServerDtSum=coop16ServerDtWorst=0;
            if(coop16ServerIdle&&Application.targetFrameRate==5)coop16ServerIdleSeen=true;
        }

        internal void Coop16ServerBad(int from){
            if(Time.unscaledTime>=coop16ServerBadLog){
                coop16ServerBadLog=Time.unscaledTime+60;
                string who="a stranger";
                if(coop16!=null&&from>=0&&from<coop16.Peers.Length)who=Coop16ServerShort(coop16.Peers[from].Address);
                Debug.Log("AMHERST server bad packets from "+who);
            }
        }

        internal void Coop16ServerJoined(int id){
            var peer=coop16.Peers[id];
            Debug.Log($"AMHERST server join {peer.Name} {Coop16ServerShort(peer.Address)}");
            if(Coop16ServerPlayers>coop16ServerSlots){
                Debug.Log($"AMHERST server kick {peer.Name} {Coop16ServerShort(peer.Address)}");
                coop16.Kick(id);
            }
        }
        internal void Coop16ServerLeft(int id,Net16Reason why){
            var g=coop16Guests[id];
            string name=g!=null&&g.name.Length>0?g.name:"A player";
            string at=coop16!=null&&id<coop16.Peers.Length?Coop16ServerShort(coop16.Peers[id].Address):"0.0";
            if(why==Net16Reason.Kicked)Debug.Log($"AMHERST server kick {name} {at}");
            else Debug.Log($"AMHERST server leave {name} {at}");
            if(coop16ServerStarter==id)coop16ServerStarter=-1;
        }

        internal void Coop16ServerMissionStart(int i){
            if(missions13Book==null||i<0||i>=missions13Book.Activities.Length)return;
            var a=missions13Book.Activities[i];
            Debug.Log("AMHERST server mission started "+a.Texts[a.Title]);
        }
        internal void Coop16ServerMissionDone(int i){
            if(missions13Book==null||i<0||i>=missions13Book.Activities.Length)return;
            var a=missions13Book.Activities[i];
            Debug.Log("AMHERST server mission finished "+a.Texts[a.Title]);
        }

        string Coop16ServerPack(){
            var store=new Valley.Store();
            store.SetFloat("hour",Valley.Hour);
            store.SetInt("weather",weather);
            store.SetInt("day",missions13Day);
            store.SetBool("clear",clearDay);
            if(missions13!=null)store.SetString("missions",missions13.Save());
            return store.ToJson();
        }
        void Coop16ServerWrite(){
            string path=Coop16ServerSavePath(),tmp=path+".tmp",text=Coop16ServerPack();
            string dir=Path.GetDirectoryName(path);
            if(!string.IsNullOrEmpty(dir)&&!Directory.Exists(dir))Directory.CreateDirectory(dir);
            File.WriteAllText(tmp,text);
            if(File.Exists(path))File.Delete(path);
            File.Move(tmp,path);
            coop16ServerSaved=File.Exists(path);
        }
        bool Coop16ServerApply(string text){
            if(string.IsNullOrEmpty(text))return false;
            var store=new Valley.Store();
            store.FromJson(text);
            if(!store.Has("hour"))return false;
            Valley.RequestHour(store.GetFloat("hour",Valley.Hour),true);
            weather=Mathf.Clamp(store.GetInt("weather",weather),0,3);
            rain=weather==2?1:0;clearDay=store.GetBool("clear",clearDay);
            missions13Day=store.GetInt("day",missions13Day);
            if(missions13!=null&&store.Has("missions")){
                string trouble=missions13.Load(store.GetString("missions"));
                if(trouble!=null)Debug.LogWarning("AMHERST server save: "+trouble);
            }
            return true;
        }
        void Coop16ServerLoad(){
            string path=Coop16ServerSavePath();
            if(!File.Exists(path))return;
            Coop16ServerApply(File.ReadAllText(path));
        }
        bool Coop16ServerReadBack(){
            string path=Coop16ServerSavePath();
            if(!File.Exists(path))return false;
            string text=File.ReadAllText(path);
            var store=new Valley.Store();store.FromJson(text);
            return store.Has("hour")&&store.Has("weather")&&Mathf.Abs(store.GetFloat("hour")-Valley.Hour)<2;
        }

        void Coop16ServerStop(bool quit){
            if(!coop16ServerOn)return;
            Coop16ServerWrite();
            if(coop16!=null){
                var w=Coop16Begin16(C16Event);w.Byte((int)A13.EventKind.Message);Coop16Text(w,"The server is stopping");
                Coop16Send(w);
                coop16.Flush();
            }
            Coop16Stop();
            coop16ServerOn=false;
            if(quit){
                if(coop16ServerQuitAt<=0)coop16ServerQuitAt=Time.realtimeSinceStartup+10;
                Application.Quit(0);
            }
        }

        System.Collections.IEnumerator Coop16ServerProbeRun(){
            float end=Time.realtimeSinceStartup+60;
            bool started=false;
            while(Time.realtimeSinceStartup<end){
                started|=coop16On&&coop16!=null&&coop16.State==Net16State.Hosting;
                if(town!=null&&town.LiveCount>0)coop16ServerStreamed=true;
                if(coop16ServerIdle&&Application.targetFrameRate==5)coop16ServerIdleSeen=true;
                yield return null;
            }
            Coop16ServerWrite();
            coop16ServerReadBack=Coop16ServerReadBack();
            bool alive=false;
            string path=Coop16ServerAlivePath();
            if(File.Exists(path))alive=(DateTime.UtcNow-File.GetLastWriteTimeUtc(path)).TotalSeconds<15;
            Coop16ServerProbeLine(started,"started");
            Coop16ServerProbeLine(coop16ServerFaults==0,"no exceptions");
            Coop16ServerProbeLine(coop16ServerStreamed,"streaming runs without a player");
            Coop16ServerProbeLine(coop16ServerSaved&&coop16ServerReadBack,"save written and read back");
            Coop16ServerProbeLine(alive,"alive file fresh");
            Coop16ServerProbeLine(coop16ServerIdleSeen,"idle rate reached");
            Application.Quit(coop16ServerFaults==0&&started&&coop16ServerStreamed&&coop16ServerSaved&&coop16ServerReadBack&&alive&&coop16ServerIdleSeen?0:3);
        }
        static void Coop16ServerProbeLine(bool ok,string what){
            Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+what);
        }
    }
}
