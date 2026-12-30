using System;
using UnityEngine;
using static Amherst.WorldData;

// The prompt at the hoop, Around the World, HORSE against whoever is standing there, records and the HUD.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool Hoops21Interact=>I1Held(Cmd.Interact);
        internal int Hoops21Choice=>I1Tap(Cmd.Answer1)?0:I1Tap(Cmd.Answer2)?1:I1Tap(Cmd.Answer3)?2:I1Tap(Cmd.Answer4)?3:-1;
        internal void Hoops21PersonShow(Events16Rig rig,int body,Color tint,Vector2 at,float face,float speed,float raise,Vector3 ball,float dt){
            if(!Events16FolkReady)return;
            body=Mathf.Clamp(body,0,folk9Prefabs.Length-1);
            if(rig.root==null||rig.body!=body){Events16CastDrop(rig);Events16CastMake(rig,body,tint);}
            if(rig.root==null||rig.held==null)return;
            if(!rig.root.activeSelf)rig.root.SetActive(true);
            rig.root.transform.SetPositionAndRotation(data.World(at,town.WalkLift(at)),Quaternion.Euler(0,face*Mathf.Rad2Deg,0));
            Events16CastPose(rig,speed,dt);
            if(raise>0){
                var right=rig.root.transform.right;
                Hoops21Arm((CastRig)rig.held,ball+right*.1f,raise,ball-right*.1f,raise);
            }
        }
        internal static float Hoops21PersonSize(Events16Rig rig)=>rig?.held is CastRig cast?cast.WorldSize:1;
        internal static void Hoops21PersonDrop(Events16Rig rig)=>Events16CastDrop(rig);
    }

    public sealed partial class Hoops21Host
    {
        internal enum Hoops21Mode{None,Menu,Stake,World,Horse}
        internal enum Hoops21Side{You,YouMatch,TheirCall,TheirMatch}
        internal const string Hoops21Key="amherst.hoops21.v1";
        internal const float Hoops21WorldTime=60;
        static readonly string[] Hoops21Times=new string[(int)Hoops21WorldTime+1];
        static readonly string[] Hoops21Scores=new string[7];
        static readonly float[] Hoops21Spots={-75,-50,-25,0,25,50,75};

        [Serializable] internal class Hoops21Record{
            public int bestHits,bestStreak,makes,coachWon,coachLost,kidWon,kidLost;
            public float bestTime;
        }
        internal Hoops21Record hoops21Record=new Hoops21Record();
        internal Hoops21Mode hoops21Mode;
        internal Hoops21Side hoops21Turn;
        internal int hoops21Pick,hoops21Stake=5,hoops21Spot,hoops21Score,hoops21Streak,hoops21YourLetters,hoops21TheirLetters,hoops21Paid;
        internal float hoops21Time,hoops21GiveIn,hoops21NextIn;
        internal Vector2 hoops21Mark,hoops21OppAt,hoops21OppTo;
        internal string hoops21Prompt="",hoops21Line="",hoops21Who="";
        internal bool hoops21Teacher,hoops21OppHere;
        float hoops21LineLeft,hoops21Hold,hoops21OppAim,hoops21OppSpeed,hoops21OppFace,hoops21OppRaise;
        bool hoops21UseWas,hoops21UseSpent,hoops21OppShot,hoops21NextMade;
        bool hoops21NextPlayer;
        internal bool hoops21NextPending;
        int hoops21RimIndex,hoops21LineSerial,hoops21Body21=-1,hoops21PanelStamp=-1,hoops21StakeShown=-1;
        Vector2 hoops21MenuAt;
        // One rig per outfit/body combination, shared by all courts.
        readonly Homecoming.Events16Rig[] hoops21Rigs={new Homecoming.Events16Rig(),new Homecoming.Events16Rig(),new Homecoming.Events16Rig()};
        Homecoming.Events16Rig hoops21Rig;
        string hoops21Title="",hoops21Sub="",hoops21Records="",hoops21StakeLine="";
        int hoops21Stamp=-1;
        string hoops21Use,hoops21Shoot,hoops21Games,hoops21Drop,hoops21Take,hoops21Options;
        readonly string[] hoops21MenuLines=new string[4];

        internal bool hoops21GameOn=>hoops21Mode==Hoops21Mode.World||hoops21Mode==Hoops21Mode.Horse;

        // greet, they make, they miss, you make, you miss, they win, they lose
        static readonly string[][] Hoops21Coach={
            new[]{"Thirty-one years of gym class. Put your money where your elbow is.","I'm retired. I have all morning to beat you."},
            new[]{"Textbook. I wrote the textbook.","Did you see that? Good. Take notes.","Net. Didn't even wake it up."},
            new[]{"That was a demonstration of what not to do.","The wind. We're blaming the wind.","My knee filed a complaint. Sustained."},
            new[]{"Hm. Even a stopped clock.","Luck. I've seen it before. That was it.","Fine. Your elbow is still wrong."},
            new[]{"I've seen better arcs in a fire drill.","Walk it off. Slowly. Past me.","That's a letter. Collect them all."},
            new[]{"Good game. For me.","Hit the showers. I'll hold your money."},
            new[]{"Do not tell the other gym teachers.","Take it. It was headed for my pension anyway."}
        };
        static readonly string[][] Hoops21Kids={
            new[]{"You play? Like, for money? Cool. Cool cool.","I have a midterm in an hour, so make it quick."},
            new[]{"Put that on my transcript.","Was anyone filming? Nobody was filming.","I'm a philosophy major. I willed it in."},
            new[]{"That one was ironic.","My laces. It's always the laces.","I'm saving my good one for grad school."},
            new[]{"Okay, who invited a ringer?","Respect. Annoying, but respect.","Do you do that on purpose?"},
            new[]{"Oof. Office hours are Tuesday.","The rim says no. I'm with the rim.","That's a letter. It's going in the group chat."},
            new[]{"That's textbook money. Thank you.","I'm eating something with a vegetable tonight."},
            new[]{"That was my laundry money. I'll be wearing this shirt until May.","I'm calling my mom."}
        };

        void Hoops21GamesStart(){
            for(int i=0;i<Hoops21Times.Length;i++)Hoops21Times[i]=i==60?"AROUND THE WORLD   1:00":"AROUND THE WORLD   0:"+i.ToString("00");
            for(int i=0;i<Hoops21Scores.Length;i++)Hoops21Scores[i]="Spot "+(i+1)+" of 7      hits "+i;
            if(!Valley.Testing&&Homecoming.U4Save.Get(Hoops21Key)!=null){
                try{hoops21Record=JsonUtility.FromJson<Hoops21Record>(Homecoming.U4Save.Get(Hoops21Key))??new Hoops21Record();}
                catch(Exception e){Debug.LogWarning("AMHERST hoops21 save unreadable: "+e.Message);}
            }
        }
        void Hoops21Store(){
            hoops21PanelStamp=-1;
            if(Valley.Testing||hoops21Game==null)return;
            Homecoming.U4Save.Set(Hoops21Key,JsonUtility.ToJson(hoops21Record));
            Homecoming.U4Save.Flush();
        }

        internal void Hoops21Say(string who,string line,float seconds=4){
            hoops21Who=who;hoops21Line=line;hoops21LineLeft=seconds;
            if(hoops21Game==null||who!=Hoops21Name)return;
            int voice76=hoops21Teacher?314:(hoops21At&1)==0?315:316;
            hoops21LineLeft=Homecoming.Named76(voice76,line,seconds,hoops21Game.TownData.World(hoops21OppAt,1.6f));
        }
        string Hoops21Name=>hoops21Teacher?"Coach (retired)":"Student";
        void Hoops21Speak(int kind){
            var lines=(hoops21Teacher?Hoops21Coach:Hoops21Kids)[kind];
            Hoops21Say(Hoops21Name,lines[hoops21LineSerial++%lines.Length]);
        }
        // Who is at the court at this hour: 1 the coach, 2 students, 0 nobody.
        internal static int Hoops21Hours(float hour)=>hour>=7&&hour<11?1:hour>=14&&hour<19?2:0;
        // Rebuild the prompts only after a device or binding change.
        void Hoops21Labels(){
            bool pad=Pad16.UsingPad;
            if(hoops21Stamp==Pad16Hints.Stamp)return;
            hoops21Stamp=Pad16Hints.Stamp;hoops21StakeShown=-1;
            hoops21Use=Pad16.Text(Pad16Hints.Either("{Interact}","{Talk}"));
            var shoot=Pad16.Text(Pad16Hints.Either("{Primary}","{Punch}"));
            hoops21Shoot=$"Hold {shoot} to shoot, release at the top    Hold {hoops21Use} to quit";
            hoops21Games=$"{hoops21Use} Games      Hold {shoot} to shoot";
            hoops21Drop=hoops21Use+" Put the ball down";
            hoops21Take=hoops21Use+" Take the ball";
            string[] names={"Shoot around","Around the World","HORSE","Put the ball down"};
            hoops21Options="";
            for(int i=0;i<names.Length;i++){
                hoops21MenuLines[i]=$"> {names[i]}      {hoops21Use} next    Hold to pick";
                var digit=pad?"":Actions.Label(Cmd.Answer1+i)+" ";
                hoops21Options+=(i==0?"":"    ")+digit+(i==3?"Drop":names[i]);
            }
        }

        bool Hoops21OthersWantE(){
            var game=hoops21Game;
            if(game.Events16MissionWantsE||Shops15Host.Events16ShopWantsE||Homes16Host.Hoops21HomeWantsE)return true;
            var events=Events16Host.Live;
            return events!=null&&events.Events16Active&&events.Events16Reach(game);
        }
        bool Hoops21Busy(){
            var game=hoops21Game;
            if(game.QuestOn84||game.Hoops21Down||game.Events16MissionBusy||Side15Host.Events16SideBusy)return true;
            return game.StreetStars>0;
        }
        internal bool Hoops21MayShoot(int rim){
            if(hoops21Mode==Hoops21Mode.Menu||hoops21Mode==Hoops21Mode.Stake)return false;
            if(!hoops21GameOn)return true;
            if(rim!=hoops21RimIndex||hoops21NextPending)return false;
            var me=hoops21Game.Events16Player;
            if(hoops21Mode==Hoops21Mode.World)return hoops21Time>0&&(me-hoops21Mark).sqrMagnitude<1.2f*1.2f;
            if(hoops21Turn==Hoops21Side.YouMatch)return (me-hoops21Mark).sqrMagnitude<1.2f*1.2f;
            return hoops21Turn==Hoops21Side.You&&Vector2.Distance(me,Hoops21GameRim.map)>1.8f;
        }
        Hoops21Rim Hoops21GameRim=>hoops21Places[hoops21At].rims[hoops21RimIndex];

        // A spot on the floor at an angle and distance from the ring, pulled in until it is clear.
        Vector2 Hoops21Floor(Hoops21Rim rim,float angle,float radius){
            var way=Hoops21Turn(rim.dir,angle);
            for(;radius>1.8f;radius-=.4f)if(!hoops21Game.Hoops21Solid(rim.map+way*radius,.3f))break;
            return rim.map+way*radius;
        }

        void Hoops21GamesTick(float dt){
            var game=hoops21Game;
            var me=game.Events16Player;
            if(hoops21LineLeft>0)hoops21LineLeft-=dt;
            bool afoot=game.Events16Afoot&&!game.Hoops21Climbing&&!game.Hoops21Limp;

            if(hoops21Mode!=Hoops21Mode.None){
                // Done to you (arrest, knock-out, a mission): free. Your own doing (a car, a climb, a walk): HORSE is lost.
                if(hoops21GameOn&&Hoops21Busy()){Hoops21Cancel();Valley.Toast("Game called off");}
                else if(game.Hoops21Limp)Hoops21Cancel();               // before the walk home: nobody chose this
                else if(!afoot){if(hoops21GameOn)Hoops21Forfeit();else Hoops21Cancel();}
                else if((hoops21Mode==Hoops21Mode.Menu||hoops21Mode==Hoops21Mode.Stake)&&((me-hoops21MenuAt).sqrMagnitude>16||hoops21State!=Hoops21Ball.Held))hoops21Mode=Hoops21Mode.None;
                else if(hoops21GameOn&&Vector2.Distance(me,Hoops21GameRim.map)>25)Hoops21Forfeit();
            }
            Hoops21OpponentTick(dt);
            if(hoops21Mode==Hoops21Mode.World)Hoops21WorldTick(dt);
            if(hoops21Mode==Hoops21Mode.Horse)Hoops21HorseTick(dt);
            if(hoops21GiveIn>0){
                hoops21GiveIn-=dt;
                if(hoops21GiveIn<=0&&hoops21GameOn&&afoot)Hoops21Take();
            }
            Hoops21Keys(dt,afoot);
        }

        void Hoops21Keys(float dt,bool afoot){
            var game=hoops21Game;
            var me=game.Events16Player;
            hoops21Prompt="";
            bool down=game.Hoops21Interact;
            bool press=down&&!hoops21UseWas,release=!down&&hoops21UseWas;
            hoops21UseWas=down;
            bool spent=hoops21UseSpent;
            if(press){hoops21Hold=0;hoops21UseSpent=spent=false;}
            if(down)hoops21Hold+=dt;
            if(game.Hoops21Inspecting||game.Events16Clean||game.Events16PhoneUp||game.Events16PhoneOver||game.Hoops21InMenu||Pad16.Lost||Hoops21OthersWantE()){
                hoops21UseSpent=true;return;
            }
            if(!afoot){
                if(press&&hoops21Body!=null&&!game.Events16Afoot){
                    var b=hoops21Body.position;
                    if((me-new Vector2(b.x,-b.z)).sqrMagnitude<9)game.Hint132Notice(Homecoming.Hint132Walk);
                }
                hoops21UseSpent=true;return;
            }
            bool tap=release&&!spent&&hoops21Hold<.5f;
            bool held=down&&!spent&&hoops21Hold>=.5f;
            Hoops21Labels();
            bool mine=false;
            if(hoops21Mode==Hoops21Mode.Menu){
                mine=true;
                hoops21Prompt=hoops21MenuLines[hoops21Pick];
                if(tap)hoops21Pick=(hoops21Pick+1)%4;
                int digit=game.Hoops21Choice;
                if(digit>=0)Hoops21PickOption(digit);
                else if(held){hoops21UseSpent=true;Hoops21PickOption(hoops21Pick);}
            }else if(hoops21Mode==Hoops21Mode.Stake){
                mine=true;
                int stamp=hoops21Stake;
                if(stamp!=hoops21StakeShown){
                    hoops21StakeShown=stamp;
                    hoops21StakeLine=$"Stake ${hoops21Stake}      {hoops21Use} raise    Hold to shake on it";
                }
                hoops21Prompt=hoops21StakeLine;
                if(tap)hoops21Stake=hoops21Stake>=50?5:hoops21Stake+5;
                else if(held){hoops21UseSpent=true;Hoops21HorseBegin(hoops21Stake);}
            }else if(hoops21GameOn){
                mine=true;
                bool there=hoops21Turn==Hoops21Side.YouMatch||hoops21Mode==Hoops21Mode.World;
                if(hoops21State==Hoops21Ball.Held)
                    hoops21Prompt=there&&(me-hoops21Mark).sqrMagnitude>1.44f?"Get to the marker":
                        !there&&Vector2.Distance(me,Hoops21GameRim.map)<=1.8f?"Back up: no layups in HORSE":
                        hoops21Shoot;
                if(down&&!spent&&hoops21Hold>=1){hoops21UseSpent=true;Hoops21Forfeit();}
            }else if(hoops21State==Hoops21Ball.Held){
                mine=true;
                Hoops21NearRim(me,out float far);
                if(far<9){
                    hoops21Prompt=hoops21Games;
                    if(press){hoops21UseSpent=true;Hoops21OpenMenu();}
                }else{
                    hoops21Prompt=hoops21Drop;
                    if(press){hoops21UseSpent=true;Hoops21Drop();}
                }
            }else if(hoops21Body!=null&&hoops21State!=Hoops21Ball.Theirs){
                var at=hoops21Body.position;
                float gap=(new Vector2(at.x,-at.z)-me).sqrMagnitude;
                if(press&&gap<9&&gap>=1.4f*1.4f)game.Hint132Notice("Step closer to the ball   {Use}");
                if(gap<1.4f*1.4f&&at.y<game.Hoops21Ground(me)+1.6f){
                    mine=true;
                    if(game.QuestOn84){
                        if(press)game.RefuseOdd84(Homecoming.LaneOdd84.Hoops);
                        return;
                    }
                    hoops21Prompt=hoops21Take;
                    if(press){hoops21UseSpent=true;Hoops21Take();}
                }
            }
            // E also turns the view on foot: give that turn back when it means the ball.
            if(mine&&down)game.Events16UndoTurn(Time.deltaTime);
        }
        void Hoops21OpenMenu(){
            hoops21Mode=Hoops21Mode.Menu;hoops21Pick=0;hoops21MenuAt=hoops21Game.Events16Player;
            hoops21RimIndex=Mathf.Max(0,Hoops21NearRim(hoops21MenuAt,out _));
            var r=hoops21Record;
            hoops21Records="Around the World  "+r.bestHits+" / 7"+(r.bestTime>0?"  in "+r.bestTime.ToString("0.0")+" s":"")+
                "\nBest streak  "+r.bestStreak+"     makes  "+r.makes+
                "\nHORSE  coach "+r.coachWon+"-"+r.coachLost+"     students "+r.kidWon+"-"+r.kidLost+
                (hoops21OppHere?"\n"+Hoops21Name+" is up for HORSE.":"\nHORSE: coach 7 to 11 AM, students 2 to 7 PM.");
        }
        internal void Hoops21PickOption(int pick){
            var game=hoops21Game;
            if(pick==0){hoops21Mode=Hoops21Mode.None;return;}
            if(pick==3){hoops21Mode=Hoops21Mode.None;Hoops21Drop();return;}
            if(Hoops21Busy()){Valley.Toast(game.StreetStars>0?"Lose the police first":game.QuestOn84?game.Busy84:game.Hoops21Down?"Get back up first":"Finish the current job first");hoops21Mode=Hoops21Mode.None;return;}
            if(pick==1){Hoops21WorldBegin();return;}
            if(!hoops21OppHere){Valley.Toast("Nobody's here. Coach: 7 to 11 AM. Students: 2 to 7 PM.",4);return;}
            if(game.StreetCash<5){Valley.Toast("HORSE costs at least $5");return;}
            hoops21Mode=Hoops21Mode.Stake;hoops21Stake=5;
            Hoops21Speak(0);
        }

        // ------------------------------------------------------------ Around the World
        void Hoops21WorldBegin(){
            hoops21Mode=Hoops21Mode.World;hoops21Spot=0;hoops21Score=0;hoops21Time=Hoops21WorldTime;hoops21NextPending=false;
            hoops21Mark=Hoops21Floor(Hoops21GameRim,Hoops21Spots[0],4.4f);
        }
        void Hoops21WorldTick(float dt){
            hoops21Time=Mathf.Max(0,hoops21Time-dt);
            if(hoops21NextPending){
                hoops21NextPending=false;
                if(hoops21NextMade){
                    hoops21Score++;hoops21Spot++;
                    if(hoops21Spot>=Hoops21Spots.Length){Hoops21WorldEnd();return;}
                    hoops21Mark=Hoops21Floor(Hoops21GameRim,Hoops21Spots[hoops21Spot],4.4f);
                }
                hoops21GiveIn=1.2f;
            }
            if(hoops21Time<=0&&(hoops21State!=Hoops21Ball.Shot||hoops21Resolved))Hoops21WorldEnd();
        }
        void Hoops21WorldEnd(){
            bool all=hoops21Score>=Hoops21Spots.Length;
            float took=Hoops21WorldTime-hoops21Time;
            var r=hoops21Record;
            r.bestHits=Mathf.Max(r.bestHits,hoops21Score);
            if(all&&(r.bestTime<=0||took<r.bestTime))r.bestTime=took;
            hoops21Paid=hoops21Score*3+(all?15:0);
            hoops21Mode=Hoops21Mode.None;hoops21GiveIn=0;hoops21NextPending=false;
            if(hoops21Paid>0)hoops21Game.StreetPay(hoops21Paid,"Around the World");
            Valley.Toast((all?"All the way round":"Time")+"   "+hoops21Score+" of 7   $"+hoops21Paid,4);
            Hoops21Store();
        }

        // ------------------------------------------------------------ HORSE
        internal void Hoops21HorseBegin(int stake){
            if(hoops21Game.StreetCash<stake){Valley.Toast("You don't have $"+stake);return;}
            hoops21Stake=stake;hoops21Mode=Hoops21Mode.Horse;hoops21Turn=Hoops21Side.You;
            hoops21YourLetters=hoops21TheirLetters=0;hoops21NextPending=false;hoops21NextIn=0;hoops21GiveIn=0;
            Hoops21Say(Hoops21Name,hoops21Teacher?"Guests first. I want to see what I'm up against.":"You go first. I'm stretching. Emotionally.");
        }
        void Hoops21HorseTick(float dt){
            if(hoops21NextPending){
                if(hoops21NextIn<=0){
                    hoops21NextIn=1.6f;
                    // The line comes with the result; the next turn a moment later.
                    Hoops21Speak(hoops21NextPlayer?(hoops21NextMade?3:4):(hoops21NextMade?1:2));
                }
                hoops21NextIn-=dt;
                if(hoops21NextIn>0)return;
                hoops21NextPending=false;hoops21NextIn=0;
                Hoops21HorseNext(hoops21NextMade);
                return;
            }
            if(hoops21Turn!=Hoops21Side.TheirCall&&hoops21Turn!=Hoops21Side.TheirMatch||hoops21State==Hoops21Ball.Shot&&!hoops21Resolved)return;
            if(hoops21OppShot)return;
            hoops21OppTo=hoops21Mark;
            if((hoops21OppAt-hoops21Mark).sqrMagnitude>.04f){hoops21OppAim=0;return;}
            var rim=Hoops21GameRim;
            hoops21OppAim+=dt;
            hoops21State=Hoops21Ball.Theirs;
            var toward=(rim.map-hoops21OppAt).normalized;
            float t=Mathf.Clamp01(hoops21OppAim/.9f);
            float size=Homecoming.Hoops21PersonSize(hoops21Rig);
            var ball=Hoops21World(hoops21OppAt+toward*.28f,hoops21Game.Hoops21Ground(hoops21OppAt)+Mathf.Lerp(1.15f,2.05f,t)*size);
            Hoops21Still(ball);
            if(hoops21OppAim<1.1f)return;
            float d=Vector2.Distance(hoops21OppAt,rim.map);
            hoops21OppShot=true;hoops21OppAim=0;
            Hoops21Shoot(rim,hoops21OppAt,0,false,Hoops21Skill(hoops21Teacher,d),2.2f*size);
        }
        internal static float Hoops21Skill(bool teacher,float d){
            float far=Mathf.Clamp01((d-Hoops21Line-.3f)/(Hoops21Arc-Hoops21Line-.3f));
            return teacher?Mathf.Lerp(.93f,.72f,far):Mathf.Lerp(.68f,.38f,far);
        }
        internal void Hoops21HorseNext(bool made){
            switch(hoops21Turn){
                case Hoops21Side.You:
                    if(made){hoops21Turn=Hoops21Side.TheirMatch;hoops21Mark=new Vector2(hoops21ShotFrom.x,-hoops21ShotFrom.z);}
                    else Hoops21TheirCall();
                    break;
                case Hoops21Side.YouMatch:
                    if(!made&&++hoops21YourLetters>=5){Hoops21HorseEnd(false);return;}
                    Hoops21TheirCall();
                    break;
                case Hoops21Side.TheirCall:
                    hoops21Turn=made?Hoops21Side.YouMatch:Hoops21Side.You;
                    break;
                default:
                    if(!made&&++hoops21TheirLetters>=5){Hoops21HorseEnd(true);return;}
                    hoops21Turn=Hoops21Side.You;
                    break;
            }
            hoops21OppShot=false;hoops21OppAim=0;
            if(hoops21Turn==Hoops21Side.You||hoops21Turn==Hoops21Side.YouMatch){hoops21OppTo=Hoops21Bench(Hoops21GameRim);Hoops21Take();}
        }
        void Hoops21TheirCall(){
            hoops21Turn=Hoops21Side.TheirCall;
            float a=(float)hoops21Random.NextDouble()*140-70,r=3+(float)hoops21Random.NextDouble()*(hoops21Teacher?3.8f:2.4f);
            hoops21Mark=Hoops21Floor(Hoops21GameRim,a,r);
        }
        internal void Hoops21HorseEnd(bool won){
            var r=hoops21Record;
            if(hoops21Teacher){if(won)r.coachWon++;else r.coachLost++;}
            else{if(won)r.kidWon++;else r.kidLost++;}
            int money=won?hoops21Stake:-Mathf.Min(hoops21Stake,hoops21Game.StreetCash);
            hoops21Paid=money;
            hoops21Game.StreetPay(money,"HORSE");
            Hoops21Speak(won?6:5);
            Valley.Toast(won?"You won HORSE   $"+money:"H-O-R-S-E   you owed $"+(-money),4);
            Hoops21Cancel();
            Hoops21Store();
        }
        // Walking away or quitting. A HORSE stake is lost; Around the World pays nothing.
        internal void Hoops21Forfeit(){
            if(hoops21Mode==Hoops21Mode.Horse){Hoops21HorseEnd(false);return;}
            Hoops21Cancel();
            Valley.Toast("Game over");
        }
        // Called off from outside (arrest, a knock-out, a teleport, a mission): no money changes hands.
        internal void Hoops21Cancel(){
            hoops21Mode=Hoops21Mode.None;hoops21NextPending=false;hoops21NextIn=0;hoops21GiveIn=0;
            hoops21OppShot=false;hoops21OppAim=0;
            if(hoops21State==Hoops21Ball.Theirs)Hoops21GoHome();
        }

        void Hoops21ShotDone(bool made,bool player,Vector2 from,Hoops21Rim rim){
            if(player){
                if(made){
                    hoops21Streak++;hoops21Record.makes++;
                    hoops21Record.bestStreak=Mathf.Max(hoops21Record.bestStreak,hoops21Streak);
                }else hoops21Streak=0;
                if(made)Hoops21Store();
            }
            if(!hoops21GameOn)return;
            bool yours=hoops21Turn==Hoops21Side.You||hoops21Turn==Hoops21Side.YouMatch;
            if(hoops21Mode==Hoops21Mode.World&&!player||hoops21Mode==Hoops21Mode.Horse&&player!=yours)return;
            hoops21NextPending=true;hoops21NextMade=made;hoops21NextPlayer=player;hoops21NextIn=0;
        }

        // ------------------------------------------------------------ the townsperson
        Hoops21Rim hoops21BenchRim;
        Vector2 Hoops21Bench(Hoops21Rim rim){
            var at=rim.map+Hoops21Turn(rim.dir,80)*3.6f;
            return hoops21Game.Hoops21Solid(at,.3f)?rim.map+Hoops21Turn(rim.dir,-80)*3.6f:at;
        }
        void Hoops21OpponentTick(float dt){
            var place=hoops21Places[hoops21At];
            int hours=Hoops21Hours(Valley.Hour);
            bool near=(hoops21Game.Events16Player-place.home).sqrMagnitude<35*35;
            bool here=hoops21Mode==Hoops21Mode.Horse||hoops21Mode==Hoops21Mode.Stake||hours!=0&&near;
            if(!here){hoops21OppHere=false;return;}
            bool game=hoops21Mode==Hoops21Mode.Horse||hoops21Mode==Hoops21Mode.Stake;
            if(!hoops21OppHere||!game&&hoops21Teacher!=(hours==1)){
                hoops21Teacher=hours==1;hoops21OppHere=true;
                var rim=place.rims[0];
                hoops21OppAt=hoops21OppTo=Hoops21Bench(rim);
                hoops21OppFace=Heading(rim.map-hoops21OppAt);
                hoops21Body21=-1;hoops21BenchRim=rim;
            }
            if(!game){
                var rim=place.rims[Mathf.Max(0,Hoops21NearRim(hoops21Game.Events16Player,out _))];
                if(hoops21BenchRim!=rim){
                    hoops21BenchRim=rim;
                    hoops21OppTo=Hoops21Bench(rim);
                }
            }else hoops21BenchRim=null;
            var to=hoops21OppTo-hoops21OppAt;
            float far=to.magnitude;
            hoops21OppSpeed=far>.05f?2.3f:0;
            if(far>.05f){
                hoops21OppAt=Vector2.MoveTowards(hoops21OppAt,hoops21OppTo,2.3f*dt);
                hoops21OppFace=Heading(to);
            }else hoops21OppFace=Heading(place.rims[Mathf.Max(0,Hoops21NearRim(hoops21OppAt,out _))].map-hoops21OppAt);
            hoops21OppRaise=hoops21State==Hoops21Ball.Theirs?1:Mathf.MoveTowards(hoops21OppRaise,0,dt*2);
        }
        void Hoops21OpponentLate(bool posed){
            var next=hoops21OppHere?hoops21Rigs[hoops21Teacher?0:1+(hoops21At&1)]:null;
            if(next!=hoops21Rig){
                if(hoops21Rig!=null&&hoops21Rig.root!=null)hoops21Rig.root.SetActive(false);
                hoops21Rig=next;
            }
            if(hoops21Rig==null)return;
            if(!posed||!hoops21Game.Events16FolkReady)return;
            if(hoops21Body21<0)hoops21Body21=hoops21Game.Events16Body(hoops21Teacher?2154:874,!hoops21Teacher&&(hoops21At&1)==0);
            var at=hoops21State==Hoops21Ball.Theirs&&hoops21Body!=null?hoops21Body.position:
                Hoops21World(hoops21OppAt,hoops21Game.Hoops21Ground(hoops21OppAt)+2*Homecoming.Hoops21PersonSize(hoops21Rig));
            hoops21Game.Hoops21PersonShow(hoops21Rig,hoops21Body21,hoops21Teacher?new Color(.5f,.1f,.1f):new Color(.1f,.3f,.6f),
                hoops21OppAt,hoops21OppFace,hoops21OppSpeed,hoops21OppRaise,at,Valley.Dt);
        }
        internal void Hoops21OpponentDrop(){
            hoops21OppHere=false;hoops21Body21=-1;
            hoops21Rig=null;
            foreach(var rig in hoops21Rigs)Homecoming.Hoops21PersonDrop(rig);
        }

        // ------------------------------------------------------------ HUD, in the look of the side jobs
        static readonly Color Hoops21Shade=new Color(.018f,.03f,.044f,.88f);
        static readonly Color Hoops21Milk=new Color(1,.956f,.838f);
        static readonly Color Hoops21Gold=new Color(1,.745f,.234f);
        static readonly Color Hoops21Mint=new Color(.34f,.906f,.814f);
        static readonly Color Hoops21Mute=new Color(.68f,.765f,.77f);
        static readonly string[] Hoops21Letters={"-","H","HO","HOR","HORS","HORSE"};

        internal void Hoops21DrawHud(ScreenLayer layer){
            var game=hoops21Game;
            if(hoops21Fault||!hoops21Live3||game==null||hoops21At<0||game.Events16Clean||Valley.Page!=0)return;
            float w=Hud.W,h=Hud.H;
            Hoops21Panel();
            if(hoops21Title.Length>0){
                layer.Block(26,168,280,52,0,Hoops21Shade);
                layer.Block(26,168,3,52,0,Hoops21Gold);
                layer.Word(hoops21Title,40,172,258,22,16,Hoops21Gold,"heavy");
                layer.Word(hoops21Sub,40,194,258,20,13,Hoops21Milk,wrap:true);
            }
            if(hoops21Prompt.Length>0){
                layer.Block(26,228,420,36,0,Hoops21Shade);
                layer.Block(26,228,3,36,0,Hoops21Gold);
                layer.Word(hoops21Prompt,38,230,400,32,14,Hoops21Milk,"heavy",wrap:true);
            }
            if(hoops21Mode==Hoops21Mode.Menu){
                layer.Block(26,268,420,100,0,Hoops21Shade);
                layer.Word(hoops21Options,38,270,404,20,12,Hoops21Mint,"heavy");
                layer.Word(hoops21Records,38,290,404,76,13,Hoops21Mute,wrap:true);
            }
            if(hoops21LineLeft>0){
                float low=h-168;
                layer.Block(w*.5f-290,low-78,580,72,0,Hoops21Shade);
                layer.Word(hoops21Who,w*.5f-274,low-74,548,20,13,Hoops21Mint,"heavy");
                layer.Word(hoops21Line,w*.5f-274,low-52,548,40,16,Hoops21Milk,wrap:true);
            }
            if(hoops21Charge>0)Hoops21DrawArc(layer);
        }
        // Rebuilt only when a number on it changes.
        void Hoops21Panel(){
            int seconds=Mathf.CeilToInt(hoops21Time);
            int stamp=hoops21Mode==Hoops21Mode.World?100000+seconds*100+hoops21Spot*10+hoops21Streak%10:
                hoops21Mode==Hoops21Mode.Horse?200000+hoops21Stake*100+hoops21YourLetters*10+hoops21TheirLetters:
                hoops21Streak>=2&&hoops21State!=Hoops21Ball.Home?300000+hoops21Streak:0;
            if(stamp==hoops21PanelStamp)return;
            hoops21PanelStamp=stamp;
            if(hoops21Mode==Hoops21Mode.World){
                hoops21Title=Hoops21Times[seconds];
                hoops21Sub=Hoops21Scores[hoops21Spot];
            }else if(hoops21Mode==Hoops21Mode.Horse){
                hoops21Title="HORSE   $"+hoops21Stake;
                hoops21Sub="You  "+Hoops21Letters[Mathf.Min(5,hoops21YourLetters)]+"      "+(hoops21Teacher?"Coach  ":"Student  ")+Hoops21Letters[Mathf.Min(5,hoops21TheirLetters)];
            }else if(stamp>0){
                hoops21Title="STREAK   "+hoops21Streak;
                hoops21Sub="Best  "+hoops21Record.bestStreak;
            }else hoops21Title=hoops21Sub="";
        }
        // A slim arc beside the player; the mint stretch is the top of the jump.
        void Hoops21DrawArc(ScreenLayer layer){
            float scale=Hud.Scale;
            var cam=hoops21Game.GameCamera;
            if(cam==null)return;
            var me=hoops21Game.Events16Player;
            var at=Hoops21World(me,hoops21Game.Hoops21Ground(me)+1.3f)+cam.transform.right*.65f;
            var s=cam.WorldToScreenPoint(at);
            if(s.z<=0)return;
            var centre=new Vector2(s.x/scale,(Screen.height-s.y)/scale);
            // Move a single viewport with the player. Tick positions stay fixed inside it.
            layer.Open(centre.x,centre.y-56,50,112);
            const int ticks=28;
            float full=Hoops21Top*1.45f;
            for(int i=0;i<ticks;i++){
                float t=(i+.5f)/ticks*full;
                float a=Mathf.Lerp(-55,55,(i+.5f)/ticks)*Mathf.Deg2Rad;
                bool sweet=Mathf.Abs(t-Hoops21Top)<=Hoops21Window;
                bool lit=t<=hoops21Charge;
                var c=sweet?Hoops21Mint:lit?Hoops21Gold:Hoops21Shade;
                if(sweet&&!lit)c.a=.55f;
                float wide=sweet?8:5;
                layer.Block(Mathf.Cos(a)*42-wide*.5f,54-Mathf.Sin(a)*52,wide,4,0,c);
            }
            layer.Close();
        }
    }
}
