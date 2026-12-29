using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal Vector2 DriverRoad84=>player;
        internal Transform MouthRoad84(int which){
            if(events16Cast!=null)foreach(var slot in events16Cast)
                if(slot!=null&&slot.folk==which&&slot.held is CastRig rig)return rig.head;
            return null;
        }
        internal void YieldRoad84(Vector2 at,Vector2 to){
            if(wildRoads22<wildRoad22.Length)wildRoad22[wildRoads22++]=new WildInRoad22{at=at,to=to};
        }
        internal int HelperRoad84(){
            if(!coop29Helper.HasValue||!coop16On)return 0;
            int seat=-1;float best=36;
            for(int i=0;i<coop16Guests.Length;i++){
                var peer=coop16Guests[i];
                if(i==Coop16Me||peer==null||!peer.here||!peer.heard)continue;
                float d=(peer.map-coop29Helper.Value).sqrMagnitude;
                if(d<best){best=d;seat=i;}
            }
            return seat<0?0:1<<seat;
        }
        internal bool LeftRoad84(int helpers){
            if(helpers==0)return false;
            if(!coop16On)return true;
            for(int i=0;i<coop16Guests.Length;i++)
                if((helpers&(1<<i))!=0&&!coop16Guests[i].here)return true;
            return false;
        }
        internal bool DrivingRoad84=>!walking&&!TriumphRiding&&!Bike29Riding&&!Coop16Riding&&!aboard14&&!bus30Taken;
        internal Vector2 ClinicRoad84=>Street13Nearest(street13Clinics);
        internal Vector2 StationRoad84=>Street13Nearest(street13Stations);
        internal bool BrakeRoad84=>Events16Held(Cmd.JumpBrake)||Events16Held(Cmd.ReverseDrop)||handbrakeInput||Actions.Axis(Cmd.Brake)>.6f;
        internal bool HandoffRoad84(){
            for(int i=0;i<street13Cops.Length;i++){
                var cop=street13Cops[i];
                if(cop!=null&&cop.on&&(cop.map-player).sqrMagnitude<81)return true;
            }
            return false;
        }
        internal bool PickupRoad84=>street13Other&&street13Type==Cars18.Pickup;
        internal void TakeRoad84(Vector2 p,float face,int paint){
            Street13Enter(p,face,data.spans.Enter(p,WorldData.Direction(face)),Cars18.Pickup,paint);
            Physics.SyncTransforms();
        }
    }

    public sealed partial class Events16Host
    {
        static partial void Road84(Quest84[] q){
            q[10]=new RideRoad84();q[11]=new LaborRoad84();q[12]=new CowRoad84();
            q[13]=new TowRoad84();q[14]=new StuntRoad84();
        }

        // Dialogue keys are also the subtitles sent to the other players.
        static readonly (int voice,string who,string text)[] LinesRoad84={
            (360,"Suit","Airport. Now."),
            (360,"Suit","You're my ride, right? Take the next two turns."),
            (360,"Suit","I robbed one guy! How's he got two cop cars?"),
            (360,"Suit","Take your cut. Oh, hell. The blue ones are evidence."),
            (360,"Suit","One star! And I'm keeping the little water!"),
            (360,"Suit","Officer, I'd like to report a very expensive kidnapping."),
            (361,"Husband","My wife's in labor! I can't feel my knees!"),
            (362,"Wife","Clinic, please. Easy on the bumps. He's delicate."),
            (361,"Husband","Is that a contraction? Oh, that's my seat belt."),
            (362,"Wife","He's out. Follow the signs. I'll tell you when to stop."),
            (362,"Wife","Right here. Thanks. Can we leave him in the car?"),
            (362,"Wife","Pull over. I'm fine. He needs an ambulance."),
            (363,"Farmer","Hundred bucks says you can't get that cow back to my gate."),
            (363,"Farmer","Get behind her. Tap the horn. Don't touch the merchandise."),
            (363,"Farmer","Here comes the bus! She thinks it's her mother!"),
            (363,"Farmer","Well, I'll be damned. She hasn't come home for me since April."),
            (363,"Farmer","Bet's off! Go pick on something with a deductible!"),
            (364,"Claimant","They took my pickup. Help me bust it out tonight?"),
            (364,"Claimant","Pull the chain or get the key. Watch those teeth."),
            (364,"Claimant","Tow truck! Get my pickup to the drop!"),
            (364,"Claimant","Huh. Mine had a stick shift. Still want your half?"),
            (364,"Claimant","Title's just a piece of paper. So's your share."),
            (364,"Claimant","You're giving it back? I already sold it!"),
            (365,"Stuntman","Last movie. You drive. I'll be the hood ornament."),
            (365,"Stuntman","Sixty miles an hour. Hit the ramp. Wait for my cue!"),
            (365,"Stuntman","Brake! Put me to bed!"),
            (365,"Stuntman","Cut! That's my first good landing in three marriages."),
            (365,"Stuntman","Cut! Who the hell moved the bed?"),
            (365,"Stuntman","Fine. We'll sell it as a blooper."),
        };

        abstract class TripRoad84:Quest84
        {
            protected Events16Host H=>host;
            protected abstract Vector2 Corner{get;}
            protected abstract int Intro{get;}
            protected abstract string Offer{get;}
            protected virtual bool NeedCar=>true;
            protected virtual int Duration=>180;
            protected int Phase{get=>H.events16Phase;set{H.events16Phase=value;elapsed=0;}}
            protected float elapsed;
            protected Vector2 Start=>H.events16Home;
            protected Vector2 Mark=>H.events16Mark;
            protected ref Events16Folk Actor(int i)=>ref H.events16Folk[i];
            protected ref Events16Prop Prop(int i)=>ref H.events16Prop[i];
            protected ref Events20Car Car(int i)=>ref H.events20Cars[i];
            protected static bool Near(Vector2 a,Vector2 b,float radius)=>(a-b).sqrMagnitude<=radius*radius;
            protected static Vector2 Forward(float yaw)=>WorldData.Direction(yaw);
            protected static Vector2 Right(float yaw)=>new(Mathf.Cos(yaw),Mathf.Sin(yaw));
            protected static bool Dry(Homecoming g,Vector2 p)=>g.Events16Resident(p)&&g.Events16Clear(p)&&!g.TownView.Crash8Water(p,.5f);
            protected static bool Street(Homecoming g,Vector2 p)=>Dry(g,p)&&g.RoadNear(p,out var r)&&r.distance<=r.width+1;
            protected bool Route(Homecoming g,Vector2 point,out Vector2 end){
                var data=g.TownData;
                var pin=data.Pin(point,Title);
                end=pin.position;
                var route=data.Route(g.DriverRoad84,pin);
                if(Near(point,end,35)&&route!=null&&route.Count>0&&Near(route[route.Count-1],end,20))return true;
                H.Events16FailKind(g,"road closed");
                return false;
            }
            protected virtual bool Open(float hour)=>true;
            protected virtual int Crowd=>1;
            protected virtual bool CanStart(Homecoming g)=>!NeedCar||g.DrivingRoad84&&Mathf.Abs(g.Events16Speed)<1&&Near(g.DriverRoad84,Start,13);
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep)=>
                Open(hour)&&Near(g.DriverRoad84,Corner,225)&&g.Events16Resident(Corner)?19:0;
            internal override bool Place(Homecoming g,out Vector2 at,out float face){
                // Fixed places must stay fixed through the base's budgeted layout checks.
                at=Corner;face=0;
                if(g.RoadNear(Corner,out var r)){
                    var side=Right(r.heading);
                    if(Vector2.Dot(Corner-r.point,side)<0)side=-side;
                    at=r.point+side*(r.width+1.35f);
                    if(g.SidewalkNear(at,out var curb)&&Near(at,curb,4))at=curb;
                    face=WorldData.Heading(-side);
                }
                return true;
            }
            int lastSecond,lastLine=-1,helpers;
            string lastGoal;
            Prize result;
            float close;
            bool hailed;
            string actionHint,timedHint;
            int hintSecond;
            protected string Timed(string action){
                // Only the leader's clock advances. Helpers get its countdown in the goal.
                if(H.coop29Mirror>=0)return action;
                int left=Mathf.Max(0,Mathf.CeilToInt(Duration-H.events16Play));
                if(action!=actionHint||hintSecond!=left){
                    hintSecond=left;actionHint=action;timedHint=action+"  "+left+" s";
                }
                return timedHint;
            }
            internal override int Body(Homecoming g,int folk,byte role)=>g.Events16Body(2*(kind-30)+folk*10,kind==31&&folk==1);
            internal override void Begin(Homecoming g,Vector2 at,float face){
                helpers=0;elapsed=close=0;lastLine=lastSecond=-1;lastGoal=null;hailed=false;result=Prize.None;
                for(int i=0;i<Crowd;i++)
                    H.Events16FolkAdd((byte)(kind==30?1:10+i),at+Right(face)*(i*1.35f),face,
                        Color.HSVToRGB((kind*.12f+i*.28f)%1,.7f,.55f));
                Setup(g,face);
            }
            protected virtual void Setup(Homecoming g,float face){}
            Mesh block;
            protected void Box(Matrix4x4 frame,Material material,Vector3 center,Vector3 size,float tilt=0){
                if(!block){
                    var vertices=new List<Vector3>(8);
                    var triangles=new List<int>(36);
                    Events16BoxAdd(vertices,triangles,-Vector3.one*.5f,Vector3.one*.5f);
                    block=Events16Finish("Road fittings",vertices,triangles);
                }
                H.Events16Put(block,material,frame*Matrix4x4.TRS(center,Quaternion.Euler(tilt,0,0),size));
            }
            internal override void Cleared(){lastLine=-1;Events16DropMesh(ref block);}
            protected void Say(int i){
                var line=LinesRoad84[i];
                var clip=Voice76.Find76(line.text)?.clip;
                float time=Mathf.Clamp(line.text.Length*.061f,2.4f,5);
                H.Events16Say(line.who,line.text,clip?Mathf.Max(time,clip.length):time);
            }
            protected void Goal(Vector2 target,string action){
                H.events16Mark=H.events16Goal=target;
                int left=Mathf.Max(0,Mathf.CeilToInt(Duration-H.events16Play));
                if(lastSecond==left&&lastGoal==action)return;
                lastSecond=left;lastGoal=action;
                H.events16GoalLine=action+"  "+left+" s";
            }
            internal override bool HasAlt=>false;
            internal override bool Reach(Homecoming g)=>Phase==0&&Near(g.Events16Player,Start,14)&&CanStart(g);
            internal override string Prompt(Homecoming g)=>Phase!=0?"":CanStart(g)?Offer:"Leader: stop a car beside me";
            internal override void Use(Homecoming g){
                if(Phase!=0||!Reach(g))return;
                helpers|=g.HelperRoad84();H.events16Joined=true;Phase=1;
                if(!hailed){hailed=true;Say(Intro);}
                Accept(g);
            }
            protected void Help(Homecoming g)=>helpers|=g.HelperRoad84();
            protected virtual void Accept(Homecoming g){}
            protected virtual void Meet(Homecoming g,float dt){}
            protected bool CloseToLeader(Homecoming g)=>Near(g.Events16Player,g.DriverRoad84,18);
            protected abstract void Play(Homecoming g,float dt);
            protected void Finish(Prize pay,int line,float linger=3.6f){
                if(Phase==30)return;
                H.events20Asking=false;H.events16Near="";
                result=pay;Phase=30;close=linger;
                H.events16MarkOn=false;
                H.events16GoalLine=pay==Prize.None?"Failed   Try again in 20 minutes":"Done   +$"+Reward(pay,0);
                Say(line);close=Mathf.Max(linger,H.events16SayLeft);H.events16SayLeft=close+.7f;
            }
            internal override void Failed(Homecoming g,string why)=>H.Events16Say(Title,"Failed. Try again in 20 minutes.",4);
            internal override void Hit(Homecoming g,int folk,float harm){
                if(Phase!=30)H.Events16FailKind(g,"hit");
            }
            internal override void Tick(Homecoming g,float dt){
                if(g.LeftRoad84(helpers)){H.Events16FailKind(g,"helper left");return;}
                elapsed+=dt;
                if(Phase==30){
                    H.events16At=g.DriverRoad84;
                    if(kind==34||kind==31)for(int i=0;i<Crowd;i++)Actor(i).at=g.DriverRoad84;
                    if(elapsed>=close){
                        H.Events16Say(Title,H.events16GoalLine,3);
                        if(result==Prize.None)H.Events16FailKind(g,"failed");
                        else H.Events16Finish(g,result,result==Prize.Keep?-2:4,Id);
                    }
                    return;
                }
                if(Phase==0){
                    if(!hailed&&Near(g.DriverRoad84,Start,25)){hailed=true;Say(Intro);}
                    Meet(g,dt);return;
                }
                if(H.events16Play>Duration){H.Events16FailKind(g,"time");return;}
                Play(g,dt);
            }

            // Keep the people in the cast. The ordinary aboard flag hides the entire body.
            protected bool Load(Homecoming g,float dt,bool hood=false){
                if(!g.DrivingRoad84||Mathf.Abs(g.Events16Speed)>2||elapsed>14){
                    H.Events16FailKind(g,"left passenger");return false;
                }
                Goal(Start,"Leader: stay stopped");
                bool ready=true;
                for(int i=0;i<Crowd;i++){
                    ref var f=ref Actor(i);
                    if(f.act84>=10)continue;
                    float yaw=g.Events16Heading;
                    Vector2 door=g.DriverRoad84+Right(yaw)*(i==0?1.55f:-1.55f)+Forward(yaw)*(hood?1.65f:-.48f);
                    if(f.act84==0&&!Near(f.at,door,.7f)){
                        f.pace=2.9f;
                        H.Events20WalkFoot(g,ref f.at,ref f.face,door,f.pace,dt,true);
                        f.goal=f.at;ready=false;continue;
                    }
                    f.pace=0;
                    if(f.act84==0){f.act84=1;f.travel=0;}
                    f.travel+=dt;
                    f.act84=(byte)Mathf.Clamp(1+(int)(f.travel*6),1,10);
                    ready&=f.act84==10;
                }
                if(!ready)return false;
                Phase=2;return true;
            }
            protected bool Ride(Homecoming g){
                if(!g.DrivingRoad84){H.Events16FailKind(g,"abandoned");return false;}
                H.events16At=g.DriverRoad84;
                for(int i=0;i<Crowd;i++){
                    ref var f=ref Actor(i);
                    f.at=g.DriverRoad84;f.face=g.Events16Heading;
                }
                return true;
            }
            internal override void Draw(Homecoming g,WorldData data){
                if(H.events16SayLeft<=0)lastLine=-1;
                else for(int i=0;i<LinesRoad84.Length;i++){
                    var l=LinesRoad84[i];
                    if(l.text!=H.events16Say)continue;
                    if(i!=lastLine){
                        // The crowd-only cast index stops at 339. Road voices use the shared text index.
                        var recording=Voice76.Find76(l.text);
                        if(recording==null||recording.voice!=l.voice){lastLine=i;break;}
                        int folk=l.voice==362?1:0;
                        var mouth=g.MouthRoad84(folk);
                        var at=mouth?mouth.position:data.World(Actor(folk).at,1.55f);
                        if(Voice76.Play76(recording,200360,2,at,40,mouth))lastLine=i;
                    }
                    break;
                }
            }
        }
    }
}
