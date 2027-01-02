using System;
using UnityEngine;
using Amherst.Net16;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        readonly Coop16Track[] events79={new Coop16Track(),new Coop16Track(),new Coop16Track(),new Coop16Track()};
        internal void SampleEvent79(int i,ref Events16Host.Events20Car car){
            if(!car.on||!events79[i].Sample(Coop16Now,out var p,out float yaw))return;
            var map=new Vector2(p.x,p.z);
            if((map-car.at).sqrMagnitude<400)car.travel+=Vector2.Dot(map-car.at,WorldData.Direction(yaw));
            car.at=map;car.face=yaw;
        }
        // Let the encounter host fill and consume the retained frame without
        // exposing the private Net16 types or allocating a second set of arrays.
        internal readonly struct Coop29View {
            readonly Homecoming game;
            readonly int id;
            internal Coop29View(Homecoming game,int id){this.game=game;this.id=id;}
            ref Coop29Scene Frame=>ref game.coop29Leases[id].frame;
            internal int Number=>Frame.number;
            internal int Kind=>Frame.kind;
            internal int Phase=>Frame.phase;
            internal int People=>Frame.n;
            internal int Props=>Frame.props;
            internal void EventCar79(int slot,Vector2 at,float yaw,int type){
                game.events79[slot].Add(Frame.stamp,Coop16Now,new Vector3(at.x,0,at.y),yaw,Number*256+type,arc79:1);
            }
            internal void Start(int kind,int phase,int people){
                Frame.part=1;Frame.kind=kind;Frame.phase=phase;Frame.n=people;Frame.props=0;Frame.marks=4;
            }
            internal void Point(int i,Vector2 at)=>Frame.points[i]=new Coop29Mark{x=at.x,y=at.y};
            internal Vector2 Point(int i)=>new Vector2(Frame.points[i].x,Frame.points[i].y);
            internal void Put(int i,int body,int tint,Vector2 at,float face,int pose,float speed){
                if(i<0){if(Frame.props>=12)return;i=12+Frame.props++;}
                Frame.pictures[i]=new Coop29Picture{body=body,tint=tint,x=at.x,y=at.y,face=Coop29Yaw(face),
                    pose=pose,speed=Mathf.Clamp(Mathf.RoundToInt(speed*10),0,255)};
            }
            internal (int body,int tint,float x,float y,float face,int pose,int speed) Get(int i){
                var p=Frame.pictures[i];return(p.body,p.tint,p.x,p.y,p.face,p.pose,p.speed);
            }
        }

        // One lease per leader. Only the authority allocates numbers and routes
        // help. The receive buffers belong to the transport and are reused.
        const int Coop29Circuit=250;
        partial void Save133PrizeTitle(int seat);
        sealed class Coop29Lease {
            public int number,leader,kind,helpers,audience,roster,paid;
            public double seen,next,over;
            public Vector2 at;
            public string text,board;
            public int quiz126Prompt;
            internal bool scene128Joined;
            internal int scene128Idle;
            internal readonly int[] scene124Pending=new int[Net16Session.MaxPeers];
            public readonly float[] times=new float[6];
            public Coop29Scene frame=new Coop29Scene{pictures=new Coop29Picture[24],points=new Coop29Mark[4],field=new Coop29FieldCar[6]};
            public void Reset(){
                number=helpers=audience=roster=paid=quiz126Prompt=0;seen=next=over=0;text=board=null;
                frame.part=frame.stamp=scene128Idle=0;
                scene128Joined=false;kind=-1;
                Array.Clear(scene124Pending,0,scene124Pending.Length);
            }
            internal bool Scene128Finish(Homecoming game,in Coop29Scene report){
                ref var f=ref frame;
                var prize=(Events16Host.Prize)(-report.reward);
                if(!scene128Joined||f.part!=1||f.kind!=kind||f.stamp!=report.stamp||(f.phase&32)==0||
                    !Events16Host.Scene128Ending(kind,f.phase&31,prize))return false;
                if(kind==52)return f.n>0&&(f.pictures[0].pose>>3)==5;
                if(kind==Events16Host.Events16Crates){
                    for(int i=0;i<f.props;i++)
                        if(f.pictures[12+i].pose==1&&f.pictures[12+i].body==1)return false;
                }
                if(prize!=Events16Host.Prize.Complete||kind is not (Events16Host.Events16Bag or
                    Events16Host.Events16Stranded or Events16Host.Events16Dog or Events16Host.Events16Wallet or
                    Events16Host.Events16Sprint or Events16Host.Events16Student or Events16Host.Events20Turkey or
                    Events16Host.Events20LostStudent))return true;
                // Allow for movement in transit. A helper can make the handoff.
                var goal=new Vector2(f.points[2].x,f.points[2].y);
                for(int i=0;i<game.coop16Guests.Length;i++)
                    if((i==leader||(helpers&(1<<i))!=0)&&game.Coop29Position(i,out var here)&&
                        (here-goal).sqrMagnitude<=35*35)return true;
                return false;
            }
            public int Seat(int slot)=>((roster>>(slot*3))&7)-1;
            public int Grid(int seat){
                for(int i=5;i>=2;i--)if(Seat(i)==seat)return i;
                return -1;
            }
        }
        readonly Coop29Lease[] coop29Leases=new Coop29Lease[Net16Session.MaxPeers];
        readonly double[] coop29Reuse=new double[256];
        int coop29SerialScene,coop29Watching=-1;
        Coop29Lease coop29Bay;
        internal bool Coop29SceneLeader(int seat)=>Coop29Seat(seat)&&coop29Leases[seat]?.number>0&&coop29Leases[seat]!=coop29Bay;
        partial void Coop29SceneBegin(bool client){
            for(int i=0;i<coop29Leases.Length;i++)coop29Leases[i]??=new Coop29Lease{leader=i};
            Events16Host.Live?.Events16Clear("fresh");
            Coop29RaceReset();
        }
        partial void Coop29SceneEnd(bool guest){
            Coop29Candido(false);
            for(int i=0;i<coop29Leases.Length;i++)coop29Leases[i]?.Reset();
            Array.Clear(coop29Reuse,0,coop29Reuse.Length);
            coop29Watching=-1;coop29Bay=null;
            live23?.Coop29Disconnect();
            Events16Host.Live?.Events16Clear("fresh");
            Coop29RaceReset();
        }
        partial void Coop29SceneJoined(int seat){
            Coop29RaceSync(seat);
            if(coop29Bay!=null)Coop29Roster(coop29Bay,seat);
        }
        partial void Coop29SceneGone(int seat){
            cine132Crew&=~(1<<seat);
            if(coop29Starter==seat){
                coop29Starter=0;
                if(coop16ServerOn)for(int i=1;i<coop16Guests.Length;i++)
                    if(i!=seat&&Coop29Position(i,out _)){coop29Starter=i;break;}
            }
            foreach(var run in coop29Runs){
                run.members&=~(1<<seat);run.finished&=~(1<<seat);run.active&=~(1<<seat);run.server130Progress&=~(1<<seat);
                if(run.starter==seat)for(int i=0;i<coop16Guests.Length;i++)
                    if((run.active&(1<<i))!=0){run.starter=i;break;}
            }
            if(missions13HotGuest==seat)missions13HotGuest=coop29Starter;
            for(int i=0;i<coop16Drove.Length;i++)if(coop16Drove[i]==seat)coop16Drove[i]=0;
            foreach(var a in coop29Leases){
                a.helpers&=~(1<<seat);a.audience&=~(1<<seat);
                a.scene124Pending[seat]=0;
                if(a.number==0)continue;
                if(a.leader==seat)Coop29Close(a);
                else if(a==coop29Bay)Coop29Withdraw(a,seat);
            }
        }
        bool Coop29Position(int seat,out Vector2 at){
            at=player;
            if(seat==Coop16Me)return !coop16ServerOn;
            if(!Coop29PlayerSeat(seat))return false;
            // A line can outlive the player it was said to.
            var g=coop16Guests[seat];if(g==null)return false;
            at=g.map;return g.here&&g.heard;
        }
        internal bool Scene124LeaderNear(int seat,int kind,Vector2 origin){
            int radius=Events16Host.Scene128Radius(kind);
            return radius==0||Coop29Position(seat,out var here)&&(here-origin).sqrMagnitude<=radius*radius;
        }
        internal bool SceneRoom42(int kind,Vector2 at,int seat){
            // The authority has positions, but no camera for another player.
            if(kind==Events16Host.Events16Wallet||kind==26)return true;
            float clearance=kind switch {
                Events16Host.Events20Prophet=>195,
                Events16Host.Events16Crates=>190,
                Events16Host.Events20Protest=>185,
                Events16Host.Events16Dog or Events16Host.Events20Turkey=>175,
                _=>165
            };
            for(int i=0;i<coop16Guests.Length;i++)
                if(i!=seat&&Coop29Position(i,out var viewer)&&(viewer-at).sqrMagnitude<clearance*clearance)return false;
            return true;
        }
        partial void Coop29AskScene(in Coop29Request request,ref bool yes,ref int value){
            int seat=request.seat;
            if(!Coop29Host||!Coop29PlayerSeat(seat))return;
            var a=coop29Leases[seat];
            if(request.sub==Coop29FinishScene){
                if(a.number!=0&&request.index==a.number){Coop29Close(a);yes=true;}
                else if(coop29Bay!=null&&request.index==coop29Bay.number){Coop29Withdraw(coop29Bay,seat);yes=true;}
                return;
            }
            if(!Coop29Position(seat,out var here)||Events16MissionBusy)return;
            if(request.sub==Coop29Night){
                if(SharedOdd84(false)||request.index!=2||!Side15Host.Coop29AtGate(2,here)||coop29Bay!=null||Coop29RaceBusy||Rally21.Running>=0||Live23Racing)return;
                Valley.RequestHour(21.4f,true);yes=true;return;
            }
            if(request.sub!=Coop29StartScene||a.number!=0)return;
            bool bay=request.kind==Coop29Circuit;
            if(!bay&&(GuestBusyOdd84(seat,here)||stage46==Start46.Scene&&(seat!=leader46||request.kind!=Events16Host.Events16Visitor)))return;
            var at=bay?Circuit23.Arch:new Vector2(request.x,request.y);
            if(!bay&&!Events16Host.Scene128Installed(request.kind)||(at-here).sqrMagnitude>(bay?160*160:240*240))return;
            if(bay&&coop29Bay!=null){
                a=coop29Bay;
                if((a.frame.part==6&&a.frame.stamp>=5200)||a.Grid(seat)>=0)return;
                for(int i=4;i>=2;i--)if(a.Seat(i)<0){
                    a.roster|=(seat+1)<<(i*3);Coop29Roster(a);
                    value=a.number|(a.leader<<8)|(i<<12);yes=true;return;
                }
                return;
            }
            if(NearOdd84(at))return;
            foreach(var other in coop29Leases){
                if(other.number==0)continue;
                // Two friends can be driving away from each other on the same block.
                if(!bay&&other!=coop29Bay&&Coop29Position(other.leader,out var leader)
                    &&(leader-here).sqrMagnitude<150*150)return;
            }
            if(!bay&&!SceneRoom42(request.kind,at,seat))return;
            for(int i=0;i<255;i++){
                coop29SerialScene=coop29SerialScene%255+1;
                if(coop29Reuse[coop29SerialScene]>Coop16Now)continue;
                coop29Reuse[coop29SerialScene]=double.PositiveInfinity;
                a.number=coop29SerialScene;a.kind=request.kind;a.at=at;a.seen=Coop16Now;
                value=a.number;yes=true;
                if(bay){
                    coop29Bay=a;a.roster=(seat+1)<<15;
                    value|=(seat<<8)|(5<<12);Coop29Roster(a);
                }
                return;
            }
        }
        internal bool Coop29Encounter(int kind,Vector2 at,Action<bool,int> answer){
            return Coop29Ask(Coop29StartScene,kind,0,at,0,(ok,n)=>{
                if(ok&&coop16Client){
                    var a=coop29Leases[Coop16Me];a.Reset();a.number=n;a.kind=kind;a.at=at;a.seen=Coop16Now;
                }
                answer(ok,n);
            });
        }
        // A one-tap favor can finish between two regular pictures.
        internal void SceneJoined42(int number){
            if(!coop16On)return;
            var a=coop29Leases[Coop16Me];
            if(a.number!=number||a.frame.part!=1||(a.frame.phase&32)!=0)return;
            a.frame.phase|=32;
            a.frame.stamp=Coop16Stamp;
            Coop29Publish(a,a.frame);
        }
        internal void Coop29ReleaseScene(int number){
            if(number>0&&coop16On)Coop29Ask(Coop29FinishScene,0,number,player,0,null);
        }
        static Coop29Scene Coop29Part(Coop29Lease a,int part)=>new Coop29Scene{
            number=a.number,leader=a.leader,stamp=Coop16Stamp,part=part};
        void Coop29SendScene(in Coop29Scene s,int to=-1,bool ordered=false){
            var w=Coop16Begin16(C29Scene);s.Write(w);
            bool reliable=ordered||s.part!=1&&s.part!=6;
            if(to<0)Coop16Send(w,reliable);
            else if(w.Ok&&to!=Coop16Me)coop16.Send(to,w.Data,w.Length,reliable);
        }
        void Coop29Close(Coop29Lease a){
            int number=a.number;
            if(number==0)return;
            var end=Coop29Part(a,5);
            if(Coop29Host){
                Coop29SendScene(end);coop29Scenes[number].Accept(end,Coop16Now);
                coop29Reuse[number]=Coop16Now+60;
            }
            bool bay=a==coop29Bay;
            a.Reset();
            if(bay){coop29Bay=null;live23?.Coop29Disconnect();}
            if(coop29Watching==a.leader){coop29Watching=-1;Events16Host.Live?.Events16Clear("fresh");}
            if(a.leader==Coop16Me&&!bay)Events16Host.Live?.Coop29Lost(number);
        }
        static bool Coop29InReach(Coop29Lease a,in Coop29Scene help,Vector2 here){
            ref var f=ref a.frame;
            if(f.part!=1)return false;
            bool hit=help.key==5;
            bool quest=a.kind>=Events16Host.Quest84First;
            if(a.kind==38&&hit&&(f.phase&32)==0)return false;
            if(quest&&hit&&help.how!=255){
                int who=help.how&15;
                if(who>=f.n||(f.pictures[who].pose&5)!=1)return false;
                var target=f.pictures[who];
                float radius=help.how/16 is >=7 and <=13?140:6;
                return (here-new Vector2(target.x,target.y)).sqrMagnitude<=radius*radius;
            }
            if(!quest&&hit!=(a.kind==Events16Host.Events20Mugger))return false;
            // Allow for one picture in transit. The leader checks the exact
            // distance and action again against its current encounter.
            if(!hit)for(int i=0;i<f.marks;i++)
                if((here-new Vector2(f.points[i].x,f.points[i].y)).sqrMagnitude<35*35)return true;
            for(int i=0;i<f.n;i++){
                var p=f.pictures[i];
                if((p.pose&1)==0||hit&&!quest&&p.body!=Events16Host.Events20RoleMugger)continue;
                if((here-new Vector2(p.x,p.y)).sqrMagnitude<(hit?quest?140*140:6*6:35*35))return true;
            }
            for(int i=0;!hit&&i<f.props;i++){
                var p=f.pictures[12+i];
                if((here-new Vector2(p.x,p.y)).sqrMagnitude<25*25)return true;
            }
            return false;
        }
        void Coop29Publish(Coop29Lease a,in Coop29Scene s){
            if(coop16Client)Coop29SendScene(s);
            else Coop29HearScene(Coop16Me,s);
        }
        int scene124Serial;
        void Scene124Assist(Coop29Lease a,Coop29Scene s,int from){
            // A guest leader echoes only the requests it actually used. Never credit the leader as a helper.
            if(s.seat==a.leader){
                int seat=(s.stamp>>5)&7;
                if(Coop29Host&&from==a.leader&&seat!=a.leader&&Coop29PlayerSeat(seat)&&
                    a.scene124Pending[seat]!=0&&a.scene124Pending[seat]==(s.stamp&~31)){
                    a.scene124Pending[seat]=0;
                    a.helpers|=1<<seat;
                }
                return;
            }
            var host=Events16Host.Live;
            if(host==null)return;
            var at=new Vector2(s.x,s.y);
            var here=at;
            int phase=s.stamp&31;
            if(Coop29Host){
                if(!Coop29Position(s.seat,out here)||(here-at).sqrMagnitude>6*6||
                    (here-a.at).sqrMagnitude>150*150||!Coop29InReach(a,s,here))return;
                if(s.key!=5&&(s.seat==Coop16Me?!RacingPond84:
                    (coop16Guests[s.seat].flags&(F16Walking|F16Triumph|F16Riding|F16Down))!=F16Walking))return;
                if(a.leader!=Coop16Me){
                    var view=new Coop29View(this,a.leader);
                    if(phase!=(view.Phase&31)||!Scene124LeaderNear(a.leader,a.kind,a.at)||
                        !host.Scene124Reach(this,view,s.key,s.how,here,at,a.text))return;
                    // Keep the receipt valid if two presses cross the first reply in transit.
                    if(a.scene124Pending[s.seat]==0&&(a.helpers&(1<<s.seat))==0){
                        scene124Serial=scene124Serial%0x7fffff+1;
                        a.scene124Pending[s.seat]=(scene124Serial<<8)|(s.seat<<5);
                    }
                    s.stamp=a.scene124Pending[s.seat]|phase;
                    Coop29SendScene(s,a.leader);
                    return;
                }
            }
            if(a.leader!=Coop16Me||!host.Scene124Action(this,a.number,phase,s.key,s.how,here,at))return;
            host.Coop29Help(this,s.key,s.how,at);
            if(!host.Scene124Used(a.number,phase,s.key))return;
            if(Coop29Host)a.helpers|=1<<s.seat;
            else if(s.stamp>=256){s.seat=a.leader;Coop29SendScene(s);}
        }
        partial void Coop29HearScene(int from,in Coop29Scene scene){
            var s=scene;
            var a=coop29Leases[s.leader];
            if(s.part==1&&!Events16Host.Scene128Installed(s.kind))return;
            if(coop16Client&&a.number==0){
                if(a.scene128Idle!=s.number){
                    if(s.part is 3 or 4 or 5)return;
                    a.Reset();
                }
                // Text can arrive first. Keep it off the map until a picture identifies the kind.
                if(s.part==2&&!s.text.StartsWith("@",StringComparison.Ordinal)){
                    a.scene128Idle=s.number;
                }else if(s.part!=4){
                    a.number=s.number;a.scene128Idle=0;a.seen=Coop16Now;
                    if(s.part==6)coop29Bay=a;
                }
            }
            if(a.number!=s.number&&a.scene128Idle!=s.number)return;
            if(s.part==5){Coop29Close(a);return;}
            if(s.part==3){
                if(Events16Host.Scene128OnFoot(a.kind)){Scene124Assist(a,s,from);return;}
                if(a==coop29Bay||s.seat==a.leader)return;
                if(a.kind==Events16Host.Events16Visitor&&s.key is >=2 and <=4&&
                    (s.stamp==0||s.stamp!=a.quiz126Prompt))return;
                if(Coop29Host){
                    if(!Coop29Position(s.seat,out var here)||(here-new Vector2(s.x,s.y)).sqrMagnitude>6*6||
                        (here-a.at).sqrMagnitude>150*150)return;
                    if(!Coop29InReach(a,s,here))return;
                    a.helpers|=1<<s.seat;
                    if(a.leader!=Coop16Me){Coop29SendScene(s,a.leader);return;}
                }
                if(a.leader==Coop16Me)Events16Host.Live?.Coop29Help(this,s.key,s.how,new Vector2(s.x,s.y));
                return;
            }
            if(s.part==4){
                if(a==coop29Bay||a.paid!=0||!Events16Host.Scene128Installed(a.kind))return;
                if(Coop29Host){
                    // Bind the outcome to the accepted final picture, even on a dedicated host.
                    if(!a.Scene128Finish(this,s))return;
                    s.stamp=-s.reward;
                    s.reward=Events16Host.Events16Reward(a.kind,(Events16Host.Prize)s.stamp,a.number,
                        coop16ServerOn?null:Events16Host.Live);
                    if(s.reward==0)return;
                }
                a.paid=s.reward;
                if(Coop29Host)for(int i=1;i<coop16Guests.Length;i++)
                    if(i==a.leader||(a.helpers&(1<<i))!=0){
                        if(a.kind==39&&s.stamp==(int)Events16Host.Prize.Keep)Save133PrizeTitle(i);
                        Coop29SendScene(s,i);
                    }
                if(!coop16ServerOn&&(coop16Client||a.leader==0||(a.helpers&1)!=0)){
                    StreetPay(s.reward,Events16Host.RewardLabel88(a.kind));
                    Events16Host.Live?.Scene128Award(this,a.kind,s.reward,a.leader==Coop16Me,(Events16Host.Prize)s.stamp);
                }
                return;
            }
            if(s.part==2){
                if(coop16Client&&s.text.StartsWith("@",StringComparison.Ordinal)){
                    a.roster=int.Parse(s.text.AsSpan(1));coop29Bay=a;a.kind=Coop29Circuit;return;
                }
                if(a==coop29Bay){
                    if(!Coop29ReadBoard(a,s.text))return;
                    a.board=s.text;
                    // The last UDP picture can be lost. The reliable result
                    // still settles an observer's most recent field.
                    if(s.text[1]=='1'&&a.frame.part==6&&a.leader!=Coop16Me)
                        live23?.Coop29Field(a);
                }else{
                    if(s.text.Length==0||s.text[0]!='!')return;
                    if(s.stamp>3||s.stamp<a.quiz126Prompt)return;
                    a.quiz126Prompt=s.stamp;a.text=s.text;
                    if(coop29Watching==a.leader)Events16Host.Live?.Coop29Words(s.text);
                }
                if(Coop29Host)Coop29Relay(a,s);
                return;
            }
            if(s.part==1){
                if(a==coop29Bay||(Coop29Host||a.frame.part==1)&&a.kind!=s.kind)return;
                var at=new Vector2(s.points[0].x,s.points[0].y);
                if(Coop29Host&&(a.at-at).sqrMagnitude>350*350)return;
                if(Coop29Host&&NearOdd84(at,a)){Coop29Close(a);return;}
                a.kind=s.kind;a.at=at;
                if(Coop29Host&&a.leader==leader46)SceneStarted46(a.kind);
            }else if(s.part!=6||a!=coop29Bay)return;
            a.seen=Coop16Now;
            if(a.leader!=Coop16Me){
                var saved=a.frame;
                a.frame=s;a.frame.pictures=saved.pictures;a.frame.points=saved.points;a.frame.field=saved.field;
                if(s.part==6)Array.Copy(s.field,saved.field,6);
                else{Array.Copy(s.pictures,saved.pictures,24);Array.Copy(s.points,saved.points,s.marks);}
            }
            if(Coop29Host){
                if(s.part==1&&!a.scene128Joined&&(s.phase&32)!=0&&
                    (a.kind!=52||(s.phase&31) is >0 and <15)&&Coop29Position(a.leader,out var here)){
                    // A helper can accept while the leader waits down the street.
                    a.scene128Joined=Scene124LeaderNear(a.leader,a.kind,a.at)&&
                        (a.helpers!=0||(here-a.at).sqrMagnitude<=35*35||Coop29InReach(a,default,here));
                }
                Coop29Relay(a,s);
            }
            if(s.part==6){
                if(a.leader!=Coop16Me)live23?.Coop29Field(a);
            }else if(!coop16ServerOn&&a.leader!=Coop16Me&&(player-a.at).sqrMagnitude<=240*240){
                var host=Events16Host.Live;
                if(host!=null&&host.Coop29Mirror(s.leader,new Coop29View(this,s.leader),a.text))coop29Watching=a.leader;
            }
        }
        // New observers need the last reliable line even when it hasn't changed.
        void Coop29Relay(Coop29Lease a,in Coop29Scene s){
            int nearby=0;
            for(int seat=1;seat<coop16Guests.Length;seat++){
                if(seat==a.leader||!Coop29Position(seat,out var at))continue;
                if(a!=coop29Bay&&(a.at-at).sqrMagnitude>240*240)continue;
                nearby|=1<<seat;
                if(s.part!=2&&(a.audience&(1<<seat))==0){
                    string line=a==coop29Bay?a.board:a.text;
                    if(line!=null){
                        var t=Coop29Part(a,2);t.text=line;
                        if(a!=coop29Bay)t.stamp=a.quiz126Prompt;
                        Coop29SendScene(t,seat);
                    }
                }
                Coop29SendScene(s,seat);
            }
            if(s.part!=2)a.audience=nearby;
        }
        internal void Quiz126Answered(){
            // A second reply can arrive before the next picture goes out.
            coop29Leases[Coop16Me].quiz126Prompt=0;
        }
        internal void Coop29Assist(int leader,int key,int how){
            var a=coop29Leases[leader];
            if(a.number==0)return;
            var s=Coop29Part(a,3);s.key=key;s.seat=Coop16Me;s.how=how;s.x=player.x;s.y=player.y;
            if(Events16Host.Scene128OnFoot(a.kind))s.stamp=a.frame.phase&31;
            if(a.kind==Events16Host.Events16Visitor&&key is >=2 and <=4)s.stamp=a.quiz126Prompt;
            Coop29Publish(a,s);
        }
        internal void Coop29PayHelpers(Events16Host.Prize result){
            var a=coop29Leases[Coop16Me];
            if(a==null||a.number==0||a==coop29Bay)return;
            // The last phase and the award must cross the same ordered channel.
            ref var picture=ref a.frame;
            picture.leader=a.leader;picture.number=a.number;
            var host=Events16Host.Live;
            if(host==null||!host.Coop29Picture(new Coop29View(this,a.leader),out _))return;
            int stamp=Coop16Stamp;
            if(!Coop16Newer(stamp,picture.stamp))stamp=(picture.stamp+1)&int.MaxValue;
            picture.stamp=stamp;
            if(coop16Client)Coop29SendScene(picture,ordered:true);
            else Coop29HearScene(Coop16Me,picture);
            if(a.number==0)return;
            var s=Coop29Part(a,4);s.stamp=stamp;s.reward=-(int)result;Coop29Publish(a,s);
        }
        // Part 2 carries reliable changes of grid (@, three bits per slot) and
        // standings (#, slot order, driver ids and finish milliseconds). Part 6
        // is the lossy field in circuit coordinates, with race milliseconds + 6s
        // as its increasing stamp. No client advances its own copy of the bots.
        void Coop29Roster(Coop29Lease a,int to=-1){
            var s=Coop29Part(a,2);s.text="@"+a.roster;Coop29SendScene(s,to);
            if(to>=0&&a.board!=null){s.text=a.board;Coop29SendScene(s,to);}
        }
        void Coop29Withdraw(Coop29Lease a,int seat){
            int slot=a.Grid(seat);
            if(slot<0)return;
            a.roster&=~(7<<(slot*3));Coop29Roster(a);
        }
        static bool Coop29ReadRoster(string text,int leader,out int roster){
            if(!int.TryParse(text.AsSpan(1),out roster)||(roster>>15)!=leader+1||(roster&63)!=0)return false;
            int used=0;
            for(int slot=2;slot<6;slot++){
                int seat=((roster>>(3*slot))&7)-1;
                if(seat<0)continue;
                if(!Coop29Seat(seat)||(used&(1<<seat))!=0)return false;
                used|=1<<seat;
            }
            return true;
        }
        static bool Coop29ReadBoard(Coop29Lease a,string text){
            if(text.Length<15||text[0]!='#'||text[1]<'0'||text[1]>'1')return false;
            int slots=0,drivers=0;
            for(int i=0;i<6;i++){
                int slot=text[2+i]-'0',id=text[8+i]-'1';
                if(slot<0||slot>=6||(slots&(1<<slot))!=0||id< -1||id>=6)return false;
                slots|=1<<slot;
                if(id>=0){
                    if((drivers&(1<<id))!=0)return false;
                    drivers|=1<<id;
                }
            }
            var fields=text.Substring(14).Split(',');
            if(fields.Length!=6)return false;
            for(int i=0;i<6;i++)if(!int.TryParse(fields[i],out int ms)||ms<0||ms>3600000)return false;
            for(int i=0;i<6;i++)a.times[i]=int.Parse(fields[i])*.001f;
            return true;
        }
        sealed partial class Live23
        {
            int coop29Grid=-1,coop29BoardHash=-1,coop29Number;
            bool coop29Asking;
            Race23 coop29Copy;
            string coop29Result;
            readonly int[] coop29Seats=new int[Cars];
            readonly double[] coop29Sample=new double[Cars];
            readonly Coop16Track[] field79={new Coop16Track(),new Coop16Track(),new Coop16Track(),
                new Coop16Track(),new Coop16Track(),new Coop16Track()};
            bool SampleField79(Car c,float dt){
                if(!Coop29Remote||race==null||race!=coop29Copy||race.Over||c.slot<0)return false;
                if(!field79[c.slot].Sample(Coop16Now,out var point,out float yaw))return false;
                ref var state=ref race.Cars[c.slot];
                var map=new Vector2(point.x,point.z);
                c.travel+=g.Roll79(map-c.map,WorldData.Direction(c.yaw),WorldData.Direction(yaw),c.shown,dt,ref c.steer79);
                c.mode=race.Time<0?(int)Mode.Slot:(int)Mode.Run;
                c.slew=state.slew;c.map=map;c.yaw=yaw;c.along=state.along;c.across=state.across;
                c.braking=state.speed<c.speed-.5f;c.speed=state.speed;
                return true;
            }
            public int Coop29Me=>coop29Grid>=0?coop29Grid:Me;
            bool Coop29Remote=>g.coop29Bay!=null&&g.coop29Bay.leader!=g.Coop16Me&&(Now==State.Idle||!Timed);
            public string Coop29Name(int slot){
                int seat=coop29Seats[slot]-1;
                return seat<0||seat==g.Coop16Me?"You":g.coop16Guests[seat].name;
            }
            void Coop29Enter(){
                if(coop29Asking)return;
                coop29Asking=true;
                if(!g.Coop29Ask(Coop29StartScene,Coop29Circuit,0,Circuit23.Arch,0,(ok,value)=>{
                    coop29Asking=false;
                    int n=value&255;
                    if(!ok||Now!=State.Card||Timed||g.coop29Bay==null||g.coop29Bay.number!=n){
                        if(ok)g.Coop29ReleaseScene(n);
                        g.Tell("The race is already running or the grid is full",3);return;
                    }
                    coop29Number=n;coop29Grid=value>>12;coop29BoardHash=-1;
                    act=1;fadingOut=true;
                }))coop29Asking=false;
            }
            public void Coop29Disconnect(){
                coop29Asking=false;
                if(coop29Number>0&&Now!=State.Results&&Now!=State.Idle){
                    coop29Number=0;Stop("The shared race ended");
                }
                if(Now!=State.Results&&(coop29Copy!=null||coop29Grid>=0||alone)){
                    race=null;alone=raceOwn=standingsDue=false;coop29Grid=-1;
                    CarsNewRace();
                }
                coop29Copy=null;coop29Number=0;
            }
            void Coop29Exit(){
                int number=coop29Number;
                coop29Number=0;coop29Grid=-1;
                if(number>0)g.Coop29ReleaseScene(number);
            }
            // The leader projects the other human drivers using the same
            // bounded search as the local driver. A shortcut cannot add a lap.
            void Coop29Drivers(){
                var a=g.coop29Bay;
                if(a==null||a.leader!=g.Coop16Me||!raceOwn)return;
                bool change=false;
                coop29Seats[Me]=g.Coop16Me+1;
                for(int i=2;i<Me;i++){
                    int seat=a.Seat(i);
                    if(coop29Seats[i]!=seat+1){
                        coop29Sample[i]=0;
                        coop29Seats[i]=seat+1;race.Coop29Human(i,seat>=0);change=true;
                    }
                    if(seat<0||!g.Coop29Position(seat,out var map))continue;
                    ref var c=ref race.Cars[i];
                    if(c.finish>0||race.Time<-.5f)continue;
                    double stamp=g.coop16Guests[seat].last;
                    if(stamp!=0&&stamp==coop29Sample[i])continue;
                    float window=Coop29Window(coop29Sample[i],stamp);
                    coop29Sample[i]=stamp;
                    float along=Project(map,c.along,window,out float across);
                    if(Mathf.Abs(across)>Circuit23.Half+4)continue;
                    c.along=along;c.across=across;c.speed=seat==g.Coop16Me?Pace():Mathf.Abs(g.coop16Guests[seat].speed);
                }
                if(change){CarsNewRace();CarsPlace();}
            }
            // Only a gap between packets widens the search. Rejected shortcuts cannot bank time.
            static float Coop29Window(double last,double stamp)=>last<=0?30:
                Mathf.Clamp(2*Mathf.Ceil((float)(stamp-last)*25),30,150);
            public bool Coop29Picture(Coop29Lease a){
                if(!raceOwn||race==null||Timed||coop29Number!=a.number||Now==State.Card)return false;
                ref var s=ref a.frame;
                s.part=6;s.stamp=Mathf.RoundToInt((race.Time+6)*1000);
                int hash=race.Over?1:0;
                for(int i=0;i<Cars;i++){
                    var c=race.Cars[i];
                    float along=c.along,across=c.across,slew=c.slew;
                    // The race clock can run ahead of a car that has gone off the line.
                    if(c.driver>=0&&cars[c.driver] is Car shown&&shown.slot==i){
                        along=Project(shown.map,c.along,24,out across);
                        slew=shown.yaw-WorldData.Heading(Way(along));
                    }
                    s.field[i]=new Coop29FieldCar{x=Mathf.Clamp(Mathf.RoundToInt(along/L*8000),-32767,32767),
                        y=Mathf.Clamp(Mathf.RoundToInt(across*100),-32767,32767),yaw=Coop29Yaw(slew)};
                    hash=unchecked(hash*397+race.Order[i]*32+(c.driver+1)*2+(c.finish>0?1:0));
                }
                if(hash!=coop29BoardHash){
                    coop29BoardHash=hash;
                    var b=new System.Text.StringBuilder(race.Over?"#1":"#0");
                    for(int i=0;i<Cars;i++)b.Append((char)('0'+race.Order[i]));
                    for(int i=0;i<Cars;i++)b.Append((char)('1'+race.Cars[i].driver));
                    for(int i=0;i<Cars;i++){if(i!=0)b.Append(',');b.Append(Mathf.RoundToInt(race.Cars[i].finish*1000));}
                    var board=Coop29Part(a,2);board.text=a.board=b.ToString();g.Coop29Publish(a,board);   // the host sends no echo to a guest who leads
                }
                return true;
            }
            public void Coop29Field(Coop29Lease a){
                if(!Built||a.board==null||!Coop29Remote||swapped||act==1)return;
                bool entered=coop29Number==a.number&&coop29Grid>=0;
                if(coop29Copy==null){
                    if(entered&&raceOwn)coop29Copy=race;
                    else{
                        if(!Entry().IsCompleted)return;
                        coop29Copy=entry.Result;entry=null;
                    }
                }
                bool fresh=race!=coop29Copy;
                race=coop29Copy;raceOwn=entered;alone=false;
                Array.Copy(race.Cars,was,Cars);
                float clock=a.frame.stamp*.001f-6;
                float elapsed=Mathf.Max(.01f,clock-race.Time);
                race.Time=clock;race.Over=a.board[1]=='1';
                for(int i=0;i<Cars;i++){
                    int slot=race.Order[i]=a.board[i+2]-'0';
                    race.Cars[slot].place=i+1;
                    ref var c=ref race.Cars[i];int id=a.board[i+8]-'1';
                    if(id!=c.driver)fresh=true;
                    c.driver=id;coop29Seats[i]=a.Seat(i)+1;
                    var f=a.frame.field[i];float along=f.x*L/8000;
                    c.speed=Mathf.Clamp((along-c.along)/elapsed,0,90);
                    c.along=along;c.across=f.y*.01f;c.slew=f.yaw;c.finish=a.times[i];
                    if(id>=0){
                        var map=Beside(c.along,c.across);
                        field79[i].Add(a.frame.stamp,a.seen,new Vector3(map.x,0,map.y),
                            WorldData.Heading(Way(c.along))+c.slew,a.number*Cars+id,arc79:1);
                    }else field79[i].Clear();
                    c.lap=Mathf.Clamp(Mathf.FloorToInt(along/L)+1,1,Race23.Laps);
                    c.mood=c.finish>0?RaceMood23.Finished:clock<0?RaceMood23.Grid:RaceMood23.Race;
                }
                if(fresh){Array.Copy(race.Cars,was,Cars);CarsNewRace();CarsPlace();}
                alpha=1;
                if(entered&&Now==State.Idle&&standingsDue&&race.Over){
                    Standings();Coop29Exit();raceOwn=false;return;
                }
                if(entered){
                    Clock=clock;
                    if(race.Over&&standingsDue)Standings();
                    if(Now==State.Results&&coop29Result!=a.board){coop29Result=a.board;ResultStamp++;}
                }
            }
        }
        partial void Coop29SceneTick(float dt){
            Coop29Candido(true);Coop29RaceTick();
            double now=Coop16Now;
            foreach(var a in coop29Leases){
                if(a.number==0){
                    if(a.scene128Idle!=0&&coop29Scenes[a.scene128Idle].Scene128Closed)a.Reset();
                    continue;
                }
                if(a==coop29Bay&&Coop29Host&&a.board!=null&&a.board[1]=='1'){
                    if(a.over==0)a.over=now;
                    if(now-a.over>1){Coop29Close(a);continue;}
                }
                bool stale=now-a.seen>=5;
                if(stale&&(Coop29Host||a==coop29Bay||coop29Scenes[a.number].Scene128Closed)){
                    Coop29Close(a);continue;
                }
                if(a.leader!=Coop16Me){
                    // Stop drawing and reserving space, but keep the receipt until a confirmed end.
                    if(stale){a.scene128Idle=a.number;a.number=0;}
                    if(coop29Watching==a.leader&&(stale||(player-a.at).sqrMagnitude>240*240||!QuestOn84&&LeavesOdd84())){
                        coop29Watching=-1;Events16Host.Live?.Events16Clear("fresh");
                    }
                    continue;
                }
                if(now<a.next)continue;
                a.next=now+.1;
                ref var s=ref a.frame;
                s.leader=a.leader;s.number=a.number;
                if(a==coop29Bay){
                    if(live23==null||!live23.Coop29Picture(a))continue;
                }else{
                    s.stamp=Coop16Stamp;
                    var host=Events16Host.Live;
                    if(host==null||!host.Coop29Picture(new Coop29View(this,a.leader),out var line))continue;
                    int prompt=host.Quiz126Prompt;
                    if(line!=a.text||prompt!=a.quiz126Prompt){
                        var t=Coop29Part(a,2);t.text=a.text=line;t.stamp=a.quiz126Prompt=prompt;
                        Coop29Publish(a,t);
                    }
                }
                a.seen=now;Coop29Publish(a,s);
            }
        }
    }

    public sealed partial class Events16Host
    {
        int coop29Number,coop29Mirror=-1;
        string coop29Line,coop29Say,coop29Who,coop29Near,coop29Goal,coop29Q,coop29A,coop29B,coop29C;
        internal void Coop29Lost(int number){
            if(coop29Number==number){coop29Number=0;Events16Clear("fresh");}
        }
        internal bool Coop29Picture(Homecoming.Coop29View s,out string line){
            line=null;
            if(!events16LiveOn||coop29Number!=s.Number)return false;
            int count=12;while(count>0&&!events16Folk[count-1].on)count--;
            s.Start(events16Kind,(events16Phase&31)|(events16Joined?32:0)|(events16MarkOn?64:0)|(events20Asking?128:0),count);
            s.Point(0,events16At);s.Point(1,events16Mark);s.Point(2,events16Goal);s.Point(3,events16Home);
            for(int i=0;i<count;i++){
                var f=events16Folk[i];Color.RGBToHSV(f.tint,out float hue,out _,out _);
                s.Put(i,f.role,Mathf.RoundToInt(hue*255),f.at,f.face,
                    (f.on?1:0)|(f.down?2:0)|(f.aboard?4:0)|(f.act84&31)<<3,f.pace);
            }
            for(int i=0;i<12;i++){
                var p=events16Prop[i];if(p.on)s.Put(-1,p.kind,0,p.at,p.face,p.on?1:0,p.speed);
            }
            for(int i=0;i<events20Cars.Length;i++){
                var c=events20Cars[i];if(!c.on)continue;
                s.Put(-1,c.type,c.paint,c.at,c.face,8|(c.parked?2:0)|(c.braking?4:0),c.speed);
            }
            if(events16Kind==Events20Influencer&&events20RampGo!=null)
                s.Put(-1,0,0,events20RampAt,events20RampFace,16,0);
            if(events16Kind==Events20Protest)
                s.Put(-1,events20Cause,0,events16At,0,32,0);
            string say=events16SayLeft>0?events16Say:"";
            if(coop29Line==null||say!=coop29Say||events16Who!=coop29Who||events16Near!=coop29Near||events16GoalLine!=coop29Goal||
                events16AskQ!=coop29Q||events16Ask0!=coop29A||events16Ask1!=coop29B||events16Ask2!=coop29C){
                coop29Line=string.Join("|","!",coop29Who=events16Who,coop29Say=say,coop29Near=events16Near,coop29Goal=events16GoalLine,
                    coop29Q=events16AskQ,coop29A=events16Ask0,coop29B=events16Ask1,coop29C=events16Ask2);
            }
            line=coop29Line;return true;
        }
        internal void Coop29Words(string line){
            if(line==null||line==coop29Line)return;
            coop29Line=line;
            var bits=line.Split('|');
            string At(int i)=>i<bits.Length?bits[i]:"";
            bool changedOdd84=events16Say!=At(2);
            events16Who=At(1);events16Say=At(2);events16SayLeft=events16Say.Length>0?5:0;
            if(changedOdd84)SpeakOdd84();
            events16Near=Scene124OnFoot?"":At(3);events16GoalLine=At(4);events16AskQ=At(5);
            events16Ask0=At(6);events16Ask1=At(7);events16Ask2=At(8);
        }
        internal bool Coop29Mirror(int leader,Homecoming.Coop29View s,string line){
            int number=s.Number,kind=s.Kind,phase=s.Phase,n=s.People,props=s.Props;
            if(!events16Ready||events16Game==null||coop29Number!=0)return false;
            if(coop29Mirror>=0&&coop29Mirror!=leader)return false;
            if(!events16Joined&&events16Game.LeavesOdd84())return false;
            if(coop29Mirror!=leader||!events16LiveOn||events16Kind!=kind||coop29MirrorNumber!=number){
                // A delayed first picture may arrive after the observer has rounded a corner.
                if(n>0&&!events16Game.Events16FolkReady)return false;
                // Who joins beside a running event, or never looks away, must still get to see it.
                // Numbers come round again: one not asked for in ten seconds is another event.
                if(late42!=number||Time.unscaledTime-asked42>10){late42=number;since42=Time.unscaledTime;}
                asked42=Time.unscaledTime;
                bool hide=Time.unscaledTime-since42<4;
                for(int i=0;i<n;i++){
                    var p=s.Get(i);
                    if((p.pose&5)!=1)continue;
                    var foot=new Vector2(p.x,p.y);
                    if(!events16Game.Events16Resident(foot)||hide&&!Unseen42(events16Game,foot))return false;
                }
                for(int i=0;i<props;i++){
                    var p=s.Get(12+i);
                    if((p.pose&8)==0&&!(p.pose==1&&p.body is 3 or 4))continue;
                    var car=new Vector2(p.x,p.y);
                    if(!events16Game.Events16Resident(car)||hide&&!Unseen42(events16Game,car))return false;
                }
                Events16Clear("fresh");coop29Mirror=leader;coop29MirrorNumber=number;
                events16LiveOn=true;events16Kind=kind;
                events16Wait=Events16NextWait(Valley.Frame);
            }
            events16Phase=phase&31;events16Joined=(phase&32)!=0;events16MarkOn=(phase&64)!=0;events20Asking=(phase&128)!=0;
            Vector2 At(int i)=>s.Point(i);
            events16At=At(0);events16Mark=At(1);events16Goal=At(2);events16Home=At(3);
            events16FolkN=n;events16PropN=0;
            Array.Clear(events16Folk,0,events16Folk.Length);Array.Clear(events16Prop,0,events16Prop.Length);
            for(int i=0;i<n;i++){
                var p=s.Get(i);
                events16Folk[i]=new Events16Folk{role=(byte)p.body,on=(p.pose&1)!=0,down=(p.pose&2)!=0,aboard=(p.pose&4)!=0,act84=(byte)(p.pose>>3),
                    at=new Vector2(p.x,p.y),face=p.face,pace=p.speed*.1f,tint=Color.HSVToRGB(p.tint/255f,.7f,.55f)};
                if(kind==Events20Mugger&&p.body==Events20RoleMugger){
                    mugger20Folk=i;mugger20State=events16Phase;mugger20DropAt=events16Mark;
                }
            }
            int cars=0;
            for(int i=0;i<props;i++){
                var p=s.Get(12+i);var at=new Vector2(p.x,p.y);
                if(p.pose==32){
                    if(kind==Events20Protest&&events20SignTex[0]==null)Events20BuildProtestSigns(events20Cause=p.body);
                }else if(p.pose==16){
                    if(kind==Events20Influencer&&events20RampGo==null&&(at-events16At).sqrMagnitude<150*150)Events20PlaceRamp(events16Game,at,p.face);
                }else if((p.pose&8)!=0){
                    if(cars<events20Cars.Length){
                        s.EventCar79(cars,at,p.face,p.body);
                        ref var car=ref events20Cars[cars++];
                        if(!car.on||car.type!=p.body)car=new Events20Car{on=true,type=p.body,at=at,face=p.face};
                        car.paint=p.tint;car.speed=p.speed*.1f;car.parked=(p.pose&2)!=0;car.braking=(p.pose&4)!=0;
                    }
                }else events16Prop[events16PropN++]=new Events16Prop{on=p.pose==1,kind=(byte)p.body,at=at,face=p.face,speed=p.speed*.1f};
            }
            Array.Clear(events20Cars,cars,events20Cars.Length-cars);
            Coop29Words(line);Notify42();return true;
        }
        int coop29MirrorNumber;
        int late42;float since42,asked42;
        void Coop29Input(Homecoming game,float dt){
            for(int i=0;i<events20Cars.Length;i++)game.SampleEvent79(i,ref events20Cars[i]);
            if(Scene124OnFoot){
                bool asking=events16Kind==Lord124Kind&&events20Asking;
                if(Events16KeyTaken(game)||Events16Menu(game)||Pad16.Lost||
                    (asking?lord124Shown!=Lord124Page||!Scene124ReplyNear(game):!Events16Reach(game))){
                    events16Near="";events16HoldArmed=false;events16Hold=0;return;
                }
                events16Near=asking?"":Events20NearText(game);
            }
            // The helper can reach the cow or key while the leader is farther away.
            else if(events16Kind==32||events16Kind==33&&events16Phase<5)
                events16Near=Events16Reach(game)?Events20NearText(game):"";
            if(Events16Menu(game)||Pad16.Lost||game.Events16Aboard||events16Kind==Events20Mugger){
                events16HoldArmed=false;return;
            }
            if(Events16Asking){
                for(int i=0;i<Events16AskCount;i++)if(game.Events16Tap(Cmd.Answer1+i)){
                    game.Coop29Assist(coop29Mirror,2+i,events16Kind==Lord124Kind?lord124Shown:0);return;
                }
                return;
            }
            if(events16Kind==25&&!game.Events16Walking&&game.Events16Tap(Cmd.Horn)){
                game.Coop29Assist(coop29Mirror,0,2);return;
            }
            if(Events16KeyTaken(game)){events16HoldArmed=false;return;}
            if(Events16TapUse(game)){
                if(events16Kind==37&&events16Phase is >=1 and <=3){game.SnapOdd84();return;}
                if(!Events16HasAlt()){
                    game.Coop29Assist(coop29Mirror,0,game.Events16Walking?0:1);return;
                }
                events16HoldArmed=true;events16Hold=0;
            }
            if(!events16HoldArmed)return;
            if(Events16HeldUse(game)){
                events16Hold+=dt;
                if(events16Hold<Events16HoldNeed)return;
            }
            game.Coop29Assist(coop29Mirror,events16Hold>=Events16HoldNeed?1:0,game.Events16Walking?0:1);
            events16HoldArmed=false;
        }
        bool Scene124ReplyNear(Homecoming game)=>(game.Events16Player-events16Folk[0].at).sqrMagnitude<=6*6;
        bool Scene124Button(Homecoming game,int key,int how,int page,bool third){
            if(key==5)return how!=255||events16Kind==Lord124Kind&&
                (game.Events16Player-events16Folk[0].at).sqrMagnitude<=25*25;
            if(events20Asking)return events16Kind==Lord124Kind&&events16Phase==Lord124.Talk&&
                key is >=2 and <=4&&(key!=4||third)&&how==page&&Scene124ReplyNear(game);
            return how==0&&(key==0||key==1&&Now84.HasAlt)&&Now84.Reach(game);
        }
        // Both positions must identify the same control when either end is usable.
        bool Scene128Positions(Homecoming game,int key,int how,int page,bool third,Vector2 here,Vector2 at){
            game.coop29Helper=here;
            try{
                if(!Scene124Button(game,key,how,page,third))return false;
                if(here.Equals(at))return true;
                game.coop29Helper=at;
                return Scene124Button(game,key,how,page,third)&&Now84.Scene128SameStation(here,at);
            }finally{game.coop29Helper=null;}
        }
        internal bool Scene124Action(Homecoming game,int number,int phase,int key,int how,Vector2 here,Vector2 at){
            if(!events16LiveOn||coop29Number!=number||events16Phase!=phase||!Scene124OnFoot||
                !game.Scene124LeaderNear(game.SceneSeat42,events16Kind,events16At))return false;
            return Scene128Positions(game,key,how,Lord124Page,events16Ask2.Length!=0,here,at);
        }
        internal bool Scene124Used(int number,int phase,int key)=>coop29Number==number&&
            (key==5?events16Kind==Lord124Kind&&phase!=Lord124.Flight&&events16Phase==Lord124.Flight:
                events16Phase!=phase||key>=2&&events20Asking);

        // Borrow only the inputs to Quest84.Reach so a dedicated host uses the same stations and sides.
        internal bool Scene124Reach(Homecoming game,Homecoming.Coop29View view,int key,int how,Vector2 here,Vector2 at,string line){
            if(view.People==0)return false;
            if(Quest84Of(view.Kind) is StoryCampus124 or ShowExhibits124 or ShowValley127 or Season127Story or ShowWild127){
                if(view.Props==0||view.Get(12).pose!=1)return false;
            }
            var saved=(events16Kind,events16Phase,events20Asking,events16At,events16Home,events16Mark,events16Goal,events16Joined);
            var actor=events16Folk[0];var prop=events16Prop[0];
            try{
                events16Kind=view.Kind;events16Phase=view.Phase&31;events20Asking=(view.Phase&128)!=0;
                events16At=view.Point(0);events16Mark=view.Point(1);events16Home=view.Point(3);
                events16Goal=view.Point(2);events16Joined=(view.Phase&32)!=0;
                var man=view.Get(0);
                events16Folk[0].at=new Vector2(man.x,man.y);
                if(view.Props>0){
                    var stage=view.Get(12);
                    events16Prop[0].face=stage.face;events16Prop[0].speed=stage.speed*.1f;
                }
                if(events20Asking&&string.IsNullOrEmpty(line))return false;
                int page=events20Asking&&line.EndsWith("|"+Lord124.Lord124More,StringComparison.Ordinal)?1:2;
                bool third=events20Asking&&line[line.Length-1]!='|';
                return Scene128Positions(game,key,how,page,third,here,at);
            }finally{
                (events16Kind,events16Phase,events20Asking,events16At,events16Home,events16Mark,events16Goal,events16Joined)=saved;
                events16Folk[0]=actor;events16Prop[0]=prop;
            }
        }
        internal void Coop29Help(Homecoming game,int key,int how,Vector2 at){
            if(!events16LiveOn||coop29Number==0)return;
            game.coop29Helper=at;
            try{
                if(events16Kind==37&&key==0&&how==2){
                    ((PhotoOdd84)Now84).Print(game);
                    return;
                }
                if(events16Kind==Events20Mugger){
                    if(key==5&&how<=2&&mugger20Folk>=0)Mugger20OnPlayerHit(game,(events16Folk[mugger20Folk].at-at).normalized,how==1,
                        how==1?Homecoming.Knife20Strength:how==2?2:1,out _);
                    return;
                }
                if(events16Kind==25&&key==0&&how==2){TownHorn84(game);return;}
                if(key==5&&events16Kind>=Quest84First){
                    if(how==255)TownAir84(game);
                    else TownImpact84(game,how%16,how/16);
                    return;
                }
                if(key>=2&&key<=4&&Events16Asking){
                    if(events16Kind==Events16Visitor)Events16Answer(game,key-2);
                    else Events20Answer(game,key-2);
                }else if(key==0&&how==1&&events16Kind==Events20Protest&&(events16At-at).sqrMagnitude<900)Events20ProtestHonk(game);
                else if(key==0&&events16Kind==Events20Proposal&&events16Joined)Events20ProposalHorn(game);
                else if(key==0&&events16Kind==Events20Prophet&&events16Phase==1)Events20ProphetWarn(game);
                else if(Events16Reach(game)){
                    if(key==1&&Events16HasAlt())Events16Alt(game);
                    else if(key==0)Events16Help(game);
                }
            }finally{game.coop29Helper=null;Notify42();}
        }
    }
}
