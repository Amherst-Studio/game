#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;
using Stopwatch=System.Diagnostics.Stopwatch;

// -amherstTest -detail -factions28Probe [-factions28Only=1-16,41]
// pair.sh supplies -coop16Probe and the connection arguments. Run 32-40 there.
// No Time.timeScale changes. Only synchronous model tests advance game time explicitly
// (rules at 10 Hz, scripted fight/movement at 30 Hz). Network, pictures and watchdogs use wall time.
namespace Amherst
{
    public sealed partial class Talk16Host
    {
        internal string Factions28DrawnWords=>coop29Measured;
    }

    public sealed partial class Homecoming
    {
        sealed class Factions28Runner:MonoBehaviour
        {
            public void Begin(Homecoming game)=>StartCoroutine(game.Factions28Run());
        }
        // U4Open has already selected the separate test profile. Stage only the spawn
        // entry before Homecoming.Start reads it, and put its old value back at PlayStart.
        static string factions28SavedSpawn;
        static bool factions28Seeded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Factions28Seed(){
            if(!Valley.Probe("-factions28Probe")||!Valley.Testing||Coop16ServerArgs()||
                Valley.Has("-coop16Host")||Valley.Has("-coop16Join"))return;
            var selection=Factions28Selection(false);
            if(!selection[44]&&!selection[13])return;
            var c=Factions28Centre(1);
            factions28SavedSpawn=U4Save.Get(SaveKey);
            U4Save.Set(SaveKey,JsonUtility.ToJson(new Progress{x=c.x,z=c.y,layer=-1,goal=-1,mute=true}));
            factions28Seeded=true;
        }
        partial void Factions28ProbeBegin(){
            if(factions28Seeded)U4Save.Set(SaveKey,factions28SavedSpawn);
            if(Valley.Probe("-factions28Probe")&&Valley.Testing&&!coop16ServerOn)gameObject.AddComponent<Factions28Runner>().Begin(this);
        }

        static double Factions28Now=>Time.realtimeSinceStartupAsDouble;
        static Vector2 Factions28Centre(int y)=>y==0?new Vector2(-2068,4548):new Vector2(-1960,-5312);
        static Vector2 Factions28Along(int y)=>y==0?new Vector2(.848f,-.530f):new Vector2(.604f,-.797f);
        static Vector2 Factions28Across(int y)=>y==0?new Vector2(.530f,.848f):new Vector2(-.797f,-.604f);
        Faction28Mood Factions28Local(int y=0)=>factions28Mood[y,Factions28Me];
        bool factions28Pair,factions28Guest;
        string factions28Shots,factions28Result,factions28Measured,factions28Wanted;
        double factions28Deadline;
        int factions28FirstBodies=-1;
        Vector2 factions28Origin;
        float factions28Bearing,factions28Hour,factions28Quality,factions28Density;
        int factions28Weather,factions28Day,factions28Fallback;
        void Factions28Expect(bool ok,string value,string want){
            factions28Result=ok?"PASS":"FAIL";factions28Measured=value;factions28Wanted=want;
        }
        void Factions28Skip(string why,string want){
            factions28Result="SKIP";factions28Measured=why;factions28Wanted=want;
        }
        static bool[] Factions28Selection(bool pair){
            var selected=new bool[48];
            const string prefix="-factions28Only=";
            foreach(string arg in Environment.GetCommandLineArgs()){
                if(!arg.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))continue;
                foreach(string part in arg.Substring(prefix.Length).Split(',')){
                    var ends=part.Split('-');
                    if(ends.Length>2||!int.TryParse(ends[0],out int a)||!int.TryParse(ends[ends.Length-1],out int b)||a<1||b>47||b<a)
                        throw new ArgumentException("Invalid -factions28Only range "+part);
                    for(int i=a;i<=b;i++)selected[i]=true;
                }
                return selected;
            }
            for(int i=1;i<=47;i++)selected[i]=!pair||i>=32&&i<=40;
            return selected;
        }
        void Factions28Watch(){
            if(Factions28Now>=factions28Deadline)throw new TimeoutException("case deadline");
        }
        // Flatten nested iterators so every wait, including a peer barrier, is interruptible.
        bool Factions28Next(Stack<IEnumerator> stack){
            while(stack.Count>0){
                Factions28Watch();
                var top=stack.Peek();
                if(!top.MoveNext()){stack.Pop();continue;}
                if(top.Current is IEnumerator child){stack.Push(child);continue;}
                return true;
            }
            return false;
        }
        static IEnumerator Factions28Wait(float seconds){
            double until=Factions28Now+seconds;
            while(Factions28Now<until)yield return null;
        }
        IEnumerator Factions28Run(){
            double stop=Factions28Now+715;
            factions28Pair=Valley.Has("-coop16Host")||Valley.Has("-coop16Join");
            factions28Guest=Valley.Has("-coop16Join");
            var selected=Factions28Selection(factions28Pair);
            while(!ready&&Factions28Now<stop)yield return null;
            // Coop16ProbeTake leaves its own two-player script out for this probe, so the guest joins here.
            if(ready&&factions28Pair&&factions28Guest&&Valley.Has("-coop16Probe"))Coop16JoinTyped();
            testThrottle=false;mute=true;
            factions28Shots=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR")??
                Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??TestFolder;
            factions28Origin=player;factions28Bearing=heading;factions28Hour=Valley.Hour;
            factions28Weather=weather;factions28Quality=Valley.Quality;factions28Density=folkScale;
            factions28Day=missions13Day;factions28Fallback=routineFallbackDay22;
            if(factions28Seeded&&ready){
                Factions28Sky(18);
                yield return null;
                factions28FirstBodies=Factions28Count(1);
            }
            bool failed=false;
            // Cold start first, permanent fault last, disconnect last in the pair.
            var order=new List<int>{13,44};
            for(int i=1;i<=47;i++)if(i!=13&&i!=44&&i!=30&&i!=39)order.Add(i);
            order.Add(39);order.Add(30);
            foreach(int n in order){
                if(!selected[n])continue;
                factions28Measured="no result";factions28Wanted="completed check";factions28Result="FAIL";
                // 39 includes the original handshake, a disconnect, a fresh join and two yard streams.
                int limit=n switch {39=>90,14=>55,21=>115,22=>80,32 or 36 or 37=>90,33=>55,31=>45,43=>110,44=>60,12 or 16=>45,_=>30};
                factions28Deadline=Math.Min(stop,Factions28Now+limit);
                var stack=new Stack<IEnumerator>();
                bool active=(n>=32&&n<=40)==factions28Pair;
                if(!active)Factions28Skip(factions28Pair?"in pair":"solo",factions28Pair?"solo player":"pair.sh");
                else stack.Push(Factions28Case(n));
                while(stack.Count>0){
                    try{if(!Factions28Next(stack))break;}
                    catch(Exception e){Factions28Expect(false,e.GetType().Name+" "+e.Message,"complete within "+limit+"s and suite budget");break;}
                    yield return null;
                }
                if(active&&ready&&Factions28Now<stop&&n!=13){
                    try{Factions28Clean();}
                    catch(Exception e){Factions28Expect(false,"cleanup "+e.Message,"clean fixture");}
                    yield return null;
                }
                string side=factions28Pair?(factions28Guest?"guest":"host"):"solo";
                Debug.Log($"PROBE {factions28Result} Factions28 {n} {side} measured={factions28Measured.Replace('\n',' ').Replace('\r',' ')} wanted={factions28Wanted}");
                failed|=factions28Result=="FAIL";
            }
            Application.Quit(failed?3:0);
        }

