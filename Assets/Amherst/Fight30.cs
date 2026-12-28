using UnityEngine;
using Amherst.Net16;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// Bare hands to the end, and the stomp. Every blow counts on the standing, the falling
// and the lying; health is the same as the weapons' (Guns27.cs). With friends the host
// counts: a guest sends each blow, and hears of a death in the crowd's snapshot.
// Probe: Fight30Probe.cs (-fight30Probe).
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Fight30StompReach=1.2f,Fight30StompTime=.9f,Fight30StompAt=.45f,Fight30StompHarm=34,
            Fight30Heals=120,Fight30Away=40,Fight30Lying=.5f;
        const int Fight30StompPose=32,Fight30Gone=8;
        const int Fight30Jab=0,Fight30Third=1,Fight30Bat=2;

        bool fight30Bare;                           // the harm in hand is from a fist or a boot
        float fight30Stomp=-1,fight30Look,fight30HealClock,fight30Gap=-1;
        bool fight30Landed,fight30Posed,fight30Stilled,fight30Hint;
        string fight30HintText;
        Rag10Body fight30Rag;Street13Officer fight30Officer;
        int fight30Slot,fight30Id,fight30Bone,fight30Stomps;
        Vector3 fight30Point;Vector2 fight30Spot;
        readonly float[] fight30Away=new float[FolkCapacity];
        readonly float[] fight30Next=new float[Net16Session.MaxPeers];

        static float Fight30Damage(int kind)=>kind==Fight30Kick?Fight30StompHarm:kind==Fight30Bat?Guns27Bat:kind==Fight30Third?Guns27ThirdFist:Guns27Fist;
        // A story holds them. A passing gesture or a remark does not.
        bool Fight30Held(int slot,Folk f)=>Guns27Dead(f)||f.life21!=0||Assigned22(f)||f.seasonJump22>0||
            mannersLive22&&f.act==Doing.Bus&&f.state==FolkState.Crossing||
            memory22!=null&&!mutedView22&&current22.scene!=null&&(current22.a==slot||current22.b==slot);
        bool Fight30Harm(int slot,float damage,bool mine,Vector3 push){
            fight30Bare=true;
            try{return Guns27Harm(slot,damage,mine,push);}
            finally{fight30Bare=false;}
        }
        bool Fight30HarmOfficer(Street13Officer o,float damage,Vector3 push,bool mine=true){
            fight30Bare=true;
            try{return Guns27HarmOfficer(o,damage,mine,push);}
            finally{fight30Bare=false;}
        }
        // The body answers where it was struck.
        void Fight30Jolt(Rag10Body r,int bone,Vector3 impulse){
            if(r==null||!r.used||r.rising||r.doll==null)return;
            Rag10Wake(r);
            if(r.loose)r.doll.body[bone].AddForce(impulse,ForceMode.Impulse);
        }
        // One blow on a townsperson, however they are. True: it killed them.
        bool Fight30Blow(int slot,float damage,Vector3 push,bool knock,bool mine){
            var f=folks[slot];
            // Getting up: down again, from where they are.
            if(f.rag!=null&&f.rag.rising){Rag10End(f.rag);f.rag=null;knock=true;}
            var was=f.rag;
            bool died=Fight30Harm(slot,damage,mine,push);
            if(!f.alive)return died;
            if(was!=null)Fight30Jolt(was,2,push*5);
            else if(!died&&knock&&f.rag==null){f.pinned=false;if(Rag10On||coop16ServerOn)Rag10Hit(slot,push,3);}
            return died;
        }
        // Officers who are down or getting up (the standing are Street13PunchOfficer's).
        bool Fight30PunchFloored(Vector2 dir,int kind){
            bool bat=kind==Fight30Bat;
            float reach=Street13PunchReach+(bat?.4f:0);
            var push=new Vector3(dir.x,0,-dir.y)*3;
            foreach(var o in street13Officers){
                if(o==null||!o.on||o.rag==null||o.guns27Dead)continue;
                var rel=o.map-player;
                if(rel.sqrMagnitude>reach*reach||Vector2.Dot(rel.normalized,dir)<.2f)continue;
                if(Fight30ReportOfficer(o,kind,dir))return true;
                if(o.rag.rising){Rag10End(o.rag);o.rag=null;Street13Floor(o,push);}
                else Fight30Jolt(o.rag,2,push*5);
                o.arrest=0;o.down=0;
                TalkDeed22(TalkWord22.punched);
                Street13Thump(o.map,bat);
                if(!Fight30HarmOfficer(o,Fight30Damage(kind),push))Street13Crime(Street13HeatOfficer,2);
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------ friends
        bool Fight30ReportOfficer(Street13Officer o,int kind,Vector2 dir){
            if(!coop16Client)return false;
            int index=System.Array.IndexOf(street13Officers,o);
            Coop29SendBlow(2,index,kind,Heading(dir),0,coop16PoliceStamp);
            if(kind!=Fight30Kick)Street13Thump(o.map,kind==Fight30Bat);
            if(kind!=3)TalkDeed22(TalkWord22.punched);
            return true;
        }
        // The host checks the target before charging cadence. Knife and car keep
        // their step 0 knockdown. Fists, bats and boots share Fight30 health.
        partial void Coop29Contact(in Coop29Blow blow,int slot,ref bool fall){
            int kind=blow.how,seat=blow.seat;
            var g=coop16Guests[seat];
            bool kick=kind==Fight30Kick;
            var o=slot<0?street13Officers[blow.index]:null;
            var f=slot>=0?folks[slot]:null;
            if(slot<0){
                if(o==null||!o.on||o.guns27Dead)return;
            }else{
                if(Guns27Dead(f)){fall=false;return;}
                if(kind==3||kind==4)return;
                if((f.wear&Child22)!=0){fall=false;return;}
                // Whoever a story holds goes down too, as from the host's own hand; Guns27Spared keeps them from harm.
            }
            fall=false;
            if(kind>3&&!kick||Valley.Time<fight30Next[seat]||(g.flags&(F16Walking|F16Down|F16Indoors|F16Riding))!=F16Walking||
                g.pose.pose==Lake27BoatPose)return;
            var way=(o!=null?o.map:f.map)-g.map;
            if(way.sqrMagnitude>4*4)return;
            var rag=o!=null?o.rag:f.rag;
            bool timed=(o!=null?o.coop29Down:f.coop29Down)>0;
            if(kick&&!timed&&(rag==null||rag.rising)||kind==3&&(timed||rag!=null))return;
            fight30Next[seat]=Valley.Time+.25f;
            way=way.sqrMagnitude>.01f?way.normalized:Direction(blow.yaw);
            var push=kick?Vector3.down*4:new Vector3(way.x,0,-way.y)*3;
            if(o!=null){
                if(kind==3){
                    o.arrest=0;o.hits+=Knife20Strength;
                    Street13Floor(o,push*(3.8f/3));
                    Coop16Raise(g.map,Street13HeatOfficer+1,3);
                    return;
                }
                if(rag!=null&&rag.rising){Rag10End(rag);o.rag=null;Street13Floor(o,push);}
                else if(rag!=null)Fight30Jolt(rag,2,push*5);
                o.arrest=o.down=0;
                bool died=Fight30HarmOfficer(o,Fight30Damage(kind),push,false);
                if(!died&&rag==null&&!timed&&(++o.hits>=3||kind!=Fight30Jab))Street13Floor(o,push);
                Coop16Raise(g.map,died?Guns27KillWeight:Street13HeatOfficer,died?Guns27OfficerStars:2);
                return;
            }
            street13Counted[slot]=f.id;
            if(Fight30Blow(slot,Fight30Damage(kind),kick?push:push+Vector3.up*.8f,false,false))
                Coop16Raise(g.map,Guns27KillWeight,Guns27FolkStars);
            else fall=!kick&&!timed&&rag==null;
        }
        // Another player's leg. It runs on by itself between packets; the phase sent with their pose only sets it right.
        static void Fight30Peer(Coop16Guest g,CastRig rig,float dt){
            if(g.pose.pose!=Fight30StompPose||(g.flags&F16Down)!=0){g.stomp=0;g.stompPhase=-1;return;}
            g.stomp=Mathf.Min(Fight30StompTime,g.stomp+dt);
            if(g.pose.phase!=g.stompPhase){
                g.stompPhase=g.pose.phase;
                float sent=Fight30StompTime*g.stompPhase/255f;
                if(Mathf.Abs(sent-g.stomp)>.1f)g.stomp=sent;
            }
            var body=rig.body;
            Fight30Leg(rig,body.position+body.forward*.32f+body.right*.09f+Vector3.up*.18f,g.stomp);
        }

        // ------------------------------------------------------------ the stomp
        bool Fight30Lies(Rag10Body r)=>r!=null&&r.used&&!r.rising&&r.doll!=null&&
            r.doll.now[0].y-Rag10Ground(r.doll.now[0])<Fight30Lying;
        // The top of the chest, the hips or a thigh, whichever is nearest the feet.
        float Fight30Nearest(Rag10Body r,out int bone,out Vector3 top){
            bone=2;top=default;float best=float.MaxValue;
            var d=r.doll;var feet=walker.position;
            for(int i=0;i<6;i++){
                if(i==1||i==3)continue;
                var shape=d.shape[i];
                var local=shape is BoxCollider box?box.center:((CapsuleCollider)shape).center;
                var middle=d.body[i].position+d.body[i].rotation*local;
                float x=middle.x-feet.x,z=middle.z-feet.z,far=x*x+z*z;
                if(far>=best)continue;
                best=far;bone=i;
                top=shape.Raycast(new Ray(middle+Vector3.up,Vector3.down),out var hit,2)?hit.point:middle;
            }
            return best;
        }
        // Somebody lying within reach. slot -1: an officer.
        bool Fight30Find(out Rag10Body rag,out int slot,out Street13Officer officer,out int bone,out Vector3 point){
            rag=null;slot=-1;officer=null;bone=2;point=default;
            if(!Rag10On)return false;
            float best=Fight30StompReach*Fight30StompReach;
            if(folkReady)for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||Factions28Member(f)||Guns27Dead(f)||(f.wear&Child22)!=0||(f.map-player).sqrMagnitude>9||!Fight30Lies(f.rag)||Fight30Held(i,f))continue;
                float far=Fight30Nearest(f.rag,out int b,out var top);
                if(far<=best){best=far;rag=f.rag;slot=i;officer=null;bone=b;point=top;}
            }
            foreach(var o in street13Officers){
                if(o==null||!o.on||o.guns27Dead||(o.map-player).sqrMagnitude>9||!Fight30Lies(o.rag))continue;
                float far=Fight30Nearest(o.rag,out int b,out var top);
                if(far<=best){best=far;rag=o.rag;slot=-1;officer=o;bone=b;point=top;}
            }
            return rag!=null;
        }
        bool Fight30StompKey(){
            if(coop16Menu||Hoops21Host.Hoops21Owns)return false;
            if(testing)return castTaps.Contains(Key.Semicolon);
            return Actions.Tap(Cmd.Stomp)&&!Valley.Testing;
        }
        bool Fight30Begin(){
            if(!Fight30Find(out fight30Rag,out fight30Slot,out fight30Officer,out fight30Bone,out fight30Point))return false;
            var at=new Vector2(fight30Point.x,-fight30Point.z);
            var dir=at-player;
            dir=dir.sqrMagnitude>.01f?dir.normalized:Direction(bodyAngle);
            bodyAngle=Heading(dir);
            // The right hip stands a little right of the middle.
            fight30Spot=at-dir*.32f-Direction(bodyAngle+Mathf.PI*.5f)*.09f;
            fight30Id=fight30Slot>=0?folks[fight30Slot].id:0;
            fight30Stomp=0;fight30Landed=fight30Posed=fight30Stilled=false;fight30Gap=-1;fight30Hint=false;
            fight30Stomps++;
            return true;
        }
        void Fight30Tick(float dt){
            if(coop16On&&!coop16Client)Guns27Corpses();      // Guns27 rests with friends; the officers' bodies still go
            Fight30HealTick(dt);
            if(fight30Stomp>=0){
                bool moving=m10InDir.sqrMagnitude>.01f;
                if(!moving)fight30Stilled=true;
                if(!Feet13||Move10Limp||Move10Busy||inspecting||moving&&fight30Stilled){fight30Stomp=-1;return;}
                fight30Stomp+=dt;
                m10Vel=default;
                if(fight30Stomp<.36f){
                    var next=Vector2.MoveTowards(player,fight30Spot,Mathf.Min(3.5f*dt,.15f));
                    if(!town.InBuilding(next)&&!Swim21Holds(next))player=m10Last=next;
                }
                if(!fight30Landed&&fight30Stomp>=Fight30StompAt&&(fight30Posed||fight30Stomp>.6f)){fight30Landed=true;Fight30Land();}
                if(fight30Stomp>=Fight30StompTime){fight30Stomp=-1;street13SinceSwing=0;}
                return;
            }
            if((fight30Look-=dt)>0)return;
            fight30Look=.15f;
            bool can=Feet13&&!Move10Busy&&!Move10Limp&&!Guns27Out&&!inspecting&&Fight30Find(out _,out _,out _,out _,out _);
            if(can&&!fight30Hint)fight30HintText=(Pad16.UsingPad?Actions.Label(Cmd.Punch,Pad16Hints.Name("X")):Actions.Label(Cmd.Primary,"Click"))+"   Stomp";
            fight30Hint=can;
        }
        void Fight30Land(){
            var r=fight30Rag;
            if(r==null||!r.used||r.rising)return;
            var down=Vector3.down*30+walker.forward*6;
            if(fight30Slot<0){
                var o=fight30Officer;
                if(o==null||!o.on||o.rag!=r||o.guns27Dead)return;
                Fight30Jolt(r,fight30Bone,down);
                Rag10Thump(fight30Point,5);
                if(Fight30ReportOfficer(o,Fight30Kick,Direction(bodyAngle)))return;
                o.arrest=0;o.down=0;
                TalkDeed22(TalkWord22.punched);
                if(!Fight30HarmOfficer(o,Fight30StompHarm,Vector3.down*3))Street13Crime(Street13HeatOfficer,2);
                return;
            }
            var f=folks[fight30Slot];
            if(!f.alive||f.id!=fight30Id||f.rag!=r)return;
            Fight30Jolt(r,fight30Bone,down);
            Fight30Jolt(r,3,Vector3.up*5);
            if(Coop29Melee(f,Fight30Kick,Direction(bodyAngle)))return;      // with its own thump
            Rag10Thump(fight30Point,5);
            TalkDeed22(TalkWord22.punched);
            street13Counted[fight30Slot]=f.id;
            int id=f.id;
            if(Fight30Harm(fight30Slot,Fight30StompHarm,true,Vector3.down*3))Street13Leaves(f.map,fight30Slot);
            else Street13Crime(Street13HeatPunch,1,id);
        }
        // Damage stays until the player has been away from them for two minutes.
        void Fight30HealTick(float dt){
            if((fight30HealClock+=dt)<1||!folkReady)return;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.guns27Hurt<=0||Guns27Dead(f)||(f.map-Coop29Nearest(f.map)).sqrMagnitude<Fight30Away*Fight30Away){fight30Away[i]=0;continue;}
                if((fight30Away[i]+=fight30HealClock)>=Fight30Heals){f.guns27Hurt=0;fight30Away[i]=0;}
            }
            fight30HealClock=0;
        }

        // ------------------------------------------------------------ the leg
        // Lift, drive down onto 'contact', hold, come back. Additive on a freshly posed skeleton.
        static void Fight30Leg(CastRig rig,Vector3 contact,float t){
            var named=rig.named;
            if(!named.TryGetValue("Bip01 R Thigh",out var thigh)||!named.TryGetValue("Bip01 R Calf",out var calf)||
                !named.TryGetValue("Bip01 R Foot",out var foot)||!named.TryGetValue("Bip01 R Toe0",out var toe)||
                !named.TryGetValue("Bip01 L Foot",out var otherFoot)||!named.TryGetValue("Bip01 L Toe0",out var otherToe))return;
            var forward=rig.body.forward;
            float ground=rig.body.position.y;
            // The shape of a planted foot, read off the other one.
            float high=otherFoot.position.y-ground,drop=otherToe.position.y-otherFoot.position.y;
            var span=otherToe.position-otherFoot.position;span.y=0;
            float length=span.magnitude;
            float w=t<.6f?Mathf.SmoothStep(0,1,t/.18f):1-Mathf.SmoothStep(0,1,(t-.6f)/(Fight30StompTime-.6f));
            var hip=thigh.position;
            var lifted=new Vector3(hip.x,ground+.5f,hip.z)+forward*.22f;
            var planted=contact+Vector3.up*high-forward*(length*.6f);
            float u=Mathf.InverseLerp(.3f,Fight30StompAt,t);
            var want=Vector3.Lerp(foot.position,Vector3.Lerp(lifted,planted,u*u),w);
            float a=Vector3.Distance(hip,calf.position),b=Vector3.Distance(calf.position,foot.position);
            var reach=want-hip;
            float d=Mathf.Clamp(reach.magnitude,Mathf.Abs(a-b)+.01f,a+b-.001f);
            var along=reach.normalized;
            var side=Vector3.ProjectOnPlane(forward,along).normalized;       // the knee goes forward
            float cos=Mathf.Clamp((a*a+d*d-b*b)/(2*a*d),-1,1);
            var knee=along*cos+side*Mathf.Sqrt(1-cos*cos);
            thigh.rotation=Quaternion.FromToRotation(calf.position-hip,knee)*thigh.rotation;
            calf.rotation=Quaternion.FromToRotation(foot.position-calf.position,hip+along*d-calf.position)*calf.rotation;
            var now=toe.position-foot.position;
            foot.rotation=Quaternion.FromToRotation(now,Vector3.Slerp(now,forward*length+Vector3.up*drop,w))*foot.rotation;
        }
        // Middle of the sole to the body it stands on.
        float Fight30SoleGap(CastRig rig){
            var named=rig.named;
            float ground=rig.body.position.y;
            var foot=named["Bip01 R Foot"].position;var toe=named["Bip01 R Toe0"].position;
            var otherFoot=named["Bip01 L Foot"].position;var otherToe=named["Bip01 L Toe0"].position;
            var sole=Vector3.Lerp(foot,toe,.6f)-Vector3.up*(Mathf.Lerp(otherFoot.y,otherToe.y,.6f)-ground);
            return Vector3.Distance(sole,fight30Rag.doll.shape[fight30Bone].ClosestPoint(sole));
        }
        void Fight30Late(float dt){
            if(dt<=0||fight30Stomp<0||!Feet13||!walker.gameObject.activeSelf||activePerson==null)return;
            Fight30Leg(activePerson,fight30Point,fight30Stomp);
            if(!fight30Posed&&fight30Stomp>=Fight30StompAt&&fight30Rag!=null&&fight30Rag.used&&fight30Rag.doll!=null){
                fight30Posed=true;fight30Gap=Fight30SoleGap(activePerson);
            }
        }
        void Fight30Hud(){
            if(fight30Hint&&street13Outcome==0)Center(fight30HintText,W*.5f-90,H-124,180,26,15,Gold,bold);
        }
        void Fight30Clear(){
            fight30Stomp=-1;fight30Hint=false;fight30Rag=null;fight30Officer=null;
            System.Array.Clear(fight30Away,0,fight30Away.Length);
        }
    }
}
