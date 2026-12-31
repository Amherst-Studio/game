using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        static partial void Valley127(Quest84[] q){
            q[56-Quest84First]=new RidgeValley127();
            q[57-Quest84First]=new InspectorValley127();
            q[58-Quest84First]=new TomValley127();
        }

        // Recording sheet. Voice76 matches the exact line.
        static readonly (string name,string sex,int age)[] castValley127={
            ("Boots","F",59),("Scarf","M",61),("Gardener","F",46),
            ("Adjuster","M",54),("Dresser","F",32),("Salesman","M",43)
        };
        static readonly (int who,string mood,string text)[][] linesValley127={
            new (int,string,string)[]{
                (0,"calling","Mountain Day! The college just called off gravity!"),
                (1,"sleepy","That bell used to get me out of chemistry."),
                (0,"proud","Got the Notch down to a carry-on."),
                (1,"coaching","Thumb on the hamper leaf. Find its twin."),
                (0,"pleased","There's the whole valley. How are your knees?"),
                (1,"relieved","First summit. Coffee's still hot."),
                (1,"amazed","One apple hauled both flags up there."),
                (0,"dry","Good. Next year we send it in our place."),
                (1,"kind","No thumb. That's the one we took notes on."),
                (0,"amused","There's lunch. Send something back for the view."),
                (1,"resigned","Back in the hamper, everybody.")
            },
            new (int,string,string)[]{
                (2,"calling","Anybody here insured against a left hook?"),
                (3,"confident","Eleven out of ten. Can't touch it."),
                (2,"patient","You measured him with his elbow bent."),
                (3,"quietly","I may have to redraw the yard."),
                (2,"delighted","He's taken up birding."),
                (3,"matter of fact","Those binoculars are a separate deductible."),
                (3,"offended","Zero? I paid good money for this chair."),
                (2,"dry","Keep the receipt. It's folding itself."),
                (2,"brisk","Crank that empty feeder down."),
                (3,"hopeful","Could you put my score up there instead?"),
                (2,"dry","I'll put him back in the shed.")
            },
            new (int,string,string)[]{
                (4,"calling","Two show-offs, one window. Crank's out back."),
                (5,"grand","One of us has dressed this window for sixteen years."),
                (4,"conspiratorial","He's posing at the glass. Try both samples."),
                (5,"hurt","I thought he came in for the ties."),
                (4,"relieved","There he goes. You can drop the pose."),
                (5,"wistful","At least he stayed for both fittings."),
                (5,"triumphant","One lap. For the people in the parking lot."),
                (4,"flat","That's your car, Tom. Those are the headrests."),
                (4,"encouraging","Half a rival left. Pull the other one."),
                (4,"soft","There. Now pick a finish before he turns around."),
                (4,"tired","Fine. The window gets a lunch break.")
            }
        };

        abstract partial class ShowValley127:Quest84
        {
            internal abstract Vector2 Seed{get;}
            protected abstract string Model{get;}
            protected abstract Vector2 Entry{get;}
            protected abstract string Offer{get;}
            protected abstract string Choice{get;}
            protected abstract string EndA{get;}
            protected abstract string EndB{get;}
            protected abstract void SetUp();
            protected abstract void Play(Homecoming g);
            protected abstract void Tap(Homecoming g);
            protected abstract void Animate(Homecoming g);
            protected virtual string Task=>null;
            protected virtual bool SideOK(Vector2 p)=>Vector2.Dot(p-Origin,F)>.44f;
            internal override bool Scene128SameStation(Vector2 a,Vector2 b)=>
                !(kind==56&&Phase==4||kind==58&&Phase==2)||(Vector2.Dot(a-Origin,R)<0)==(Vector2.Dot(b-Origin,R)<0);
            protected const int Pick=20,A=21,B=22;
            protected int Phase=>host.events16Phase;
            protected bool End=>Phase==A||Phase==B;
            protected float T=>host.Campus124Clock;
            protected Vector2 Origin=>host.events16At;
            protected float Yaw=>host.events16Prop[0].face;
            protected Vector2 F=>WorldData.Direction(Yaw);
            protected Vector2 R=>new(-F.y,F.x);
            protected Vector2 At(float x,float z)=>Origin+R*x+F*z;
            protected ref Events16Folk Actor(int i)=>ref host.events16Folk[i];
            protected float Ease(float from,float to)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,T));
            Vector2 site;
            float face;
            int cursor,lastLine;
            bool found,called;

            // Stay in the measured clearing even when a parked car blocks its center.
            internal bool Survey(Homecoming g,int budget){
                host=Live;
                for(int i=0;i<budget;i++){
                    int n=cursor++%48;
                    if(!g.RoadNear(Seed+WorldData.Direction(n*2.4f)*(.26f*n),out var road))continue;
                    var along=WorldData.Direction(road.heading);
                    var f=new Vector2(-along.y,along.x);
                    if(Vector2.Dot(road.point-Seed,f)<0)f=-f;
                    var p=road.point-f*(road.width+5.6f+((n+1)%3-1)*.94f);
                    if((p-Seed).sqrMagnitude>144||!Clear(g,p,f)||!g.Civic124View(road.point,p))continue;
                    found=true;site=p;face=WorldData.Heading(f);return true;
                }
                return false;
            }
            bool Clear(Homecoming g,Vector2 p,Vector2 f){
                if(!g.Events16Resident(p)||!host.Foot42(g,p))return false;
                if(kind==57&&host.Events16PlaceBand(g,p)!=2||kind==58&&g.DistrictOf(p)!=Valley.District.Commercial)return false;
                if(kind!=58){
                    bool woods=false;
                    for(int i=5;i<=23&&!woods;i+=2)woods=g.Routes124Woods(p-f*i);
                    if(!woods)return false;
                }
                var r=new Vector2(-f.y,f.x);
                float h=g.TownData.Height(p)+g.TownView.WalkLift(p);
                for(int x=-4;x<=4;x++)for(int z=-2;z<=2;z++){
                    var v=p+r*x+f*z;
                    if(!host.Foot42(g,v)||!g.ClearPond84(v)||g.TownView.Swim21Surface(v,out _)||
                        Mathf.Abs(g.TownData.Height(v)+g.TownView.WalkLift(v)-h)>.13f+.025f*Mathf.Abs(x))return false;
                }
                return g.Events128Room(p,f,2,4.15f);
            }
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep){
                if(g==null||!Live||hour<8||hour>=19.5f||weather is 2 or 3||
                    (g.Events16Player-Seed).sqrMagnitude>252*252||g.OccupiedOdd84())return 0;
                host=Live;
                if(found&&!Clear(g,site,WorldData.Direction(face)))found=false;
                if(!found&&!Survey(g,3))return 0;
                float d=(site-g.Events16Player).sqrMagnitude;
                return d>=45*45&&d<=240*240&&host.Unseen42(g,site)?17:0;
            }
            internal override bool Place(Homecoming g,out Vector2 at,out float turn){
                at=site;turn=face;return found;
            }
            internal override int Body(Homecoming g,int folk,byte role)=>
                g.Events16Body(178+kind*6+folk*12,castValley127[(kind-56)*2+folk].sex=="F");
            protected void Add(float x,float z,float turn,Color tint)=>
                host.Events16FolkAdd((byte)(14+host.events16FolkN),At(x,z),Yaw+turn,tint);
            protected void Say(int i){
                if(lastLine==i)return;
                lastLine=i;
                var line=linesValley127[kind-56][i];
                host.Events16Say(castValley127[line.who].name,line.text,3.65f);
            }
            protected void Step(int next,Vector2 point,string goal,byte left=0,byte right=0){
                host.events16Phase=next;host.events16Prop[0].speed=0;
                host.events16Goal=host.events16Mark=point;host.events16MarkOn=!End;
                host.events16Near="";host.events16GoalLine=goal;host.events16HoldArmed=false;
                Actor(0).act84=left;Actor(1).act84=right;
            }
            internal override void Begin(Homecoming g,Vector2 at,float turn){
                lastLine=-1;called=false;host.events16Limit=0;
                host.events16AskQ=host.events16Ask0=host.events16Ask1=host.events16Ask2="";
                host.Events16PropAdd(27,at,turn);
                host.events16Home=Entry;
                SetUp();
                Step(0,Entry,"",1,2);
            }
            internal override void Greet(Homecoming g){
                if(!called&&Phase==0&&(g.Events16Player-Origin).sqrMagnitude<26*26){called=true;Say(0);}
            }
            internal override bool HasAlt=>Phase==Pick;
            protected virtual bool InRange(Vector2 p)=>(p-host.events16Mark).sqrMagnitude<=1.65f*1.65f;
            internal override bool Reach(Homecoming g){
                if(Phase!=0&&Phase!=Pick&&Task==null||!g.coop29Helper.HasValue&&!g.Events16Afoot)return false;
                var p=g.Events16Player;
                return SideOK(p)&&InRange(p);
            }
            internal override string Prompt(Homecoming g)=>!Reach(g)?"":Phase==0?Offer:Phase==Pick?Choice:Task;
            internal override void Use(Homecoming g){
                if(!Reach(g))return;
                if(Phase==0){
                    host.events16Joined=true;host.events16Play=0;host.events16Limit=120;
                    if(!called)Say(0);
                    Step(1,Entry,kind==56?"[Bell rings] Watch the ridge unfold":kind==57?"Watch the elbow on the stand":"[Blind clicks] Watch the two tails",3,2);
                }else if(Phase==Pick)Step(A,Origin,EndA,4,5);
                else Tap(g);
            }
            internal override void Alt(Homecoming g){
                if(HasAlt&&Reach(g))Step(B,Origin,EndB,6,7);
            }
            internal override void Failed(Homecoming g,string why)=>Say(10);
            internal override void Ignored(Homecoming g){if(called)Say(10);}
            internal override void Hit(Homecoming g,int folk,float harm){
                if(harm>0)host.Events16FailKind(g,"show stopped");
            }
            internal override void Tick(Homecoming g,float dt){
                if(Phase==0)Greet(g);
                else if(host.events16Play>=120||g.LeavesOdd84()||(g.Events16Player-Origin).sqrMagnitude>32*32){
                    host.Events16FailKind(g,"left demonstration");return;
                }
                host.events16Prop[0].speed+=dt;
                // The picture carries seconds in tenths on one byte.
                if(Phase==0||Task!=null||Phase==Pick){
                    if(T>=24)host.events16Prop[0].speed-=24;
                }
                if(Phase==1&&T>=3.8f)Say(T<7.7f?1:2);
                if(End){
                    if(T>=14.6f){host.Events16Finish(g,Phase==A?Prize.Answer1:Prize.Answer2,0,Id);return;}
                    if(T>=5.3f)Say((Phase==A?4:6)+(T>=9.6f?1:0));
                }
                Play(g);
            }
        }

        sealed partial class RidgeValley127:ShowValley127
        {
            internal override string Id=>"valley127ridge";
            internal override string Title=>"Mountain Day in Miniature";
            internal override Vector2 Seed=>new(429.38f,3712.87f);
            protected override string Model=>"Ridge";
            protected override Vector2 Entry=>At(-2.12f,1.17f);
            internal override int Reward(Prize p,int number)=>p==Prize.Answer1?22:p==Prize.Answer2?24:0;
            protected override string Offer=>"{Use} Ring the bell";
            protected override string Task=>Phase==4?"{Use} Pick this leaf":null;
            protected override string Choice=>"{Use} Send leaf   Hold {Use} Send apple";
            protected override string EndA=>"The valley unfolds at the picnic end";
            protected override string EndB=>"Watch the apple haul up both flags";
            protected override void SetUp(){
                Add(-1.2f,-.96f,.18f,new Color(.68f,.24f,.11f));
                Add(1.2f,-.96f,-.21f,new Color(.19f,.43f,.36f));
            }
            protected override bool InRange(Vector2 p)=>Phase==4?
                (p-At(-.98f,1.14f)).sqrMagnitude<1.25f||(p-At(1.77f,1.14f)).sqrMagnitude<1.25f:base.InRange(p);
            protected override void Tap(Homecoming g){
                if(Vector2.Dot(g.Events16Player-Origin,R)<0){
                    Step(5,At(-.98f,1.14f),"No thumb. Try the far brass button",3,2);Say(8);
                }else{
                    Step(6,At(1.77f,1.14f),"[Cable rattles] Catch the picnic basket",3,3);Say(9);
                }
            }
            void Match()=>Step(4,At(.4f,1.15f),"Match the hamper leaf at either brass button",3,3);
            protected override void Play(Homecoming g){
                if(Phase==A){Actor(0).face=Yaw+.18f;Actor(1).face=Yaw-.21f;}
                if(Phase==1&&T>=11.6f){
                    Step(2,At(-.65f,1.78f),"Walk the bend in front of the ridge",3,2);Say(3);
                }else if(Phase is 2 or 3&&!g.coop29Helper.HasValue&&g.Events16Afoot&&SideOK(g.Events16Player)&&
                    (g.Events16Player-host.events16Mark).sqrMagnitude<1.04f){
                    if(Phase==2)Step(3,At(.93f,1.53f),"Follow the bend to the second overlook",3,3);
                    else Match();
                }else if(Phase==5&&T>=4)Match();
                else if(Phase==6&&T>=7)Step(Pick,At(1.77f,1.14f),"At the basket, send the leaf or the apple",3,2);
            }
        }

        sealed partial class InspectorValley127:ShowValley127
        {
            internal override string Id=>"valley127inspect";
            internal override string Title=>"The Feeder Inspector";
            internal override Vector2 Seed=>new(486.59f,-2044.05f);
            protected override string Model=>"Inspector";
            protected override Vector2 Entry=>At(-1.34f,1.1f);
            internal override int Reward(Prize p,int number)=>p==Prize.Answer1?17:p==Prize.Answer2?19:0;
            protected override string Offer=>"{Use} Replay the reach";
            protected override string Task=>Phase==2?"{Use} Lower feeder":null;
            protected override string Choice=>"{Use} Hoist bird   Hold {Use} Hoist score";
            protected override string EndA=>"The inspector takes a closer look";
            protected override string EndB=>"The inspector revises the score";
            protected override void SetUp(){
                Add(-2.2f,-.17f,.81f,new Color(.24f,.47f,.25f));
                Add(2.35f,0,-.32f,new Color(.38f,.31f,.21f));
            }
            protected override bool SideOK(Vector2 p)=>base.SideOK(p)&&Vector2.Dot(p-Origin,R)*(Phase==0?-1:1)>.18f;
            protected override void Tap(Homecoming g){
                Step(3,At(1.28f,1.1f),"[Winch clicks] Let the empty feeder down",3,2);Say(8);
            }
            protected override void Play(Homecoming g){
                Actor(1).face=Yaw-.32f;
                if(Phase==1&&T>=11.6f){
                    Step(2,At(1.28f,1.1f),"Use the red crank to lower the empty feeder",3,2);Say(3);
                }else if(Phase==3){
                    if(T>=4)Say(9);
                    if(T>=8)Step(Pick,At(1.28f,1.1f),"At the crank, raise the wooden bird or the score",3,2);
                }
            }
        }

        sealed partial class TomValley127:ShowValley127
        {
            internal override string Id=>"valley127tom";
            internal override string Title=>"The Other Tom";
            internal override Vector2 Seed=>new(-2852.76f,3642.43f);
            protected override string Model=>"Tom";
            protected override Vector2 Entry=>At(0,-1.04f);
            internal override int Reward(Prize p,int number)=>p==Prize.Answer1?20:p==Prize.Answer2?22:0;
            protected override string Offer=>"{Use} Turn blind crank";
            protected override string Task=>Phase==2||Phase==4?"{Use} Pull swatch":null;
            protected override string Choice=>"{Use} Matte   Hold {Use} Pleats";
            protected override string EndA=>"Come around front for a private showing";
            protected override string EndB=>"Step around front for Tom's victory lap";
            protected override void SetUp(){
                Add(-2.54f,-.16f,.54f,new Color(.63f,.24f,.22f));
                Add(2.44f,.55f,-.47f,new Color(.15f,.24f,.32f));
            }
            protected override bool SideOK(Vector2 p)=>Vector2.Dot(p-Origin,F)<-.42f&&
                (Phase is not (2 or 4)||Mathf.Abs(Vector2.Dot(p-Origin,R))>1.03f);
            protected override bool InRange(Vector2 p)=>Phase==2?
                Mathf.Abs(Mathf.Abs(Vector2.Dot(p-Origin,R))-1.81f)<1&&Vector2.Dot(p-Origin,F)>-2.17f:base.InRange(p);
            protected override void Tap(Homecoming g){
                if(Phase==2){
                    bool left=Vector2.Dot(g.Events16Player-Origin,R)<0;
                    host.events16Prop[0].kind=left?(byte)28:(byte)29;
                    Step(3,At(left?1.81f:-1.81f,-1),"[Fabric slides] Go to the other handle",3,2);Say(3);
                }else Step(5,Entry,"Watch the model fold its tail",3,3);
            }
            protected override void Play(Homecoming g){
                if(Phase==1&&T>=11.6f)Step(2,Entry,"Behind the display, pull either red handle",3,2);
                else if(Phase==3&&T>=4.1f){
                    Step(4,host.events16Mark,"Pull the opposite swatch behind the display",3,2);Say(8);
                }else if(Phase==5&&T>=5.6f){
                    Step(Pick,Entry,"At the rear crank, choose matte or pleats",3,3);Say(9);
                }else if(Phase==B){
                    ref var tom=ref Actor(1);
                    float a=2*Mathf.PI*Mathf.SmoothStep(0,1,(T-3.5f)/8.6f);
                    tom.goal=At(.91f+1.11f*Mathf.Sin(a),.92f+.48f*(1-Mathf.Cos(a)));
                    tom.pace=T<12.8f?1.27f:0;
                    if((T<3.5f&&(tom.goal-tom.at).sqrMagnitude<.04f)||T>=12.8f){
                        tom.pace=0;tom.face=Yaw;
                    }
                }else if(Phase==A){
                    ref var tom=ref Actor(1);
                    tom.goal=At(.32f,.94f);
                    tom.pace=(tom.goal-tom.at).sqrMagnitude>.04f?1.06f:0;
                    if(tom.pace==0)tom.face=Yaw-2.36f;
                }
            }
        }
    }
}