        void Factions28Sky(float hour){
            Valley.Hour=hour;Valley.RequestHour(hour,true);Valley.RequestWeather(0,true);
        }
        void Factions28ClearPlayer(){
            castHeld.Clear();castTaps.Clear();page=0;Lower14();Window16Shut();ReleaseCamera();
            street13Outcome=0;street13OutcomeClock=0;Move10LimpDrop();
            StreetSetStars(0);street13Health=Street13MaxHealth;StreetWallet.RestoreCash(3000);
            Knife20Sheath();street13Bat=false;Street13FightClear();street13Combo=0;street13SinceSwing=9;
        }
        void Factions28Clean(){
            Factions28ClearPlayer();
            missions13Day=factions28Day;routineFallbackDay22=factions28Fallback;
            folkScale=factions28Density;Valley.Quality=factions28Quality;
            Valley.Hour=factions28Hour;Valley.RequestHour(factions28Hour,true);Valley.RequestWeather(factions28Weather,true);
            Teleport(factions28Seeded?new Vector2(0,500):factions28Origin,factions28Bearing);
            if(!Valley.Failed("factions28"))Factions28Fresh();
        }
        // Reset is a teleport (persistent grudges survive it). Load an empty transient save
        // too, and replace the contract's per-visit records, never the production save file.
        void Factions28Fresh(){
            Factions28Reset();
            for(int y=0;y<2;y++)for(int p=0;p<4;p++)factions28Mood[y,p]=new Faction28Mood();
            foreach(var b in factions28Bikes){b.fallen=false;b.fall=0;}
            foreach(var m in factions28Members){
                m.health=90;m.harm=m.downFor=0;m.down=m.dead=m.outOfFight=false;
                m.role=Faction28Role.None;m.arm=Faction28Arm.None;m.target=-1;
            }
            if(Factions28Host)Factions28Load(new Valley.Store());
        }
        void Factions28Foot(Vector2 at,Vector2 dir){
            if(!walking){ParkPhysics();walking=true;parked=at+Vector2.right*205;}
            player=lastPose=at;speed=gaze=pitch=0;heading=bodyAngle=yaw=Heading(dir);
        }
        int Factions28Count(int y){
            int count=0;
            foreach(var m in factions28Members)if(m.yard==y&&m.present&&m.slot>=0){
                var f=folks[m.slot];
                if(f.alive&&f.faction28==m.index+1&&f.id==0x10000+m.index)count++;
            }
            return count;
        }
        IEnumerator Factions28Place(int y,Vector2 at,float hour=18){
            Factions28Sky(hour);yield return null;
            Teleport(at,Heading(-Factions28Across(y)));
            Factions28Foot(at,-Factions28Across(y));
            for(int i=0;i<90&&(i<6||town.Queued>0);i++)yield return null;
        }
        IEnumerator Factions28Picture(string name){
            Directory.CreateDirectory(factions28Shots);
            yield return null;yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(factions28Shots,"factions28-"+name+".png"));
            yield return null;yield return null;
        }
        IEnumerator Factions28Case(int n){
            if(n>=32&&n<=40){yield return Factions28PairCase(n);yield break;}
            if(n==13){
                Directory.CreateDirectory(factions28Shots);
                ScreenCapture.CaptureScreenshot(Path.Combine(factions28Shots,"factions28-load.png"));
                yield return null;
                Factions28Expect(factions28FirstBodies>=4&&Vector2.Distance(factions28Origin,Factions28Centre(1))<1,
                    $"{factions28FirstBodies} at {factions28Origin}","the hour's crew (4 or 6) on the first frame from a yard save");
                yield break;
            }
            Factions28ClearPlayer();
            if(n!=44){Factions28Fresh();Factions28Sky(18);yield return null;}
            if(n<=11)yield return Factions28Peace(n);
            else if(n<=16)yield return Factions28Arrival(n);
            else if(n<=25)yield return Factions28Combat(n);
            else if(n<=31)yield return Factions28Progress(n);
            else yield return Factions28World(n);
        }

        // Pure rule inputs. No frame can overwrite Who between samples.
        Faction28Who Factions28Fixture(int y=0){
            Factions28Watch();
            for(int p=0;p<4;p++){
                factions28Who[p]=new Faction28Who();
                for(int j=0;j<2;j++)factions28Mood[j,p]=new Faction28Mood();
            }
            foreach(var m in factions28Members){
                m.map=Factions28Centre(m.yard)+new Vector2(m.index%6*2-5,-4);
                m.health=90;m.present=true;m.down=m.seated=m.dead=m.outOfFight=false;
            }
            var w=factions28Who[0];w.here=w.foot=true;w.health=100;w.map=Factions28Centre(y);
            return w;
        }
        void Factions28Advance(int ticks){
            for(int i=0;i<ticks;i++){if((i&63)==0)Factions28Watch();Factions28Rules(.1f);}
        }
        IEnumerator Factions28Peace(int n){
            var centre=Factions28Centre(0);
            if(n<=3){
                int bad=0,passes=0,samples=0;
                for(int y=0;y<2;y++){
                    var road=data.Snap(Factions28Centre(y));
                    for(int k=0;k<(n==3?1:n==2?20:10);k++){
                        var w=Factions28Fixture(y);
                        w.foot=k<10;w.armed=n==2;w.speed=n==3?0:w.foot?1.5f:14;
                        if(n==2)factions28Mood[y,0].grudge=3;
                        var dir=Factions28Along(y)*(k%2==0?1:-1);
                        w.vel=dir*w.speed;w.heading=Heading(dir);
                        int ticks=n==3?1200:Mathf.CeilToInt(900/w.speed);
                        for(int t=0;t<ticks;t++){
                            w.map=n==3?road:data.Snap(road+dir*(t*.1f*w.speed-45));
                            Factions28Advance(1);samples++;
                            if(!Factions28Road(w.map,y)||factions28Mood[y,0].state>Faction28State.Watching)bad++;
                        }
                        passes++;
                    }
                }
                Factions28Expect(bad==0,$"{passes} runs {bad}/{samples} invalid road/state","0 off-road or above Watching");
                yield break;
            }
            if(n==4){
                Factions28Sky(5);yield return null;
                int bad=0;
                for(int y=0;y<2;y++){
                    Factions28Fixture(y);
                    foreach(var m in factions28Members)m.present=false;
                    for(int i=0;i<600;i++){
                        Factions28Advance(1);Factions28Routine(.1f);
                        if(factions28Mood[y,0].state!=Faction28State.Unaware)bad++;
                        foreach(var m in factions28Members)if(m.yard==y&&m.present)bad++;
                    }
                }
                Factions28Expect(bad==0,$"{bad} active ticks","0 through 60s each at 05h");yield break;
            }
            var who=Factions28Fixture();var mood=Factions28Local();
            if(n==5){
                int first=-1,last=-1,fight=-1;
                for(int t=1;t<=255;t++){
                    Factions28Advance(1);
                    if(mood.state==Faction28State.First&&first<0)first=t;
                    if(mood.state==Faction28State.Last&&last<0)last=t;
                    if(mood.state==Faction28State.Hostile&&fight<0)fight=t;
                }
                Factions28Expect(Math.Abs(first-30)<=3&&Math.Abs(last-150)<=3&&Math.Abs(fight-250)<=3,
                    $"{first/10f}/{last/10f}/{fight/10f}s","3/15/25s +/-0.3");
                // Replay on screen without advancing through a render boundary with synthetic Who.
                Factions28Fresh();yield return Factions28Place(0,centre);
                Factions28Players();factions28Who[0].immune=false;
                Factions28Advance(40);yield return Factions28Picture("first");
                Factions28Advance(120);yield return Factions28Picture("last");
                yield break;
            }
            if(n==6){
                int safe=0,started=0;
                for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)for(int s=3;s<25;s++){
                    who=Factions28Fixture();mood=Factions28Local();
                    who.map=centre+new Vector2(x*13,z*12);
                    Factions28Advance(s*10+2);
                    if(mood.state!=Faction28State.First&&mood.state!=Faction28State.Last)continue;
                    started++;
                    var way=24-Math.Abs(x*13)<20-Math.Abs(z*12)?Vector2.right*x:Vector2.up*(z<0?-1:1);
                    who.vel=way*1.5f;who.speed=1.5f;who.outward=true;
                    for(int t=0;t<170&&mood.state!=Faction28State.Hostile;t++){who.map+=who.vel*.1f;Factions28Advance(1);}
                    if(mood.state==Faction28State.Calming||mood.state<=Faction28State.Watching)safe++;
                }
                Factions28Expect(safe==198,$"{started} warned {safe} safe","198 warned exits without attack");yield break;
            }
            if(n==7){
                Factions28Advance(40);float a=mood.clock;Factions28Advance(10);float b=mood.clock;
                who.outward=true;who.vel=Vector2.up*.55f;who.speed=.55f;
                for(int t=0;t<300;t++){who.map+=who.vel*.1f;Factions28Advance(1);}
                float c=mood.clock;Factions28Advance(10);
                Factions28Expect(a-b>.8f&&Mathf.Abs(b-c)<.2f&&c-mood.clock>.7f&&mood.state==Faction28State.First,
                    $"{a:F1}/{b:F1}/{c:F1}/{mood.clock:F1}","run 1s, freeze 30s, resume");yield break;
            }
            if(n==8){
                yield return Factions28Place(0,centre);
                int ok=0;
                for(int k=0;k<3;k++){
                    who=Factions28Fixture();mood=Factions28Local();Factions28Advance(130);
                    if(k==0)Raise14();else if(k==1)page=1;else window16=true;
                    Factions28Players();who=factions28Who[0];who.immune=false;
                    bool held=who.held;
                    Factions28Advance(600);
                    Lower14();page=0;window16=false;Factions28Players();factions28Who[0].immune=false;
                    Factions28Advance(1);
                    if(held&&!factions28Who[0].held&&mood.state==Faction28State.First&&mood.clock>=4.89f)ok++;
                }
                Factions28Expect(ok==3,$"{ok}/3 held and restored","phone/menu/window 60s then >=5s");yield break;
            }
            if(n==9){
                who.map=centre+Vector2.up*19;Factions28Advance(40);int bad=0;
                for(int i=0;i<200;i++){
                    who.map=centre+Vector2.up*(i/10%2==0?20.25f:19.75f);
                    Factions28Advance(1);
                    if(mood.state!=Faction28State.First&&mood.state!=Faction28State.Last)bad++;
                }
                Factions28Expect(bad==0,$"{bad} unexpected ticks","0 across 20 edge crossings");yield break;
            }
            if(n==10){
                int ok=0;
                for(int k=0;k<5;k++){
                    who=Factions28Fixture();mood=Factions28Local();
                    who.busy=k<2;who.foot=k!=1;who.immune=k==2;
                    if(k>=3){StreetSetStars(1);who.chased=k==4;}
                    Factions28Advance(k==2?150:k<2?300:40);
                    if(k<2){if(mood.state<=Faction28State.Watching)ok++;}
                    else if(k==2){
                        bool quiet=mood.state<=Faction28State.Watching;who.immune=false;Factions28Advance(32);
                        if(quiet&&mood.state==Faction28State.First)ok++;
                    }else if(k==3){if(mood.state==Faction28State.First)ok++;}
                    else{
                        Factions28Advance(240);bool quiet=mood.state<=Faction28State.First;
                        Factions28Advance(300);if(quiet&&mood.state==Faction28State.Hostile)ok++;
                    }
                }
                Factions28Expect(ok==5,$"{ok}/5 Who inputs","busy foot/passenger, 15s immunity, star, 30s chase cap");yield break;
            }
            foreach(var m in factions28Members)m.down=true;
            Factions28Advance(300);
            Factions28Expect(mood.state<=Faction28State.Watching&&mood.clock<=0,$"{mood.state} {mood.clock}","no clock with all down");
        }

        IEnumerator Factions28Arrival(int n){
            var c=Factions28Centre(0);
            if(n==12){
                int full=0;
                string seen="";
                for(int y=0;y<2;y++)foreach(int sign in new[]{-1,1}){
                    var d=Factions28Along(y)*sign;var start=Factions28Centre(y)-d*175;
                    Teleport(start,Heading(d));
                    for(float s=0;s<79;s+=14*Mathf.Min(.066f,Time.deltaTime)){
                        ProbeMove(start+d*s,Heading(d));speed=14;Pose(1);
                        HoldCamera(data.World(start+d*(s-7),3),data.World(start+d*(s+10),1),60);yield return null;
                    }
                    if(Factions28Count(y)==6)full++;
                    ReleaseCamera();
                    int here=0;for(int i=y*6;i<y*6+6;i++)if(factions28Members[i].present)here++;
                    seen+=$" [{Factions28Count(y)} bodies, {here} present, eye {Vector2.Distance(FolkEye,Factions28Centre(y)):F0} m, walking {walking}, hour {Valley.Hour:F1}]";
                }
                Factions28Expect(full==4,$"{full}/4 full approaches{seen}","6 bodies before 95m on all four");yield break;
            }
            if(n==14){
                int changes=0,pops=0;string phases="";
                for(int y=0;y<2;y++){
                    yield return Factions28Place(y,Factions28Centre(y),5);
                    Factions28Fresh();Factions28Advance(2);Factions28Routine(.1f);
                    Factions28Players();factions28Who[0].busy=true;
                    foreach(float h in new[]{18f,5f}){
                        Valley.Hour=h;
                        var visible=new bool[6];var old=new Vector2[6];
                        for(int i=0;i<6;i++){var m=factions28Members[y*6+i];visible[i]=m.present;old[i]=m.map;}
                        int before=changes;
                        for(int t=0;t<1800;t++){
                            Factions28Advance(1);Factions28Routine(.1f);
                            for(int i=0;i<6;i++){
                                var m=factions28Members[y*6+i];
                                if(visible[i]!=m.present){
                                    changes++;if(Vector2.Distance(player,m.present?m.map:old[i])<=95)pops++;
                                }
                                old[i]=m.map;visible[i]=m.present;
                            }
                        }
                        phases+=$" [yard {y} to {h}h: {changes-before}, wet {factions28Wet}]";
                    }
                }
                Factions28Expect(changes==24&&pops==0,$"{changes} transitions {pops} pops{phases}","24 transitions beyond 95m");yield break;
            }
            if(n==15){
                yield return Factions28Place(0,c);int before=Factions28Count(0);
                var clinic=Street13Nearest(street13Clinics);
                Street13Begin(1);while(street13Outcome!=0)yield return null;
                yield return Factions28Wait(1);
                int marked=0;foreach(var f in folks)if(f.alive&&f.faction28!=0)marked++;
                float distance=Vector2.Distance(player,clinic);
                Factions28Expect(before==6&&distance<100&&marked==0&&Factions28Bodies==0&&folkReady&&folkAlive>0,
                    $"before={before} clinic={distance:F0}m marked={marked} slots={Factions28Bodies} crowd={folkAlive}","clinic, 0 members, live crowd");yield break;
            }
            int visits=0,leaks=0;
            for(int i=0;i<10;i++){
                int y=i%2;Teleport(Factions28Centre(y),0);yield return null;yield return null;
                if(Factions28Count(y)==6)visits++;
                Teleport(new Vector2(0,500),0);yield return null;
                leaks+=Factions28Bodies;foreach(var f in folks)if(f.alive&&f.faction28!=0)leaks++;
            }
            Factions28Expect(visits==10&&leaks==0,$"{visits} full visits {leaks} leftovers","10 full visits, 0 leftovers");
        }

        bool Factions28Armed(int y=0){
            foreach(var m in factions28Members)if(m.yard==y&&m.arm==Faction28Arm.Pistol)return true;
            return false;
        }
        void Factions28Strike(int i,Faction28Hit hit,bool fault=true,float speedIn=9){
            Factions28Struck(i,hit,0,(factions28Members[i].map-player).normalized,speedIn,fault);
        }
        void Factions28Settle(){factions28NetImmune[Factions28Me]=0;factions28NetOutAt=-99;}
        void Factions28Trespass(){
            Factions28Settle();Factions28Players();Factions28Advance(253);
            if(Factions28Local().state!=Faction28State.Hostile)throw new InvalidOperationException("no fight after warnings");
        }
        IEnumerator Factions28Restart(int y=0){
            Factions28ClearPlayer();FolkReset();Factions28Fresh();
            Factions28Foot(Factions28Centre(y),Vector2.up);
            for(int i=0;i<12&&(i<2||Factions28Count(y)<6);i++)yield return null;
            if(Factions28Count(y)!=6)throw new InvalidOperationException("incomplete roster "+Factions28Count(y));
        }
        void Factions28Drive(Vector2 at,Vector2 dir,float velocity){
            walking=false;ProbeMove(at,Heading(dir));Pose(1);SolidShell();speed=velocity;Engage();
        }
        IEnumerator Fix127ContactDrive(Faction28Member target,bool bump){
            // Leave room for two driving poses before the normal sweep reports contact.
            float run=bump?3.15f:7.5f;
            Vector2 dir=Factions28Across(target.yard);
            float best=-1;
            for(int k=0;k<8;k++){
                var way=Direction(k*Mathf.PI*.25f);
                float gap=100;
                foreach(var other in factions28Members){
                    if(other==target||other.yard!=target.yard||!other.present)continue;
                    var delta=target.map-other.map;
                    float along=Mathf.Clamp(Vector2.Dot(delta,way),0,run+2);
                    gap=Mathf.Min(gap,(delta-way*along).sqrMagnitude);
                }
                if(gap>best){best=gap;dir=way;}
            }
            var fighter=factions28Fighters[target.index];
            float before=bump?fighter.touchAt:fighter.carAt;
            Factions28Drive(target.map-dir*run,dir,bump?1.6f:9);
            double end=Factions28Now+1.5;
            while(Factions28Now<end&&(bump?fighter.touchAt:fighter.carAt)==before)yield return null;
            // Stop before the chassis reaches the next member or repeats the bump.
            Factions28Foot(player,dir);
        }
        IEnumerator Factions28RamBike(){
            var bike=factions28Bikes[3];var dir=-Factions28Across(1);
            Factions28Drive(bike.map-dir*7,dir,10);
            double end=Factions28Now+2;
            while(!bike.fallen&&Factions28Now<end)yield return null;
        }
        IEnumerator Factions28Combat(int n){
            var c=Factions28Centre(0);
            yield return Factions28Place(0,c);
            if(Factions28Count(0)!=6)throw new InvalidOperationException("yard bodies "+Factions28Count(0));
            if(n==17){
                int ok=0;
                foreach(var hit in new[]{Faction28Hit.Fist,Faction28Hit.Bat,Faction28Hit.Knife,Faction28Hit.Bullet,Faction28Hit.Car})
                    for(int k=0;k<(hit==Faction28Hit.Car?1:2);k++){
                        yield return Factions28Restart();
                        var m=factions28Members[0];var f=folks[m.slot];
                        m.seated=k==1;f.state=m.seated?FolkState.Sitting:FolkState.Standing;
                        Factions28Foot(m.map-Vector2.up,Vector2.up);Factions28Players();
                        if(hit==Faction28Hit.Car)Factions28Strike(0,hit);
                        else if(hit==Faction28Hit.Bullet)Factions28Bullet(m.slot,false,Vector3.back);
                        else Factions28Blow(m.slot,hit,Vector2.up);
                        Factions28Advance(2);
                        if(Factions28Local().state==Faction28State.Hostile&&m.health<90)ok++;
                    }
                yield return Factions28Place(1,Factions28Centre(1));yield return Factions28RamBike();
                if(factions28Bikes[3].fallen){
                    double deadline=Factions28Now+.2;
                    while(Factions28Local(1).state!=Faction28State.Hostile&&Factions28Now<deadline)yield return null;
                    if(Factions28Local(1).state==Faction28State.Hostile)ok++;
                }
                Factions28Expect(ok==10,$"{ok}/10 hostile","10 attacks within 0.2s");yield break;
            }
            if(n==18){
                int ok=0;string detail="";
                foreach(int range in new[]{50,70,88}){
                    yield return Factions28Restart();
                    var d=Factions28Across(0);var at=c-d*range;
                    Factions28Foot(at,d);Factions28Players();
                    Factions28Shot(data.World(at,1.4f),new Vector3(d.x,0,-d.y),range);
                    bool cover=false,shot=false,hostile=false;
                    var gun=factions28Members[2];byte shots=gun.blow;
                    for(float t=0;t<6;t+=Time.deltaTime){
                        yield return null;
                        hostile|=Factions28Local().state==Faction28State.Hostile;
                        foreach(var m in factions28Members)if(m.yard==0&&m.role==Faction28Role.Cover&&
                            Vector2.Distance(m.goal,m.map)<1&&t<=4)cover=true;
                        shot|=gun.arm==Faction28Arm.Pistol&&gun.blow!=shots;
                    }
                    if(cover&&shot&&hostile)ok++;
                    detail+=$" {range}m hostile={hostile} cover={cover} fire={shot} role={gun.role} scatter={factions28Brawls[0].scatter} dist={Vector2.Distance(gun.map,player):F1} blocked={!Guns27Sight(Guns27Chest(gun.map,1),Guns27Chest(player,1))}";
                }
                Factions28Expect(ok==3,$"{ok}/3 hostile, covered and fired{detail}","50/70/88m cover by 4s and return fire");yield break;
            }
            if(n==19){
                int ok=0;
                for(int k=0;k<4;k++){
                    yield return Factions28Restart();
                    var m=factions28Members[0];var before=Factions28Local().state;
                    var dir=Vector2.up;
                    Factions28Drive(m.map-dir*2,dir,k==2?0:k==3?1:7);
                    Factions28Players();
                    if(k<2){
                        Factions28Nudged(k==0?street13Cops[0].body:crash8Cars[0].body);
                        Factions28Car(m.slot,chassis,7);
                    }else if(k==2)Factions28Car(m.slot,chassis,0);
                    else Factions28Bump(m.slot,chassis,Vector3.forward,1);
                    Factions28Advance(2);
                    if(Factions28Local().state==before&&Factions28Local().grudge==0)ok++;
                }
                Factions28Expect(ok==4,$"{ok}/4 unchanged","police, push, stationary, slow bump unchanged");yield break;
            }
            if(n==21){yield return Factions28Bands();yield break;}
            if(n==22){
                Factions28Drive(c,Vector2.up,0);Factions28Players();
                // The crew rotates places. Approach the person in the open aisle, away from the chairs and fire.
                var aisle=c-Factions28Across(0)*3.5f;
                var target=factions28Members[0];
                for(int i=1;i<6;i++)
                    if((factions28Members[i].map-aisle).sqrMagnitude<(target.map-aisle).sqrMagnitude)target=factions28Members[i];
                for(int i=0,hits=0;hits<2;i++){
                    if(i==target.index||Factions28FightGun(i))continue;
                    Factions28Strike(i,Faction28Hit.Car);hits++;
                }
                bool gun=false,pulled=false,aside=false;
                float stopped=0;var start=target.map;
                var dir=(start-c).normalized;Factions28Drive(start-dir*6,dir,4);
                for(float t=0;t<60;t+=Mathf.Min(.1f,Time.deltaTime)){
                    if(t<1.2f)aside|=Mathf.Abs(Vector2.Dot(target.map-start,new Vector2(dir.y,-dir.x)))>.5f;
                    if(t>=1.2f&&!walking)castHeld.Add(Actions.Legacy(Cmd.JumpBrake));
                    stopped=Mathf.Max(stopped,factions28FightStand[Factions28Me]);
                    gun|=Factions28Armed();pulled|=walking&&street13Outcome==0;
                    street13Health=Street13MaxHealth;yield return null;
                }
                Factions28Expect(gun&&pulled&&aside,$"sidestep={aside} pull={pulled} gun={gun} stopped={stopped:F1}s","all true over 60s");yield break;
            }
            if(n==23){
                int clean=0;
                foreach(var hit in new[]{Faction28Hit.Fist,Faction28Hit.Car,Faction28Hit.Bullet}){
                    yield return Factions28Restart();Factions28Trespass();
                    Guns27Person(player+Vector2.right*5,false);
                    var m=factions28Members[0];
                    for(int i=0;i<10&&!m.down&&!m.dead&&m.health>0;i++)Factions28Strike(0,hit);
                    yield return Factions28Wait(1);
                    if(StreetStars==0&&(m.down||m.dead||m.health<=0))clean++;
                }
                yield return Factions28Restart();Guns27Person(player+Vector2.right*5,false);
                Factions28Strike(0,Faction28Hit.Car);yield return Factions28Wait(9);
                Factions28Expect(clean==3&&StreetStars>0,$"{clean} clean witness stars={StreetStars}","3 clean defences and witnessed attack >0 stars");yield break;
            }
            if(n==24){
                for(int i=0;i<4;i++)Factions28Strike(i,Faction28Hit.Car);
                var member=factions28Members[0];int peak=0;float rise=-1;    // until the rise starts; it takes 3 s more
                for(float t=0;t<19;t+=Mathf.Min(.1f,Time.deltaTime)){
                    int down=0;foreach(var m in factions28Members)if(m.yard==0&&m.down)down++;
                    peak=Math.Max(peak,down);
                    var lying=member.slot>=0?folks[member.slot].rag:null;
                    if(rise<0&&(!member.down||lying!=null&&lying.rising))rise=t;
                    street13Health=Street13MaxHealth;
                    yield return null;
                }
                bool up=member.slot>=0&&folks[member.slot].rag==null&&!folks[member.slot].hurt&&member.outOfFight&&!member.down;
                Factions28Expect(peak==3&&rise>=11&&rise<=13&&up,$"peak={peak} rise={rise:F2} recovered={up} slot={member.slot} down={member.down} out={member.outOfFight} rag={member.slot>=0&&folks[member.slot].rag!=null} hurt={member.slot>=0&&folks[member.slot].hurt}","3 max, lying 11-13s, then standing and out of the fight");yield break;
            }
            Factions28Trespass();
            if(n==25){
                bool pistol=false;
                for(int i=0;i<60;i++){pistol|=Factions28Armed();yield return null;}
                var member=factions28Members[0];Factions28Foot(member.map-Vector2.up,Vector2.up);
                Factions28Strike(0,Faction28Hit.Fist);byte swing=member.swing;
                Guns27Cop(0,player+Vector2.right*12);yield return Factions28Wait(2.9f);
                bool returned=member.swing!=swing;
                yield return Factions28Restart();Guns27Cop(0,player+Vector2.right*12);
                Factions28Settle();Factions28Players();Factions28Advance(260);
                bool blocked=Factions28Local().state!=Faction28State.Hostile;
                Factions28Expect(!pistol&&returned&&blocked,$"pistol={pistol} defended={returned} blocked={blocked}","false/true/true");yield break;
            }
            yield return Factions28Picture("fight");
            float[] close=new float[36];float longest=0;int peakAttack=0,peakGun=0,road=0;
            for(float t=0;t<12;t+=Mathf.Min(.1f,Time.deltaTime)){
                int attack=0,gun=0;
                for(int i=0;i<6;i++){
                    var m=factions28Members[i];if(!m.present)continue;
                    if(m.role==Faction28Role.Attack)attack++;
                    if(m.role==Faction28Role.Pistol||m.arm==Faction28Arm.Pistol)gun++;
                    if(Factions28Road(m.map,0))road++;
                    for(int j=0;j<i;j++){
                        int index=i*6+j;
                        close[index]=Vector2.Distance(m.map,factions28Members[j].map)<.6f?close[index]+Time.deltaTime:0;
                        longest=Mathf.Max(longest,close[index]);
                    }
                }
                peakAttack=Math.Max(attack,peakAttack);peakGun=Math.Max(gun,peakGun);yield return null;
            }
            Factions28Expect(peakAttack>0&&peakAttack<=3&&peakGun<=1&&longest<=1&&road==0,
                $"attack={peakAttack} pistol={peakGun} close={longest:F2}s road={road}","1-3 / <=1 / <=1s / 0");
        }

        // factions28-starts begin
        // Keep the same twenty views and lineups across machines and frame rates.
        static readonly Vector2[] starts38={new(0,-3.5f),new(4.8f,-2),new(7.2f,-2),new(-6,3.9f),new(-6,2.1f),new(11,1)};
        float Lineup38(int seed){
            var random=new System.Random(seed*7919+13);
            float view=(float)random.NextDouble()*6.283f;
            int[] order={0,1,2,3,4,5};
            for(int k=5;k>0;k--){int j=random.Next(k+1);(order[k],order[j])=(order[j],order[k]);}
            for(int i=0;i<6;i++){
                var m=factions28Members[i];
                var ab=starts38[order[i]]+new Vector2((float)random.NextDouble()-.5f,(float)random.NextDouble()-.5f);
                m.map=m.goal=Factions28FightAt(0,ab);
                m.hurt=0;m.seated=m.onFoot=false;
                factions28Side[i]=(i&1)==0?1:-1;
                if(m.slot>=0)folks[m.slot].map=m.map;
            }
            return view;
        }
        // factions28-starts end
        IEnumerator Factions28Bands(){
            int[] wins=new int[4];int five=0,batKOs=0,fistKOs=0;
            const float dt=1f/30;
            var road=data.Snap(Factions28Centre(0));
            for(int mode=0;mode<4;mode++)for(int run=0;run<20;run++){
                yield return Factions28Restart();
                if(mode==1)Arms29Give(2,0);
                Arms29Draw(mode==1?2:0);
                Factions28Trespass();
                factions28FightNow=0;
                bodyAngle=heading=Lineup38(run*4+mode);
                var prior=lens.transform.rotation;
                lens.transform.rotation=Quaternion.Euler(0,180-heading*Mathf.Rad2Deg,0);
                bool joined=false,hit=false;
                float stagger=0;
                for(int frame=0;frame<3600;frame++){
                    if(frame%30==0)Factions28Watch();
                    int active=0,beaten=0;float near=float.MaxValue;Vector2 aim=default;
                    for(int i=0;i<6;i++){
                        var m=factions28Members[i];
                        if(m.outOfFight){beaten++;continue;}
                        if(m.target!=0||m.down)continue;
                        active++;var v=m.map-player;if(v.sqrMagnitude<near){near=v.sqrMagnitude;aim=v;}
                    }
                    joined|=active==5;
                    hit|=street13Health<Street13MaxHealth;
                    if(street13Health<=0||street13Outcome!=0)break;
                    if(mode<2&&beaten>=4){wins[mode]++;break;}
                    if(mode==2&&hit){
                        Factions28Foot(Vector2.MoveTowards(player,road,5*dt),road-player);
                        if(Factions28Road(player,0)){wins[2]++;break;}
                    }
                    if(mode==3&&frame>=300&&hit){wins[3]++;break;}
                    // Match PlayTick. Move10 is off here, so time its recovery on the script clock.
                    float before=street13Health;
                    Factions28Tick(dt);
                    stagger=street13Health<before?.26f:stagger-dt;
                    if(mode<2&&near<Arms29Reach*Arms29Reach){bodyAngle=heading=Heading(aim);if(stagger<=0)castTaps.Add(Key.Z);}
                    Arms29ChooseTick(dt);
                    if(arms29Held!=(mode==1?2:0))throw new InvalidOperationException("unexpected weapon "+arms29Held+" in mode "+mode);
                    Street13FightTick(dt);castTaps.Clear();
                }
                lens.transform.rotation=prior;
                if(joined)five++;
                if(mode<2)for(int i=0;i<6;i++)if(factions28Members[i].outOfFight){
                    if(mode==1)batKOs++;else fistKOs++;
                }
            }
            Factions28Expect(five==80&&wins[0]>=5&&wins[0]<=9&&wins[1]>=9&&wins[1]<=15&&wins[2]>=19&&wins[3]==20,
                $"five={five} wins={string.Join("/",wins)} out={fistKOs}/{batKOs}","80 five-member fights, fists 5-9 bat 9-15 escape >=19 survive 10s 20");
        }

        void Factions28Edge(){
            var at=Factions28Centre(0)+Vector2.down*21;
            Factions28Foot(at,Vector2.up);
            var lead=factions28Members[0];lead.map=at+Vector2.up*3;
            if(lead.slot>=0)folks[lead.slot].map=lead.map;
            Factions28Players();factions28Who[0].immune=false;Factions28Advance(2);
        }
        IEnumerator Factions28Progress(int n){
            if(n==26||n==27){
                Factions28Fixture();var mood=Factions28Local();
                if(n==27){
                    mood.grudge=3;int last=0,first=0;
                    for(int i=0;i<130;i++){
                        Factions28Advance(1);if(mood.state==Faction28State.Last)last++;
                        if(mood.state==Faction28State.First)first++;
                    }
                    Factions28Expect(first==0&&Math.Abs(last-100)<=2&&mood.state==Faction28State.Hostile,
                        $"first={first} last={last*.1f:F1}s state={mood.state}","no First, Last 10s then Hostile");yield break;
                }
                Factions28Provoke(0,0,true,3);int rise=mood.grudge;
                Factions28FightOver(0,0,false);factions28Who[0].map+=Vector2.right*300;
                var save=new Valley.Store();Factions28Save(save);
                var copy=new Valley.Store();copy.FromJson(save.ToJson());
                mood.grudge=0;Factions28Load(copy);int loaded=Factions28Local().grudge;
                Factions28Advance(4790);int before=Factions28Local().grudge;
                Factions28Advance(12);int after=Factions28Local().grudge;
                Factions28Expect(rise==1&&loaded==1&&before==1&&after==0,$"{rise}/{loaded}/{before}/{after}","attack/load/479s/480s = 1/1/1/0");yield break;
            }
            yield return Factions28Place(0,Factions28Centre(0));
            if(n==28){
                int ok=0;var costs=new List<int>();
                for(int tier=1;tier<=4;tier++){
                    yield return Factions28Restart();Factions28Edge();
                    var mood=Factions28Local();int cash=StreetCash;
                    if(tier==4){
                        Factions28Knocked(1,0,true);Factions28Ask(2);
                        if(!mood.blood||mood.grudge!=3||StreetCash!=cash)continue;
                        missions13Day++;routineFallbackDay22++;Factions28Advance(2);
                    }else mood.grudge=tier;
                    Factions28Ask(2);int paid=cash-StreetCash;costs.Add(paid);
                    Factions28Ask(2);
                    if(paid==new[]{0,60,120,240,500}[tier]&&cash-StreetCash==paid&&mood.grudge==Math.Min(3,tier)-1)ok++;
                }
                Factions28Expect(ok==4,$"costs={string.Join("/",costs)} accepted={ok}","60/120/240/500 once, blood next day only");yield break;
            }
            if(n==29){
                Factions28Edge();Factions28Ask(0);var mood=Factions28Local();
                float start=mood.welcome;factions28Who[0].map=Factions28Centre(0);
                Factions28Advance(1790);float left=mood.welcome;bool safe=mood.state<=Faction28State.Watching;
                Factions28Advance(12);Factions28Edge();Factions28Ask(0);
                Factions28Expect(Mathf.Abs(start-180)<.2f&&left>0&&safe&&mood.welcome<=0,
                    $"start={start} left={left:F1} safe={safe} repeat={mood.welcome}","180s safe, once per day");yield break;
            }
            if(n==30){
                int before=Factions28Bodies;
                try{throw new InvalidOperationException("deliberate P4 fault");}
                catch(Exception e){Factions28Fault(e);}
                yield return Factions28Wait(1);
                bool live=On(Valley.Sys.Folk)&&On(Valley.Sys.Play)&&street13On&&folkReady;
                foreach(var f in folks)if(f.alive&&f.faction28!=0)live=false;
                Factions28Expect(before>0&&Valley.Failed("factions28")&&Factions28Bodies==0&&live,
                    $"disabled={Valley.Failed("factions28")} slots={before}->{Factions28Bodies} live={live}","only factions disabled, 0 slots");yield break;
            }
            var pack=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"Activities","factions28.json")));
            var talk=Talk16Host.Instance;
            if(talk==null||talk.Loaded22==null){Factions28Skip("Talk22 unavailable","running Talk22");yield break;}
            int eligible=0,drawn=0,total=0;
            for(int y=0;y<2;y++){
                if(y==1)yield return Factions28Place(y,Factions28Centre(y));
                var book=(Newtonsoft.Json.Linq.JObject)pack[y==0?"overdues":"gravel"];
                var lead=factions28Members[y*6];
                foreach(var group in book.Properties()){
                    var entries=(Newtonsoft.Json.Linq.JArray)group.Value;
                    for(int i=0;i<entries.Count;i++){
                        total++;
                        string raw=(string)entries[i];
                        int end=raw.IndexOf('|');
                        string words=Factions28Line(y,(byte)Array.IndexOf(factions28Situations,group.Name),(byte)i);
                        if(words==null||words.Length!=(end<0?raw.Length:end)||!raw.StartsWith(words,StringComparison.Ordinal))continue;
                        if(!Factions28TryLine(lead,group.Name,raw,words,entries.Count))continue;
                        eligible++;
                        HoldCamera(data.World(lead.map+Vector2.up*4,1.6f),data.World(lead.map,1.45f),48);
                        int start=Time.frameCount;
                        for(int t=0;t<10;t++){
                            yield return null;
                            if(!Factions28Bubble(out _,out string line,out float alpha)||alpha<=0||line!=words)continue;
                            if(talk.LastDrawnFrame<start||talk.LastDrawnFrame<Time.frameCount-1||talk.Factions28DrawnWords!=words)continue;
                            var rect=talk.LastDrawnRect;
                            if(rect.width>0&&rect.height>0&&rect.xMin>=0&&rect.yMin>=0&&rect.xMax<=talk.LastCanvasW&&rect.yMax<=talk.LastCanvasH){
                                drawn++;break;
                            }
                        }
                    }
                }
            }
            Factions28Expect(total==200&&eligible==total&&drawn==total,$"eligible={eligible}/{total} drawn={drawn}","all lines eligible and drawn by Talk22");
        }

        // Give the real selector a matching audience and sample its clock before the next frame.
        bool Factions28TryLine(Faction28Member lead,string group,string raw,string words,int count){
            var who=factions28Who[0];var bike=factions28Bikes[0];var other=factions28Members[lead.index+1];
            bool foot=who.foot,sit=lead.seated,also=other.seated;
            var at=bike.map;float hour=Valley.Hour;int weather=Valley.Weather,tick=factions28Tickno;
            int y=lead.yard;
            try{
                Valley.Hour=raw.Contains("|day")?13:18;
                Valley.Weather=raw.Contains("|rain")?2:0;
                who.foot=!raw.Contains("|car");
                if(raw.Contains("|bike"))bike.map=lead.map+Vector2.right*2;
                if(raw.Contains("|sit"))lead.seated=other.seated=true;
                for(int k=0;k<count;k++){
                    Array.Clear(factions28Recent,y*6,6);
                    factions28RecentAt[y]=0;factions28Tickno=tick+k;factions28Said=null;
                    Factions28Say(lead.index,group);
                    if(factions28Said==words)return true;
                }
                return false;
            }finally{
                factions28Tickno=tick;Valley.Hour=hour;Valley.Weather=weather;
                who.foot=foot;bike.map=at;lead.seated=sit;other.seated=also;
            }
        }

        // Use Coop16's reliable probe channel. Stable stage numbers also allow recovery
        // after one side times out. The guest owns actions, the host reads its guest mood.
        IEnumerator Factions28Sync(int stage){
            double resend=0;
            while(coop16PeerStage<stage){
                if(!coop16On)throw new InvalidOperationException("peer disconnected");
                if(Factions28Now>=resend){Coop16Reached(stage);resend=Factions28Now+.3;}
                yield return null;
            }
            Coop16Reached(stage);
            if(coop16PeerStage>stage+2)throw new InvalidOperationException("peer passed stage "+stage);
        }
        IEnumerator Factions28PairCase(int n){
            bool guest=factions28Guest,duo=coop16Duo>0;
            int stage=(n==39?41:n)*5;
            if(n==37&&!duo){Factions28Skip("pair.sh has one guest and a listen host","dedicated server and two -coop16Duo guests");yield break;}
            if(duo&&n!=37){Factions28Skip("dedicated duo","listen host and guest");yield break;}
            double retry=0;
            while(!coop16On||duo&&Coop16Other()==0||!coop16Guests[Coop16Other()].heard){
                if(guest&&coop16==null&&Factions28Now>=retry){Coop16JoinTyped();retry=Factions28Now+2;}
                yield return null;
            }
            Factions28ClearPlayer();Factions28Fresh();
            int y=n==34?1:0;
            var c=Factions28Centre(y);var road=data.Snap(c);
            if(!guest)Factions28Sky(18);
            yield return Factions28Sync(stage);
            var at=guest?c:n==36?c+Vector2.right*2000:road;
            Teleport(at,0);Factions28Foot(at,-Factions28Across(y));
            yield return Factions28Wait(1.5f);
            yield return Factions28Sync(stage+1);
            int who=guest?Factions28Me:Coop16Other();
            var mood=factions28Mood[y,who];
            var m=factions28Members[y*6+(n==38?1:0)];
            if(n==32||n==36||n==37||n==33){
                bool warned=false,last=false,hostile=false,damaged=false,hostSafe=true;
                bool full=guest?Factions28Count(y)==6:Array.TrueForAll(factions28Members,a=>a.yard!=y||a.present);
                double end=Factions28Now+(n==33?29:46);
                while(Factions28Now<end){
                    warned|=mood.state==Faction28State.First;last|=mood.state==Faction28State.Last;
                    hostile|=mood.state==Faction28State.Hostile;
                    if(!guest){
                        hostSafe&=Factions28Local().state<=Faction28State.Watching&&street13Health==Street13MaxHealth;
                        if(n==32)hostSafe&=Factions28Road(player,0);
                        if(n==36)hostSafe&=Vector2.Distance(player,c)>=1990;
                    }
                    damaged|=guest?street13Health<Street13MaxHealth:factions28Who[who].health<Street13MaxHealth;
                    if(n==33?warned:damaged&&hostile)break;
                    yield return null;
                }
                yield return Factions28Sync(stage+2);
                if(n==33){
                    float drift=0;int held=0;
                    for(int k=0;k<2;k++){
                        if(guest){if(k==0)Raise14();else page=1;}
                        yield return Factions28Wait(.7f);
                        float clock=mood.clock;
                        if(guest?(k==0?up14:page!=0):factions28Who[who].held)held++;
                        yield return Factions28Wait(3);
                        drift+=Math.Abs(mood.clock-clock);
                        if(guest){Lower14();page=0;}
                    }
                    Factions28Expect(warned&&held==2&&drift<.3f&&mood.state==Faction28State.First,
                        $"held={held} drift={drift:F2} state={mood.state}","2 holds, <0.3s drift during First");
                }else{
                    bool ended=true;
                    if(n!=32){
                        if(guest)Factions28Foot(c+Vector2.right*85,Vector2.right);
                        yield return Factions28Wait(13.5f);
                        ended=mood.state<=Faction28State.Watching||mood.state==Faction28State.Calming;
                    }
                    bool same=true;
                    if(duo){
                        // C16Hattie is a pair of floats relayed to the other guest by the dedicated server.
                        coop16PassengerHeard=false;
                        yield return Factions28Sync(stage+3);
                        int mask=0;float checksum=0;
                        for(int i=0;i<6;i++){
                            var a=factions28Members[i];if(a.present)mask|=1<<i;
                            checksum+=(a.map-c).magnitude;
                        }
                        var w=Coop16Begin16(C16Probe);w.Byte(C16Hattie);w.F32(mask);w.F32(checksum);Coop16Send(w);
                        yield return Factions28Wait(.5f);
                        same=coop16PassengerHeard&&mask==63&&coop16PassengerAt.x==mask&&Math.Abs(checksum-coop16PassengerAt.y)<3;
                    }
                    Factions28Expect(full&&warned&&last&&hostile&&damaged&&hostSafe&&ended&&same,
                        $"full={full} first={warned} last={last} hostile={hostile} hurt={damaged} hostSafe={hostSafe} end={ended} agree={same}",
                        "full yard, both warnings and guest hit, host safe, withdraw for distant/duo");
                }
            }else if(n==39){
                if(guest){Factions28Foot(m.map-Vector2.up,Vector2.up);yield return Factions28Wait(.35f);Factions28Blow(m.slot,Faction28Hit.Fist,Vector2.up);}
                yield return Factions28Wait(1);
                bool fighting=mood.state==Faction28State.Hostile&&mood.grudge>0;
                byte generation=coop16Gen[who];
                yield return Factions28Sync(stage+2);
                if(guest){Coop16Stop();yield return Factions28Wait(2);Coop16JoinTyped();while(!coop16On)yield return null;
                    Teleport(c,0);Factions28Foot(c,Vector2.up);yield return Factions28Wait(1);}
                else while(coop16Gen[who]==generation||!coop16Guests[who].heard)yield return null;
                who=guest?Factions28Me:Coop16Other();
                if(guest)while(factions28NetHeard[y]<=0)yield return null;
                yield return Factions28Sync(stage+3);
                mood=factions28Mood[y,who];
                bool released=guest||!factions28Brawls[y].on&&!Array.Exists(factions28Members,a=>a.target==who);
                Factions28Expect(fighting&&released&&mood.grudge==0&&mood.state!=Faction28State.Hostile,
                    $"fight={fighting} grudge={mood.grudge} state={mood.state}","fight before leave, no fight/grudge on rejoin");
            }else if(n==34){
                int changed=0,duplicates=0;var took=(int[])factions28Accepted.Clone();
                // The bike first: after the blows the yard is up and somebody stands in the way of the car.
                if(guest){
                    yield return Factions28RamBike();
                    Factions28Foot(player,Direction(heading));
                }
                yield return Factions28Sync(stage+2);
                // The host's answer may come after the next blow on a slow line, so count when all are in.
                var hurt=new byte[5];
                for(int k=0;k<5;k++)hurt[k]=factions28Members[6+k].hurt;
                for(int k=0;k<5;k++){
                    var a=factions28Members[6+k];
                    if(guest){
                        int row=k==1?2:k==2?1:0;
                        if(row>0)Arms29Bit(row,true);
                        arms29Held=row;
                        if(k<3){
                            Factions28Foot(a.map-Vector2.up,Vector2.up);
                            yield return Factions28Wait(.4f);
                            Factions28Blow(a.slot,new[]{Faction28Hit.Fist,Faction28Hit.Bat,Faction28Hit.Knife}[k],Vector2.up);
                        }else yield return Fix127ContactDrive(a,k==4);
                    }else yield return Factions28Wait(.4f);
                    yield return Factions28Wait(.55f);
                }
                yield return Factions28Sync(stage+3);
                yield return Factions28Wait(1);
                for(int k=0;k<5;k++){
                    int more=(byte)(factions28Members[6+k].hurt-hurt[k]);
                    if(more==1)changed++;else if(more>1)duplicates++;
                    // Both sides print this: a blow the host refused and one the guest never heard of look the same in the sum.
                    var seen=factions28Members[6+k];
                    Debug.Log($"PROBE NOTE Factions28 34 {(guest?"guest":"host")} blow {k} hurt {hurt[k]} to {seen.hurt} present {seen.present} down {seen.down} out {seen.outOfFight} dead {seen.dead} harm {seen.harm:F0} held {(guest?arms29Held:coop16Guests[who].pose.held)} metres {(seen.map-(guest?player:coop16Guests[who].map)).magnitude:F1}");
                }
                yield return Factions28Wait(.5f);
                if(!guest){
                    for(int i=0;i<took.Length;i++)took[i]=factions28Accepted[i]-took[i];
                    Factions28Expect(duplicates==0&&took[0]==1&&took[2]==1&&took[3]==1&&took[6]>=2&&took[7]>=1&&factions28Bikes[3].fallen,
                        $"accepted={string.Join("/",took)} bike={factions28Bikes[3].fallen}","fist, bat, knife once, car hit, bump and bike down");
                    yield return Factions28Sync(stage+4);yield break;
                }
                if(duplicates>0||changed<3||!factions28Bikes[3].fallen)Factions28Expect(false,$"hurt changes={changed} duplicate increments={duplicates} bike={factions28Bikes[3].fallen}","melee, car, bump and bike once");
                else Factions28Skip($"hurt changes={changed}, fallen bike, no per-kind receipt for bump or duplicate packets","six unique accepted actions");
            }else if(n==35){
                if(guest)yield return Fix127ContactDrive(m,false);
                yield return Factions28Sync(stage+2);
                yield return Factions28Wait(1);
                bool fell=m.down&&m.slot>=0&&folks[m.slot].rag!=null;
                var refused=factions28Members[1];
                bool prediction=!guest,wrongFall=false;
                if(guest){
                    // Only the distance is wrong for this rejected prediction.
                    Factions28Drive(c+Vector2.right*35,Vector2.right,9);
                    yield return Factions28Wait(.5f);
                    Factions28Car(refused.slot,chassis,9);
                    if(folks[refused.slot].rag==null)Rag10Hit(refused.slot,default,9);
                    prediction=folks[refused.slot].rag!=null;
                    Factions28Foot(player,Vector2.right);
                }
                double started=Factions28Now,recovery=started+(guest?9:4.5),stood=-1;
                while(Factions28Now<recovery){
                    if(!guest)wrongFall|=refused.down;
                    else if(stood<0&&!refused.down&&refused.slot>=0&&folks[refused.slot].rag==null)stood=Factions28Now-started;
                    yield return null;
                }
                bool up=!refused.down&&refused.slot>=0&&folks[refused.slot].rag==null;
                Factions28Expect(fell&&up&&prediction&&!wrongFall,$"member0 down={fell} refused1 up={up} after {stood:F1}s prediction={prediction} wrongFall={wrongFall}","shared fall, rejected prediction up again (1 s wait and the rise)");
            }else if(n==38){
                // Three spaced bat blows, then the same payment requested twice.
                // A guest sees the hit counter and wallet, the host sees health and grudge.
                byte previous=m.hurt;int increments=0,falls=0;bool down=m.down,damage=true;
                for(int i=0;i<3;i++){
                    if(guest){street13Bat=true;Factions28Foot(m.map-Vector2.up*1.8f,Vector2.up);}
                    yield return Factions28Wait(.4f);
                    if(guest)Factions28Blow(m.slot,Faction28Hit.Bat,Vector2.up);
                    yield return Factions28Wait(.45f);
                    increments+=(byte)(m.hurt-previous);previous=m.hurt;
                    if(!guest)damage&=Mathf.Abs(m.health-(60-30*i))<.01f;
                    if(!down&&m.down)falls++;down=m.down;
                }
                int initial=mood.grudge,cash=StreetCash;
                var edge=c+Vector2.down*21;
                if(guest){street13Bat=false;Factions28Foot(edge,Vector2.up);}
                else{
                    Factions28FightOver(y,who,false);
                    var lead=factions28Members[0];
                    lead.map=edge+Vector2.up*3;
                }
                yield return Factions28Wait(.65f);
                yield return Factions28Sync(stage+2);
                if(guest)Factions28Ask(2);
                yield return Factions28Wait(.6f);
                if(guest)Factions28Ask(2);
                yield return Factions28Wait(.6f);
                int delta=cash-StreetCash;
                Factions28Expect(damage&&increments==3&&falls==1&&initial==2&&mood.grudge==1&&delta==(guest?120:0),
                    $"hits={increments} KO={falls} grudge={initial}->{mood.grudge} cost={delta} damage={damage}",
                    "3 single bat hits, 1 KO, 2->1, cost "+(guest?120:0));
            }else{
                // The shared session now supports lethal blows. Sledge + crowbar = 90, then stomp.
                foreach(int row in new[]{6,4,0}){
                    if(guest){
                        if(row!=0)arms29Own|=1<<row;
                        arms29Held=row;Factions28Foot(m.map-Vector2.up,Vector2.up);
                    }
                    yield return Factions28Wait(.45f);
                    if(guest)Factions28Blow(m.slot,row==6?Faction28Hit.Knife:row==4?Faction28Hit.Bat:Faction28Hit.ThirdFist,
                        Vector2.up,row==0?(int)Fight30StompHarm:(int)Arms29.Rows[row].gangHarm);
                    yield return Factions28Wait(.75f);
                    if(row==4&&!m.down)throw new InvalidOperationException("missing tool KO");
                }
                Factions28Expect(m.dead&&m.down,$"down={m.down} dead={m.dead}","shared tool KO and lethal stomp");
            }
            yield return Factions28Sync(stage+4);
        }

        bool Factions28Solid(Vector2 at,Vector2 way){
            Vector2 start=at-way*2.5f;
            Factions28Foot(start,way);parked=start+Vector2.right*205;
            var end=Solid8Step(start,at);
            Move10Gather(start,4);
            Vector2 p=start;bool blocked=false;
            for(int i=0;i<50;i++){
                p=Move10Slide(p,way*.05f,data.Height(p),.25f,out bool hit);blocked|=hit;
            }
            return blocked&&Vector2.Distance(p,at)>.25f&&Vector2.Distance(end,at)>.25f&&Factions28Bars(at,Vector2.Distance(at,Factions28Centre(0))<50?0:1);
        }
        IEnumerator Factions28Gallery(){
            for(int y=0;y<2;y++){
                var c=Factions28Centre(y);var v=Factions28Across(y);
                yield return Factions28Place(y,c+v*35,17.1f);
                HoldCamera(data.World(c+v*33,12),data.World(c,1),52);
                yield return Factions28Picture($"yard-{y}-day");
                for(int i=y*6;i<y*6+6;i++){
                    var m=factions28Members[i];
                    foreach(int sign in new[]{1,-1}){
                        var eye=m.map+Direction(m.heading)*(3*sign);
                        HoldCamera(data.World(eye,1.15f),data.World(m.map,1),43);
                        yield return Factions28Picture($"member-{i}-"+(sign==1?"front":"back"));
                    }
                }
                HoldCamera(data.World(c+v*15,1.7f),data.World(c,1),55);
                yield return Factions28Picture($"yard-{y}-15m");
                Factions28Sky(22);HoldCamera(data.World(c+v*33,12),data.World(c,1),52);
                yield return Factions28Wait(.6f);yield return Factions28Picture($"yard-{y}-night");
                ReleaseCamera();
            }
            Raise14();Go14(Screen14.Map,true);yield return Factions28Wait(.6f);
            yield return Factions28Picture("phone-map");Lower14();
            // What the player sees: the warning, the fight and somebody who has had enough.
            for(int y=0;y<2;y++){
                Factions28Sky(17.1f);yield return Factions28Restart(y);
                var lead=factions28Members[y*6];
                Factions28Foot(Factions28Centre(y),(lead.map-Factions28Centre(y)).normalized);
                Factions28Settle();Factions28Players();Factions28Advance(40);
                yield return Factions28Wait(2);yield return Factions28Picture($"warning-{y}");
                street13Health=Street13MaxHealth;Factions28Advance(220);
                yield return Factions28Wait(2.5f);yield return Factions28Picture($"fight-{y}");
                for(int i=y*6;i<y*6+4;i++)for(int k=0;k<3;k++)
                    Factions28Struck(i,Faction28Hit.Bat,0,Vector2.up,0,true);
                street13Health=Street13MaxHealth;
                yield return Factions28Wait(1.5f);yield return Factions28Picture($"winded-{y}");
                var down=factions28Members[y*6+3];
                HoldCamera(data.World(down.map+Factions28Across(y)*3.5f,1.6f),data.World(down.map,.6f),50);
                yield return Factions28Picture($"winded-{y}-close");ReleaseCamera();
                Factions28ClearPlayer();
            }
        }
        IEnumerator Factions28World(int n){
            var c=Factions28Centre(1);
            if(n==47){
                // The yard is gravel: nowhere inside it may a blade be rooted. Its uneven corners are left out.
                var bare=new System.Random(28);int grown=0,tried=0;
                for(int y=0;y<2;y++){
                    yield return Factions28Place(y,Factions28Centre(y));
                    for(int k=0;k<200;){
                        var q=new Vector2((float)bare.NextDouble()*45-22.5f,(float)bare.NextDouble()*37-18.5f);
                        if(Mathf.Abs(q.x)>18&&Mathf.Abs(q.y)>14)continue;
                        k++;
                        int grass=town.Factions28Grass(Factions28Centre(y)+q);
                        if(grass<0)continue;
                        tried++;grown+=grass;
                    }
                }
                Factions28Expect(tried==400&&grown==0,$"grass at {grown} of {tried} points","0 of 400");yield break;
            }
            if(n==44){
                bool cold=Vector2.Distance(player,c)<60&&GameObject.Find("Triumph")==null;
                if(!cold)yield return Factions28Place(1,c);
                else{
                    Factions28Foot(c,Factions28Across(1));
                    for(int i=0;i<90&&(i<5||town.Queued>0);i++)yield return null;
                }
                HoldCamera(data.World(c+Factions28Across(1)*16,4),data.World(c+Factions28Across(1)*7,1),55);
                yield return null;yield return null;
                int drawn=0;
                for(int i=1;i<=4;i++){
                    var bike=GameObject.Find("LooseGravel bike "+i);
                    if(bike!=null&&Array.Exists(bike.GetComponentsInChildren<MeshRenderer>(),r=>r.enabled&&r.isVisible))drawn++;
                }
                var at=factions28Bikes[0].map;
                HoldCamera(data.World(at+Factions28Along(1),.85f),data.World(at,.75f),80);
                yield return Factions28Picture("bike-1m");ReleaseCamera();
                Teleport(new Vector2(661,-1021),0);
                double until=Factions28Now+12;
                while(triumphModel==null&&Factions28Now<until){TriumphFind();yield return null;}
                bool works=false;
                if(triumphModel!=null&&triumphModel!=triumphBare){
                    if(!triumphPlaced)TriumphHome();
                    Factions28Foot(TriumphBikeMap+Vector2.right,Vector2.up);
                    TriumphMount();works=TriumphRiding&&TriumphDismount();
                }
                if(drawn!=4||!works)Factions28Expect(false,$"drawn={drawn} mount/dismount={works}","4 bikes and working Triumph");
                else if(!cold)Factions28Skip("4 bikes, Triumph works, initial player outside yard or Triumph loaded","cold startup at Loose Gravel");
                else Factions28Expect(true,"4 drawn, mounted and dismounted","4 and working Triumph at cold start");
                yield break;
            }
            if(n==41){
                yield return Factions28Place(1,c);bool bike=Factions28Solid(factions28Bikes[3].map,Factions28Along(1));
                var van=Factions28Centre(0)-Factions28Along(0)*2-Factions28Across(0)*7;
                yield return Factions28Place(0,van-Factions28Across(0)*3);
                bool solid=Factions28Solid(van,Factions28Across(0));
                Factions28Expect(bike&&solid,$"bike={bike} van={solid}","both block Solid8 and Move10, car >200m");yield break;
            }
            if(n==42){
                yield return Factions28Place(1,c);var b=factions28Bikes[3];bool initial=b.fallen;
                yield return Factions28RamBike();int falls=!initial&&b.fallen?1:0;
                bool was=b.fallen;
                for(int i=0;i<60;i++){yield return null;if(!was&&b.fallen)falls++;was=b.fallen;}
                bool solid=b.fallen&&Factions28Solid(b.map,Factions28Along(1));
                Factions28Expect(falls==1&&solid,$"falls={falls} solid={solid}","1 fall and solid");yield break;
            }
            if(n==43){
                yield return Factions28Gallery();
                int seen=0,wrong=0,looks=0;
                var materials=new HashSet<Material>();
                for(int y=0;y<2;y++){
                    yield return Factions28Place(y,Factions28Centre(y));
                    for(int i=y*6;i<y*6+6;i++){
                        var m=factions28Members[i];if(m.slot<0)continue;
                        var f=folks[m.slot];if(Factions28LookKey(f)==1000+i)looks++;
                        foreach(var mat in Factions28Set(f))if(mat!=null)materials.Add(mat);
                    }
                }
                // Reuse the pool, not a simultaneous crowd (FolkCapacity is 96).
                Factions28Foot(player,Vector2.up);
                HoldCamera(data.World(player-Vector2.up*2,1.4f),data.World(player+Vector2.up,1),50);
                yield return null;yield return null;
                for(int i=0;i<500;i++){
                    Factions28Watch();
                    int slot=FolkSlot();if(slot<0)break;
                    var f=FolkMake(slot,player+Vector2.up,0);
                    if(f.faction28!=0||Factions28Member(f))wrong++;
                    // Exercise the material switch directly without a nearest-five tie
                    // deciding whether a particular civilian ever receives a skeleton.
                    int rig=f.rig*folkRigsPerPerson;
                    if(folkPoolUser[rig]>=0)FolkRelease(rig);
                    FolkGiveRig(rig,slot);
                    if(f.near>=0){
                        seen++;if(folkPoolLook[f.near]>=1000||materials.Contains(folkSkins[f.near].sharedMaterial))wrong++;
                    }
                    FolkRemove(slot);
                }
                Factions28Expect(looks==12&&seen==500&&wrong==0&&factions28Cloth>.5f&&factions28Cloth<4&&On(Valley.Sys.Folk),
                    $"outfits={looks} rendered rigs={seen} wrong={wrong} smallest trousers={factions28Cloth:F2} m2","12 outfits, 500 civilian rigs, 0 leaks, trousers .5 to 4 m2");yield break;
            }
            if(n==45){
                double peak=0;long garbage=0;double[] avg=new double[3];bool active=true;
                for(int k=0;k<3;k++){
                    yield return Factions28Place(0,Factions28Centre(0)+Vector2.right*(k==0?300:k==1?35:0));
                    if(k==2)Factions28Trespass();
                    if(k>0)active&=Factions28Count(0)==6;
                    if(k==2){
                        yield return Factions28Wait(.5f);
                        active&=Array.FindAll(factions28Members,m=>m.target==0&&!m.outOfFight).Length==5;
                    }
                    for(int i=-10;i<120;i++){
                        long start=GC.GetAllocatedBytesForCurrentThread(),ticks=Stopwatch.GetTimestamp();
                        Factions28Tick(1f/60);Factions28Late(1f/60);
                        double ms=(Stopwatch.GetTimestamp()-ticks)*1000.0/Stopwatch.Frequency;
                        long bytes=GC.GetAllocatedBytesForCurrentThread()-start;
                        if(i<0)continue;
                        avg[k]+=ms/120;peak=Math.Max(peak,ms);garbage=Math.Max(garbage,bytes);
                    }
                }
                string value=$"ms={avg[0]:F4}/{avg[1]:F4}/{avg[2]:F4} peak={peak:F4} GC={garbage}B active={active}";
                const string want="ms <=0.01/0.12/0.25 peak<=1 GC=0 memory<=15MB";
                long own=Factions28OwnBytes,cloth=0,body=0;
                foreach(var item in factions28Clothes){
                    if(item is Mesh)body+=Factions28Size(item);else cloth+=Factions28Size(item);
                }
                var bike=wheels32BikeAtlas;
                if(bike)value+=$" bike={bike.width}x{bike.height} {Factions28Size(bike)/1048576.0:F2}MB";
                value+=$" own={own/1048576.0:F1}MB sheets={cloth/1048576.0:F2} bodies={body/1048576.0:F2} yard={(own-cloth-body)/1048576.0:F2}";
                Factions28Expect(active&&avg[0]<=.01&&avg[1]<=.12&&avg[2]<=.25&&peak<=1&&garbage==0&&own>0&&own<=15*1048576,value,want);
                yield break;
            }
            Valley.Quality=.35f;yield return Factions28Place(0,Factions28Centre(0));Factions28Trespass();
            int posed=0,missing=0,noSlot=0,noRig=0,disabled=0;
            for(int t=0;t<150;t++){
                Valley.Quality=.35f;yield return null;
                int shown=0;
                foreach(var m in factions28Members){
                    if(!m.present||m.down||m.target!=0||m.role==Faction28Role.None)continue;
                    bool close=(m.map-player).sqrMagnitude<25;
                    if(Factions28Whose(m.slot)!=m){if(close)noSlot++;continue;}
                    var f=folks[m.slot];
                    if(f.near<0){if(close)noRig++;continue;}
                    if(!folkSkins[f.near].enabled||!folkSkins[f.near].gameObject.activeInHierarchy){if(close)disabled++;continue;}
                    if(f.life21First==28&&(m.pose==Life21Pose.Guard||m.swing!=0))shown++;
                }
                posed=Math.Max(posed,shown);
            }
            missing=noSlot+noRig+disabled;
            Factions28Expect(posed>=5&&missing==0,$"peak={posed} missing={missing} slot={noSlot} rig={noRig} disabled={disabled} quality={Valley.Quality}","5 posed rigs, 0 missing at .35");
        }
    }
    public sealed partial class Neighborhood {
        // Check 47. 1: a blade may be rooted here, 0: none may, -1: the ground here is not loaded.
        internal int Factions28Grass(Vector2 p){
            var cell=Cell(p);
            if(!active.TryGetValue(cell,out var block)||block.tile.pixels==null)return -1;
            return Grass9Clear(block,cell,p,false,.08f)?1:0;
        }
    }
}
#endif
