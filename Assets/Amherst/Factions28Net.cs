using UnityEngine;
using Amherst.Net16;
using static Amherst.WorldData;

// Factions28: playing together, and who the players are.
// The host decides everything. A guest sends what it did (12), what it asks (13) and what state it
// is in (14); the host sends the yard (10), lines (11) and answers (13). Every value that arrives
// is checked. An exception here switches off Factions28 only.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // factions28-wire begin
        // What goes over the wire, and nothing of Unity: _builds/factions28/fight reads it back.
        // Every Write follows the message kind; every Read clears r.Ok on a value it does not know.
        static class Factions28Wire{
            public const int Present=1,Out=2,Down=4,Seated=8,OnFoot=16,Dead=32;          // a member's bits
            public const int Held=1,Bat=2,Knife=4,Leaving=8,Braking=16,Knocked=32;       // message 14
            public const int Member=0,Bike=1,Nobody=2;                                   // what was hit
            public const int Said=0,Pulled=1,Loot=2,Struck=3;                            // the host's answers
            public const int MostPrice=500;
            const float Edge=40000,Turn=3.15f,Far=327;

            public struct Body{public int bits,pose,arm,role,swing,blow,hurt;public float x,y,heading,pace;}   // x, y: from the yard's centre
            public sealed class Yard{
                public int yard,stamp,state,grudge,reason,warner,bikes,offer126;public bool open,blood;
                public float clock,exitX,exitY;
                public readonly Body[] body=new Body[6];
            }
            public struct Hit{public int yard,target,index,how,harm;public float heading,speed;public bool fault;}
            public struct Answer{public int type,what,yard,member,price;public bool yes;public float x,y;}

            static float Within(float v,float most)=>float.IsNaN(v)?0:v<-most?-most:v>most?most:v;
            static int Upto(int v,int most)=>v<0?0:v>most?most:v;
            static int Flag(Net16Reader r,int below){int v=r.Byte();if(v>=below)r.Ok=false;return r.Ok?v:0;}

            public static void Write(Net16Writer w,Yard s){
                w.Byte(s.yard);w.I32(s.stamp);w.Byte((s.open?1:0)|(s.blood?2:0)|(s.offer126<<2));w.Byte(s.state);
                w.U16(Upto((int)(Within(s.clock,6000)*10+.5f),60000));w.Byte(Upto(s.grudge,255));w.Byte(s.reason);
                w.Fixed32(Within(s.exitX,Edge),100);w.Fixed32(Within(s.exitY,Edge),100);
                w.Byte(Upto(s.warner+1,12));w.Byte(s.bikes&15);
                for(int k=0;k<6;k++){
                    var b=s.body[k];
                    w.Byte(b.bits&63);w.Byte(b.pose);w.Byte(b.arm);w.Byte(b.role);w.Byte(b.swing&255);w.Byte(b.blow&255);w.Byte(b.hurt&255);
                    w.Fixed16(Within(b.x,Far),100);w.Fixed16(Within(b.y,Far),100);
                    w.Fixed16(Within(b.heading,Turn-.005f),10000);
                    w.Byte(Upto((int)(Within(b.pace,2)*127),254));
                }
            }
            public static bool Read(Net16Reader r,Yard s){
                s.yard=Flag(r,2);s.stamp=r.I32();
                int flags=Flag(r,16);s.open=(flags&1)!=0;s.blood=(flags&2)!=0;s.offer126=flags>>2;
                s.state=Flag(r,7);s.clock=r.U16()*.1f;s.grudge=r.Byte();s.reason=Flag(r,4);
                s.exitX=r.Fixed32(100,Edge);s.exitY=r.Fixed32(100,Edge);
                s.warner=Flag(r,13)-1;s.bikes=Flag(r,16);
                for(int k=0;k<6;k++){
                    var b=new Body{bits=Flag(r,64),pose=Flag(r,16),arm=Flag(r,3),role=Flag(r,9),swing=r.Byte(),blow=r.Byte(),hurt=r.Byte()};
                    b.x=r.Fixed16(100);b.y=r.Fixed16(100);b.heading=r.Fixed16(10000);b.pace=r.Byte()/127f;
                    if(b.heading<-Turn||b.heading>Turn)r.Ok=false;
                    s.body[k]=b;
                }
                return r.Ok=r.Ok&&r.Left==0;
            }
            public static void WriteSay(Net16Writer w,int member,int situation,int line,bool night){
                w.Byte(member);w.Byte(situation);w.Byte(line);w.Bool(night);
            }
            public static bool ReadSay(Net16Reader r,out int member,out int situation,out int line,out bool night){
                member=Flag(r,12);situation=r.Byte();line=r.Byte();night=Flag(r,2)!=0;
                return r.Ok=r.Ok&&r.Left==0;
            }
            public static void WriteHit(Net16Writer w,in Hit h){
                w.Byte(h.yard);w.Byte(h.target);w.Byte(h.index);w.Byte(h.how);
                w.Fixed16(Within(h.heading,Turn-.005f),10000);w.U16((int)(Within(h.speed<0?0:h.speed,60)*100));w.Bool(h.fault);w.Byte(Upto(h.harm,255));
            }
            public static bool ReadHit(Net16Reader r,out Hit h){
                h=new Hit{yard=Flag(r,2),target=Flag(r,3),index=r.Byte(),how=Flag(r,9)};
                h.heading=r.Fixed16(10000);h.speed=Within(r.U16()*.01f,60);h.fault=Flag(r,2)!=0;
                if(h.heading<-Turn||h.heading>Turn)r.Ok=false;
                h.harm=r.Byte();
                if(h.target==Member?h.index>=12||h.index/6!=h.yard:h.target==Bike?h.yard!=1||h.index>=4:h.index!=0)r.Ok=false;
                return r.Ok=r.Ok&&r.Left==0;
            }
            public static void WriteAsk(Net16Writer w,int what,int yard,int cash){w.Byte(what);w.Byte(yard);w.I32(cash<0?0:cash);}
            public static bool ReadAsk(Net16Reader r,out int what,out int yard,out int cash){
                what=Flag(r,3);yard=Flag(r,2);cash=r.I32();
                if(cash<0)r.Ok=false;
                return r.Ok=r.Ok&&r.Left==0;
            }
            public static void WriteAnswer(Net16Writer w,in Answer a){
                w.Byte(a.type);
                if(a.type==Said){w.Byte(a.what);w.Byte(a.yard);w.Bool(a.yes);w.I32(Upto(a.price,MostPrice));}
                else if(a.type==Loot){w.Byte(a.member);w.Fixed32(Within(a.x,Edge),100);w.Fixed32(Within(a.y,Edge),100);}
            }
            public static bool ReadAnswer(Net16Reader r,out Answer a){
                a=new Answer{type=Flag(r,4)};
                if(a.type==Said){
                    a.what=Flag(r,3);a.yard=Flag(r,2);a.yes=Flag(r,2)!=0;a.price=r.I32();
                    if(a.price<0||a.price>MostPrice)r.Ok=false;
                }else if(a.type==Loot){a.member=Flag(r,12);a.x=r.Fixed32(100,Edge);a.y=r.Fixed32(100,Edge);}
                return r.Ok=r.Ok&&r.Left==0;
            }
            public static void WriteMe(Net16Writer w,int bits,int sinceJump,int health){
                w.Byte(bits&63);w.Byte(Upto(sinceJump,255));w.Byte(Upto(health,100));
            }
            public static bool ReadMe(Net16Reader r,out int bits,out int sinceJump,out int health){
                bits=Flag(r,64);sinceJump=r.Byte();health=Flag(r,101);
                return r.Ok=r.Ok&&r.Left==0;
            }
        }
        // factions28-wire end

        const float Factions28NetYardReach=175,Factions28NetSayReach=60,Factions28NetNear=200,Factions28NetTalk=8,Factions28NetHitReach=4;

        readonly Coop16Track[] factions28NetTracks=new Coop16Track[12];
        readonly Factions28Wire.Yard factions28NetOut=new Factions28Wire.Yard(),factions28NetIn=new Factions28Wire.Yard();
        readonly int[] factions28NetStamp=new int[2];
        readonly float[] factions28NetHeard=new float[2];                                 // guest: when a yard was last heard, 0 never
        readonly float[] factions28NetPredicted=new float[12],factions28NetMine=new float[12];
        readonly bool[] factions28NetHostDown=new bool[12];
        // per player, host
        readonly Vector2[] factions28NetLast=new Vector2[Factions28Seats],factions28NetFrom=new Vector2[Factions28Seats],factions28NetVel=new Vector2[Factions28Seats];
        readonly float[] factions28NetFromAt=new float[Factions28Seats],factions28NetImmune=new float[Factions28Seats],
            factions28NetPolice=new float[Factions28Seats],factions28NetTokens=new float[Factions28Seats],
            factions28NetTokensAt=new float[Factions28Seats],factions28NetToldAt=new float[Factions28Seats];
        readonly int[] factions28NetBits=new int[Factions28Seats],factions28NetHealth=new int[Factions28Seats],
            factions28NetGen=new int[Factions28Seats];
        readonly bool[] factions28NetSeen=new bool[Factions28Seats];
        // game days: paid, visited, and the day somebody was killed. The rules save the host's column 0.
        readonly int[,] factions28NetPaid=new int[2,Factions28Seats],factions28NetVisit=new int[2,Factions28Seats],factions28NetBlood=new int[2,Factions28Seats];
        readonly int[] fix126Offers=new int[2];
        bool factions28NetClient,factions28NetShut,factions28NetJumped,factions28NetWalking;
        Net16Session factions28NetSession;                       // guest: whose stamps and yards we are holding
