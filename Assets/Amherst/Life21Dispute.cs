using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Life21CrashQuarrel=.5f,Life21CrashShove=.3f,Life21CrashFight=.5f;
        const float Life21OtherShove=.38f,Life21OtherFightAt=.6f;
        enum Life21Beat:byte { Meet, Words, Cool, Shove, Square, Fight, End, Watch }
        enum Life21Ending:byte { Fall=0, Run=1, Yield=2, Separate=3, Natural=4 }
        struct Life21Role {
            public int actor,slot,id;
            public byte mark;
        }
        struct Life21Scene {
            public int ticket,turn,turns,blows,total;
            public Life21Role a,b,friend;
            public byte mark;
            public Life21Beat beat;
            public Life21Ending ending;
            public string cause;
            public float age,time,next,heat;
            public bool forced,physical,fight,second,contact,pending,hit,bump,split;
            public bool Driver=>cause=="crash";
            public Life21Role Attacker=>second?b:a;
            public Life21Role Receiver=>second?a:b;
        }
        readonly Life21Scene[] life21Scenes=new Life21Scene[2];
        int life21Number;

        Life21Role Life21RoleOf(int actor){
            ref var a=ref life21Cast[actor];
            return new Life21Role{actor=actor,slot=a.slot,id=a.id,mark=a.scene};
        }
        bool Life21Own(in Life21Role role,out Folk f){
            f=null;
            if(role.mark==0||(uint)role.actor>=life21Cast.Length)return false;
            ref var a=ref life21Cast[role.actor];
            return a.scene==role.mark&&a.slot==role.slot&&a.id==role.id&&Life21Has(role.actor,out f);
        }
        bool Life21OtherFight(byte mark){
            foreach(var s in life21Scenes)if(s.ticket!=0&&s.mark!=mark&&s.physical)return true;
            return false;
        }
        bool Life21CanCast(int slot){
            var f=folks[slot];
            if(!f.alive||f.pinned||f.life21!=0||f.lead>=0||f.partner>=0||f.act!=Doing.None||f.jogger||
                f.rag!=null||f.hurt||f.flee>0||f.bump>0||f.state==FolkState.Sitting||
                f.state==FolkState.Waiting||f.state==FolkState.Crossing||Has(f,StreetKit.Item.Umbrella)||
                folkWalks.Kind(f.map)!=FolkWalks.Walk||Protected22(slot,f)||Life21Claimed(slot,f.id))return false;
            foreach(var g in folks)if(g.alive&&g.lead==slot&&g.leadId==f.id)return false;
            return true;
        }
        bool Life21Space(Vector2 p){
            // Room to step back both ways along the pavement. Most are two metres wide, with a kerb on one side.
            if(folkWalks.Kind(p)!=FolkWalks.Walk||ParkedAt(p,.5f))return false;
            var dir=folkWalks.Along(p);
            return FolkRun(p,dir,2.1f)>=2&&FolkRun(p,-dir,2.1f)>=2;
        }
        bool Life21Physical(Folk a,Folk b)=>Life21Rig(a,out _)&&Life21Rig(b,out _)&&
            folk9Female[a.rig]==folk9Female[b.rig]&&(a.group<=0||a.group!=b.group)&&
            !Has(a,StreetKit.Item.Tote)&&!Has(b,StreetKit.Item.Tote)&&Life21Space(a.map)&&Life21Space(b.map);

        bool Life21Path(Vector2 from,Vector2 to){
            if(!folkWalks.WalkLine(from,to))return false;
            // This scene needs room for a straight retreat, away from vehicles and drive verges.
            int steps=Mathf.CeilToInt(Vector2.Distance(from,to)/.32f);
            for(int k=1;k<=steps;k++){
                var p=Vector2.Lerp(from,to,k/(float)steps);
                if(folkWalks.Kind(p)!=FolkWalks.Walk||ParkedAt(p,.25f)||FolkCarStep(from,p))return false;
            }
            return true;
        }
        string Life21ReasonForWords(Vector2 mid,out float heat){
            var district=DistrictOf(mid);
            if(district==Valley.District.Downtown&&(Valley.Hour>=22||Valley.Hour<2)){heat=.55f;return "drunk";}
            if(ParkedAt(mid,3)&&Life21Novel(mid,"space")){heat=.4f;return "space";}
            if((district==Valley.District.Campus||district==Valley.District.College)&&Life21Novel(mid,"campus")){
                heat=.2f;return "campus";
            }
            heat=.35f;return "spill";
        }
        bool Life21FindPair(byte mark){
            for(int i=0;i<folks.Length;i++){
                var a=folks[i];float d=(a.map-player).sqrMagnitude;
                if(d<100||d>784||!Life21CanCast(i)||Life21Hidden(a.map))continue;
                for(int j=i+1;j<folks.Length;j++){
                    var b=folks[j];d=(b.map-player).sqrMagnitude;
                    float gap=(b.map-a.map).sqrMagnitude;
                    if(d<100||d>784||gap<1.44f||gap>81||!Life21CanCast(j)||Life21Hidden(b.map))continue;
                    var mid=(a.map+b.map)*.5f;
                    string cause=Life21ReasonForWords(mid,out float heat);
                    if(!Life21Novel(mid,cause)||Life21Event(mid)||!Life21Path(a.map,b.map))continue;
                    int first=Life21Take(i,mark,28);
                    if(first<0)continue;
                    int second=Life21Take(j,mark,28);
                    if(second<0){Life21Give(first,Life21Exit.Walk,mid);continue;}
                    Life21Open(mark,first,second,cause,heat,Life21Ending.Natural);
                    return true;
                }
            }
            return false;
        }
        // Probe-only staging. Seed matched strangers in real walkable space.
        // Rigs are assigned normally in FolkLate, before any physical action.
        partial void Life21DisputeForce(byte ending,ref bool began){
            began=false;
            if(!life21ProbeMode||!Life21Authority||!folkReady||!Life21RagReady||
                ending>=(byte)Life21Ending.Natural||life21Busy[2]||life21Busy[3]||life21Stop==Life21Stop.EndNow)return;
            int space=0,seen=0,room=0,path=0,run=0;
            for(int k=0;k<120;k++){
                float angle=heading+((k%11)-5)*.085f;
                var at=player+Direction(angle)*(10.5f+k/11);
                if(!Life21Space(at))continue;
                space++;if(Life21Hidden(at))continue;
                seen++;if(!StreetRoom(at))continue;
                room++;
                for(int n=0;n<12;n++){
                    var dir=Direction(angle+Mathf.PI*n/12);
                    var to=at+dir*1.6f;
                    if(!Life21Space(to)||!StreetRoom(to)||Life21Hidden(to)||!Life21Path(at-dir*.6f,to+dir*1.2f))continue;
                    path++;
                    if(ending==(byte)Life21Ending.Run&&!Life21Runway(at,Heading(dir),out _))continue;
                    run++;
                    int a=Life21Make(at,Heading(dir),2,60);
                    if(a<0)continue;
                    int b=Life21Make(to,Heading(-dir),2,60);
                    if(b<0){Life21Release(a,folks[life21Cast[a].slot],true);continue;}
                    var fa=folks[life21Cast[a].slot];var fb=folks[life21Cast[b].slot];
                    if(folk9Female[fa.rig]!=folk9Female[fb.rig]){
                        FolkChangeBody(fb,fa.rig);fb.look=(fa.look+1)%FolkLooks.PerRig;
                    }
                    Life21Open(2,a,b,"spill",.45f,(Life21Ending)ending);
                    began=true;return;
                }
            }
            Debug.Log($"LIFE21 no place to force a dispute: of 120 spots {space} wide enough, {seen} in sight, {room} free; {path} lines clear, {run} long enough, cast failed for those");
        }

        int Life21Open(byte mark,int a,int b,string cause,float heat,Life21Ending ending){
            var x=folks[life21Cast[a].slot];var y=folks[life21Cast[b].slot];
            var mid=(x.map+y.map)*.5f;var dir=(y.map-x.map).normalized;
            bool driver=cause=="crash",forced=ending!=Life21Ending.Natural;
            if(!driver)Life21Start(mark,mid,cause);
            else life21Busy[mark]=true; // borrow both drivers, leave A's clocks alone
            if(life21Number==int.MaxValue)life21Number=0;
            ref var s=ref life21Scenes[mark-2];
            s=new Life21Scene{ticket=++life21Number,mark=mark,a=Life21RoleOf(a),b=Life21RoleOf(b),
                heat=heat,cause=cause,forced=forced,ending=ending,turns=forced||driver?3:3+Valley.HashInt(life21Number,4)};
            Life21Pose_(a,Life21Pose.Listen);Life21Pose_(b,Life21Pose.Listen);
            Life21Go(a,mid-dir*.54f,1.65f,driver);Life21Go(b,mid+dir*.54f,1.65f,driver);
            Life21Face(a,y.map);Life21Face(b,x.map);
            return s.ticket;
        }
        partial void Life21DisputeBegin(int a,int b,string cause,float heat,ref int ticket){
            ticket=-1;
            if(!Life21Authority||life21Stop==Life21Stop.EndNow||cause!="crash"||
               a==b||!Life21Has(a,out var x)||!Life21Has(b,out var y)||x.life21!=1||y.life21!=1||
               x.rag!=null||y.rag!=null||x.flee>0||y.flee>0||x.bump>0||y.bump>0)return;
            for(byte mark=2;mark<=3;mark++)if(!life21Busy[mark]){
                ticket=Life21Open(mark,a,b,cause,heat,Life21Ending.Natural);return;
            }
        }
        partial void Life21DisputeState(int ticket,ref bool over){
            over=true;
            foreach(var s in life21Scenes)if(ticket>0&&s.ticket==ticket){over=false;return;}
        }
        static void Life21ClearBlow(Folk f){
            f.life21Swing=f.life21Hurt=0;f.life21Target=null;f.life21TargetId=0;
            f.life21Blow=f.life21Impact=0;f.life21Wide=false;
        }
        void Life21LeaveRole(in Life21Role role,Vector2 from,bool run){
            if(!Life21Own(role,out var f))return;
            Life21ClearBlow(f);
            if(role.mark==1){
                // A owns both doors. A may already be directing Watch or Look.
                if(life21Stage==Life21Stage.Quarrel&&f.rag==null&&f.life21Pose!=Life21Pose.Listen){
                    Life21Go(role.actor,f.map,0,true);Life21Pose_(role.actor,Life21Pose.None);
                }
                return;
            }
            Life21Give(role.actor,run?Life21Exit.Flee:Life21Exit.Walk,from);
        }
        void Life21Close(ref Life21Scene s,bool run=false){
            if(s.ticket==0)return;
            bool hasA=Life21Own(s.a,out var a),hasB=Life21Own(s.b,out var b);
            var mid=hasA&&hasB?(a.map+b.map)*.5f:hasA?a.map:hasB?b.map:player;
            Life21LeaveRole(s.a,hasB?b.map:mid,run&&s.second);
            Life21LeaveRole(s.b,hasA?a.map:mid,run&&!s.second);
            Life21LeaveRole(s.friend,mid,false);
            Life21Done(s.mark,"dispute");
            s=default;
        }
        partial void Life21DisputeDrop(){
            // A calls Drop both after CastReset and when reclaiming its drivers.
            bool reclaim=life21Stage==Life21Stage.Quarrel;
            for(int i=0;i<life21Scenes.Length;i++)
                if(!reclaim||life21Scenes[i].Driver)Life21Close(ref life21Scenes[i]);
        }
        static void Life21ChangeBeat(ref Life21Scene s,Life21Beat beat){
            s.beat=beat;s.next=s.time=0;
        }
        static string Life21WordsKey(string cause,bool second)=>cause switch {
            "drunk"=>second?"drunk.b":"drunk.a", "campus"=>second?"campus.b":"campus.a",
            "space"=>second?"space.b":"space.a", "crash"=>second?"crash.b":"crash.a",
            _=>second?"spill.b":"spill.a"
        };
        void Life21Line(int actor,string key){
            bool said=false;Life21Say(actor,key,ref said);
        }
        void Life21StepAway(int actor,Folk f,Vector2 dir,float amount,float speed){
            var to=f.map+dir*amount;
            if(Life21Path(f.map,to))Life21Go(actor,to,speed,false,true);
        }
        void Life21Cool(ref Life21Scene s,Folk a,Folk b){
            Life21ChangeBeat(ref s,Life21Beat.Cool);
            s.physical=false;a.life21Target=null;
            Life21Pose_(s.a.actor,Life21Pose.Palms);Life21Pose_(s.b.actor,Life21Pose.Shake);
            var dir=(b.map-a.map).normalized;
            Life21StepAway(s.a.actor,a,-dir,.78f,.75f);Life21StepAway(s.b.actor,b,dir,.62f,.7f);
            if(s.Driver)Life21Line(s.a.actor,"crash.settle");
        }
        void Life21Words(ref Life21Scene s,Folk a,Folk b){
            if(s.time>=20||s.time>=s.next&&s.turn>=s.turns){
                float choice=Life21Random(351);
                if(!s.forced&&choice<(s.Driver?Life21CrashShove:Life21OtherShove)||Life21OtherFight(s.mark)||!Life21Physical(a,b)||
                    (a.map-b.map).sqrMagnitude>2.56f){
                    Life21Cool(ref s,a,b);return;
                }
                s.physical=true;s.fight=s.forced||choice>=(s.Driver?Life21CrashFight:Life21OtherFightAt)&&s.cause!="campus";
                Life21ChangeBeat(ref s,Life21Beat.Shove);
                Life21Pose_(s.a.actor,Life21Pose.Shove);Life21Pose_(s.b.actor,Life21Pose.Listen);
                a.life21Target=b;a.life21TargetId=b.id;
                Life21Go(s.a.actor,b.map+(a.map-b.map).normalized*.53f,1.55f);
                return;
            }
            bool second=(s.turn&1)!=0;
            if(s.time>=s.next){
                s.turn++;s.heat=Mathf.Min(1,s.heat+.06f+.08f*Life21Random(352));
                s.next=s.time+(s.forced?1.65f:s.Driver?2.1f:2.65f+.55f*Life21Random(353));
                int who=second?s.b.actor:s.a.actor,other=second?s.a.actor:s.b.actor;
                Life21Pose_(who,Life21Pose.Speak);
                Life21Pose_(other,s.turn==1?Life21Pose.Listen:s.heat>.72f?Life21Pose.Hips:Life21Pose.Shake);
                Life21Line(who,Life21WordsKey(s.cause,second));
                if(s.turn%3==0)Life21Noise((a.map+b.map)*.5f,Life21Sound.Shout);
                if(s.turn>=2){
                    var x=second?b:a;var y=second?a:b;var dir=(y.map-x.map).normalized;
                    if((x.map-y.map).sqrMagnitude>1.15f)Life21Go(who,x.map+dir*.39f,.83f,s.Driver);
                    if(s.turn%3==0)Life21StepAway(other,y,dir,.34f,.72f);
                }
            }else if(s.next-s.time<1.16f){
                int speaker=second?s.a.actor:s.b.actor;
                Life21Pose_(speaker,s.next-s.time<.23f?Life21Pose.Listen:
                    s.turn==1?Life21Pose.Palms:s.turn%2==0?Life21Pose.Point:Life21Pose.Arms);
            }
        }
        bool Life21RoomBehind(Folk f,Vector2 dir)=>FolkRun(f.map,dir,1.4f)>=1.2f&&
            Life21Path(f.map,f.map+dir*.8f)&&Life21ClearStep(f,f.map+dir*.64f);
        void Life21Impact(Folk victim,Vector2 dir,byte kind,bool bump){
            victim.life21Hurt=.4f;victim.life21Impact=kind;victim.flinch=1;
            if(bump&&Life21RoomBehind(victim,dir)){victim.bumpWay=dir;victim.bump=.45f;}
            if((victim.map-player).sqrMagnitude<=144)Life21Heard("car/bump_soft",victim.map,.38f);
            Life21Noise(victim.map,Life21Sound.Blow);
        }
        void Life21Shove(ref Life21Scene s,Folk a,Folk b){
            var dir=(b.map-a.map).normalized;
            if(!s.contact&&s.time>=.33f){
                if(!Life21RoomBehind(b,dir)){Life21Cool(ref s,a,b);return;}
                if(Life21Rig(a,out var x)&&Life21Rig(b,out var y)&&
                   (Life21Knuckle(x.left)-Life21PalmGoal(y,b.scale,-1)).sqrMagnitude<=.08f*.08f&&
                   (Life21Knuckle(x.right)-Life21PalmGoal(y,b.scale,1)).sqrMagnitude<=.08f*.08f){
                    s.contact=true;
                    Life21Go(s.a.actor,a.map,0);Life21Go(s.b.actor,b.map,0);
                    Life21Impact(b,dir,1,true);Life21Line(s.b.actor,"shove");
                    a.life21Target=null;
                    Life21Pose_(s.a.actor,s.fight?Life21Pose.Guard:Life21Pose.Palms);
                }
            }
            if(!s.contact&&s.time>.94f){Life21Cool(ref s,a,b);return;}
            if(s.time<1.35f)return;
            if(!s.contact||!s.fight){Life21Cool(ref s,a,b);return;}
            Life21ChangeBeat(ref s,Life21Beat.Square);
            Life21Pose_(s.b.actor,Life21Pose.Guard);
            Life21Circle(ref s,a,b,1);
        }
        void Life21Circle(ref Life21Scene s,Folk a,Folk b,float sign){
            var mid=(a.map+b.map)*.5f;
            var dir=(b.map-a.map).normalized;
            var step=dir*.50f+Life21Right(dir)*(.27f*sign);
            if(Life21Path(a.map,mid-step)&&Life21Path(b.map,mid+step)){
                Life21Go(s.a.actor,mid-step,.72f);Life21Go(s.b.actor,mid+step,.72f);
            }
        }
        void Life21CloseRange(ref Life21Scene s,Folk a,Folk b){
            var mid=(a.map+b.map)*.5f;
            var dir=(b.map-a.map).normalized;
            // Life21Move stops up to .15 m short on each side.
            Life21Go(s.a.actor,mid-dir*.24f,1.38f);Life21Go(s.b.actor,mid+dir*.24f,1.38f);
        }
        void Life21SwingStart(ref Life21Scene s,Folk a,Folk b){
            Life21Go(s.a.actor,a.map,0);Life21Go(s.b.actor,b.map,0);
            s.second=(s.blows&1)!=0;
            var x=s.second?b:a;var y=s.second?a:b;
            float roll=Life21Random(354);
            s.blows++;
            s.hit=roll>=.45f;s.bump=roll>=.8f;
            if(s.blows==s.total&&s.ending==Life21Ending.Fall)s.hit=true;
            x.life21Blow=(byte)(1+Valley.HashInt(s.ticket*13+s.blows,3));
            if(s.blows==s.total&&s.ending==Life21Ending.Fall)x.life21Blow=1;
            x.life21Swing=.34f;x.life21Wide=!s.hit;x.life21Motion.aim=default;
            x.life21Target=y;x.life21TargetId=y.id;
            s.pending=true;s.contact=false;s.next=s.time+1.1f+.7f*Life21Random(355);
        }
        bool Life21Touch(Folk x,Folk y){
            if(x.life21Target!=y||x.life21TargetId!=y.id||!Life21Rig(x,out var rig)||!Life21Rig(y,out var other))return false;
            var tip=Life21Knuckle(Life21Hand(rig,x.life21Blow));
            var goal=Life21Aim(other,x.life21Blow,y.scale);
            return (tip-goal).sqrMagnitude<=.08f*.08f;
        }
        void Life21Fight(ref Life21Scene s,Folk a,Folk b,float dt){
            var x=s.second?b:a;var y=s.second?a:b;
            if(s.pending){
                // Always render one sample at .13, even across a long frame.
                // Test it after BOTH rigs were drawn, independent of slot order.
                if(!s.contact&&x.life21Swing<=.21f){
                    s.contact=true;
                    if(s.hit&&Life21Touch(x,y)){
                        Life21Impact(y,(y.map-x.map).normalized,x.life21Blow,s.bump&&s.blows<s.total);
                        if(s.blows==s.total&&s.ending==Life21Ending.Fall){
                            Life21End(ref s,a,b,true);return;
                        }
                    }else if(s.blows==s.total&&s.ending==Life21Ending.Fall&&s.blows<6&&s.time<7){
                        s.total++; // no knockdown on air
                    }
                }
                x.life21Swing=Mathf.Max(s.contact?0:.21f,x.life21Swing-dt);
                if(x.life21Swing<=0){s.pending=false;x.life21Target=null;}
            }
            if(s.time>=9||!s.pending&&s.blows>=s.total){
                Life21End(ref s,a,b,false);return;
            }
            if(s.pending||a.bump>0||b.bump>0)return;
            if(s.next-s.time<.56f&&(b.map-a.map).sqrMagnitude>.78f*.78f)Life21CloseRange(ref s,a,b);
            if(s.time>=s.next&&(b.map-a.map).sqrMagnitude<.91f*.91f)Life21SwingStart(ref s,a,b);
        }

        Life21Ending Life21Outcome(Vector2 mid){
            float noFriend=1;
            for(int i=0;i<life21Cast.Length;i++)if(life21Cast[i].scene==4&&Life21Has(i,out var g)&&
                (g.map-mid).sqrMagnitude<81)noFriend*=.6f;
            float r=Life21Random(357);
            if(Life21Random(358)>noFriend||r>=.85f)return Life21Ending.Separate;
            return r<.4f?Life21Ending.Fall:r<.65f?Life21Ending.Run:Life21Ending.Yield;
        }
        // Street13 uses this slot for real run-overs too. Only lend it our
        // victim's id for the duration of this fall, including on a guest.
        readonly int[] life21Falls=new int[FolkCapacity];
        void Life21ProtectFall(int slot,int id){
            if(street13Counted[slot]!=id)life21Falls[slot]=street13Counted[slot]=id;
        }
        void Life21RestoreFalls(bool reset){
            for(int i=0;i<life21Falls.Length;i++){
                int id=life21Falls[i];
                if(id==0)continue;
                if(!reset&&folks!=null&&folks[i].alive&&folks[i].id==id&&folks[i].rag!=null)continue;
                if(street13Counted[i]==id)street13Counted[i]=0;
                life21Falls[i]=0;
            }
        }
        bool Life21Fall(in Life21Role role,Vector2 dir){
            if(!rag10Ready||Rag10Count()>3||!Life21Own(role,out var f)||f.rag!=null||!Life21RoomBehind(f,dir))return false;
            int old=street13Counted[role.slot];
            Life21ProtectFall(role.slot,f.id);
            life21Quiet=true;
            try{
                if(Rag10Hit(role.slot,new Vector3(dir.x*2.2f,.6f,-dir.y*2.2f),3))return true;
                street13Counted[role.slot]=old;
                life21Falls[role.slot]=0;
                return false;
            }finally{life21Quiet=false;}
        }
        bool Life21Intervene(ref Life21Scene s,Vector2 mid,Vector2 dir){
            int best=-1;
            float near=6.5f;
            for(int i=0;i<folks.Length;i++){
                float d=Vector2.Distance(folks[i].map,mid);
                if(d<1||d>=near||!Life21CanCast(i)||!Life21Path(folks[i].map,mid))continue;
                near=d;best=i;
            }
            int helper=best<0?-1:Life21Take(best,s.mark,16);
            if(helper<0&&s.forced){
                for(int i=0;i<8&&helper<0;i++){
                    var spot=mid+Direction(i*Mathf.PI/4)*2.7f;
                    if(Life21Path(spot,mid)&&StreetRoom(spot))helper=Life21Make(spot,Heading(mid-spot),s.mark,16);
                }
            }
            if(!Life21Has(helper,out var friend))return false;
            s.friend=Life21RoleOf(helper);
            var side=Life21Right(dir);
            if(Vector2.Dot(friend.map-mid,side)<0)side=-side;
            Life21Go(helper,mid+side*.68f,1.9f);Life21Face(helper,mid);
            Life21Pose_(helper,Life21Pose.Calm);Life21Line(helper,"friend");
            return true;
        }
        void Life21End(ref Life21Scene s,Folk a,Folk b,bool landed){
            Life21ChangeBeat(ref s,Life21Beat.End);
            var x=s.second?b:a;var y=s.second?a:b;
            var dir=(y.map-x.map).normalized;
            Life21Go(s.a.actor,a.map,0);Life21Go(s.b.actor,b.map,0);
            if(x.life21Swing<=0)Life21Pose_(s.Attacker.actor,Life21Pose.Winded);
            if(s.ending==Life21Ending.Fall){
                if(landed&&!s.Driver&&Life21Fall(s.Receiver,dir))return;
                s.ending=Life21Ending.Run;
            }
            if(s.ending==Life21Ending.Separate&&!Life21Intervene(ref s,(a.map+b.map)*.5f,dir))
                s.ending=Life21Ending.Yield;
            Life21Pose_(s.Receiver.actor,s.ending switch {
                Life21Ending.Separate=>Life21Pose.Guard,Life21Ending.Run=>Life21Pose.Shake,_=>Life21Pose.HandsUp
            });
            if(s.ending!=Life21Ending.Separate)Life21Line(s.Receiver.actor,s.ending==Life21Ending.Run?"run":"giveup");
        }
        void Life21After(ref Life21Scene s,Folk a,Folk b,float dt){
            var x=s.second?b:a;var y=s.second?a:b;
            x.life21Swing=Mathf.Max(0,x.life21Swing-dt);
            if(!s.split&&x.life21Swing<=0)Life21Pose_(s.Attacker.actor,Life21Pose.Winded);
            if(s.ending==Life21Ending.Fall&&y.rag==null){
                y.gawkAt=x.map;y.gawk=1.2f;y.gawkWait=0;
                Life21Close(ref s);return;
            }
            if(s.time>=8){Life21Close(ref s);return;}
            switch(s.ending){
                case Life21Ending.Run:
                    if(s.time>.65f)Life21Close(ref s,true);
                    break;
                case Life21Ending.Yield:
                    if(s.time>2)Life21Pose_(s.Receiver.actor,Life21Pose.Winded);
                    if(s.time>=4)Life21Close(ref s);
                    break;
                case Life21Ending.Separate:
                    if(!Life21Own(s.friend,out var h)||h.rag!=null){Life21Close(ref s);return;}
                    if(!s.split&&(s.time>4||Life21There(s.friend.actor)||(h.map-(a.map+b.map)*.5f).sqrMagnitude<1.2f)){
                        var dir=(b.map-a.map).normalized;
                        s.split=true;s.next=s.time+3;
                        Life21Pose_(s.a.actor,Life21Pose.Palms);Life21Pose_(s.b.actor,Life21Pose.Shake);
                        Life21StepAway(s.a.actor,a,-dir,2.1f,.7f);Life21StepAway(s.b.actor,b,dir,2.1f,.7f);
                        Life21StepAway(s.friend.actor,h,(h.map-(a.map+b.map)*.5f).normalized,2.1f,.7f);
                    }
                    if(s.split&&s.time>=s.next)Life21Close(ref s);
                    break;
            }
        }

        bool Life21Borrowed(in Life21Scene s){
            if(life21Stage!=Life21Stage.Quarrel||life21Ticket!=s.ticket)return false;
            foreach(var d in life21Pair)if(d.stolen||d.inside||d.actor!=s.a.actor&&d.actor!=s.b.actor||
                !Life21Valid(d.car,d.uid)||d.car.life21!=1)return false;
            return true;
        }
        // Street13 may already have taken the struck actor. Only read their
        // last location while that slot still holds the same person.
        bool Life21WatchStruck(in Life21Role lost,in Life21Role other){
            if((uint)lost.slot>=folks.Length||!Life21Own(other,out var watcher)||watcher.rag!=null)return false;
            var struck=folks[lost.slot];
            if(!struck.alive||struck.id!=lost.id||struck.life21!=lost.mark||
                !Life21Claimed(lost.slot,lost.id))return false;
            Life21ClearBlow(watcher);Life21Go(other.actor,watcher.map,0);
            Life21Face(other.actor,struck.map);Life21Pose_(other.actor,Life21Pose.Listen);
            return true;
        }
        void Life21Advance(ref Life21Scene s,float dt,Life21Stop stop){
            s.age+=dt;s.time+=dt;
            if(stop==Life21Stop.EndNow||!folkReady||!Life21RagReady||s.age>=(s.Driver?30:45)||
                s.Driver&&!Life21Borrowed(s)){
                Life21Close(ref s);return;
            }
            if(s.beat==Life21Beat.Watch){
                if(s.time>=5)Life21Close(ref s);
                return;
            }
            if(!Life21Own(s.a,out var a)||!Life21Own(s.b,out var b)){
                if(!s.Driver&&(Life21WatchStruck(s.a,s.b)||Life21WatchStruck(s.b,s.a)))
                    Life21ChangeBeat(ref s,Life21Beat.Watch);
                else Life21Close(ref s);
                return;
            }
            if(Life21Event(a.map)||Life21Event(b.map)||a.flee>0||b.flee>0||
               !town.Resident(Cell(a.map))||!town.Resident(Cell(b.map))||
               a.rag==null&&folkWalks.Kind(a.map)!=FolkWalks.Walk||b.rag==null&&folkWalks.Kind(b.map)!=FolkWalks.Walk){
                Life21Close(ref s);return;
            }
            bool ownFall=s.beat==Life21Beat.End&&s.ending==Life21Ending.Fall;
            if((a.rag!=null&&!(ownFall&&s.second))||(b.rag!=null&&!(ownFall&&!s.second))){
                Life21ChangeBeat(ref s,Life21Beat.Watch);
                Life21ClearBlow(a);Life21ClearBlow(b);
                int witness=a.rag!=null?s.b.actor:s.a.actor;
                Life21Go(witness,a.rag!=null?b.map:a.map,0);
                Life21Face(witness,a.rag!=null?a.map:b.map);Life21Pose_(witness,Life21Pose.Listen);
                return;
            }
            if(s.physical&&s.beat!=Life21Beat.End&&(!Life21Rig(a,out _)||!Life21Rig(b,out _)||
                (a.map-b.map).sqrMagnitude>6.25f)){
                Life21Close(ref s);return;
            }
            a.life21Hurt=Mathf.Max(0,a.life21Hurt-dt);b.life21Hurt=Mathf.Max(0,b.life21Hurt-dt);
            Life21Face(s.a.actor,b.map);Life21Face(s.b.actor,a.map);
            switch(s.beat){
                case Life21Beat.Meet:
                    if(Life21There(s.a.actor)&&Life21There(s.b.actor)||s.time>=4){
                        if((a.map-b.map).sqrMagnitude>4){Life21Close(ref s);return;}
                        Life21Go(s.a.actor,a.map,0,s.Driver);Life21Go(s.b.actor,b.map,0,s.Driver);
                        Life21ChangeBeat(ref s,Life21Beat.Words);
                    }
                    break;
                case Life21Beat.Words:Life21Words(ref s,a,b);break;
                case Life21Beat.Cool:
                    if(s.time>=1.5f){
                        Life21Face(s.a.actor,2*a.map-b.map);Life21Face(s.b.actor,2*b.map-a.map);
                        Life21Pose_(s.a.actor,Life21Pose.None);Life21Pose_(s.b.actor,Life21Pose.None);
                    }
                    if(s.time>=2.7f)Life21Close(ref s);
                    break;
                case Life21Beat.Shove:Life21Shove(ref s,a,b);break;
                case Life21Beat.Square:
                    if(s.time>=.7f&&s.next==0){Life21Circle(ref s,a,b,-1);s.next=1;}
                    if(s.time>=1.55f){
                        Life21ChangeBeat(ref s,Life21Beat.Fight);
                        s.total=s.forced?3:3+Valley.HashInt(s.ticket*31,4);
                        if(!s.forced)s.ending=Life21Outcome((a.map+b.map)*.5f);
                        if(s.Driver&&(s.ending==Life21Ending.Fall||s.ending==Life21Ending.Run))s.ending=Life21Ending.Yield;
                        Life21CloseRange(ref s,a,b);s.next=.52f;
                    }
                    break;
                case Life21Beat.Fight:Life21Fight(ref s,a,b,dt);break;
                case Life21Beat.End:Life21After(ref s,a,b,dt);break;
            }
        }
        partial void Life21DisputeTick(float dt,Life21Stop stop){
            if(!Life21On||!Coop29OwnCrowd||dt<=0)return;
            Life21LoadLines();
            for(int i=0;i<life21Scenes.Length;i++)if(life21Scenes[i].ticket!=0)
                Life21Advance(ref life21Scenes[i],dt,stop);
            if(stop==Life21Stop.None&&folkReady&&Life21RagReady)
                for(byte mark=2;mark<=3;mark++)if(Life21Ask(mark)){Life21FindPair(mark);break;}
        }
    }
}
