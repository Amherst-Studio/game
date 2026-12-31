using System;
using System.Text;
using UnityEngine;
using Amherst.Net16;
using A13=Amherst.Activities;

// Activities played together. The engine runs on the host alone. Before each of its steps the
// host answers it as the player who best fits the step; a guest sends what they did (talked,
// photographed, started, retried) and shows the state, the actors and the cards sent back.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const byte C16Talk=0,C16Shot=1,C16Begin=2,C16Retry=3,C16Quit=4,C16Answer=5,C16Air=6,C16Paid=7;
        const byte C16Answered=100,C16NotTaken=101;

        int coop29Starter,coop29CashDue=-1;
        int coop16Subject;                                 // whose answers the engine is getting
        readonly int[] coop16Carrier=new int[A13.Book.MaxActors];
        int coop16Talker=-1,coop16TalkActor=-1,coop16Shooter=-1,coop28Answerer;float coop16ShotHeading,coop16ShotWidth;
        readonly Coop16Track[] coop16ActorTracks=new Coop16Track[A13.Book.MaxActors];
        readonly int[] coop16ActorFlags=new int[A13.Book.MaxActors];
        readonly float[] coop16ActorSpeed=new float[A13.Book.MaxActors];
        bool coop16MissionHeard;int coop16MissionStamp;string coop16OwnSave;int coop16OwnDay;
        Func<A13.Condition,bool> coop16Stays;
        readonly float[] landing126Air=new float[Net16Session.MaxPeers];
        bool cash126First;

        int[] soloHeard278;
        int soloCandido278;
        int[] cine136SoloSeen;
        int cine136SoloDay;
        bool cine136Visiting;
        void Cine136Visit(bool visiting){
            if(visiting==cine136Visiting)return;
            cine136Visiting=visiting;
            if(visiting){
                soloHeard278=heard278;soloCandido278=candidoDay278;
                heard278=null;candidoDay278=0;
                cine136SoloSeen=cine132Seen;cine136SoloDay=cine132Day;
                cine132Seen=null;cine132Day=0;
            }else{
                heard278=soloHeard278;candidoDay278=soloCandido278;soloHeard278=null;
                cine132Seen=cine136SoloSeen;cine132Day=cine136SoloDay;
                cine136SoloSeen=null;
            }
        }
        void Coop16MissionBegin(){
            IntroShotEnd();Cine132Stop();cine132Crew=0;cine132RemoteUntil=0;
            Cine136Visit(coop16Client);
            coop29Starter=0;coop29CashDue=-1;
            Array.Clear(landing126Air,0,landing126Air.Length);
            coop16Subject=0;coop16Talker=coop16Shooter=-1;coop28Answerer=0;coop16MissionHeard=false;
            Heist29Reset();
            for(int k=0;k<coop16Carrier.Length;k++){coop16Carrier[k]=0;if(coop16ActorTracks[k]==null)coop16ActorTracks[k]=new Coop16Track();coop16ActorTracks[k].Clear();coop16ActorFlags[k]=0;}
            coop16Stays=Coop16Stays;
            System.Array.Clear(coop16Drove,0,coop16Drove.Length);
            coop16OwnSave=null;
            if(coop16Client&&missions13!=null){
                // Our own activities are put by until we leave.
                coop16OwnSave=missions13.Save();coop16OwnDay=missions13Day;
                Coop16ClearMission();
                missions13.Coop16Idle();
            }
        }
        void Coop16MissionEnd(bool guest){
            IntroShotEnd();Cine132Stop();cine132Crew=0;cine132RemoteUntil=0;
            Cine136Visit(false);
            coop29Starter=0;
            coop16Subject=0;
            Heist29Reset();
            // A chase that was a friend's, or waiting for a new driver, is the host's from now on.
            if(!guest&&(heist29Pending>0||missions13HotStars&&missions13HotGuest>0)){
                int stars=heist29Pending>0?heist29Pending:coop16Guests[missions13HotGuest]?.stars??0;
                heist29Pending=0;heist29Taken=false;
                if(stars>0)StreetSetStars(Mathf.Max(StreetStars,stars));
            }
            missions13HotGuest=0;
            for(int k=0;k<coop16Carrier.Length;k++)coop16Carrier[k]=0;
            if(!guest||missions13==null)return;
            Coop16ClearMission();
            var can=missions13.Can;
            missions13=new A13.Engine(missions13Book,(uint)Environment.TickCount);
            missions13.Can.Clear();foreach(var s in can)missions13.Can.Add(s);
            missions13Day=coop16OwnDay;
            if(coop16OwnSave!=null){string trouble=missions13.Load(coop16OwnSave);if(trouble!=null)Debug.LogWarning("AMHERST coop restore: "+trouble);}
            for(int k=0;k<missions13Serial.Length;k++)missions13Serial[k]=0;
        }
        void Coop16ClearMission(){
            Missions13GiveBack();
            for(int k=0;k<A13.Book.MaxActors;k++)if(missions13Actors[k].here){
                Missions13Destroy(missions13Actors[k].body);missions13Actors[k].body=null;missions13Actors[k].here=false;
            }
            Missions13ClearGivers();Missions13ClearCard();
            missions13Offer=missions13Tracked=-1;dismissDob47=false;missions13RouteDirty=true;
        }

        // ------------------------------------------------------------ what a player is
        struct Coop16Who { public Vector2 map,parked;public float heading,speed,lean;public bool walking,driving;public int vehicle,car; }
        bool Coop16Read(int id,out Coop16Who who){
            who=default;who.car=-1;who.vehicle=-1;
            if(id==0){
                if(coop16ServerOn)return false;                 // a server is not a player
                who.map=player;who.parked=parked;who.heading=heading;who.walking=walking;
                who.speed=walking?pace*FootSpeed(runWeight>.5f):Mathf.Abs(speed);who.lean=missions13Lean;
                if(Bike29Riding){
                    who.walking=false;who.speed=Bike29Core.Speed;who.driving=true;
                    who.vehicle=Bike29Type;who.car=Bike29Loan;
                }else if(!walking){who.vehicle=missions13LoanActor>=0?missions13LoanKind:0;who.car=missions13LoanActor;who.driving=!aboard14&&!Coop16Riding;}
                return true;
            }
            var g=coop16Guests[id];
            if(!g.here||!g.heard)return false;
            bool riding=(g.flags&F16Riding)!=0;
            who.map=g.map;who.parked=g.parkedMap;who.heading=g.heading;who.walking=(g.flags&F16Walking)!=0&&!riding;
            who.speed=Mathf.Abs(g.speed);who.lean=g.lean;
            if(!who.walking){
                who.driving=!riding;
                int loan=g.loan<missions13.CastCount?g.loan:-1;
                who.car=loan;
                who.vehicle=Bike29Peer(g)?Bike29Type:loan>=0?A13.Book.Vehicle(missions13.Now.Actors[loan].Model):0;
                if(who.vehicle<0)who.vehicle=0;
            }
            return true;
        }
        // A parked loan still belongs to its driver. Only a moving car has a peer body.
        bool Loan128Reserved(int k)=>coop16On&&(Coop16LoanHolder(k)>=0||
            coop16Client&&(coop16ActorFlags[k]>>5)!=0);
        bool Coop16Loaned(int k){
            if(!coop16On)return false;
            int id=Coop16LoanHolder(k);
            if(id<0||id==Coop16Me)return false;
            var g=coop16Guests[id];
            return (g.flags&F16Walking)==0||g.bailKind70==32;
        }
        int Coop16LoanHolder(int k){
            if(missions13LoanActor==k||Bike29Loan==k)return Coop16Me;
            for(int id=0;id<coop16Guests.Length;id++){var g=coop16Guests[id];if(id!=Coop16Me&&g.here&&g.heard&&g.loan==k)return id;}
            return -1;
        }

        // ------------------------------------------------------------ host: who answers
        float Coop16ToActor(in Coop16Who who,int id,int k){
            var a=missions13Actors[k];
            if(!a.here)return 1e5f;
            if(a.aboard)return coop16Carrier[k]==id&&!who.walking?0:Coop16Read(coop16Carrier[k],out var other)?Vector2.Distance(who.map,other.map):1e5f;
            return Vector2.Distance(who.map,a.at);
        }
        float Coop16Score(in Coop16Who who,int id,A13.Step step){
            float score=id==coop16Subject?6:0,far=0;bool placed=false;
            foreach(var c in step.Need)switch(c.Is){
                case A13.Is.In:
                    if(who.vehicle>=0&&who.car==c.Actor)score+=100000;
                    else far=Mathf.Max(far,Coop16ToActor(who,id,c.Actor));
                    placed=true;break;
                case A13.Is.Drive:if(who.vehicle>=0&&who.driving&&(c.Types>>who.vehicle&1)!=0)score+=20000;break;
                case A13.Is.Foot:if(who.walking)score+=2000;break;
                case A13.Is.Aboard:
                    if(missions13Actors[c.Actor].aboard&&coop16Carrier[c.Actor]==id)score+=40000;
                    else if(!missions13Actors[c.Actor].aboard){far=Mathf.Max(far,Coop16ToActor(who,id,c.Actor));placed=true;}
                    break;
                case A13.Is.Near:case A13.Is.Talk:case A13.Is.Posts:far=Mathf.Max(far,Coop16ToActor(who,id,c.Actor));placed=true;break;
                case A13.Is.Photo:if(c.Actor>=0){far=Mathf.Max(far,Coop16ToActor(who,id,c.Actor));placed=true;}break;
            }
            // "Drive and it is lost": judged on somebody who is walking, not on the other one in their car.
            foreach(var c in step.Fail)if(c.Is==A13.Is.Foot&&c.Not&&who.walking)score+=20000;
            // Places: the nearest of whatever the step has marked on the map.
            float mark=float.MaxValue;
            for(int i=0;i<missions13.MarkerCount;i++){
                var m=missions13.Markers[i];
                if(m.Place<0)continue;
                mark=Mathf.Min(mark,Vector2.Distance(who.map,new Vector2(m.X,m.Y)));
            }
            if(mark<float.MaxValue){far+=mark;placed=true;}
            // Passengers are delivered by whoever carries them.
            for(int k=0;k<missions13.CastCount;k++)if(missions13Actors[k].here&&missions13Actors[k].aboard&&coop16Carrier[k]==id&&!who.walking){score+=30000;break;}
            return score-(placed?Mathf.Min(far,15000):0);
        }
        void Coop16Fill(A13.Engine e){
            if(!coop16On||coop16Client)return;
            var w=e.In;
            if(w.Answer>=0&&e.Question!=null&&w.Answer<e.Question.Options.Length){
                int by=coop28Answerer;
                string line=(by>0?coop16Guests[by].name:coop16.Peers[0].Name)+" chose: "+e.Option(w.Answer);
                var o=Coop16Begin16(C16Event);o.Byte(C16Answered);Coop16Text(o,line);Coop16Send(o);
                if(by>0&&!coop16ServerOn)Missions13Sign(line);
            }
            coop28Answerer=0;
            if(w.Shot){coop16Shooter=0;coop16ShotHeading=w.ShotHeading;coop16ShotWidth=w.ShotWidth;}
            if(w.Talk>=0){coop16Talker=0;coop16TalkActor=w.Talk;}
            if(e.State!=A13.State.Running){Array.Clear(landing126Air,0,landing126Air.Length);coop16Subject=0;coop16Talker=coop16Shooter=-1;return;}
            var step=e.Now.Steps[e.StepIndex];
            Coop16Drivers();
            int best=0;float most=float.MinValue;
            for(int id=0;id<coop16Guests.Length;id++){
                if(!Coop16Read(id,out var one))continue;
                float score=Coop16Score(one,id,step);
                if(score>most){most=score;best=id;}
            }
            // Somebody who has just talked or taken a picture is asked about it.
            if(coop16Talker>=0)best=coop16Talker;else if(coop16Shooter>=0)best=coop16Shooter;
            if(!Coop16Read(best,out var who))Coop16Read(best=0,out who);
            coop16Subject=best;
            cine132Crew|=1<<best;
            w.Travel126Driver=best;
            for(int k=0;k<e.CastCount;k++)if(coop16Carrier[k]!=best)w.Travel126OtherCarriers|=1<<k;
            if(best>0){
                w.X=who.map.x;w.Y=who.map.y;w.Heading=who.heading*Mathf.Rad2Deg;w.Speed=who.speed;
                w.Vehicle=who.vehicle;w.Car=who.car;w.Driving=who.driving;
                w.Air=who.driving?landing126Air[best]:0;
            }else if(!who.driving){w.Driving=false;w.Air=0;}
            Array.Clear(landing126Air,0,landing126Air.Length);
            w.Talk=coop16Talker>=0?coop16TalkActor:-1;
            if(coop16Talker>=0)Face315MissionSeat=coop16Talker;
            w.Shot=coop16Shooter>=0;
            if(w.Shot){w.ShotHeading=coop16ShotHeading;w.ShotWidth=coop16ShotWidth;}
            coop16Talker=coop16Shooter=-1;
            // What is carried is shaken by whoever carries it.
            if(e.Cargo>=0){
                int carrier=best;
                for(int k=0;k<e.CastCount;k++)if(missions13Actors[k].here&&missions13Actors[k].aboard)carrier=coop16Carrier[k];
                if(carrier>0&&Coop16Read(carrier,out var c)){w.Hit=coop16Guests[carrier].hit;w.Lean=c.lean;}
                else if(carrier==0&&best!=0){w.Hit=0;w.Lean=missions13Lean;}
            }
            for(int id=1;id<coop16Guests.Length;id++)coop16Guests[id].hit=0;
            e.Coop16Spare(coop16Stays);
        }
        // Has anybody not walked off?
        bool Coop16Stays(A13.Condition c){
            for(int id=0;id<coop16Guests.Length;id++){
                if(!Coop16Read(id,out var who))continue;
                switch(c.Is){
                    case A13.Is.Near:if(Coop16ToActor(who,id,c.Actor)<c.Min)return true;break;
                    case A13.Is.Away:{
                        missions13.Coop16Place(c,out float x,out float y);
                        if(Vector2.Distance(who.map,new Vector2(x,y))<=c.Radius)return true;
                    }break;
                    case A13.Is.In:if(who.vehicle>=0&&who.car==c.Actor)return true;break;
                }
            }
            return false;
        }

        // ------------------------------------------------------------ host: the actors
        // Where an actor is, when a friend's vehicle has it. Before the engine hears it.
        void Coop16ActorAt(int k,Missions13Actor a,ref Vector2 at,ref float facing){
            if(!coop16On||coop16Client)return;
            int holder=a.kind==A13.Stuff.Vehicle?Coop16LoanHolder(k):-1;
            int id=holder>0?holder:a.aboard?coop16Carrier[k]:0;
            if(id>0&&Coop16Read(id,out var who)){
                at=who.walking?who.parked:who.map;
                facing=who.walking&&coop16Guests[id].bailKind70==32?coop16Guests[id].bailYaw70:who.heading;
            }
        }
        // Where somebody getting out appears: beside the vehicle that carried them.
        Vector2 Coop16Out(Missions13Actor a){
            if(!coop16On||!coop16Client&&coop16Carrier[a.id]==0)return Missions13Door();
            // Where the car is now, not where the passenger was last moved with it: the order can come in the frame
            // in which the car arrived, or after a jump, and a.at is then one tick or many metres behind.
            var at=a.at;var turn=Vector2.right;
            if(!coop16Client&&Coop16Read(coop16Carrier[a.id],out var c)){at=c.walking?c.parked:c.map;turn=WorldData.Direction(c.heading+Mathf.PI*.5f);}
            var side=at+turn*1.5f;
            return Missions13Spot(town.Blocked(side,.3f)?at-turn*1.5f:side);
        }
        // True when co-op has moved the actor itself.
        bool coop16Acting;
        bool Coop16Act(Missions13Actor a,int k,float dt){
            if(!coop16On||coop16Acting)return false;
            if(a.kind==A13.Stuff.Vehicle){
                int holder=Coop16LoanHolder(k);
                if(holder>0&&Coop16Read(holder,out var h)){a.at=h.walking?h.parked:h.map;a.facing=h.heading;a.speed=0;return true;}
            }
            bool perched=A13.Engine.Perched(a.order);
            if(a.order==A13.Order.Ride||perched){
                if(a.down)return true;
                if(perched&&a.fallen>0)return false;          // lying in the road: Mounted counts it down
                if(a.aboard){
                    // They left: the passenger is with the host, and on a server gets out where they are.
                    if(!Coop16Read(coop16Carrier[k],out var c)&&!Coop16Read(coop16Carrier[k]=0,out c)){a.aboard=false;return true;}
                    // On the outside, whoever carries them shakes them (Mounted).
                    if(perched)return false;
                    a.at=c.walking?c.parked:c.map;a.speed=0;return true;
                }
                // To a car that has stopped near; a parked one only if nobody is sitting in one.
                int best=-1;float near=0;int rank=-1;Coop16Who to=default;     // the borrowed vehicle, then any car with somebody in it, then a parked one
                for(int id=0;id<coop16Guests.Length;id++){
                    if(!Coop16Read(id,out var who)||!who.walking&&who.speed>=1||!who.walking&&!who.driving)continue;
                    var spot=who.walking?who.parked:who.map;
                    float d=(spot-a.at).sqrMagnitude;
                    if(d>=(perched?80*80:60*60))continue;
                    int r=who.walking?0:who.car>=0?2:1;
                    if(r>rank||r==rank&&d<near){rank=r;near=d;best=id;to=who;}
                }
                a.speed=0;
                if(best<0)return true;
                var car2=to.walking?to.parked:to.map;
                a.wait+=dt;
                var side=WorldData.Direction(to.heading+Mathf.PI*.5f)*1.5f;
                var door=town.Blocked(car2+side,.3f)?car2-side:car2+side;
                bool there=Missions13Walk(a,door,perched?2.4f:1.7f,dt);
                if(there||(a.at-car2).sqrMagnitude<(perched?8:6)||a.wait>(perched?14:20)/missions13Haste){a.aboard=true;a.at=car2;a.wobble=0;coop16Carrier[k]=best;}
                return true;
            }
            if(a.order==A13.Order.Follow&&coop16Subject>0&&Coop16Read(coop16Subject,out var lead)){
                var mine=player;player=lead.map;coop16Acting=true;
                try{Missions13Act(a,k,dt);}finally{player=mine;coop16Acting=false;}
                return true;
            }
            return false;
        }
        // Whose driving the followers follow.
        Vector2 Coop16Lead(out bool drives){
            if(coop16On&&coop16Subject>0&&Coop16Read(coop16Subject,out var who)){drives=!who.walking;return who.map;}
            drives=!walking;return player;
        }

        // ------------------------------------------------------------ the wheel after a retry
        // Keep track of the last driver even while the retry card is open.
        readonly int[] coop16Drove=new int[A13.Book.MaxActors];
        void Coop16Drivers(){
            for(int k=0;k<missions13.CastCount;k++){int id=Coop16LoanHolder(k);if(id>0)coop16Drove[k]=id;else if(!coop16ServerOn&&missions13LoanActor==k&&!walking)coop16Drove[k]=0;}
        }
        int Coop16Wheel(int k,int by){
            int who=by;
            if(!coop16On)return 0;
            if(by<0||!Coop16Read(by,out _)||(by==0?Coop16Riding:(coop16Guests[by].flags&F16Riding)!=0)){
                who=coop16Drove[k];
                if(!Coop16Read(who,out _))who=coop16ServerOn?Coop16ServerFirst():0;
            }
            if(coop16On)for(int i=0;i<missions13.CastCount;i++)if(missions13Actors[i].here&&missions13Actors[i].aboard)coop16Carrier[i]=who;
            return who;
        }
        // Guest: the wheel is ours. No PutActor is carried out here, so the vehicle may be missing.
        void Coop16TakeWheel(int k){
            if(missions13.Now==null||k>=missions13.Now.Actors.Length)return;
            if(!missions13Actors[k].here)Missions13Create(missions13Actors[k],missions13.Now.Actors[k],player,heading);
            Missions13TakeWheel(k);
        }

        // ------------------------------------------------------------ host: sending
        static readonly byte[] coop16Utf=new byte[1024];
        static void Coop16Text(Net16Writer w,string s){
            s??="";if(s.Length>250)s=s.Substring(0,250);
            int n=Encoding.UTF8.GetBytes(s,0,s.Length,coop16Utf,0);
            w.U16(n);w.Bytes(coop16Utf,0,n);
        }
        static string Coop16Text(Net16Reader r){
            int n=r.U16();
            if(!r.Ok||n>coop16Utf.Length||n>r.Left){r.Ok=false;return "";}
            for(int i=0;i<n;i++)coop16Utf[i]=(byte)r.Byte();
            return Encoding.UTF8.GetString(coop16Utf,0,n);
        }
        void Coop16MissionEvent(in A13.Event e){
            if(!coop16On||coop16Client)return;
            if(coop16ServerOn&&(e.Kind==A13.EventKind.Done||e.Kind==A13.EventKind.Failed))
                Debug.Log($"AMHERST server mission {(e.Kind==A13.EventKind.Done?"finished":"failed")} {missions13Book.Activities[e.A].Id}");
            var w=Coop16Begin16(C16Event);
            w.Byte((int)e.Kind);w.I32(e.A);w.I32(e.B);w.I32(e.C);
            w.F32(e.X);w.F32(e.Y);w.F32(e.Heading);w.F32(e.Seconds);
            w.Byte(e.Kind==A13.EventKind.Cash||e.Kind==A13.EventKind.Done?missions13.Last.Activity:0);
            Coop16Text(w,e.Text);Coop16Text(w,e.Who);
            Coop16Send(w);
        }
        void Coop16SendMission(){
            if(missions13==null||coop16Tick%2!=0||coop16.Count<2)return;
            var w=Coop16Begin16(C16Mission);
            var e=missions13;
            w.I32(Coop16Stamp);
            e.Coop16Write(w);
            if(e.State!=A13.State.Idle)for(int k=0;k<e.CastCount;k++){
                var a=missions13Actors[k];
                // The top three bits acknowledge the borrower, including a parked loan.
                int owner=a.here&&a.kind==A13.Stuff.Vehicle?Coop16LoanHolder(k)+1:0;
                w.Byte((a.here?1:0)|(a.aboard?2:0)|(a.arrived?4:0)|(a.down?8:0)|(a.fallen>0?16:0)|(owner<<5));
                w.Fixed32(a.at.x,100);w.Fixed32(a.at.y,100);w.Fixed16(Coop16Wrap(a.facing),10000);
                w.Byte(Mathf.Clamp(Mathf.RoundToInt(a.speed*10),0,255));
            }
            w.Byte((int)stage46);w.Byte(leader46);
            Coop16Send(w,false);
        }

        // ------------------------------------------------------------ guest: hearing
        void Coop16HearMission(Net16Reader r){
            if(missions13==null)return;
            int stamp=r.I32();
            var e=missions13;
            if(coop16MissionHeard&&!Coop16Newer(stamp,coop16MissionStamp))return;
            if(!e.Coop16Read(r,(int)Start46.Free,coop16Guests.Length)){r.Ok=false;return;}
            double now=Coop16Now;
            if(e.State!=A13.State.Idle)for(int k=0;k<e.CastCount;k++){
                int flags=r.Byte();
                if((flags>>5)>Net16Session.MaxPeers){r.Ok=false;return;}
                float x=r.Fixed32(100,Coop16Edge),y=r.Fixed32(100,Coop16Edge),facing=r.Fixed16(10000),pace=r.Byte()*.1f;
                if(!r.Ok)return;
                coop16ActorFlags[k]=flags;coop16ActorSpeed[k]=pace;
                if((flags&1)==0)coop16ActorTracks[k].Clear();
                else coop16ActorTracks[k].Add(stamp,now,new Vector3(x,0,y),facing,
                    arc79:e.Now.Actors[k].Is==A13.Stuff.Vehicle&&e.Now.Actors[k].Model!="bicycle"?1:0);
            }
            int phase=r.Byte(),leader=r.Byte();
            if(!r.Ok||phase>(int)Start46.Free||leader>=coop16Guests.Length){r.Ok=false;return;}
            remote46=(Start46)phase;leader46=leader;
            coop16MissionHeard=true;coop16MissionStamp=stamp;
            cine136SnapshotAt=now;
            int loan=missions13LoanActor;
            if(loan>=0&&loan<e.CastCount&&(coop16ActorFlags[loan]&1)!=0)
                Loan128Answer((coop16ActorFlags[loan]>>5)-1);
        }
        // Done and its optional Cash follow each other on the reliable channel.
        bool Coop29ReadResult(int activity,int index,int stars){
            if(index!=activity||stars<1||stars>3)return false;
            coop29CashDue=activity;return true;
        }
        bool Coop29ReadCash(int activity,int amount,int pay,int tip){
            if(activity!=coop29CashDue||amount<=0||amount<pay||amount-pay>tip)return false;
            coop29CashDue=-1;return true;
        }
        void Coop16HearEvent(Net16Reader r){
            if(missions13==null)return;
            int kind=r.Byte();
            if(kind==C16Answered){var chose=Coop16Text(r);if(r.Ok)Missions13Sign(chose);return;}
            if(kind==C16NotTaken){Heist29Refund();return;}
            var e=new A13.Event{Kind=(A13.EventKind)kind,A=r.I32(),B=r.I32(),C=r.I32()};
            e.X=r.F32(-Coop16Edge,Coop16Edge);e.Y=r.F32(-Coop16Edge,Coop16Edge);e.Heading=r.F32();e.Seconds=r.F32();
            int activity=r.Byte();e.Text=Coop16Text(r);e.Who=Coop16Text(r);
            int activities=missions13Book.Activities.Length,actors=A13.Book.MaxActors;
            if(!r.Ok||r.Left!=0||kind>(int)A13.EventKind.Quit||activity>=activities){r.Ok=false;return;}
            switch(e.Kind){
                case A13.EventKind.Done:
                    // The reliable result can arrive on either side of the count snapshot.
                    if(e.C<1||!Coop29ReadResult(activity,e.A,e.B)){r.Ok=false;return;}
                    cash126First=e.C==1;
                    break;
                case A13.EventKind.Cash:
                    var job=missions13Book.Activities[activity];
                    if(!Coop29ReadCash(activity,e.A,job.Cash+(cash126First?job.FirstPay:0),job.Tip)){r.Ok=false;return;}
                    break;
                case A13.EventKind.Say:if((uint)e.C>coop16Guests.Length){r.Ok=false;return;}break;
                case A13.EventKind.Message:if(e.A<0||e.A>=activities){r.Ok=false;return;}break;
                case A13.EventKind.Release:
                    if(e.A<0||e.A>=actors){r.Ok=false;return;}
                    coop16ActorFlags[e.A]=0;coop16ActorTracks[e.A].Clear();
                    break;
                case A13.EventKind.PutActor:return;          // the actors come with the state
                case A13.EventKind.Clock:return;             // the clock is the host's already
                case A13.EventKind.PutPlayer:{
                    if(e.A>=0&&e.B>=0&&(e.B>=actors||!Coop29Seat(e.C))){r.Ok=false;return;}
                    if(e.A==Bike29Type&&e.B>=0){
                        Bike29Retry(e.B,new Vector2(e.X,e.Y),e.Heading*Mathf.Deg2Rad,e.C);
                        return;
                    }
                    // Everybody goes back together, on foot beside the host.
                    Missions13DropLoan();
                    // C: who is put at the wheel itself (Coop16Wheel).
                    if(e.A>=0&&e.B>=0&&e.C==Coop16Me){
                        Coop16Place(new Vector2(e.X,e.Y),e.Heading*Mathf.Deg2Rad);
                        Coop16TakeWheel(e.B);
                        return;
                    }
                    var side=WorldData.Direction(e.Heading*Mathf.Deg2Rad+Mathf.PI*.5f)*(1.6f+Coop16Me);
                    var at=new Vector2(e.X,e.Y)+side;
                    if(town.Blocked(at,.3f))at=new Vector2(e.X,e.Y)-side;
                    Coop16Place(at,e.Heading*Mathf.Deg2Rad);
                    Missions13StepOut();
                    return;
                }
            }
            missions13.Coop16Event(e.Kind,activity,e.A,e.B,e.Text);
            Missions13Event(in e);
        }

        // ------------------------------------------------------------ guest: each step
        // The next pose may reach the host before the landing does.
        bool Landing126Send(float time){
            if(missions13.State!=A13.State.Running||walking||aboard14||Coop16Riding)return false;
            bool landed=false;
            foreach(var c in missions13.Now.Steps[missions13.StepIndex].Need){
                if(c.Is==A13.Is.In&&((!street13Other&&missions13LoanActor==c.Actor)==c.Not))return false;
                if(c.Is==A13.Is.Air)landed=missions13.Landing126Fits(c,time,player.x,player.y);
            }
            return landed;
        }
        // In place of MissionsTick: nothing is decided here.
        void Coop16MissionTick(float dt){
            var e=missions13;
            if(!coop16MissionHeard)return;
            Missions13Buttons();
            if(e.In.Talk>=0){var w=Coop16Begin16(C16Act);w.Byte(C16Talk);w.Byte(e.In.Talk);Coop16Send(w);}
            if(e.In.Answer>=0){var w=Coop16Begin16(C16Act);w.Byte(C16Answer);w.Byte(e.In.Answer);w.Byte(e.StepIndex&255);Coop16Send(w);}
            e.In.Talk=e.In.Answer=-1;
            Missions13Loaning(dt);
            // Blows to the car, for whatever we carry.
            float hit=0;
            if(!walking&&!missions13Fresh&&dt>0){
                float change=Mathf.Abs(speed-missions13PrevSpeed);
                if(change>2&&change/dt>18)hit=change;
                float g=Mathf.Abs(speed*Angle(missions13PrevHeading,heading)/dt)/9.81f;
                missions13Lean=Mathf.Lerp(missions13Lean,Mathf.Min(g,2),1-Mathf.Exp(-dt/.2f));
            }else missions13Lean=0;
            missions13PrevSpeed=speed;missions13PrevHeading=heading;missions13Fresh=false;
            if(hit>0){var w=Coop16Begin16(C16Hit);w.F32(Mathf.Min(hit,100));Coop16Send(w);}
            float landed=Missions13AirSense(dt);
            if(landed>0&&Landing126Send(landed)){var w=Coop16Begin16(C16Act);w.Byte(C16Air);w.F32(Mathf.Min(landed,20));Coop16Send(w);}
            if(cleanFrame&&!window16&&lens!=null){
                var f=lens.transform.forward;
                var w=Coop16Begin16(C16Act);w.Byte(C16Shot);
                w.F32(Mathf.Atan2(f.x,f.z)*Mathf.Rad2Deg);
                w.F32(2*Mathf.Atan(Mathf.Tan(lens.fieldOfView*.5f*Mathf.Deg2Rad)*lens.aspect)*Mathf.Rad2Deg);
                Coop16Send(w);
            }
            double now=Coop16Now;
            for(int k=0;k<A13.Book.MaxActors;k++){
                var a=missions13Actors[k];
                if(e.State==A13.State.Idle||k>=e.CastCount||(coop16ActorFlags[k]&1)==0||
                    !coop16ActorTracks[k].Sample(now,out var p,out float facing)){
                    if(a.here)Missions13Release(k);
                    continue;
                }
                var at=new Vector2(p.x,p.z);
                if(!a.here)Missions13Create(a,e.Now.Actors[k],at,facing);
                a.speed=coop16ActorSpeed[k];
                if(a.kind==A13.Stuff.Vehicle&&a.model!="bicycle"){
                    float roll=Roll79(at-a.at,WorldData.Direction(a.facing),WorldData.Direction(facing),a.shape,dt,ref a.steer79);
                    a.travel+=roll;
                    if(dt>0)a.speed=roll/dt;
                }else a.travel+=a.speed*dt;
                a.at=a.target=at;a.facing=facing;
                a.aboard=(coop16ActorFlags[k]&2)!=0;a.arrived=(coop16ActorFlags[k]&4)!=0;a.down=(coop16ActorFlags[k]&8)!=0;
                // Fallen off the outside: thrown once, here as on the host.
                bool off=(coop16ActorFlags[k]&16)!=0;
                if(off&&a.fallen<=0){a.fallen=6;a.flung=new Vector3(0,3,0);}else if(!off)a.fallen=0;else a.fallen=Mathf.Max(.1f,a.fallen-dt);
                a.order=e.Cast[k].Order;
                if(k==missions13LoanActor){a.at=walking?parked:player;a.facing=walking?parkedHeading:heading;}
                Missions13Show(a,dt);
            }
            for(int i=missions13Leaving.Count-1;i>=0;i--){
                var a=missions13Leaving[i];a.wait+=dt;
                if(Cine132Active&&a.body==cine132Body)continue;
                if(a.wait>8){Missions13Destroy(a.body);missions13Leaving.RemoveAt(i);}else Missions13Show(a,dt);
            }
            Missions13GiversTick(dt);
        }
        // A guest starting, retrying or leaving asks the host. True when it was asked.
        bool Coop16Ask(byte what,int which){
            if(!coop16On||!coop16Client)return false;
            var w=Coop16Begin16(C16Act);w.Byte(what);w.Byte(which);Coop16Send(w);
            return true;
        }
        // A line of the host's on one guest's screen (the message that says who chose what).
        void Coop28Sign(int to,string line){
            var o=Coop16Begin16(C16Event);o.Byte(C16Answered);Coop16Text(o,line);coop16.Send(to,o.Data,o.Length,true);
        }
        bool Server130JobOwner(int from){
            // A restored job may have no starter until its first guest arrives.
            if(coop16ServerOn&&(coop29Starter<=0||!Coop29Present(coop29Starter)))coop29Starter=Coop16ServerFirst();
            return from==coop29Starter;
        }
        void Coop16HearAct(int from,Net16Reader r){
            if(missions13==null)return;
            int what=r.Byte();
            var g=coop16Guests[from];
            if(!g.heard)return;
            // Photo samples can arrive every frame. Menu decisions cannot.
            if(what!=C16Shot&&what!=C16Air&&what!=C16Paid&&!g.server130Mission.Take(Coop16Now))return;
            if((what==C16Retry||what==C16Quit)&&r.Byte()!=0){r.Ok=false;return;}
            if((what==C16Retry||what==C16Quit)&&!Server130JobOwner(from)){
                Coop28Sign(from,"Only "+coop16.Peers[coop29Starter].Name+" can end or retry this job.");return;
            }
            switch(what){
                case C16Talk:{
                    int k=r.Byte();
                    if((g.flags&F16Indoors)!=0)break;
                    if(r.Ok&&k<missions13.CastCount&&missions13Actors[k].here&&(missions13Actors[k].at-g.map).sqrMagnitude<6*6){coop16Talker=from;coop16TalkActor=k;}
                }break;
                case C16Shot:{
                    float bearing=r.F32(-360,360),width=r.F32(1,179);
                    if(r.Ok){coop16Shooter=from;coop16ShotHeading=bearing;coop16ShotWidth=width;}
                }break;
                case C16Begin:{
                    int i=r.Byte();
                    if(r.Ok&&SharedOdd84(false))Coop28Sign(from,"Wait for the street encounter to end");
                    else if(r.Ok&&i<missions13Book.Activities.Length&&(missions13.State!=A13.State.Idle||!missions13.CanStart(i)))Coop28Sign(from,"Not just now");
                    else if(r.Ok&&i<missions13Book.Activities.Length){
                        Coop16Say(g.name+" started "+missions13Book.Activities[i].Texts[missions13Book.Activities[i].Title]);
                        if(Missions13Begin(i,from)&&coop16ServerOn){
                            Debug.Log("AMHERST server mission started "+missions13Book.Activities[i].Id);
                        }
                    }
                }break;
                case C16Answer:{
                    int n=r.Byte(),step=r.Byte();
                    // Two answer at once: the first counts, and the late one is not taken for an answer to the next question.
                    if(!r.Ok||step!=(missions13.StepIndex&255)||missions13.Question==null||n>=missions13.Question.Options.Length)break;
                    if(missions13.In.Answer<0){missions13.In.Answer=n;coop28Answerer=from;}
                }break;
                case C16Air:{
                    float time=r.F32(0,30);
                    if(r.Ok&&missions13.State==A13.State.Running&&Coop16Read(from,out var driver)&&driver.driving)
                        landing126Air[from]=time;
                }break;
                case C16Retry:if(Heist29Fades())Coop28Sign(from,"ONE MOMENT");else Missions13Retry(from);break;
                // From the pause menu while it runs, or from the card after it was lost.
                case C16Quit:if(missions13.State!=A13.State.Idle){
                    if(missions13.State==A13.State.Running){string line=g.name+" ended the job";Coop16Say(line);var o=Coop16Begin16(C16Event);o.Byte(C16Answered);Coop16Text(o,line);Coop16Send(o);}
                    missions13.Quit();Missions13Drain();
                }break;
                case C16Paid:Heist29HearPay(from);break;
                default:r.Ok=false;break;
            }
        }
    }
}