#if AMHERST_TESTS
        // Host: guests' actions that were accepted. 0..8: a hit, by Faction28Hit (a bike under the kind
        // that knocked it over); 9..11: greet, insult, pay.
        internal readonly int[] factions28Accepted=new int[12];
#endif
        // host, per guest: joined, came near a yard, fell silent (-1: not)
        readonly float[] factions28NetJoinAt=new float[Factions28Seats],factions28NetRingAt=new float[Factions28Seats],
            factions28NetSilentAt=new float[Factions28Seats];
        const float Factions28NetQuiet=1.5f,Factions28NetDeaf=2,Factions28NetGone=4,Factions28NetSettling=5;
        float factions28NetJumpAt,factions28NetOutAt=-99;
        int factions28NetTurn,factions28NetDead;

        // ------------------------------------------------------------ what the rules and daily life ask of the fight
        partial void Factions28Broken(int yard,ref bool closed)=>closed|=factions28FightClosed[yard]>0;   // police shut a yard
        partial void Factions28ArmsLate(float dt)=>Factions28Arms(dt);                                     // swings and blocks
        partial void Factions28Bled(int yard,int who)=>factions28NetBlood[yard,who]=missions13Day;         // PAY waits a day
        partial void Factions28Days(bool load,int[] paid,int[] visit,int[] blood,ref int loot,ref int lootDay){   // saves
            for(int y=0;y<2;y++)
                if(load){factions28NetPaid[y,0]=paid[y];factions28NetVisit[y,0]=visit[y];factions28NetBlood[y,0]=blood[y];}
                else{paid[y]=factions28NetPaid[y,0];visit[y]=factions28NetVisit[y,0];blood[y]=factions28NetBlood[y,0];}
            if(load){factions28FightLoot=loot;factions28FightLootDay=lootDay;}
            else{loot=factions28FightLoot;lootDay=factions28FightLootDay;}
        }

        void Factions28NetStart(){                                             // during loading
            for(int i=0;i<12;i++){factions28NetTracks[i]=new Coop16Track();factions28NetPredicted[i]=factions28NetMine[i]=0;}
            for(int y=0;y<2;y++){
                factions28NetStamp[y]=-1;factions28NetHeard[y]=0;fix126Offers[y]=Fix126Closed;
                for(int p=0;p<Factions28Seats;p++)factions28NetPaid[y,p]=factions28NetVisit[y,p]=factions28NetBlood[y,p]=-1;
            }
            for(int p=0;p<Factions28Seats;p++){factions28NetSeen[p]=false;factions28NetImmune[p]=0;factions28NetPolice[p]=factions28NetToldAt[p]=-99;factions28NetGen[p]=-1;}
            factions28NetClient=factions28NetShut=false;factions28NetOutAt=-99;factions28NetSession=null;
        }
        // Any teleport of the own player.
        void Factions28NetReset(){
            factions28NetJumped=true;
            // A host teleport must not erase the snapshots a guest is aiming at.
            if(coop16Client)foreach(var t in factions28NetTracks)t?.Clear();
        }
        void Factions28NetDispose(){
            for(int i=0;i<12;i++)factions28NetTracks[i]=null;
        }
        bool Factions28NetOff=>factions28NetTracks[0]==null||Factions28FightOff;
        bool Factions28NetNearYard(Vector2 p,float reach)=>
            (p-factions28FightCentre[0]).sqrMagnitude<reach*reach||(p-factions28FightCentre[1]).sqrMagnitude<reach*reach;
        bool Factions28NetHeld=>page!=0||window16||up14||cleanFrame||typing||coop16Menu;

        // ------------------------------------------------------------ who the players are, every step, every machine
        void Factions28Players(){
            if(Factions28NetOff)return;
            try{Factions28NetStep();}
            catch(System.Exception e){Factions28Fault(e);}
        }
        void Factions28NetStep(){
            float now=Valley.Time;
            // A guest may leave and join again without a step between: the session tells, not only the flag.
            if(coop16Client!=factions28NetClient||coop16Client&&coop16!=factions28NetSession)Factions28NetSwitch();
            int me=Factions28Me;
            if(coop16Client)for(int p=0;p<Factions28Seats;p++)if(p!=me)factions28Who[p].here=false;
            if(coop16ServerOn)factions28Who[0].here=false;
            else Factions28NetOwn(me,now);
            if(!coop16Client)for(int p=1;p<Factions28Seats;p++)Factions28NetGuest(p,now);
            bool near=false;
            for(int p=0;p<Factions28Seats;p++)near|=factions28Who[p].here&&Factions28NetNearYard(factions28Who[p].map,Factions28NetNear);
            if(coop16Client)Factions28NetMirror(now);
            if(near&&!coop16ServerOn)Factions28FightDrive();
        }
        // Position, speed, and the fifteen seconds of peace after a jump of more than 30 m.
        void Factions28NetMoved(int p,Vector2 map,float now,bool jumped){
            var w=factions28Who[p];
            if(!factions28NetSeen[p]||jumped||(map-factions28NetLast[p]).sqrMagnitude>30*30){
                factions28NetSeen[p]=true;factions28NetImmune[p]=now+15;
                factions28NetFrom[p]=map;factions28NetFromAt[p]=now;factions28NetVel[p]=default;
                if(p==Factions28Me)factions28NetJumpAt=now;
            }else if(now-factions28NetFromAt[p]>=.1f){
                factions28NetVel[p]=(map-factions28NetFrom[p])/(now-factions28NetFromAt[p]);
                factions28NetFrom[p]=map;factions28NetFromAt[p]=now;
            }
            factions28NetLast[p]=map;
            w.map=map;w.vel=factions28NetVel[p];w.speed=w.vel.magnitude;w.immune=now<factions28NetImmune[p];
            // Outward: away from the middle, nearer to the edge, or toward the way out.
            int y=(map-factions28FightCentre[0]).sqrMagnitude<(map-factions28FightCentre[1]).sqrMagnitude?0:1;
            w.outward=false;
            if(w.speed<=.5f||!Factions28NetNearYard(map,Factions28NetNear))return;
            var exit=factions28Mood[y,p].exit;
            var way=exit.sqrMagnitude<4?exit:exit-map;
            w.outward=Vector2.Dot(w.vel,(map-factions28FightCentre[y]).normalized)>.5f
                ||(Factions28NetDepth(map-w.vel*.25f,y)-Factions28NetDepth(map,y))/.25f>.5f
                ||way.sqrMagnitude>.01f&&Vector2.Dot(w.vel,way.normalized)>.5f;
        }
        // Metres to the nearest edge from inside; negative outside.
        float Factions28NetDepth(Vector2 p,int y){
            var rel=p-factions28FightCentre[y];
            return Mathf.Min(24-Mathf.Abs(rel.x),20-Mathf.Abs(rel.y));
        }
        void Factions28NetOwn(int p,float now){
            var w=factions28Who[p];
            w.here=rooms19Room==null;
            Factions28NetMoved(p,player,now,factions28NetJumped);
            factions28NetJumped=false;
            if(walking&&!factions28NetWalking)factions28NetOutAt=now;
            factions28NetWalking=walking;
            w.foot=Feet13&&!aboard14&&!Coop16Riding;
            w.saddle=TriumphRiding&&TriumphSpeed<Factions28Brawl.Saddle;
            w.armed=w.foot&&(Arms29Tool||Knife20Drawn||Guns27Out);
            w.busy=QuestOn84||Events16MissionBusy||RaceBusy23||Side15Host.Events16SideBusy||aboard14||Coop16Riding;
            w.held=Factions28NetHeld;
            w.down=Move10Limp||street13Outcome!=0;
            factions28FightKnocked[p]=street13Outcome==1||street13Health<=0;
            w.heading=walking?bodyAngle:heading;
            w.health=street13Health;
            w.braking=!walking&&braking;
            w.leavingCar=walking&&(Board18Busy||now-factions28NetOutAt<1.5f);
            if(street13Stars>0&&(coop16On?Street13PoliceWithin(player,60):street13Seen))factions28NetPolice[p]=now;
            w.chased=street13Stars>0&&now-factions28NetPolice[p]<5;
        }
        void Factions28NetGuest(int p,float now){
            var w=factions28Who[p];
            var g=coop16On?coop16Guests[p]:null;
            // Gone, or somebody new in the seat.
            if(factions28NetSeen[p]&&(g==null||!g.here||factions28NetGen[p]!=coop16Gen[p]))Factions28Left(p);
            if(g==null||!g.here||!g.heard){w.here=false;return;}
            Fix128ContactSample(p,g);
            factions28NetGen[p]=coop16Gen[p];
            w.here=(g.flags&F16Indoors)==0;
            if(!factions28NetSeen[p]){factions28NetJoinAt[p]=now;factions28NetRingAt[p]=factions28NetSilentAt[p]=-1;}
            Factions28NetMoved(p,g.map,now,false);
            bool fresh=now-factions28NetToldAt[p]<1.5f;
            int bits=fresh?factions28NetBits[p]:0;
            w.foot=(g.flags&F16Walking)!=0&&(g.flags&F16Riding)==0;
            w.saddle=(g.flags&F16Triumph)!=0&&Mathf.Abs(g.speed)<Factions28Brawl.Saddle;
            w.armed=w.foot&&(Arms29.OfWire(g.pose.held)!=0||(g.flags&F16Knife)!=0||(bits&(Factions28Wire.Bat|Factions28Wire.Knife))!=0);
            w.busy=Coop29SceneLeader(p)||(g.flags&(Rage27Occupied|F16Riding))!=0||g.loan>=0||g.race>=0;
            w.held=(bits&Factions28Wire.Held)!=0;
            w.down=(g.flags&F16Down)!=0;
            factions28FightKnocked[p]=(bits&Factions28Wire.Knocked)!=0;
            w.heading=g.heading;
            w.health=fresh?factions28NetHealth[p]:100;
            w.braking=(g.flags&F16Braking)!=0||(bits&Factions28Wire.Braking)!=0;
            w.leavingCar=(bits&Factions28Wire.Leaving)!=0;
            if(g.stars>0&&Street13PoliceWithin(g.map,60))factions28NetPolice[p]=now;
            w.chased=g.stars>0&&now-factions28NetPolice[p]<5;
            // Their game or their line stands still, or their Factions28 has stopped: message 14 comes five times a
            // second from within 175 m of a yard. What C16Hurt they are sent would all land at once later.
            if(!Factions28NetNearYard(g.map,165))factions28NetRingAt[p]=-1;
            else if(factions28NetRingAt[p]<0)factions28NetRingAt[p]=now;
            w.silent=Coop16Now-g.last>Factions28NetQuiet||factions28NetRingAt[p]>=0&&now-factions28NetJoinAt[p]>Factions28NetSettling
                &&now-Mathf.Max(factions28NetRingAt[p],factions28NetToldAt[p])>Factions28NetDeaf;
            if(!w.silent){factions28NetSilentAt[p]=-1;return;}
            w.held=true;
            if(factions28NetSilentAt[p]<0)factions28NetSilentAt[p]=now;
            else if(now-factions28NetSilentAt[p]>Factions28NetGone)w.here=false;
        }
        // Host: a guest's slow car. Their machine only staggers the body it draws, and the roster would put it back,
        // so the member steps to the nearer side here. A faster car knocks them down (message 12).
        void Factions28NetPush(float dt){
            if(!coop16On||coop16Client||Factions28NetOff)return;
            for(int p=1;p<Factions28Seats;p++){
                var g=coop16Guests[p];
                if(g==null||!g.here||!g.heard||(g.flags&(F16Walking|F16Riding|F16Triumph))!=0||Mathf.Abs(g.speed)>Rag10HitSpeed
                    ||!Factions28NetNearYard(g.map,60))continue;
                var side=Life21Right(Direction(g.heading));
                for(int i=0;i<12;i++){
                    var m=factions28Members[i];
                    if(!m.present||m.down||m.dead||!Factions28CarAt(m.map,g.map,g.heading))continue;
                    var out_=side*(Vector2.Dot(m.map-g.map,side)<0?-1:1);
                    var next=m.map+out_*((Mathf.Abs(g.speed)+1)*dt);
                    if(Factions28Bars(next,m.yard)||Factions28Road(next,m.yard))continue;
                    m.map=next;m.seated=false;
                }
            }
        }
        // Into a session as a guest, from one into the next, or out of it: what was fought on one side is not true on the other.
        // The next reading of every player counts as a join: fifteen seconds of peace.
        void Factions28NetSwitch(){
            int dead=0;
            foreach(var m in factions28Members)if(m.dead)dead|=1<<m.index;
            if(coop16Client&&!factions28NetClient)factions28NetDead=dead;      // our own dead stay ours
            factions28NetClient=coop16Client;factions28NetSession=coop16Client?coop16:null;
            for(int y=0;y<2;y++){
                factions28NetStamp[y]=-1;factions28NetHeard[y]=0;fix126Offers[y]=Fix126Closed;
                for(int p=1;p<Factions28Seats;p++){
                    Factions28NetFresh(factions28Mood[y,p]);factions28Case[y,p]=new Faction28Case();
                    factions28NetPaid[y,p]=factions28NetVisit[y,p]=factions28NetBlood[y,p]=-1;
                }
                // Our own: the grudge stays, what was going on does not.
                Factions28Quiet(y,0);factions28Case[y,0].Forget();
                factions28Mood[y,0].welcome=0;factions28Mood[y,0].visits=0;
                factions28Brawls[y]=new Factions28Brawling();
                factions28Fresh[y]=factions28Stale[y]=true;          // simply there again, not walking in from the verge
            }
            Factions28FightClearPlayers();
            for(int p=0;p<Factions28Seats;p++){
                factions28NetSeen[p]=false;
            }
            for(int i=0;i<12;i++){
                var m=factions28Members[i];
                m.outOfFight=m.down=false;m.downFor=0;m.seated=false;m.health=Factions28Brawl.Full;m.harm=0;
                m.dead=!coop16Client&&(factions28NetDead>>i&1)!=0;
                m.role=Faction28Role.None;m.arm=Faction28Arm.None;m.pose=Life21Pose.None;m.target=-1;
                m.present=false;                                     // the routine or the host puts them back
                factions28NetTracks[i].Clear();factions28NetPredicted[i]=0;factions28NetHostDown[i]=false;factions28Fighters[i].wind=0;
            }
            foreach(var bike in factions28Bikes)bike.fallen=false;
        }
        static void Factions28NetFresh(Faction28Mood mood){
            mood.state=Faction28State.Unaware;mood.clock=mood.peace=mood.welcome=0;mood.grudge=mood.visits=0;
            mood.warner=-1;mood.blood=mood.theyBegan=false;mood.exit=default;mood.reason=0;
        }
        // A guest has gone: their fight is over and their grudge with it.
        void Factions28Left(int who){
            if(Factions28NetOff||coop16Client||who<1||who>=Factions28Seats)return;
            try{
                for(int y=0;y<2;y++){
                    if(factions28Mood[y,who].state>=Faction28State.First)Factions28FightOver(y,who,false);
                    Factions28NetFresh(factions28Mood[y,who]);factions28Case[y,who]=new Faction28Case();
                    factions28NetPaid[y,who]=factions28NetVisit[y,who]=factions28NetBlood[y,who]=-1;
                    factions28FightDeadly[y*Factions28Seats+who]=factions28FightFelled[y*Factions28Seats+who]=false;factions28FightRanDown[y*Factions28Seats+who]=0;
                    var fight=factions28Brawls[y];
                    if(!fight.on)continue;
                    bool hot=false;
                    for(int p=0;p<Factions28Seats;p++)if(p!=who&&Factions28FightHot(y,p))hot=true;
                    if(hot)continue;
                    Factions28FightRelease(y);
                    factions28Brawls[y]=new Factions28Brawling{dirty=fight.dirty,serial=fight.serial};
                }
                factions28FightStruckAt[who]=-999;
                factions28NetRingAt[who]=-1;factions28NetBits[who]=0;factions28NetHits[who]=12;factions28NetTokens[who]=4;
                factions28Who[who].here=false;factions28FightKnocked[who]=false;
                factions28FightNextLand[who]=factions28FightStand[who]=factions28FightPullIn[who]=0;factions28FightBumpAt[who]=-999;
                factions28NetSeen[who]=false;factions28NetImmune[who]=0;factions28NetToldAt[who]=factions28NetPolice[who]=-99;
                for(int i=0;i<12;i++)if(factions28Members[i].target==who){factions28Members[i].target=-1;factions28Fighters[i].wind=0;}
            }catch(System.Exception e){Factions28Fault(e);}
        }

        // ------------------------------------------------------------ sending, every 50 ms (hook H22)
        void Factions28Send(){
            if(factions28NetTracks[0]==null||!coop16On||coop16==null)return;
            try{
                if(Valley.Failed("factions28")){Factions28NetShutYards();return;}
                if(Factions28FightOff)return;
                factions28NetTurn++;
                if(coop16Client){
                    if(factions28NetTurn%4==0&&Factions28NetNearYard(player,Factions28NetYardReach))Factions28NetTell();
                    return;
                }
                if((factions28NetTurn&1)!=0)return;                  // ten a second
                for(int id=1;id<Factions28Seats;id++){
                    var g=coop16Guests[id];
                    if(!coop16.Peers[id].Live||!g.here||!g.heard)continue;
                    for(int y=0;y<2;y++)
                        if((g.map-factions28FightCentre[y]).sqrMagnitude<Factions28NetYardReach*Factions28NetYardReach)Factions28NetSendYard(id,y);
                }
            }catch(System.Exception e){Factions28Fault(e);}
        }
        void Factions28NetSendYard(int id,int y){
            var s=factions28NetOut;var mood=factions28Mood[y,id];var centre=factions28FightCentre[y];
            s.yard=y;s.stamp=Coop16Stamp;s.state=(int)mood.state;s.clock=mood.clock;s.grudge=mood.grudge;s.blood=mood.blood;
            s.reason=mood.reason;s.exitX=mood.exit.x;s.exitY=mood.exit.y;s.warner=mood.warner;s.open=false;
            s.offer126=Fix126Offer(y,id);
            s.bikes=0;
            if(y==1)for(int b=0;b<factions28Bikes.Length;b++)if(factions28Bikes[b].fallen)s.bikes|=1<<b;
            for(int k=0;k<6;k++){
                var m=factions28Members[y*6+k];
                s.open|=m.present;
                // Rewind to the yard snapshot the shooter saw.
                var track=factions28NetTracks[m.index];
                if(m.present)track.Add(s.stamp,Coop16Now,data.World(m.map,town.WalkLift(m.map)),m.heading,m.index);
                else track.Clear();
                s.body[k]=new Factions28Wire.Body{
                    bits=(m.present?Factions28Wire.Present:0)|(m.outOfFight?Factions28Wire.Out:0)|(m.down?Factions28Wire.Down:0)|
                        (m.seated?Factions28Wire.Seated:0)|(m.onFoot?Factions28Wire.OnFoot:0)|(m.dead?Factions28Wire.Dead:0),
                    pose=(int)m.pose,arm=(int)m.arm,role=(int)m.role,swing=m.swing,blow=m.blow,hurt=m.hurt,
                    x=m.map.x-centre.x,y=m.map.y-centre.y,heading=Coop16Wrap(m.heading),pace=Hit132MemberPace(m)};
            }
            var w=Coop16Begin16(C16Faction);Factions28Wire.Write(w,s);
            coop16.Send(id,w.Data,w.Length,false);
        }
        // Switched off on the host: the guests hear once that the yards are closed.
        void Factions28NetShutYards(){
            if(factions28NetShut||coop16Client)return;
            factions28NetShut=true;
            var s=factions28NetOut;
            for(int y=0;y<2;y++){
                s.yard=y;s.stamp=Coop16Stamp;s.state=0;s.clock=0;s.grudge=0;s.blood=false;s.reason=0;
                s.exitX=s.exitY=0;s.warner=-1;s.open=false;s.bikes=s.offer126=0;
                for(int k=0;k<6;k++)s.body[k]=default;
                var w=Coop16Begin16(C16Faction);Factions28Wire.Write(w,s);
                for(int id=1;id<Factions28Seats;id++)if(coop16.Peers[id].Live)coop16.Send(id,w.Data,w.Length,true);
            }
        }
        // Guest: what the host cannot see for itself (message 14).
        void Factions28NetTell(){
            int bits=(Factions28NetHeld?Factions28Wire.Held:0)|(street13Bat&&Feet13?Factions28Wire.Bat:0)|
                (Knife20Drawn?Factions28Wire.Knife:0)|(walking&&(Board18Busy||Valley.Time-factions28NetOutAt<1.5f)?Factions28Wire.Leaving:0)|
                (!walking&&braking?Factions28Wire.Braking:0)|(street13Outcome==1||street13Health<=0?Factions28Wire.Knocked:0);
            var w=Coop16Begin16(C16FactionMe);
            Factions28Wire.WriteMe(w,bits,(int)Mathf.Min(255,Valley.Time-factions28NetJumpAt),Mathf.CeilToInt(street13Health));
            Coop16Send(w,false);
        }
        // Host: a line was said (message 11), to guests near the one who said it.
        void Factions28SendSay(int member,byte situation,byte line){
            if(Factions28NetOff||(uint)member>=12)return;
            try{
                factions28Fighters[member].spokeAt=factions28FightNow;
                if(!coop16On||coop16Client||coop16==null)return;
                var w=Coop16Begin16(C16FactionSay);
                Factions28Wire.WriteSay(w,member,situation,line,Valley.Hour>=17||Valley.Hour<6);
                var at=factions28Members[member].map;
                for(int id=1;id<Factions28Seats;id++){
                    var g=coop16Guests[id];
                    if(coop16.Peers[id].Live&&g.here&&g.heard&&(g.map-at).sqrMagnitude<Factions28NetSayReach*Factions28NetSayReach)
                        coop16.Send(id,w.Data,w.Length,true);
                }
            }catch(System.Exception e){Factions28Fault(e);}
        }
        // Guest: a blow, a car or a bike of ours (message 12).
        void Factions28NetHit(int yard,int target,int index,Faction28Hit how,Vector2 dir,float speed,bool fault,int harm=0){
            if(!coop16On||!coop16Client)return;
            var h=new Factions28Wire.Hit{yard=yard,target=target,index=index,how=(int)how,harm=harm,
                heading=dir.sqrMagnitude>.0001f?Heading(dir):0,speed=speed,fault=fault};
            var w=Coop16Begin16(C16FactionHit);Factions28Wire.WriteHit(w,h);
            Coop16Send(w);
            if(target==Factions28Wire.Member)factions28NetMine[index]=Valley.Time;
        }
        // Guest: our car threw them before the host knows. It has a second to agree.
        void Factions28NetPredict(int member,float speedIn){
            var m=factions28Members[member];
            if(m.down)return;
            m.down=true;m.downFor=speedIn>Factions28Brawl.CarKnock?Factions28Brawl.Down:Factions28Brawl.Fall;
            factions28NetPredicted[member]=Valley.Time+1;factions28NetHostDown[member]=false;
        }

        // ------------------------------------------------------------ asking (messages 13): greet, insult, pay
        void Factions28Ask(byte what){
            if(Factions28NetOff||what>2)return;
            try{
                int yard=(player-factions28FightCentre[0]).sqrMagnitude<(player-factions28FightCentre[1]).sqrMagnitude?0:1;
                if((player-factions28FightCentre[yard]).sqrMagnitude>80*80)return;
                if(coop16Client){
                    var w=Coop16Begin16(C16FactionAsk);Factions28Wire.WriteAsk(w,what,yard,StreetCash);
                    Coop16Send(w);
                }else if(!coop16ServerOn){
                    int price=Factions28NetAnswerTo(Factions28Me,what,yard,StreetCash);
                    if(price>0)StreetPay(-price,"the yard");
                }
            }catch(System.Exception e){Factions28Fault(e);}
        }
        const int Fix126Ready=0,Fix126Tomorrow=1,Fix126Welcome=2,Fix126Closed=3;
        int Fix126Offer(int yard,int who){
            var w=factions28Who[who];var mood=factions28Mood[yard,who];
            bool quiet=mood.state<=Faction28State.Watching||mood.state==Faction28State.Calming;
            float outside=Factions28FightOutside(w.map,yard);
            if(!w.here||w.down||w.armed||!quiet||outside<=0||outside>Factions28NetTalk)return Fix126Closed;
            if(coop16Client)return fix126Offers[yard];
            if(mood.grudge==0&&mood.welcome>0)return Fix126Welcome;
            bool locked=mood.grudge==0?factions28NetVisit[yard,who]==missions13Day:
                factions28NetPaid[yard,who]==missions13Day||mood.blood&&factions28NetBlood[yard,who]==missions13Day;
            return locked?Fix126Tomorrow:Fix126Ready;
        }
        static int Fix126Price(Faction28Mood mood)=>mood.blood?500:60<<Mathf.Min(mood.grudge-1,2);

        // Host. -1: no. Otherwise what it costs (0 for a greeting or an insult).
        int Factions28NetAnswerTo(int who,int what,int yard,int cash){
            var w=factions28Who[who];
            if(!w.here||w.down)return -1;
            float outside=Factions28FightOutside(w.map,yard);
            int speaker=Factions28FightSpeaker(yard);
            if(speaker<0||outside>Factions28NetTalk)return -1;
            var mood=factions28Mood[yard,who];
            bool inside=outside<=0;
            int day=missions13Day;
            if(what==1){                                     // an insult: in the yard it provokes, from outside they answer
                if(inside){factions28Brawls[yard].struckAt=factions28FightNow;factions28Brawls[yard].dirty=true;Factions28Provoke(yard,who,false,2);}
                else Factions28Say(speaker,"insult");
                return 0;
            }
            if(what==0){                                     // a visit: from outside, no grudge, once a day
                if(mood.grudge!=0||Fix126Offer(yard,who)!=Fix126Ready)return -1;
                factions28NetVisit[yard,who]=day;mood.welcome=180;
                Factions28Say(speaker,"greet");
                return 0;
            }
            if(mood.grudge<=0)return -1;
            int price=Fix126Price(mood);
            if(Fix126Offer(yard,who)!=Fix126Ready||cash<price){
                Factions28Say(speaker,"refuse");
                return -1;
            }
            mood.grudge--;mood.blood=false;factions28NetPaid[yard,who]=day;
            Factions28Say(speaker,"pay");
            return price;
        }
        void Factions28NetSendAnswer(int to,in Factions28Wire.Answer a){
            if(!coop16On||coop16Client||coop16==null||to<1||to>=Factions28Seats||!coop16.Peers[to].Live)return;
            var w=Coop16Begin16(C16FactionAsk);Factions28Wire.WriteAnswer(w,a);
            coop16.Send(to,w.Data,w.Length,true);
        }
        void Factions28NetStruck(int who){Factions28NetSendAnswer(who,new Factions28Wire.Answer{type=Factions28Wire.Struck});}
        void Factions28NetPulled(int who){Factions28NetSendAnswer(who,new Factions28Wire.Answer{type=Factions28Wire.Pulled});}
        void Factions28NetLoot(int who,int member){
            var at=factions28Members[member].map;
            Factions28NetSendAnswer(who,new Factions28Wire.Answer{type=Factions28Wire.Loot,member=member,x=at.x,y=at.y});
        }

        // ------------------------------------------------------------ hearing
        void Factions28Hear(int kind,int from,Net16Reader r){
            if(Factions28NetOff)return;
            try{
                switch(kind){
                    case C16Faction:if(coop16Client)Factions28NetHearYard(r);break;
                    case C16FactionSay:if(coop16Client)Factions28NetHearSay(r);break;
                    case C16FactionHit:if(!coop16Client)Factions28NetHearHit(from,r);break;
                    case C16FactionAsk:if(coop16Client)Factions28NetHearAnswer(r);else Factions28NetHearAsk(from,r);break;
                    case C16FactionMe:if(!coop16Client)Factions28NetHearMe(from,r);break;
                }
            }catch(System.Exception e){Factions28Fault(e);}
        }
        void Factions28NetHearYard(Net16Reader r){
            var s=factions28NetIn;
            if(!Factions28Wire.Read(r,s))return;
            if(Coop16Overtaken(ref factions28NetStamp[s.yard],s.stamp))return;
            int me=Factions28Me;
            float now=Valley.Time;double clock=Coop16Now;
            var mood=factions28Mood[s.yard,me];var centre=factions28FightCentre[s.yard];
            fix126Offers[s.yard]=s.offer126;
            mood.state=(Faction28State)s.state;mood.clock=s.clock;mood.grudge=s.grudge;mood.blood=s.blood;
            mood.reason=(byte)s.reason;mood.exit=new Vector2(s.exitX,s.exitY);mood.warner=s.warner;
            factions28NetHeard[s.yard]=Mathf.Max(.001f,now);
            if(s.yard==1)for(int b=0;b<factions28Bikes.Length;b++)
                if(now>=factions28FightBikeHeld[b])factions28Bikes[b].fallen=(s.bikes>>b&1)!=0;
            for(int k=0;k<6;k++){
                int i=s.yard*6+k;var m=factions28Members[i];var b=s.body[k];
                bool was=m.present,fell=m.down;byte hurt=m.hurt;
                m.present=(b.bits&Factions28Wire.Present)!=0;m.outOfFight=(b.bits&Factions28Wire.Out)!=0;
                m.seated=(b.bits&Factions28Wire.Seated)!=0;m.onFoot=(b.bits&Factions28Wire.OnFoot)!=0;m.dead=(b.bits&Factions28Wire.Dead)!=0;
                bool down=(b.bits&Factions28Wire.Down)!=0;
                factions28NetHostDown[i]=down;
                if(down)factions28NetPredicted[i]=0;                   // agreed
                m.down=down||factions28NetPredicted[i]>now;
                if(!m.down)m.downFor=0;else if(m.downFor<=0)m.downFor=Factions28Brawl.Fall;
                m.pose=(Life21Pose)b.pose;m.arm=(Faction28Arm)b.arm;m.role=(Faction28Role)b.role;
                m.swing=(byte)b.swing;m.blow=(byte)b.blow;m.hurt=(byte)b.hurt;m.pace=b.pace>1?0:b.pace;
                int hit132=Mathf.RoundToInt(b.pace*127)-128;
                var at=centre+new Vector2(b.x,b.y);
                if(m.seated)Sit215YardMirror(m,at);
                var track=factions28NetTracks[i];
                if(!m.present){track.Clear();continue;}
                if(!was){
                    track.Clear();m.map=at;m.heading=b.heading;
                    factions28Fighters[i].seenSwing=m.swing;factions28Fighters[i].seenBlow=m.blow;
                }
                track.Add(s.stamp,clock,new Vector3(at.x,0,at.y),b.heading);
                if(!was)continue;
                if(m.hurt!=hurt&&now-factions28NetMine[i]>.7f)Factions28Thump(m.map);  // somebody else's hit is heard
                if(!down&&Factions28FightBody(m) is Folk member){
                    int packet=(uint)hit132<64?hit132+1:0;
                    if(packet!=0&&(member.hit132Packet!=packet||m.hurt!=hurt))Hit132Replay(member,null,packet-1);
                    member.hit132Packet=packet;
                }
                if(down&&!fell){
                    var f=Factions28FightBody(m);
                    if(f!=null&&f.rag==null&&Rag10On){
                        var back=hit132>=64?Hit132Way(hit132)*(hit132>=80?4.5f:2.8f):-Hit132World(Direction(m.heading))*2.8f;
                        f.pinned=false;Rag10Hit(m.slot,back+Vector3.up*.8f,3);
                    }
                }
            }
        }
        // Guest, every step: members run about 100 ms behind the host, smoothly.
        void Factions28NetMirror(float now){
            double clock=Coop16Now;
            for(int y=0;y<2;y++){
                if(factions28NetHeard[y]<=0||now-factions28NetHeard[y]<1.5f)continue;
                // Silent: no warning stands. A guest at the yard keeps seeing them where they were for a few seconds
                // (the host may only be loading); out of the host's reach nothing old stays standing.
                int me=Factions28Me;
                factions28Mood[y,me].state=Faction28State.Unaware;factions28Mood[y,me].clock=0;
                if((player-factions28FightCentre[y]).sqrMagnitude<Factions28NetYardReach*Factions28NetYardReach
                    &&now-factions28NetHeard[y]<5){
                    for(int i=y*6;i<y*6+6;i++)factions28Members[i].pace=0;
                    continue;
                }
                factions28NetHeard[y]=0;
                for(int i=y*6;i<y*6+6;i++){
                    var m=factions28Members[i];
                    m.present=m.down=false;m.downFor=0;factions28NetTracks[i].Clear();factions28NetPredicted[i]=0;
                }
            }
            for(int i=0;i<12;i++){
                var m=factions28Members[i];
                if(m.present&&factions28NetTracks[i].Sample(clock,out var p,out float yaw)){m.map=new Vector2(p.x,p.z);m.heading=yaw;}
                if(factions28NetPredicted[i]<=0||now<factions28NetPredicted[i])continue;
                factions28NetPredicted[i]=0;
                if(factions28NetHostDown[i])continue;
                m.down=false;m.downFor=0;                              // the host says no: up again
                var f=Factions28FightBody(m);
                if(f!=null&&f.rag!=null)Rag10Rise(f.rag);
            }
        }
        void Factions28NetHearSay(Net16Reader r){
            if(!Factions28Wire.ReadSay(r,out int member,out int situation,out int line,out _))return;
            var text=Factions28Line(member/6,(byte)situation,(byte)line);
            if(text!=null)Factions28Spoken(member,text);
        }
        // From a guest: four requests a second. Hits have an allowance of their own, 12 at once and 8 a second: a car
        // through a talk circle is several real hits in one second, and the reach and down tests already stop repeats.
        readonly float[] factions28NetHits=new float[Factions28Seats],factions28NetHitsAt=new float[Factions28Seats];
        static bool Factions28NetAllow(float[] left,float[] at,int from,float most,float rate){
            float now=Valley.Time;
            left[from]=Mathf.Min(most,left[from]+Mathf.Max(0,now-at[from])*rate);
            at[from]=now;
            if(left[from]<1)return false;
            left[from]--;
            return true;
        }
        // Keep a short approach even when the car rebounds before the report arrives.
        struct Fix128ContactPose {
            public Vector2 map;
            public double heard;
            public int stamp;
            public float speed;
            public bool valid;
        }
        readonly Fix128ContactPose[] fix128ContactStart=new Fix128ContactPose[Factions28Seats];
        readonly Fix128ContactPose[] fix128ContactLast=new Fix128ContactPose[Factions28Seats];
        readonly double[,] fix128ContactNext=new double[Factions28Seats,16];
        void Fix128ContactReset(int seat){
            fix128ContactStart[seat]=fix128ContactLast[seat]=default;
            for(int i=0;i<16;i++)fix128ContactNext[seat,i]=0;
        }
        bool Fix128ContactSample(int seat,Coop16Guest g){
            ref var start=ref fix128ContactStart[seat];
            ref var last=ref fix128ContactLast[seat];
            bool rolling=g.bailKind70 is 16 or 32;
            var map=rolling?g.bailMap70:g.map;
            if((g.flags&(F16Riding|F16Indoors|F16Triumph))!=0||Coop29Phone(g)||
                g.pose.pose is Lake27BoatPose or Bus30PassengerPose||((g.flags&F16Walking)!=0)!=rolling||
                Coop16Now-g.last>.5){
                start=last=default;
                return false;
            }
            if(!last.valid||g.last-last.heard>.5||(map-last.map).sqrMagnitude>30*30){
                start=last=default;
                // A walker cannot start a history for a rolling vehicle.
                if(rolling)return false;
            }
            if(!last.valid||((g.stamp-last.stamp)&int.MaxValue)>=150){
                start=last;
                last=new Fix128ContactPose{valid=true,map=map,stamp=g.stamp,heard=g.last,
                    speed=Mathf.Abs(rolling?g.bailSpeed70:g.speed)};
            }
            return start.valid;
        }
        bool Fix128Contact(int seat,Coop16Guest g,Vector2 at,ref Factions28Wire.Hit h){
            if(!Fix128ContactSample(seat,g))return false;
            bool rolling=g.bailKind70!=0,bike=h.target==Factions28Wire.Bike,bump=h.how==(int)Faction28Hit.Bump;
            var map=rolling?g.bailMap70:g.map;
            float speed=Mathf.Abs(rolling?g.bailSpeed70:g.speed);
            var start=fix128ContactStart[seat];
            float dt=((g.stamp-start.stamp)&int.MaxValue)*.001f;
            if(dt<=0||dt>.5f||Coop16Now-start.heard>.75)return false;
            var travel=map-start.map;
            float distance=travel.magnitude,pace=distance/dt;
            if(pace<.15f||pace>Mathf.Max(start.speed,speed)+5)return false;
            // Match the sweep's height limit, including a car left rolling on a deck.
            float y=guestY73[seat];
            if(g.bailKind70==16){ParkPose124(g,out var parkedAt,out _);y=parkedAt.y;}
            else if(rolling)y=data.World(map).y;
            if(Mathf.Abs(y-data.World(at,town.WalkLift(at)).y)>1.7f)return false;
            float reach=Factions28NetHitReach+Mathf.Min(60,Mathf.Abs(g.speed))*.15f;
            if((map-at).sqrMagnitude>reach*reach)return false;
            var dir=travel/distance;
            float along=Vector2.Dot(at-start.map,dir);
            var near=start.map+dir*Mathf.Clamp(along,0,distance+pace*Step*3);
            if((near-at).sqrMagnitude>Factions28NetHitReach*Factions28NetHitReach)return false;
            int target=bike?12+h.index:h.index;
            if(Coop16Now<fix128ContactNext[seat,target])return false;
            // A toppled bike carries no impact speed. Members use closing speed.
            if(bike){
                if(bump||pace<1)return false;
            }else{
                h.speed=Mathf.Min(h.speed,Mathf.Min(pace,Mathf.Max(start.speed,speed))+3);
                if(bump){
                    h.fault&=h.speed>.3f&&pace>.3f;
                }else{
                    if(h.speed<=Rag10HitSpeed||pace<=Rag10HitSpeed)return false;
                    h.heading=Heading(dir);
                }
            }
            if(!bump)h.fault&=Vector2.Dot(travel/dt,(at-start.map).normalized)>=2&&
                ((g.flags&F16Braking)==0||speed>=4);
            fix128ContactNext[seat,target]=Coop16Now+1;
            return true;
        }
        void Factions28NetHearHit(int from,Net16Reader r){
            if(!Factions28Wire.ReadHit(r,out var h)||from<1||from>=Factions28Seats)return;
            var g=coop16Guests[from];
            if(g==null||!g.here||!g.heard||(g.flags&F16Down)!=0||!Factions28NetAllow(factions28NetHits,factions28NetHitsAt,from,12,8))return;
            if(h.target==Factions28Wire.Nobody)return;
            var at=h.target==Factions28Wire.Bike?factions28Bikes[h.index].map:factions28Members[h.index].map;
            // Bullets only travel in the dated shot. A separate claim would hit twice.
            if(h.how is (int)Faction28Hit.Bullet or (int)Faction28Hit.Head)return;
            if(h.how<=(int)Faction28Hit.Knife||h.how==(int)Faction28Hit.Miss){
                if((g.flags&(F16Walking|F16Riding|F16Indoors))!=F16Walking)return;
                int row=Arms29.OfWire(g.pose.held);
                bool stomp=h.how==(int)Faction28Hit.ThirdFist&&h.harm==(int)Fight30StompHarm;
                float reach=h.how==(int)Faction28Hit.Miss?2:stomp?3.2f:Arms29.Rows[row<Arms29.FirstGun?row:0].range;
                if(h.target==Factions28Wire.Bike)reach+=.5f;
                bool down=stomp||h.target==Factions28Wire.Member&&factions28Members[h.index].down;
                if(!Fix126Reach(Fix126GuestFeet(from),data.World(at,town.WalkLift(at)),reach,down))return;
            }else if(!Fix128Contact(from,g,at,ref h))return;
#if AMHERST_TESTS
            factions28Accepted[h.how]++;
#endif
            if(h.target==Factions28Wire.Bike){
                if(!factions28Bikes[h.index].fallen)Factions28FightBikeFell(h.index,from,h.fault);
                return;
            }
            Factions28Struck(h.index,(Faction28Hit)h.how,from,Direction(h.heading),h.speed,h.fault,h.harm);
        }
        void Factions28NetHearAsk(int from,Net16Reader r){
            if(!Factions28Wire.ReadAsk(r,out int what,out int yard,out int cash)||from<1||from>=Factions28Seats)return;
            var g=coop16Guests[from];
            if(g==null||!g.here||!g.heard||!Factions28NetAllow(factions28NetTokens,factions28NetTokensAt,from,4,4))return;
            int price=Factions28NetAnswerTo(from,what,yard,cash);
#if AMHERST_TESTS
            if(price>=0)factions28Accepted[9+what]++;
#endif
            Factions28NetSendAnswer(from,new Factions28Wire.Answer{type=Factions28Wire.Said,what=what,yard=yard,yes=price>=0,price=Mathf.Max(0,price)});
        }
        void Factions28NetHearAnswer(Net16Reader r){
            if(!Factions28Wire.ReadAnswer(r,out var a))return;
            if(a.type==Factions28Wire.Said){
                // The guest pays from its own wallet, after the host's yes.
                if(a.yes&&a.what==2&&a.price>0)StreetPay(-a.price,"the yard");
            }else if(a.type==Factions28Wire.Pulled)Factions28FightOutOfCar();
            else if(a.type==Factions28Wire.Struck)Street13Thump(player);
            else Street13Leaves(new Vector2(a.x,a.y),a.member);
        }
        void Factions28NetHearMe(int from,Net16Reader r){
            if(!Factions28Wire.ReadMe(r,out int bits,out _,out int health)||from<1||from>=Factions28Seats)return;
            factions28NetBits[from]=bits;factions28NetHealth[from]=health;factions28NetToldAt[from]=Valley.Time;
            // Only Factions28NetMoved grants protection for a jump the host observed.
        }
    }
}
