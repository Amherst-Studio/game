using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        void PoseOddNight84(CastRig rig,int kind,int folk,byte role,byte act,float dt){
            if(kind==36&&act!=0){
                var side=rig.body.right;
                var ahead=rig.body.forward;
                var center=rig.right.upper.position+side*.07f+ahead*.35f-Vector3.up*.19f;
                Grip77(rig.right,center,side-Vector3.up,ahead,Vector3.up,.023f);
            }
            if(kind==38&&folk==0&&act==1){
                var eye=rig.head.position+rig.body.forward*.14f;
                Reach(rig.left.upper,rig.left.lower,rig.left.wrist,eye-rig.body.right*.11f,-rig.body.right-Vector3.up);
                Reach(rig.right.upper,rig.right.lower,rig.right.wrist,eye+rig.body.right*.11f,rig.body.right-Vector3.up);
            }
        }

        // The mask and lamp always belong to the leader, even on a spectator's screen.
        CastRig PerformerOdd84(int folk,int leader){
            if(folk<0)return leader<0?(Events16Afoot?activePerson:null):coop16Guests[leader]?.rig;
            if(events16Cast!=null)for(int i=0;i<events16Cast.Length;i++){
                var s=events16Cast[i];
                if(s!=null&&s.folk==folk&&s.root&&s.root.activeSelf)return s.held as CastRig;
            }
            return null;
        }

        internal bool LampOdd84(int folk,int leader,out Vector3 center,out Quaternion turn){
            center=default;turn=Quaternion.identity;
            var rig=PerformerOdd84(folk,leader);
            if(rig==null||!rig.body||!rig.body.gameObject.activeInHierarchy)return false;
            turn=rig.body.rotation;
            if(folk<0){
                var f=rig.body.forward;
                var r=rig.body.right;
                var goal=rig.right.upper.position+f*.41f+r*.05f-Vector3.up*.17f;
                Grip77(rig.right,goal,r-Vector3.up,f,Vector3.up,.023f);
            }
            center=Center77(rig.right,.023f);
            return true;
        }

        internal bool CapeOdd84(int folk,int leader,out Vector3 eyes,out Quaternion look,out Vector3 neck,out Quaternion cape){
            eyes=neck=default;look=cape=Quaternion.identity;
            var rig=PerformerOdd84(folk,leader);
            if(rig==null||!rig.body||!rig.body.gameObject.activeInHierarchy)return false;
            var across=rig.right.upper.position-rig.left.upper.position;
            var up=rig.head.position-rig.pelvis.position;
            cape=Quaternion.LookRotation(Vector3.Cross(across,up),up);
            neck=(rig.right.upper.position+rig.left.upper.position)*.5f;
            look=cape;
            if(rig.left.eye&&rig.right.eye){
                eyes=(rig.left.eye.position+rig.right.eye.position)*.5f;
                var side=rig.right.eye.position-rig.left.eye.position;
                if(side.sqrMagnitude>.0001f)look=Quaternion.LookRotation(Vector3.Cross(side,up),up);
            }else eyes=rig.head.position+look*new Vector3(0,.087f,.088f);
            return true;
        }
        internal void DiveOdd84(){
            var d=WorldData.Direction(bodyAngle);
            if(!Move10Limp)Move10Knock(new Vector3(-d.x,.3f,d.y)*1.7f,default,default,"dive");
        }
        internal void HoldDiveOdd84(){
            // Stay down for the count. The normal get-up takes over after the bell.
            if(m10Doll!=null&&m10LastKnock=="dive")m10Down=0;
        }
    }

    public sealed partial class Events16Host
    {
        // Check the entire approach on the mill yard or Common before laying out the scene.
        Vector2 LaneOdd84(Homecoming g,Vector2 at,float preferred,float length){
            for(int i=0;i<12;i++){
                var d=WorldData.Direction(preferred+((i+1)/2)*((i&1)==1?1:-1)*Mathf.PI/6);
                float span=.7f;
                while(span<=length&&Foot42(g,at+d*span))span+=.7f;
                if(span>length&&Foot42(g,at+d*length))return d;
            }
            return default;
        }

        static string[] ClockOdd84(string text,int seconds){
            var lines=new string[seconds+1];
            for(int i=0;i<lines.Length;i++)lines[i]=text+"  "+i+" s";
            return lines;
        }
        void PairOdd84(Homecoming g,Vector2 at,float face,Color one,Color two){
            Events16FolkAdd(1,at,face,one);
            var d=LaneOdd84(g,at,face+Mathf.PI*.5f,1.65f);
            Events16FolkAdd(2,at+d*1.65f,face,two);
        }
        void MarkOdd84(Vector2 p,string line){
            events16Goal=events16Mark=p;
            events16GoalLine=line;
        }

        internal sealed class GhostOdd84 : Quest84
        {
            // The stack of boards outside the old mill, places.json mill_boards.
            static readonly Vector2 mill=new(-1237,-2707);
            const int Limit=150;
            readonly string[] aim=ClockOdd84("Leader: face the noise at 2-8 m",Limit);
            readonly string[] stay=ClockOdd84("Keep the beam steady",Limit);
            readonly string[] hunt=ClockOdd84("Follow the raccoon",Limit);
            readonly string[] tape=ClockOdd84("{Use} Pick up the tape",Limit);
            readonly string[] back=ClockOdd84("Leader: light the hunters at 3-8 m",Limit);
            readonly string[] watch=ClockOdd84("Keep watching the shadows",Limit);
            Vector2 path;
            float exposure,elapsed;
            bool warned,greeted;
            Mesh meter,animal,shade;
            Light lamp;
            int sound;
            internal override string Id=>"ghost";
            internal override string Title=>"Split Four Ways";
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep)=>
                g!=null&&(hour>=21||hour<5)&&(mill-g.Events16Player).sqrMagnitude<=240*240?15:0;
            internal override bool Place(Homecoming g,out Vector2 at,out float face){at=mill;face=Mathf.PI;return true;}
            internal override int Body(Homecoming g,int folk,byte role)=>g.Events16Body(folk==0?8:14,folk==1);
            internal override void Begin(Homecoming g,Vector2 at,float face){
                path=host.LaneOdd84(g,at,Mathf.PI*.5f,15);
                if(path==default)path=host.LaneOdd84(g,at,0,8);
                host.PairOdd84(g,at,face,new Color(.21f,.55f,.42f),new Color(.9f,.44f,.12f));
                host.events16Folk[1].act84=1;
                exposure=elapsed=0;warned=greeted=false;sound=0;
            }
            internal override bool HasAlt=>false;
            internal override void Greet(Homecoming g){
                // The mill streams in long before anyone can hear the call.
                if(greeted||path==default||(g.Events16Player-host.events16At).sqrMagnitude>20*20)return;
                greeted=true;host.SayOdd84(371,0);
            }
            internal override bool Reach(Homecoming g)=>!host.events16Joined?base.Reach(g):
                host.events16Phase==2&&host.events16Folk[0].act84==2&&(g.Events16Player-host.events16Mark).sqrMagnitude<9;
            internal override string Prompt(Homecoming g)=>host.events16Joined?host.events16GoalLine:
                !g.Events16Afoot?"Get out to carry the light":(g.Events16Player-host.events16At).sqrMagnitude>9?
                "Approach the ghost hunters":"{Use} Take the light (leader)";
            internal override void Use(Homecoming g){
                if(!g.Events16Afoot||!Reach(g))return;
                if(!host.events16Joined){
                    if(g.coop29Helper.HasValue||(g.Events16Player-host.events16At).sqrMagnitude>9||path==default)return;
                    host.events16Joined=true;
                    host.events16Phase=1;
                    host.events16Folk[0].act84=1;
                    host.MarkOdd84(host.events16At+path*5,aim[Limit]);
                }else{
                    elapsed=exposure=0;
                    host.events16Phase=3;
                    host.MarkOdd84((host.events16Folk[0].at+host.events16Folk[1].at)*.5f,back[Limit]);
                }
            }
            internal override void Tick(Homecoming g,float dt){
                if(path==default){host.Events16Clear("blocked mill");return;}
                if(!greeted)Greet(g);
                if(!host.events16Joined)return;
                if(host.events16Phase>=5){
                    if((elapsed+=dt)>=5){
                        bool sold=host.events16Phase==6;
                        host.Events16Finish(g,sold?Prize.Keep:Prize.Complete,sold?-3:5,"Split Four Ways");
                    }
                    return;
                }
                int left=Mathf.CeilToInt(Limit-host.events16Play);
                if(left<=0||!g.Events16Afoot){host.Events16FailKind(g,"Ghost hunt failed - try later");return;}
                elapsed+=dt;
                var delta=host.events16Mark-g.Events16Player;
                bool shines=Vector2.Dot(WorldData.Direction(g.SceneHeading42),delta.normalized)>.94f&&delta.sqrMagnitude<=64;
                switch(host.events16Phase){
                    case 1:
                        if(!warned&&host.events16SayLeft<=0){warned=true;host.SayOdd84(371,1);}
                        bool lit=shines&&delta.sqrMagnitude>=4;
                        host.events16GoalLine=(lit?stay:aim)[left];
                        exposure=Mathf.Max(0,exposure+(lit?dt:-dt));
                        if(exposure>=6&&warned&&host.events16SayLeft<=0){
                            host.events16Phase=2;
                            host.SayOdd84(371,2);elapsed=exposure=0;
                        }
                        break;
                    case 2:
                        ref var hunter=ref host.events16Folk[0];
                        if(hunter.act84==1&&elapsed>3){
                            var next=host.events16Mark+path*(dt*1.45f);
                            if((next-host.events16At).sqrMagnitude>225||!host.Foot42(g,next))hunter.act84=2;
                            else host.MarkOdd84(next,hunt[left]);
                        }
                        host.events16GoalLine=(hunter.act84==1||delta.sqrMagnitude>=9?hunt:tape)[left];
                        break;
                    case 3:
                        bool steady=shines&&delta.sqrMagnitude>=9;
                        host.events16GoalLine=(steady?watch:back)[left];
                        if(steady)exposure+=dt;
                        if(exposure>4&&host.events16Folk[1].act84==1){
                            host.events16Folk[1].act84=3;
                            host.SayOdd84(372,0);
                        }
                        if(exposure>=11&&host.events16SayLeft<=0){
                            host.events16Phase=4;
                            host.Ask84("Who gets the tape?","Keep it private  $90","Sell the footage  $160");
                        }
                        break;
                    case 4:host.events16GoalLine=watch[left];break;
                }
            }
            internal override void Answer(Homecoming g,int pick){
                if(host.events16Phase!=4)return;
                bool sell=pick==1;
                elapsed=0;host.events16Phase=sell?6:5;
                host.events16GoalLine=sell?"Tape sold  +$160":"Secret kept  +$90";
                host.SayOdd84(372,sell?2:1);
            }
            internal override void Hit(Homecoming g,int folk,float harm){
                if(host.events16Phase<5)host.Events16FailKind(g,"Ghost hunt failed - try later");
            }
            internal override void Failed(Homecoming g,string why){host.SayOdd84(371,3);g.FailedOdd84();}
            internal override int Reward(Prize prize,int number)=>prize==Prize.Keep?160:prize==Prize.Complete?90:0;

            internal override void Draw(Homecoming g,WorldData data){
                if(!meter)Build();
                int phase=host.events16Phase;
                for(int i=0;i<2;i++){
                    if(i==0&&phase==0||!g.LampOdd84(i,host.coop29Mirror,out var hand,out var grip))continue;
                    var p=Matrix4x4.TRS(hand,grip,Vector3.one);
                    host.Events16Put(meter,host.events16Dark,p);
                    host.Events16Put(meter,host.events16Apple,p,1);
                }
                var spot=host.events16Mark;
                Vector3 ground=data.World(spot,g.TownView.WalkLift(spot));
                if(phase==0||!g.LampOdd84(-1,host.coop29Mirror,out var center,out var turn)){
                    lamp.enabled=false;return;
                }
                lamp.enabled=true;
                var pose=Matrix4x4.TRS(center,turn,Vector3.one);
                host.Events16Put(meter,host.events16CoatD,pose);
                host.Events16Put(meter,host.events16Lit,pose,1);
                var origin=center+turn*new Vector3(0,.112f,.15f);
                lamp.transform.SetPositionAndRotation(origin,turn*Quaternion.Euler(phase<=2?13:6,0,0));
                int cue=phase==1?1:host.events16Folk[1].act84==3?2:0;
                if(cue>sound){
                    sound=cue;
                    Homecoming.Fx76(cue==1?"wood":"fall_wood",ground+Vector3.up*.4f,.83f);
                }
                if(phase==2){
                    var facing=Quaternion.Euler(0,WorldData.Heading(spot-host.events16At)*Mathf.Rad2Deg,0);
                    bool moving=host.events16Folk[0].act84==1;
                    float cycle=moving?Mathf.Sin((spot-host.events16At).magnitude*10):0;
                    var body=Matrix4x4.TRS(ground+Vector3.up*(.02f*Mathf.Abs(cycle)),facing,Vector3.one);
                    host.Events16Put(animal,host.events16CoatC,body);
                    host.Events16Put(animal,host.events16Dark,body,1);
                    for(int i=0;i<4;i++){
                        float swing=(i==0||i==3?1:-1)*cycle*30;
                        var leg=Matrix4x4.TRS(new Vector3(i%2==0?-.065f:.065f,.14f,i<2?.15f:-.15f),
                            Quaternion.Euler(swing,0,0),new Vector3(.52f,.5f,.52f));
                        host.Events16Put(host.events16DogLeg,host.events16Dark,body*leg);
                    }
                    if(!moving)host.Events16Put(host.events16Wallet,host.events16Apple,Matrix4x4.TRS(ground+facing*Vector3.back*.55f,facing,Vector3.one));
                }
                if(host.events16Folk[1].act84==3){
                    var middle=Vector3.Lerp(origin,ground,.62f);
                    middle.y=ground.y;
                    // Only the extra shadow exists. The light and terrain determine where it falls.
                    host.events16Shown.Put(shade,host.events16Dark,Matrix4x4.TRS(middle,turn,Vector3.one),0,ShadowCastingMode.ShadowsOnly);
                }
            }
            void Build(){
                var v=new List<Vector3>(1000);
                var a=new List<int>(2000);
                var b=new List<int>(1000);
                void Round(List<int> t,Vector3 pos,Vector3 radius)=>Events16Ellipsoid(v,t,pos,radius,12,8);
                Events16BoxAdd(v,a,new(-.021f,-.081f,-.022f),new(.021f,.08f,.022f));
                Events16BoxAdd(v,a,new(-.064f,.067f,-.061f),new(.064f,.153f,.104f));
                Events16BoxAdd(v,b,new(-.046f,.079f,-.066f),new(.046f,.137f,-.06f));
                Round(b,new(0,.112f,.105f),new(.051f,.04f,.022f));
                for(int i=-1;i<=1;i+=2)Round(a,new(i*.045f,.194f,-.02f),new(.004f,.064f,.004f));
                meter=Events16Finish("Tape recorder with work light",v,a,b);
                v.Clear();a.Clear();b.Clear();
                Round(a,new(0,.21f,0),new(.14f,.14f,.28f));
                Round(a,new(0,.263f,.238f),new(.124f,.111f,.127f));
                Round(b,new(0,.273f,.319f),new(.116f,.039f,.057f));
                Round(a,new(0,.242f,.35f),new(.05f,.043f,.055f));
                Round(b,new(0,.252f,.403f),new(.023f,.016f,.014f));
                for(int i=-1;i<=1;i+=2)Round(b,new(i*.084f,.339f,.23f),new(.043f,.053f,.027f));
                for(int i=0;i<7;i++)Round(i%2==0?b:a,new(.017f*i,.19f-.015f*i,-.23f-.05f*i),new(.065f,.064f,.048f));
                animal=Events16Finish("Ringtail",v,a,b);
                v.Clear();a.Clear();
                Round(a,new(0,.92f,0),new(.17f,.42f,.125f));
                Round(a,new(0,1.39f,0),new(.11f,.148f,.11f));
                for(int i=-1;i<=1;i+=2){
                    Round(a,new(i*.09f,.339f,0),new(.063f,.353f,.06f));
                    Round(a,new(i*.192f,.915f,0),new(.056f,.34f,.06f));
                }
                shade=Events16Finish("Fourth shadow",v,a);
                lamp=new GameObject("Work light").AddComponent<Light>().TownLight();
                lamp.transform.SetParent(host.transform,false);
                lamp.type=LightType.Spot;lamp.range=16;lamp.spotAngle=55;lamp.innerSpotAngle=26;
                lamp.color=new Color(.92f,1,.88f);lamp.intensity=24;lamp.shadows=LightShadows.Soft;
            }
            internal override void Cleared(){
                if(lamp)Object.Destroy(lamp.gameObject);
                Events16DropMesh(ref animal);Events16DropMesh(ref shade);Events16DropMesh(ref meter);
            }
        }

        internal sealed class WrestleOdd84 : Quest84
        {
            // The public footpath on the Common, places.json common_walk.
            static readonly Vector2 lawn=new(-365,1668);
            const int Limit=120;
            readonly string[] fight=ClockOdd84("{Punch} Fight the red cape",Limit);
            readonly string[] rest=ClockOdd84("Back up and hear his offer",Limit);
            readonly string[] dive=ClockOdd84("Take the dive",5);
            readonly string[] ready=ClockOdd84("Move to the red cape",Limit);
            Mesh cape,mask;
            float time;
            int speech;
            bool greeted;
            internal override string Id=>"wrestle";
            internal override string Title=>"The Lawn Undertaker";
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep)=>
                g!=null&&hour>=10&&hour<22&&(lawn-g.Events16Player).sqrMagnitude<=240*240?15:0;
            internal override bool Place(Homecoming g,out Vector2 at,out float face){at=lawn;face=0;return true;}
            internal override int Body(Homecoming g,int folk,byte role)=>g.Events16Body(folk==0?2:12,false);
            internal override void Begin(Homecoming g,Vector2 at,float face){
                host.PairOdd84(g,at,face,new Color(.13f,.42f,.86f),new Color(.91f,.12f,.15f));
                time=0;speech=0;greeted=false;
            }
            internal override void Greet(Homecoming g){
                if(greeted||(g.Events16Player-host.events16At).sqrMagnitude>20*20)return;
                greeted=true;host.SayOdd84(374,0);
            }
            internal override bool HasAlt=>false;
            internal override string Prompt(Homecoming g)=>host.events16Joined?host.events16GoalLine:
                !g.Events16Afoot?"Step out to wrestle":(g.Events16Player-host.events16At).sqrMagnitude>9?
                "Meet the masked challenger":"{Use} Wear his mask (leader)";
            internal override void Use(Homecoming g){
                if(!g.Events16Afoot||!Reach(g))return;
                if(g.coop29Helper.HasValue||(g.Events16Player-host.events16At).sqrMagnitude>9)return;
                host.events16Joined=true;host.events16Phase=1;
                ref var friend=ref host.events16Folk[0];
                ref var rival=ref host.events16Folk[1];
                friend.act84=1;
                friend.goal=friend.at+host.LaneOdd84(g,friend.at,WorldData.Heading(friend.at-rival.at),5)*5;
                friend.pace=2.7f;
                host.MarkOdd84(rival.at,ready[Limit]);
            }
            internal override void Hit(Homecoming g,int folk,float harm){
                if(host.events16Phase>=4)return;
                if(!host.events16Joined||folk!=1){
                    host.Events16FailKind(g,"Disqualified - try later");return;
                }
                if(host.events16Phase==1&&host.health84[1]<=50){
                    host.Stop84(1);host.events16Phase=2;
                    host.events16Folk[1].pace=0;
                    host.events16Folk[1].act84=2;
                    time=0;
                    host.events16GoalLine=rest[Mathf.Clamp(Mathf.CeilToInt(Limit-host.events16Play),0,Limit)];
                }else if(host.events16Phase==2){
                    host.Events16FailKind(g,"Hit after the bell - try later");
                }else if(host.events16Phase==3&&host.events16Folk[1].down){
                    host.Stop84(1);host.events16Phase=5;time=0;
                    host.events16GoalLine="Down for the count";
                }
            }
            internal override void Tick(Homecoming g,float dt){
                if(!greeted)Greet(g);
                if(!host.events16Joined)return;
                if(host.events16Phase>=6){
                    if((time+=dt)>=5){
                        bool sold=host.events16Phase==6;
                        host.Events16Finish(g,sold?Prize.Keep:Prize.Complete,sold?-5:7,sold?"Took a dive":"Won on the Common");
                    }
                    return;
                }
                int left=Mathf.CeilToInt(Limit-host.events16Play);
                if(left<=0||!g.Events16Afoot||(g.Events16Player-host.events16At).sqrMagnitude>25*25){
                    host.Events16FailKind(g,"Match lost - try later");return;
                }
                time+=dt;
                ref var friend=ref host.events16Folk[0];
                ref var rival=ref host.events16Folk[1];
                if((friend.goal-friend.at).sqrMagnitude<.25f)friend.pace=0;
                switch(host.events16Phase){
                    case 1:
                    case 3:
                        if(host.events16SayLeft<=0&&speech<2){
                            if(speech++==0)host.SayOdd84(374,1);
                            else host.SayOdd84(375,0);
                        }
                        bool close=(rival.at-g.Events16Player).sqrMagnitude<3.61f;
                        host.MarkOdd84(rival.at,(close?fight:ready)[left]);
                        if(time>3&&!host.Fights84(1))host.Fight84(1,-1);
                        break;
                    case 2:
                        host.events16GoalLine=rest[left];
                        if(host.events16SayLeft>0||host.events20Asking)break;
                        if(speech<3){speech=3;host.SayOdd84(375,1);}
                        else host.Ask84("The champ offers a bribe.","Fight for the purse  $175","Take a dive  $240");
                        break;
                    case 4:
                        g.HoldDiveOdd84();
                        host.events16GoalLine=dive[Mathf.Clamp(Mathf.CeilToInt(5-time),0,5)];
                        if(time>=5){
                            host.SayOdd84(374,3);
                            host.events16Phase=6;time=0;
                            host.events16GoalLine="Took a dive  +$240";
                        }
                        break;
                    case 5:
                        if(time>=3){
                            host.SayOdd84(374,2);
                            host.events16Phase=7;time=0;
                            host.events16GoalLine="Won on the Common  +$175";
                        }
                        break;
                }
            }
            internal override void Answer(Homecoming g,int pick){
                if(host.events16Phase!=2)return;
                time=0;
                host.events16Folk[1].act84=0;
                if(pick==1){
                    host.events16Phase=4;g.DiveOdd84();
                }else{
                    host.events16Phase=3;host.Fight84(1,-1);
                }
            }
            internal override void Failed(Homecoming g,string why){host.SayOdd84(375,2);g.FailedOdd84();}
            internal override int Reward(Prize prize,int number)=>prize==Prize.Complete?175:prize==Prize.Keep?240:0;

            internal override void Draw(Homecoming g,WorldData data){
                if(!cape)Build();
                for(int i=host.events16Joined?-1:0;i<2;i++){
                    if(!g.CapeOdd84(i,host.coop29Mirror,out var eyes,out var look,out var neck,out var turn))continue;
                    var cloth=i==1?host.events16Apple:host.events16Dark;
                    if(i>=0){
                        var body=Matrix4x4.TRS(neck,turn,Vector3.one);
                        host.Events16Put(cape,cloth,body);
                        host.Events16Put(cape,host.events16CoatD,body,1);
                    }
                    if(i==0&&host.events16Joined)continue;
                    var head=Matrix4x4.TRS(eyes,look,Vector3.one);
                    host.Events16Put(mask,cloth,head);
                    host.Events16Put(mask,host.events16CoatD,head,1);
                }
            }
            void Build(){
                var v=new List<Vector3>(160);
                var cloth=new List<int>(300);
                var trim=new List<int>(100);
                // Sew two curved sheets together along the rim for an opaque folded cape.
                for(int side=0;side<2;side++)for(int j=0;j<=8;j++)for(int i=0;i<=12;i++){
                    float x=(i-6)/6f,t=j/8f;
                    float folds=Mathf.Cos(x*Mathf.PI*4)*(.008f+.021f*t);
                    v.Add(new Vector3(x*(.22f+t*.085f),.035f-t*(.83f-.035f*x*x),
                        -.12f-.165f*t+x*x*.055f+folds-side*.011f));
                }
                void Quad(List<int> target,int a,int b,int c,int d){
                    target.Add(a);target.Add(b);target.Add(c);target.Add(a);target.Add(c);target.Add(d);
                }
                const int n=117;
                for(int j=0;j<8;j++)for(int i=0;i<12;i++){
                    int p=j*13+i;
                    var fabric=(i==0||i==11||j==7||j==Mathf.Abs(i-6)/2+2)?trim:cloth;
                    Quad(fabric,p,p+13,p+14,p+1);
                    Quad(fabric,p+n,p+1+n,p+14+n,p+13+n);
                    if(i==0)Quad(trim,p,p+n,p+13+n,p+13);
                    if(i==11)Quad(trim,p+1,p+14,p+14+n,p+1+n);
                    if(j==0)Quad(trim,p,p+1,p+1+n,p+n);
                    if(j==7)Quad(trim,p+13,p+13+n,p+14+n,p+14);
                }
                cape=Events16Finish("Double sewn cape",v,cloth,trim);
                v.Clear();cloth.Clear();trim.Clear();
                // The mask sits around both eye sockets and wraps behind the ears.
                for(int i=-1;i<=1;i+=2){
                    Events16Ellipsoid(v,cloth,new(i*.077f,.006f,-.07f),new(.027f,.052f,.105f),12,8);
                    Events16Ellipsoid(v,trim,new(i*.035f,.035f,.015f),new(.057f,.019f,.03f),12,8);
                    Events16Ellipsoid(v,cloth,new(i*.038f,-.029f,.011f),new(.048f,.017f,.029f),12,8);
                }
                Events16Ellipsoid(v,cloth,new(0,.004f,.027f),new(.015f,.046f,.018f),12,8);
                Events16Ellipsoid(v,cloth,new(0,.006f,-.151f),new(.093f,.031f,.031f),12,8);
                mask=Events16Finish("Domino mask",v,cloth,trim);
            }
            internal override void Cleared(){
                host.Stop84(1);
                Events16DropMesh(ref cape);Events16DropMesh(ref mask);
            }
        }
    }
}
