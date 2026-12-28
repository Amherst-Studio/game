using System.Collections.Generic;
using UnityEngine;

// Factions28: the rules. Pure code, no Unity objects, so it can be tested alone (_builds/factions28/rules).
// The world is asked only through Factions28Bars (the yard), Factions28Sight, Factions28Officer and Factions28Say.
// What a fight does, who lies where and what GREET and PAY answer is Fight and Net; this file only counts it.
// State: one per yard and player, ten times a second (DESIGN.md, section 3). Yard 0 the Overdues, 1 Loose Gravel.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // ------------------------------------------------------------ numbers
        const float Factions28HalfX=24,Factions28HalfY=20;                 // the yard: 48 x 40 m, square to the map
        const float Factions28Ring=25,Factions28Gone=30,Factions28Leash=45,Factions28Officers=40;
        const float Factions28RoadSide=2.5f,Factions28RoadCopy=240;        // segments kept: the 120 m of the rules and the walk along the verge
        const float Factions28Grace=3,Factions28GraceShort=1.5f;
        const float Factions28FirstFor=12,Factions28FirstArmed=8,Factions28LastFor=10,Factions28LastArmed=7,Factions28LastCar=14,Factions28LastBike=8;
        const float Factions28OutFor=2,Factions28FightMost=120,Factions28LostFor=6,Factions28SearchFor=12,Factions28CalmFor=20;
        const float Factions28MoveMost=30,Factions28AfterPage=5,Factions28Fade=480,Factions28WelcomeFor=180,Factions28PeaceFor=60;
        const float Factions28Health=90,Factions28ShotFor=8,Factions28Again=120,Factions28Thrice=600;

        // ------------------------------------------------------------ the two yards and twelve members
        static readonly Vector2[] factions28Centre={new Vector2(-2068,4548),new Vector2(-1960,-5312)};
        static readonly Vector2[] factions28U={new Vector2(.848f,-.530f),new Vector2(.604f,-.797f)};     // along the road
        static readonly Vector2[] factions28V={new Vector2(.530f,.848f),new Vector2(-.797f,-.604f)};     // towards it
        static Vector2 Factions28Point(int yard,float a,float b)=>factions28Centre[yard]+factions28U[yard]*a+factions28V[yard]*b;
        static readonly string[] factions28Names={"Zuri","Jorge","Aoi","Omari","Bo","Jorge","Walter","Sunita","Vivian","Grace","Walter","Grace"};
        static readonly float[] factions28Scale={1,1.03f,.97f,1.05f,1.06f,.94f,1.02f,.96f,.98f,.99f,.95f,1.05f};
        // What each one owns. Faction28Member.arm is what is in the hand just now.
        static readonly Faction28Arm[] factions28Owns={
            Faction28Arm.None,Faction28Arm.None,Faction28Arm.Pistol,Faction28Arm.None,Faction28Arm.Bat,Faction28Arm.None,
            Faction28Arm.None,Faction28Arm.None,Faction28Arm.Pistol,Faction28Arm.Bat,Faction28Arm.None,Faction28Arm.None};
        static readonly float[] factions28BikeA={-4.5f,-1.5f,1.5f,4.5f};const float Factions28BikeB=7;

        // ------------------------------------------------------------ what the rules keep
        sealed class Faction28Case {
            public bool inside,held,noticed,called;
            public float inFor,outFor,lost,fight,moved,chased,bikeFor,fade=Factions28Fade;
            public float hitAt=-999,leftAt=-999,start1=-999,start2=-999;    // the last two warnings began
            public int knocked,edge=-1;                                     // members knocked out in this fight; exit edge
            public int koDay=-1,bloodDay=-1;
            public bool won;                                                // the gang gave up: peace until they leave
            public Vector2 seen;                                            // where the player was last seen
            public Faction28Mood mood;public int warnings;                  // to notice that the mood was wiped
            // Everything about visits, returns and grace. The grudge's own days stay.
            public void Forget(){
                inside=held=noticed=called=won=false;knocked=warnings=0;edge=-1;
                inFor=outFor=lost=fight=moved=chased=bikeFor=0;hitAt=leftAt=start1=start2=-999;
            }
        }
        readonly Faction28Case[,] factions28Case=new Faction28Case[2,Factions28Seats];
        readonly bool[] factions28Open=new bool[2],factions28Seen=new bool[2];   // seen: the player has been there (the map)
        readonly int[] factions28Want=new int[2],factions28Dead=new int[2];
        float factions28Played;
        static float factions28RuleHour=>Valley.Hour;
        static bool factions28Wet=>Valley.Weather==2;
        int factions28LastDay=-1;                       // missions13Day when last looked at
        // New or just loaded: whoever is wanted is simply there, however near a player is.
        readonly bool[] factions28Fresh=new bool[2];bool factions28Counted;
        // The fight closes a yard for ten minutes when police break up a gunfight.
        partial void Factions28Broken(int yard,ref bool closed);

        void Factions28Muster(){
            factions28Fresh[0]=factions28Fresh[1]=true;factions28Counted=false;
            for(int y=0;y<2;y++)for(int p=0;p<Factions28Seats;p++)factions28Case[y,p]=new Faction28Case();
            for(int i=0;i<factions28Members.Length;i++){
                var m=factions28Members[i];m.yard=i/6;m.health=Factions28Health;m.harm=0;m.target=-1;
                m.present=m.dead=m.down=m.outOfFight=m.seated=m.onFoot=false;m.arm=Faction28Arm.None;m.role=Faction28Role.None;
                m.map=m.goal=m.face=factions28Centre[m.yard];
            }
            for(int i=0;i<factions28Bikes.Length;i++){
                var b=factions28Bikes[i];b.map=Factions28Point(1,factions28BikeA[i],Factions28BikeB);
                b.yaw=Mathf.Atan2(factions28V[1].x,-factions28V[1].y);b.fallen=false;b.fall=0;
            }
        }

        // ------------------------------------------------------------ roads and the rectangle
        struct Faction28Seg { public Vector2 a,b;public float half; }
        readonly List<Faction28Seg>[] factions28Roads={new List<Faction28Seg>(48),new List<Faction28Seg>(48)};
        static float Factions28SegDistance(Vector2 p,Vector2 a,Vector2 b){
            var ab=b-a;float q=ab.sqrMagnitude;
            float t=q<1e-6f?0:Mathf.Clamp01(Vector2.Dot(p-a,ab)/q);
            return (p-a-ab*t).magnitude;
        }
        void Factions28AddRoad(Vector2 a,Vector2 b,float half){
            for(int y=0;y<2;y++)
                if(Factions28SegDistance(factions28Centre[y],a,b)<Factions28RoadCopy)factions28Roads[y].Add(new Faction28Seg{a=a,b=b,half=half});
        }
        // Metres to the nearest road and its verge of 2.5 m; 0 or less: on it.
        float Factions28RoadGap(Vector2 p,int yard){
            float best=1e9f;var list=factions28Roads[yard];
            for(int i=0;i<list.Count;i++){
                var s=list[i];
                float d=Factions28SegDistance(p,s.a,s.b)-s.half-Factions28RoadSide;
                if(d<best)best=d;
            }
            return best;
        }
        bool Factions28Road(Vector2 p,int yard)=>Factions28RoadGap(p,yard)<=0;
        bool Factions28Inside(Vector2 p,int yard,float margin){
            var d=p-factions28Centre[yard];
            return Mathf.Abs(d.x)<=Factions28HalfX+margin&&Mathf.Abs(d.y)<=Factions28HalfY+margin;
        }
        // Metres outside the yard, 0 inside.
        static float Factions28Outside(Vector2 p,int yard){
            var d=p-factions28Centre[yard];
            float x=Mathf.Max(0,Mathf.Abs(d.x)-Factions28HalfX),y=Mathf.Max(0,Mathf.Abs(d.y)-Factions28HalfY);
            return Mathf.Sqrt(x*x+y*y);
        }

        // ------------------------------------------------------------ hours
        static bool Factions28Hours(int yard,float hour)=>yard==0?hour>=11||hour<1.5f:hour>=9&&hour<23.5f;
        static int Factions28Strength(int yard,float hour,bool wet){
            if(!Factions28Hours(yard,hour))return 0;
            if(yard==0)return hour<1.5f||hour>=23?4:hour>=16?6:3;
            return (hour>=17?6:4)-(wet?2:0);
        }
        // Who should be there: by the hour, and nobody leaves or a yard closes in the middle of a warning or a fight.
        void Factions28Opening(){
            factions28Counted=true;
            for(int y=0;y<2;y++){
                bool heated=false;
                for(int p=0;p<Factions28Seats;p++){var s=factions28Mood[y,p].state;heated|=s>=Faction28State.First&&s<=Faction28State.Searching;}
                bool broken=false;Factions28Broken(y,ref broken);
                if(broken){factions28Open[y]=false;factions28Want[y]=0;continue;}
                bool hours=Factions28Hours(y,factions28RuleHour);
                int n=hours?Factions28Strength(y,factions28RuleHour,factions28Wet):factions28Want[y];
                if(heated)n=Mathf.Max(n,factions28Want[y]);
                factions28Open[y]=hours||heated;
                factions28Want[y]=factions28Open[y]?n:0;
            }
        }
        // Whether a dead member's body still lies on this machine (Factions28.cs).
        partial void Factions28Lies(Faction28Member m,ref bool lies);
        void Factions28Calendar(){
            if(factions28LastDay>=0&&missions13Day!=factions28LastDay)for(int y=0;y<2;y++)factions28Dead[y]=0;
            factions28LastDay=missions13Day;
            // Back the next day, but not while the body is still lying there: only then is there a body to give them.
            foreach(var m in factions28Members){
                if(!m.dead||(factions28Dead[m.yard]>>(m.index%6)&1)!=0)continue;
                bool lies=false;Factions28Lies(m,ref lies);
                if(lies)continue;
                m.dead=m.down=m.outOfFight=false;m.health=Factions28Health;m.harm=0;m.downFor=0;
            }
        }

        // ------------------------------------------------------------ the step
        void Factions28Rules(float dt){                                        // 10 times per second
            factions28Played+=dt;
            Factions28Calendar();
            Factions28Opening();
            for(int y=0;y<2;y++)for(int p=0;p<Factions28Seats;p++)Factions28Judge(y,p,dt);
        }
        static bool Factions28Able(Faction28Member m)=>m.present&&!m.dead&&!m.down&&!m.outOfFight;
        bool Factions28Sighted(int yard,Vector2 p,float range){
            for(int i=yard*6;i<yard*6+6;i++){
                var m=factions28Members[i];
                if(Factions28Able(m)&&(m.map-p).sqrMagnitude<=range*range&&Factions28Sight(m,p))return true;
            }
            return false;
        }
        // The lead if they can, else whoever stands nearest.
        int Factions28Warner(int yard,Vector2 p){
            var lead=factions28Members[yard*6];
            if(Factions28Able(lead)&&(lead.map-p).sqrMagnitude<40*40)return lead.index;
            int best=-1;float near=1e9f;
            for(int i=yard*6;i<yard*6+6;i++){
                var m=factions28Members[i];
                if(!Factions28Able(m))continue;
                float d=(m.map-p).sqrMagnitude;
                if(d<near){near=d;best=i;}
            }
            return best;
        }
        // A line from the warner, else from the nearest.
        void Factions28Call(int yard,int who,string situation){
            var mood=factions28Mood[yard,who];
            int i=mood.warner>=0&&Factions28Able(factions28Members[mood.warner])?mood.warner:Factions28Warner(yard,factions28Who[who].map);
            if(i>=0)Factions28Say(i,situation);
        }

        static float Factions28Allowed(Faction28State state,Faction28Who w,Faction28Mood m){
            if(m.reason==1&&state==Faction28State.Last)return Factions28LastBike;
            if(w.armed)return state==Faction28State.First?Factions28FirstArmed:Factions28LastArmed;
            if(state==Faction28State.First)return Factions28FirstFor;
            return w.foot?Factions28LastFor:Factions28LastCar;
        }
        // Back to nothing. The grudge, the peace and the day's marks stay.
        void Factions28Quiet(int yard,int who){
            var m=factions28Mood[yard,who];var c=factions28Case[yard,who];
            m.state=Faction28State.Unaware;m.clock=0;m.warner=-1;m.reason=0;m.theyBegan=false;
            c.inFor=c.outFor=c.lost=c.fight=c.bikeFor=0;c.knocked=0;c.held=c.noticed=c.called=false;c.edge=-1;
        }
        // A new warning. state: First, or Last when it starts there.
        void Factions28Warn(int yard,int who,Faction28State state,bool back,byte reason){
            var m=factions28Mood[yard,who];var c=factions28Case[yard,who];var w=factions28Who[who];
            bool third=factions28Played-c.start2<Factions28Thrice;
            if(third||m.grudge>=2)state=Faction28State.Last;
            c.start2=c.start1;c.start1=factions28Played;
            m.state=state;m.reason=reason;m.clock=Factions28Allowed(state,w,m);m.theyBegan=false;m.visits++;
            c.moved=c.chased=c.outFor=c.inFor=c.bikeFor=0;c.held=false;c.noticed=true;c.edge=-1;
            m.warner=Factions28Warner(yard,w.map);
            Factions28Exit(yard,who);
            Factions28Call(yard,who,reason==1?"bike":back?"again":state==Faction28State.First?"first":"last");
        }
        // Over for this player: walk back, then watch or forget.
        void Factions28End(int yard,int who,string situation){
            var m=factions28Mood[yard,who];var c=factions28Case[yard,who];
            if(situation!=null)Factions28Call(yard,who,situation);
            m.state=Faction28State.Calming;m.clock=Factions28CalmFor;m.warner=-1;
            m.theyBegan=false;                              // whoever strikes now is the attacker
            c.leftAt=factions28Played;c.inFor=c.outFor=c.lost=0;c.held=false;
        }
        void Factions28Hostile(int yard,int who,bool theyBegan){
            var m=factions28Mood[yard,who];var c=factions28Case[yard,who];
            m.state=Faction28State.Hostile;m.theyBegan=theyBegan;m.clock=Factions28FightMost;
            c.fight=c.lost=0;c.knocked=0;c.seen=factions28Who[who].map;
            if(theyBegan)Factions28Call(yard,who,"stay");            // else the fight says what hurt
        }
        // The arrow: the nearest edge with nothing solid in the way. A map point a metre outside.
        static Vector2 Factions28Edge(int yard,Vector2 p,int edge){
            var d=p-factions28Centre[yard];
            float x=Mathf.Clamp(d.x,-Factions28HalfX,Factions28HalfX),y=Mathf.Clamp(d.y,-Factions28HalfY,Factions28HalfY);
            if(edge<2)x=edge==0?-Factions28HalfX-1:Factions28HalfX+1;
            else y=edge==2?-Factions28HalfY-1:Factions28HalfY+1;
            return factions28Centre[yard]+new Vector2(x,y);
        }
        bool Factions28Clear(int yard,Vector2 from,Vector2 to){
            var d=to-from;float far=d.magnitude;
            for(float s=1;s<far;s+=1)if(Factions28Bars(from+d*(s/far),yard))return false;
            return true;
        }
        void Factions28Exit(int yard,int who){
            var m=factions28Mood[yard,who];var c=factions28Case[yard,who];var p=factions28Who[who].map;
            int best=-1;float near=1e9f;bool clear=false;
            for(int e=0;e<4;e++){
                var q=Factions28Edge(yard,p,e);
                float d=(q-p).magnitude;
                if(e==c.edge)d-=2;                                  // the arrow does not jump back and forth at a diagonal
                if(clear&&d>=near)continue;
                bool open=Factions28Clear(yard,p,q);
                if(open&&!clear||open==clear&&d<near){best=e;near=d;clear=open;}
            }
            c.edge=best;m.exit=Factions28Edge(yard,p,best);
        }
        // Walking out: faster than .5 m/s towards the arrow, or away from the middle of the yard.
        static bool Factions28Outward(int yard,Faction28Who w,Faction28Mood m){
            if(w.outward)return true;
            if(w.vel.sqrMagnitude<.25f)return false;
            var to=m.exit-w.map;
            if(to.sqrMagnitude>.01f&&Vector2.Dot(w.vel,to.normalized)>.5f)return true;
            var d=w.map-factions28Centre[yard];
            float x=Mathf.Abs(d.x)<.5f?0:w.vel.x*Mathf.Sign(d.x),y=Mathf.Abs(d.y)<.5f?0:w.vel.y*Mathf.Sign(d.y);
            return x>.5f||y>.5f;
        }
        bool Factions28ByBike(Vector2 p){
            for(int i=0;i<factions28Bikes.Length;i++){
                var b=factions28Bikes[i];
                var nose=new Vector2(Mathf.Sin(b.yaw),-Mathf.Cos(b.yaw));
                if(Factions28SegDistance(p,b.map-nose*.7f,b.map+nose*.7f)<=1.4f)return true;     // a metre from a .8 m wide bike
            }
            return false;
        }
        static void Factions28Grudge(Faction28Mood m,Faction28Case c,int add){
            m.grudge=Mathf.Min(3,m.grudge+add);c.fade=Factions28Fade;
        }

        void Factions28Judge(int yard,int who,float dt){
            var w=factions28Who[who];var m=factions28Mood[yard,who];var c=factions28Case[yard,who];
            // A new mood, or one wiped for a new player in the seat: nothing of the old one counts.
            if(c.mood!=m||m.visits<c.warnings){c.Forget();c.mood=m;}
            c.warnings=m.visits;
            if(m.grudge>0&&!(m.blood&&missions13Day==c.bloodDay)){
                c.fade-=dt;
                if(c.fade<=0){m.grudge--;c.fade=Factions28Fade;if(m.grudge==0)m.blood=false;}
            }
            if(m.peace>0)m.peace=Mathf.Max(0,m.peace-dt);
            // Whoever beat them is left alone for as long as they stay, and a minute at least.
            if(c.won){
                if(!w.here||Factions28Outside(w.map,yard)>0)c.won=false;
                else m.peace=Mathf.Max(m.peace,1);
            }
            if(m.welcome>0)m.welcome=Mathf.Max(0,m.welcome-dt);
            if(!w.here){if(m.state!=Faction28State.Unaware)Factions28Quiet(yard,who);return;}
            float out_=Factions28Outside(w.map,yard);
            if(m.state==Faction28State.Unaware&&out_>Factions28Gone){c.inside=false;c.bikeFor=0;return;}       // far away: nothing to do
            // In from half a metre inside, out from half a metre outside.
            if(c.inside){if(!Factions28Inside(w.map,yard,.5f))c.inside=false;}
            else if(Factions28Inside(w.map,yard,-.5f))c.inside=true;
            bool open=factions28Open[yard],road=Factions28Road(w.map,yard);
            bool exempt=w.busy||w.immune||m.peace>0||m.welcome>0;
            bool trespass=open&&c.inside&&!road&&!exempt;
            bool warned=m.state==Faction28State.First||m.state==Faction28State.Last;
            if(warned&&(w.busy||w.immune)){m.state=Faction28State.Watching;m.clock=0;m.warner=-1;c.inFor=0;warned=false;}
            if(warned||m.state==Faction28State.Hostile||m.state==Faction28State.Searching)Factions28Exit(yard,who);

            // A metre from a bike for two seconds.
            if(yard==1&&trespass&&w.foot&&Factions28ByBike(w.map)&&Factions28Sighted(yard,w.map,40)){
                c.bikeFor+=dt;
                if(c.bikeFor>=2&&m.state!=Faction28State.Last&&m.state!=Faction28State.Hostile&&m.state!=Faction28State.Searching){
                    Factions28Warn(yard,who,Faction28State.Last,false,1);return;
                }
            }else c.bikeFor=0;

            switch(m.state){
                case Faction28State.Unaware:
                    if(open&&out_<=Factions28Ring){m.state=Faction28State.Watching;c.inFor=c.outFor=0;c.noticed=c.called=false;}
                    break;
                case Faction28State.Watching:{
                    if(!open||out_>Factions28Gone){Factions28Quiet(yard,who);break;}
                    if(exempt)c.inFor=0;
                    else if(trespass&&Factions28Sighted(yard,w.map,40)){
                        c.outFor=0;
                        bool back=factions28Played-c.leftAt<Factions28Again;
                        c.inFor+=dt;
                        float grace=w.armed||m.grudge>=1?Factions28GraceShort:Factions28Grace;
                        if(back||c.inFor>=grace-.001f){Factions28Warn(yard,who,Faction28State.First,back,0);break;}
                    }else if(!c.inside){
                        c.outFor+=dt;
                        if(c.outFor>=Factions28OutFor)c.inFor=0;
                    }
                    if(!c.noticed&&!c.inside&&out_<=Factions28Ring&&Factions28Sighted(yard,w.map,8)){c.noticed=true;Factions28Call(yard,who,"notice");}
                    if(m.grudge>=3&&!c.called&&!c.inside&&out_<=12&&Factions28Able(factions28Members[yard*6])){
                        c.called=true;Factions28Say(yard*6,"again");
                    }
                    break;
                }
                case Faction28State.First:
                case Faction28State.Last:{
                    if(!c.inside){
                        c.outFor+=dt;
                        if(c.outFor>=Factions28OutFor)Factions28End(yard,who,"leave");
                        break;
                    }
                    c.outFor=0;
                    if(!Factions28Sighted(yard,w.map,40))break;             // nobody to say it: the clock waits
                    if(m.warner<0||!Factions28Able(factions28Members[m.warner]))m.warner=Factions28Warner(yard,w.map);
                    m.clock=Mathf.Min(m.clock,Factions28Allowed(m.state,w,m));
                    bool paused=false;
                    if(w.held||w.down){c.held=paused=true;}
                    else if(c.held){c.held=false;m.clock=Mathf.Max(m.clock,Factions28AfterPage);}
                    bool leaving=Factions28Outward(yard,w,m)||w.leavingCar;
                    if(!paused&&w.chased&&c.chased<Factions28MoveMost){c.chased+=dt;paused=true;}
                    if(!paused&&leaving&&c.moved<Factions28MoveMost){c.moved+=dt;paused=true;}
                    if(!paused)m.clock-=dt;
                    if(m.clock>.001f||w.held||w.down)break;
                    if(m.state==Faction28State.First){
                        m.state=Faction28State.Last;m.clock=Factions28Allowed(m.state,w,m);
                        Factions28Call(yard,who,"last");
                    }else if(!leaving&&!(m.warner>=0&&Factions28Officer(factions28Members[m.warner].map,Factions28Officers)))
                        Factions28Hostile(yard,who,true);                   // not on the way out, not before an officer
                    else m.clock=0;
                    break;
                }
                case Faction28State.Hostile:
                case Faction28State.Searching:{
                    bool shot=factions28Played-c.hitAt<Factions28ShotFor;
                    bool sees=(shot||!road&&out_<=Factions28Leash)&&Factions28Sighted(yard,w.map,shot?90:40);
                    c.fight+=dt;
                    bool able=false;
                    for(int i=yard*6;i<yard*6+6;i++){var g=factions28Members[i];able|=g.present&&!g.dead&&!g.outOfFight;}
                    if(!able){Factions28End(yard,who,null);break;}
                    if(c.fight>=Factions28FightMost){Factions28End(yard,who,"flee");break;}
                    if(m.state==Faction28State.Hostile){
                        c.lost=sees?0:c.lost+dt;
                        if(sees)c.seen=w.map;
                        if(out_>Factions28Leash&&!shot||c.lost>=Factions28LostFor-.001f){m.state=Faction28State.Searching;m.clock=Factions28SearchFor;}
                        else m.clock=Factions28FightMost-c.fight;
                    }else if(sees){m.state=Faction28State.Hostile;c.lost=0;c.seen=w.map;}
                    else{
                        m.clock-=dt;
                        if(m.clock<=.001f)Factions28End(yard,who,"flee");
                    }
                    break;
                }
                case Faction28State.Calming:{
                    m.clock-=dt;
                    if(trespass&&Factions28Sighted(yard,w.map,40)){Factions28Warn(yard,who,Faction28State.First,true,0);break;}
                    if(m.clock>0)break;
                    Factions28Quiet(yard,who);
                    if(open&&out_<=Factions28Ring){m.state=Faction28State.Watching;c.noticed=true;}
                    break;
                }
            }
        }

        // ------------------------------------------------------------ from outside
        // The only way in from outside. attack: hostile at once. Else straight to the last warning.
        void Factions28Provoke(int yard,int who,bool attack,byte reason){
            if((uint)yard>1||(uint)who>=Factions28Seats)return;
            var m=factions28Mood[yard,who];var c=factions28Case[yard,who];var w=factions28Who[who];
            bool anyone=false;
            for(int i=yard*6;i<yard*6+6;i++)anyone|=factions28Members[i].present&&!factions28Members[i].dead;
            if(!anyone)return;
            m.welcome=0;
            if(attack){
                c.hitAt=factions28Played;c.won=false;m.peace=0;
                if(m.state==Faction28State.Searching){m.state=Faction28State.Hostile;c.lost=0;}
                else if(m.state!=Faction28State.Hostile){
                    Factions28Grudge(m,c,1);
                    Factions28Hostile(yard,who,false);
                }else c.lost=0;
                m.reason=reason;
                Factions28Exit(yard,who);
                return;
            }
            if(m.peace>0||m.state==Faction28State.Last||m.state==Faction28State.Hostile||m.state==Faction28State.Searching)return;
            if(m.state==Faction28State.First){
                m.state=Faction28State.Last;m.reason=reason;m.clock=Factions28Allowed(m.state,w,m);
                Factions28Call(yard,who,reason==1?"bike":"last");
                return;
            }
            Factions28Warn(yard,who,Faction28State.Last,false,reason);
        }
        // The fight part: two thirds are out (playerDown false), or the gang has knocked the player out. It says so.
        void Factions28FightOver(int yard,int who,bool playerDown){
            if((uint)yard>1||(uint)who>=Factions28Seats)return;
            var m=factions28Mood[yard,who];var c=factions28Case[yard,who];
            if(playerDown){
                m.peace=Factions28PeaceFor;
                if(m.grudge>0&&c.koDay!=missions13Day){
                    m.grudge--;c.koDay=missions13Day;
                    if(m.grudge==0)m.blood=false;
                }
            }
            if(m.state!=Faction28State.Unaware)Factions28End(yard,who,null);
        }
        // The gang broke and gave this player up.
        void Factions28GaveUp(int yard,int who){
            if((uint)yard>1||(uint)who>=Factions28Seats)return;
            factions28Mood[yard,who].peace=Factions28PeaceFor;factions28Case[yard,who].won=true;
        }
        void Factions28Knocked(int member,int who,bool killed){
            if((uint)member>11||(uint)who>=Factions28Seats)return;
            var g=factions28Members[member];int yard=g.yard,bit=1<<(member%6);
            var m=factions28Mood[yard,who];var c=factions28Case[yard,who];
            g.outOfFight=true;
            if(killed){
                factions28Dead[yard]|=bit;g.dead=true;g.present=false;
                m.blood=true;c.bloodDay=missions13Day;Factions28Grudge(m,c,3);
                Factions28Bled(yard,who);
            }else if((c.knocked&bit)==0){c.knocked|=bit;Factions28Grudge(m,c,1);}
        }

        // Somebody was killed: PAY waits for the next day. Net keeps that day for its answer.
        partial void Factions28Bled(int yard,int who);

        // ------------------------------------------------------------ saving (section 9). The own player's only
        static readonly string[] factions28Keys={"factions28.v1.overdues.","factions28.v1.gravel."};
        // The days Net and Fight keep for the own player (paid, visited, somebody killed; what was dropped): load or hand out.
        partial void Factions28Days(bool load,int[] paid,int[] visit,int[] blood,ref int loot,ref int lootDay);
        void Factions28Write(Valley.Store s){
            int[] paid={-1,-1},visit={-1,-1},blood={-1,-1};int loot=0,lootDay=-1;
            Factions28Days(false,paid,visit,blood,ref loot,ref lootDay);
            for(int y=0;y<2;y++){
                var m=factions28Mood[y,0];var c=factions28Case[y,0];var k=factions28Keys[y];
                s.SetInt(k+"grudge",m.grudge);s.SetFloat(k+"decay",c.fade);
                s.SetInt(k+"blood",m.blood?c.bloodDay:-1);s.SetInt(k+"koday",c.koDay);
                s.SetInt(k+"paidday",paid[y]);s.SetInt(k+"visitday",visit[y]);s.SetBool(k+"seen",factions28Seen[y]);
                s.SetInt(k+"dead",factions28Dead[y]);s.SetInt(k+"day",missions13Day);
            }
            s.SetInt("factions28.v1.loot",loot);s.SetInt("factions28.v1.lootday",lootDay);
        }
        void Factions28Read(Valley.Store s){
            int[] paid=new int[2],visit=new int[2],blood=new int[2];
            factions28Fresh[0]=factions28Fresh[1]=true;factions28Counted=false;
            foreach(var g in factions28Members){g.present=g.down=g.outOfFight=false;g.downFor=0;g.health=Factions28Health;g.harm=0;}
            factions28LastDay=s.Has(factions28Keys[0]+"day")?s.GetInt(factions28Keys[0]+"day"):-1;
            for(int y=0;y<2;y++){
                var m=factions28Mood[y,0];var k=factions28Keys[y];
                var c=factions28Case[y,0]=new Faction28Case();
                Factions28Quiet(y,0);m.peace=m.welcome=0;m.visits=0;
                m.grudge=Mathf.Clamp(s.GetInt(k+"grudge"),0,3);
                c.fade=Mathf.Clamp(s.GetFloat(k+"decay",Factions28Fade),0,Factions28Fade);
                c.bloodDay=s.GetInt(k+"blood",-1);m.blood=m.grudge>0&&c.bloodDay>=0;
                c.koDay=s.GetInt(k+"koday",-1);
                paid[y]=s.GetInt(k+"paidday",-1);visit[y]=s.GetInt(k+"visitday",-1);blood[y]=c.bloodDay;
                factions28Seen[y]=s.GetBool(k+"seen");
                factions28Dead[y]=s.GetInt(k+"dead")&63;
                for(int i=0;i<6;i++){
                    var g=factions28Members[y*6+i];
                    g.dead=(factions28Dead[y]>>i&1)!=0;
                    if(g.dead)g.present=false;
                }
            }
            int loot=s.GetInt("factions28.v1.loot"),lootDay=s.GetInt("factions28.v1.lootday",-1);
            Factions28Days(true,paid,visit,blood,ref loot,ref lootDay);
        }
    }
}
