using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        static partial void Wild127(Quest84[] q){
            q[59-Quest84First]=new MooseWild127();
            q[60-Quest84First]=new TenantWild127();
            q[61-Quest84First]=new AppleWild127();
        }

        sealed partial class MooseWild127:ShowWild127
        {
            internal override string Id=>"wild127moose";
            internal override string Title=>"Moose, Actual Size";
            internal override Vector2 Seed=>new(1488,-1545);
            internal override int Reward(Prize prize,int number)=>prize switch{Prize.Answer1=>18,Prize.Answer2=>22,_=>0};
            protected override string Offer=>"{Use} Wind the measuring reel";
            protected override string Choice=>"{Use} Travel size   Hold {Use} Full size";
            protected override string Outcome(bool second)=>second?"Press the last crease out":"Watch the antlers clear the hedge";
            protected override Civic124Line[] Lines=>takes;
            static readonly Civic124Line[] takes={
                new(0,"Model maker","F",47,"urgent","Stay there! At that distance he's perfect."),
                new(1,"Tailor","M",61,"dry","His left knee needs oil."),
                new(0,"Model maker","F",47,"proud","Two pegs. Same bull. Go have a look."),
                new(1,"Tailor","M",61,"confidential","From this end he's mostly coat hangers."),
                new(0,"Model maker","F",47,"satisfied","Fits right under the seat."),
                new(1,"Tailor","M",61,"flat","Which seat? The whole row just stood up."),
                new(1,"Tailor","M",61,"strained","That's the last time I press a moose."),
                new(0,"Model maker","F",47,"tentative","Can you let him out a little at the hips?")
            };
        }

        sealed partial class TenantWild127:ShowWild127
        {
            internal override string Id=>"wild127tenant";
            internal override string Title=>"The Upstairs Tenant";
            internal override Vector2 Seed=>new(10,-2906);
            internal override int Reward(Prize prize,int number)=>prize is Prize.Answer1 or Prize.Answer2?20:0;
            protected override string Offer=>"{Use} Unfold the habitat";
            protected override string Choice=>"{Use} Upstairs   Hold {Use} Side by side";
            protected override string Outcome(bool second)=>second?"Watch the lease change hands":"Watch the heron move in";
            protected override Civic124Line[] Lines=>takes;
            static readonly Civic124Line[] takes={
                new(0,"Birder","M",39,"calling","Anybody know the ceiling height on a beaver lodge?"),
                new(1,"Landlady","F",58,"defensive","He was sitting down when he signed."),
                new(0,"Birder","M",39,"hushed","Push both pins in back. Quietly. He works nights."),
                new(1,"Landlady","F",58,"muttering","Two tenants. One square foot. That's Amherst."),
                new(0,"Birder","M",39,"impressed","Now that's a view of the pond."),
                new(1,"Landlady","F",58,"brisk","That's a balcony. That's another hundred."),
                new(1,"Landlady","F",58,"suspicious","Did that bird just take your pencil?"),
                new(0,"Birder","M",39,"resigned","He's crossing out the pet deposit.")
            };
        }

        sealed partial class AppleWild127:ShowWild127
        {
            internal override string Id=>"wild127second";
            internal override string Title=>"Best in Second Place";
            internal override Vector2 Seed=>new(866,5455);
            internal override int Reward(Prize prize,int number)=>prize switch{Prize.Answer1=>18,Prize.Answer2=>21,_=>0};
            protected override string Offer=>"{Use} Practice judging";
            protected override string Choice=>"{Use} Character   Hold {Use} Cider";
            protected override string Outcome(bool second)=>second?"Keep an eye on second place":"Find the winner behind the ribbon";
            protected override Civic124Line[] Lines=>takes;
            static readonly Civic124Line[] takes={
                new(0,"Fair judge","M",55,"urgent","I need an impartial opinion. Agree with me."),
                new(1,"Cider maker","F",34,"weary","He's been polishing that dent since breakfast."),
                new(0,"Fair judge","M",55,"instructive","Round one first. Then the one with a hip."),
                new(1,"Cider maker","F",34,"sly","That one's been around the circuit twice."),
                new(0,"Fair judge","M",55,"pompous","A clear winner. Once I cut a little window."),
                new(1,"Cider maker","F",34,"pleased","Look at that. A frame for the dent."),
                new(1,"Cider maker","F",34,"teasing","How's second looking now?"),
                new(0,"Fair judge","M",55,"awed","First looks a lot better through it.")
            };
        }

        abstract partial class ShowWild127:Civic124Story
        {
            Vector2 site;
            float bearing;
            bool surveyed,said;
            int cursor;
            protected bool Moose=>kind==59;
            protected bool Tenant=>kind==60;
            protected bool Apple=>kind==61;
            internal Vector2 Entry=>Moose?Station(-2.25f,1.8f):Tenant?Station(-1.31f,1.1f):Station(.4f,1.35f);
            internal Vector2 Peg(int i)=>Moose?(i==0?Station(0,4):Station(-3.9f,-1.5f)):
                Tenant?Station(i==0?-1.22f:1.22f,-1.03f):Station(-1.49f,1.04f);
            internal Vector2 Decision=>Moose?Station(2.25f,1.35f):Entry;
            internal float Clock=>host.events16Prop[0].speed;
            internal bool Final=>Phase is First or Second or ReplyA or ReplyB;
            internal bool Other=>Phase is Second or ReplyB;
            internal float ShowTime=>Clock+(Phase is ReplyA or ReplyB?4.6f:0);

            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep){
                if(hour<8||hour>=19.5f||weather is 2 or 3||(g.Events16Player-Seed).sqrMagnitude>310*310||
                    g.OccupiedOdd84()||!FindSite(g,4))return 0;
                float d=(g.Events16Player-site).sqrMagnitude;
                return d>=45*45&&d<=240*240&&host.Unseen42(g,site)?17:0;
            }
            internal override bool Place(Homecoming g,out Vector2 at,out float face){
                at=site;face=bearing;return surveyed;
            }
            internal bool FindSite(Homecoming g,int budget){
                host=Live;
                if(surveyed&&host.Foot42(g,site))return true;
                surveyed=false;
                for(int i=0;i<budget;i++){
                    int j=cursor++%128;
                    var hint=Seed+WorldData.Direction(j*2.4f)*(Mathf.Sqrt(j)*5);
                    if(!g.RoadNear(hint,out var road)||road.type>3||road.width>6.5f)continue;
                    var a=WorldData.Direction(road.heading);
                    var f=new Vector2(-a.y,a.x);
                    if(Vector2.Dot(Seed-road.point,f)>0)f=-f;
                    for(int sign=1;sign>=-1;sign-=2){
                        var front=f*sign;
                        var p=road.point-front*(road.width+(Moose?7.2f:4.2f)+j%4*1.43f);
                        if((p-Seed).sqrMagnitude>60*60||!host.Foot42(g,p)||!g.Civic124View(road.point,p))continue;
                        if(Moose&&!g.Routes124Woods(p-front*7)&&!g.Routes124Woods(p-front*14)&&!g.Routes124Woods(p-front*21))continue;
                        if(!Room(g,p,front))continue;
                        site=p;bearing=WorldData.Heading(front);surveyed=true;return true;
                    }
                }
                return false;
            }
            static float Ground(Homecoming g,Vector2 p)=>g.TownData.Height(p)+g.TownView.WalkLift(p);
            bool Room(Homecoming g,Vector2 p,Vector2 f){
                var r=new Vector2(-f.y,f.x);
                if(Moose&&(!g.Civic124View(p+f*4,p)||!g.Civic124View(p-r*3.9f-f*1.5f,p)))return false;
                float h=Ground(g,p),dx=(Ground(g,p+r)-Ground(g,p-r))*.5f,dz=(Ground(g,p+f)-Ground(g,p-f))*.5f;
                if(dx*dx+dz*dz>.0144f)return false;
                for(int z=-2;z<=(Moose?4:2);z++)for(int x=Moose?-4:-3;x<=(Moose?4:3);x++){
                    var v=p+f*z+r*x;
                    if(!host.Foot42(g,v)||!g.ClearPond84(v)||g.TownView.Swim21Surface(v,out _)||
                        Mathf.Abs(Ground(g,v)-h-x*dx-z*dz)>.105f+.026f*(Mathf.Abs(x)+Mathf.Abs(z)))return false;
                }
                return g.Events128Room(Moose?p+f:p,f,Moose?3:2,Moose?4.2f:2.1f);
            }

            internal override void Begin(Homecoming g,Vector2 at,float face){
                base.Begin(g,at,face);
                host.Events16PropAdd(27,at,face);
                host.events16Mark=Entry;
                host.events16Goal=Decision;
                said=false;
            }
            protected override void Cast(){
                if(Moose){
                    Actor(-2.67f,1.22f,-1,new Color(.69f,.23f,.1f));
                    Actor(2.72f,.65f,1,new Color(.15f,.27f,.34f));
                }else{
                    Actor(Tenant?-1.66f:-1.81f,.12f,0,new Color(.19f,.39f,.38f));
                    Actor(Tenant?1.72f:1.47f,Tenant?.11f:-.91f,Tenant?0:1.35f,new Color(.69f,.38f,.15f));
                }
            }
            internal override string Prompt(Homecoming g){
                if(!g.Events16Afoot&&!g.coop29Helper.HasValue)return "";
                if(!Moose&&(Phase==0||Phase==Choose)&&Vector2.Dot(g.Events16Player-At,Inward)<.55f)return "";
                if(Phase==0)return Close(g,Entry,1.55f)?Offer:"";
                if(Phase==Choose)return Close(g,Decision,1.48f)?Choice:"";
                return TaskHint(g);
            }
            internal override bool Scene128SameStation(Vector2 a,Vector2 b)=>Scene128Target(a)==Scene128Target(b);
            int Scene128Target(Vector2 p){
                if(Phase is not (2 or 3 or 4))return -1;
                if(Tenant&&Vector2.Dot(p-At,Inward)>-.51f)return -1;
                if(Phase!=2&&Clock<(Apple?1.45f:3.4f))return -1;
                float r=Tenant?1.12f:1.39f;
                if(Phase!=3&&(p-Peg(0)).sqrMagnitude<=r*r)return 0;
                if((!Apple||Phase==3)&&Phase!=4&&(p-Peg(1)).sqrMagnitude<=r*r)return 1;
                return -1;
            }
            protected override string TaskHint(Homecoming g)=>Scene128Target(g.Events16Player) switch{
                0=>Moose?"{Use} Sight peg one":Tenant?"{Use} Push the gold pin":"{Use} Roll the round apple",
                1=>Moose?"{Use} Sight peg two":Tenant?"{Use} Push the green pin":"{Use} Roll the crooked apple",
                _=>""
            };
            void Cue(int phase,Vector2 mark,string text){
                Step(phase,mark,text);
                host.events16Prop[0].speed=0;
                host.events16HoldArmed=false;
                host.events16Near="";
                said=false;
            }
            protected override void StartTask()=>Cue(1,Entry,Moose?"[Wheel squeaks] Watch the hedge":
                Tenant?"[Knocking] Watch the roof":"Watch the judge polish the dent");
            protected override void Tap(Homecoming g){
                int hit=Scene128Target(g.Events16Player);
                if(hit<0)return;
                host.events16Prop[0].kind=(byte)(27+hit);
                if(Phase==2){
                    Cue(3+hit,Peg(1-hit),Apple?"Release the crooked apple at the brass lever":
                        Moose?(hit==0?"Check peg two behind the rack":"Check peg one by the road"):
                        hit==0?"Push the green pin behind the stage":"Push the gold pin behind the stage");
                }else Cue(5,Decision,Moose?"Return to the trouser press":Tenant?"Return to the crank in front":"Watch the crooked apple, then return to the podium");
            }
            protected override void Advance(Homecoming g){
                if(Phase==1){
                    if(!said&&Elapsed>=4.1f){Say(1);said=true;}
                    if(Elapsed>=8.3f){
                        Cue(2,Peg(0),Moose?"Check both viewing pegs in either order":Tenant?"Push both branch pins in back":"Release the round apple at the red lever");
                        Say(2);
                    }
                }else if(Phase==5){
                    if(!said&&Elapsed>=4.4f){Say(3);said=true;}
                    if(Elapsed>=11.6f)Cue(Choose,Decision,Moose?"Choose a size at the press":Tenant?"Choose a layout at the crank":"Award the ribbon at the podium");
                }
            }
            internal override void Use(Homecoming g){
                int old=Phase;
                base.Use(g);
                if(old==Choose&&Phase==First)host.events16Prop[0].speed=0;
            }
            internal override void Alt(Homecoming g){
                int old=Phase;
                base.Alt(g);
                if(old==Choose&&Phase==Second)host.events16Prop[0].speed=0;
            }
            internal override void Tick(Homecoming g,float dt){
                base.Tick(g,dt);
                if(!host.events16LiveOn)return;
                if(Apple){
                    ref var maker=ref host.events16Folk[1];
                    maker.face=WorldData.Heading(Station(1.29f,0)-maker.at);
                }
                host.events16Prop[0].speed=Phase is 3 or 4?Mathf.Min(Elapsed,23):Mathf.Repeat(Phase==0?Clock+dt:Elapsed,24);
                host.events16Folk[0].act84=host.events16Folk[1].act84=(byte)Phase;
            }
            internal override void Cleared(){
                base.Cleared();
                surveyed=false;
                HideWild127();
            }
        }
    }
}
