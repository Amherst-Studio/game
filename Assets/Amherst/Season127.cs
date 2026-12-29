using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        static partial void Season127(Quest84[] q){
            q[53-Quest84First]=new Season127Sleigh();
            q[54-Quest84First]=new Season127Booth();
            q[55-Quest84First]=new Season127Ledger();
        }

        // Civic owns the join, helper reach, choice lock, two replies and settlement.
        abstract partial class Season127Story:Civic124Story
        {
            protected abstract string EitherEnd{get;}
            protected abstract string OneLeft{get;}
            protected abstract string Hint{get;}
            protected abstract string Reveal{get;}
            protected abstract string DecideAt{get;}
            protected abstract string Opening{get;}
            protected abstract string Model{get;}
            protected abstract float Span{get;}
            protected virtual Vector2 Entry=>Station(0,1.08f);
            internal Vector2 End(int sign)=>Station(Span*sign,kind==54?.83f:.68f);
            internal override bool Scene128SameStation(Vector2 a,Vector2 b)=>Phase!=2||
                ((a-End(-1)).sqrMagnitude<=1.25f*1.25f)==((b-End(-1)).sqrMagnitude<=1.25f*1.25f);
            protected Vector2 Center=>Station(0,kind==54?1.58f:1.07f);
            int cursor;
            bool found,explained;
            Vector2 site;
            float face;
            bool Clear(Homecoming g,Vector2 p,Vector2 forward){
                if(!host.Foot42(g,p)||kind==54&&host.Events16PlaceBand(g,p)!=2)return false;
                foreach(var lot in Homecoming.dealers124)if(lot.InRow(p,30))return false;
                foreach(var door in Shops15Places.All)if((p-door.door).sqrMagnitude<900)return false;
                var right=new Vector2(-forward.y,forward.x);
                var data=g.TownData;
                var town=g.TownView;
                float height=data.Height(p)+town.WalkLift(p);
                float dx=(data.Height(p+right)-data.Height(p-right))*.5f;
                float dz=(data.Height(p+forward)-data.Height(p-forward))*.5f;
                if(Mathf.Abs(dx)>.094f||Mathf.Abs(dz)>.094f)return false;
                for(int z=kind==54?-4:-2;z<=2;z++){
                    for(int x=-3;x<=3;x++){
                        var at=p+right*x+forward*z;
                        if(!host.Foot42(g,at)||!g.ClearPond84(at)||town.Swim21Surface(at,out _))return false;
                        if((kind==53||kind==54&&z<0)&&town.Paving(at)==2)return false;
                        if(Mathf.Abs(data.Height(at)+town.WalkLift(at)-height-dx*x-dz*z)>.145f)return false;
                    }
                }
                return g.Events128Room(kind==54?p-forward:p,forward,kind==54?3:2,3.35f);
            }

            // Cap the search at the audited boundary, including when the nearest road changes.
            internal bool FindSite(Homecoming g,int budget){
                host=Live;
                if(found&&g.Events16Resident(site)&&host.Foot42(g,site))return true;
                found=false;
                float radius=kind==53?34:kind==54?51:45;
                for(int j=0;j<budget;j++){
                    int n=(cursor+++(kind==53?4:0))%160;
                    var hint=Seed+WorldData.Direction((n/2)*2.39996f)*(radius*Mathf.Sqrt((n/2)/80f));
                    if(!g.RoadNear(hint,out var road)||road.type==0||kind==54&&road.type>2)continue;
                    var d=WorldData.Direction(road.heading);
                    var f=new Vector2(-d.y,d.x);
                    if((Vector2.Dot(Seed-road.point,f)>0)==((n&1)==0))f=-f;
                    var p=road.point-f*(road.width+5.7f+(n/2%3)*1.15f);
                    if((p-Seed).sqrMagnitude>radius*radius||!g.Events16Resident(p)||!g.Civic124View(road.point,p)||!Clear(g,p,f))continue;
                    site=p;face=WorldData.Heading(f);found=true;return true;
                }
                return false;
            }
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep){
                // The autumn map has no settled snow. Rehearse the winter show on dry ground.
                if(g==null||hour<9||hour>=18.5f||weather is 2 or 3||!Close(g,Seed,292)||
                    g.OccupiedOdd84()||!FindSite(g,4))return 0;
                return Close(g,site,240)&&!Close(g,site,45)&&host.Unseen42(g,site)?16:0;
            }
            internal override bool Place(Homecoming g,out Vector2 at,out float bearing){
                at=site;bearing=face;return found;
            }
            internal override void Begin(Homecoming g,Vector2 at,float bearing){
                explained=false;
                host.Events16PropAdd(24,at,bearing);
                base.Begin(g,at,bearing);
                host.events16AskQ=host.events16Ask0=host.events16Ask1=host.events16Ask2="";
                host.events16Mark=Entry;
            }
            protected override void StartTask()=>Step(1,Entry,Opening);
            internal override string Prompt(Homecoming g){
                if(!g.Events16Afoot&&!g.coop29Helper.HasValue)return "";
                if(Phase==0)return Close(g,Entry,1.72f)?Offer:"";
                if(Phase==Choose)return Close(g,Center,1.27f)?Choice:"";
                return TaskHint(g);
            }
            protected override string TaskHint(Homecoming g){
                if(Phase is 2 or 5&&Close(g,End(1),1.25f))return Hint;
                if(Phase is 2 or 6&&Close(g,End(-1),1.25f))return Hint;
                return "";
            }
            protected override void Tap(Homecoming g){
                if(Phase==2){
                    bool negative=Close(g,End(-1),1.25f);
                    Step(negative?3:4,End(negative?1:-1),OneLeft);
                    Say(2);
                }else if(Phase is 5 or 6){
                    // Keep the first side in the picture through the second mechanism's travel.
                    host.events16Goal=host.events16Mark;
                    Step(7,Center,Reveal);Say(3);
                }
            }
            protected override void Advance(Homecoming g){
                switch(Phase){
                    case 1 when Elapsed>=4.4f:Step(Listening,Center,Opening);Say(1);break;
                    case Listening when Elapsed>=4.4f:Step(2,Center,EitherEnd);break;
                    case 3 or 4 when Elapsed>=4.9f:Step(Phase+2,host.events16Mark,OneLeft);break;
                    case 7 when Elapsed>=9.2f:Decide(Center,DecideAt);break;
                    case 7 when !explained&&Elapsed>=4.5f:explained=true;Say(8);break;
                }
            }
            internal override void Tick(Homecoming g,float dt){
                base.Tick(g,dt);
                if(host.events16LiveOn)host.events16Prop[0].speed=host.events16Joined?Elapsed:0;
            }
            internal override void Use(Homecoming g){
                int old=Phase;
                base.Use(g);
                if(Phase!=old)host.events16Prop[0].speed=0;
            }
            internal override void Alt(Homecoming g){
                if(HasAlt&&Reach(g)){base.Alt(g);host.events16Prop[0].speed=0;}
            }
            protected void Walk(int index,Vector2 point,float speed){
                ref var f=ref host.events16Folk[index];
                f.goal=point;f.pace=(point-f.at).sqrMagnitude>.17f?speed:0;
            }
        }

        // Recording sheet in caption order. Lines 4-5 and 6-7 are alternate endings.
        sealed class Season127Sleigh:Season127Story
        {
            internal override string Id=>"season127sleigh";
            internal override string Title=>"Sleigh Carry-On";
            internal override Vector2 Seed=>new(-417,1229);
            internal override int Reward(Prize prize,int number)=>prize switch{Prize.Answer1=>16,Prize.Answer2=>19,_=>0};
            protected override string Model=>"Sledge";
            protected override float Span=>1.79f;
            protected override Vector2 Entry=>Station(2.32f,.44f);
            protected override Civic124Line[] Lines{get;}=new Civic124Line[]{
                new(0,"Captain","M",56,"urgent","Quick. How wide is a standard door?"),
                new(1,"Costumer","F",44,"flat","The pageant wanted a sleigh. I wanted a bag."),
                new(0,"Captain","M",56,"defensive","They were the same size in the catalog."),
                new(1,"Costumer","F",44,"pleased","Runners are in. Now we can carry it."),
                new(0,"Captain","M",56,"proud","One small bag. Two changes of clothes."),
                new(1,"Costumer","F",44,"dry","And an entire change of season."),
                new(1,"Costumer","F",44,"testing","How about now?"),
                new(0,"Captain","M",56,"contrite","I'll go apologize to the door."),
                new(1,"Costumer","F",44,"businesslike","You've got a handle. I've got shoulder straps.")
            };
            protected override string Offer=>"{Use} Start the dry run at the blue fan";
            protected override string Opening=>"Watch the captain lower the sleigh";
            protected override string EitherEnd=>"Open both brass catches, one at each end";
            protected override string Hint=>"{Use} Release the brass catch";
            protected override string OneLeft=>"[Click] Open the other brass catch";
            protected override string Reveal=>"Watch the runners fold in";
            protected override string DecideAt=>"Pick a disguise at the center of the rack";
            protected override string Choice=>"{Use} Suitcase   Hold {Use} Wings";
            protected override string Outcome(bool second)=>second?"[Snap] Dress rehearsal":"[Click] Carry-on luggage";
            protected override void Cast(){
                Actor(-1.05f,-.59f,-1.05f,new Color(.49f,.13f,.11f));
                Actor(2.35f,-.61f,2.4f,new Color(.12f,.27f,.5f));
            }
            protected override void Finale(Homecoming g,bool second){
                if(!second&&Phase==First&&Elapsed>2.2f)Walk(0,Station(-2.76f,-.78f),.68f);
                if(!second&&Phase==ReplyA)host.events16Folk[0].pace=0;
            }
        }

        sealed class Season127Booth:Season127Story
        {
            internal override string Id=>"season127booth";
            internal override string Title=>"Quiet on Wheels";
            internal override Vector2 Seed=>new(-847,1198);
            internal override int Reward(Prize prize,int number)=>prize switch{Prize.Answer1=>20,Prize.Answer2=>22,_=>0};
            protected override string Model=>"Booth";
            protected override float Span=>1.72f;
            protected override Civic124Line[] Lines{get;}=new Civic124Line[]{
                new(0,"Librarian","F",62,"whisper","Could you keep the cookbooks from rattling?"),
                new(1,"Roadie","M",67,"reminiscing","Northampton had a bookmobile in the sixties. I had a van."),
                new(0,"Librarian","F",62,"dry","We both did two shows a day."),
                new(1,"Roadie","M",67,"reverent","That's a reading room. Listen to the quiet."),
                new(1,"Roadie","M",67,"awed","That was one page?"),
                new(0,"Librarian","F",62,"deadpan","Paperback. Hardcovers are outdoor venues only."),
                new(0,"Librarian","F",62,"dismayed","Oh. My lunch was due at noon."),
                new(1,"Roadie","M",67,"gentle","You can renew a sandwich once."),
                new(1,"Roadie","M",67,"conspiratorial","Want to hear a page turn? Or try the returns?")
            };
            protected override string Offer=>"{Use} Unlock the bookmobile shelf";
            protected override string Opening=>"Stand clear of the sliding bookcase";
            protected override string EitherEnd=>"Secure both shelf ends beside the van";
            protected override string Hint=>"{Use} Latch this shelf end";
            protected override string OneLeft=>"[Clack] Latch the other end of the shelf";
            protected override string Reveal=>"Check the listening booth";
            protected override string DecideAt=>"Aim the horn from the middle of the booth";
            protected override string Choice=>"{Use} Inside   Hold {Use} Return slot";
            protected override string Outcome(bool second)=>second?"[Paper unrolls] Overdue":"[A page thunders] Encore";
            protected override void Cast(){
                host.Events20CarAdd(Cars18.Van,4,Station(0,-2.13f),host.events16Prop[0].face+Mathf.PI*.5f,true);
                Actor(2.32f,.38f,1,new Color(.12f,.43f,.39f));
                Actor(-2.18f,.35f,-1,new Color(.28f,.19f,.15f));
            }
        }

        sealed class Season127Ledger:Season127Story
        {
            internal override string Id=>"season127ledger";
            internal override string Title=>"A Seat at the Table";
            internal override Vector2 Seed=>new(-330,1820);
            internal override int Reward(Prize prize,int number)=>prize switch{Prize.Answer1=>26,Prize.Answer2=>24,_=>0};
            protected override string Model=>"Ledger";
            protected override float Span=>1.56f;
            protected override Civic124Line[] Lines{get;}=new Civic124Line[]{
                new(0,"Presenter","M",48,"projecting","Can the back row see my good side?"),
                new(1,"Carpenter","F",53,"measured","1786. Farmers here faced losing land over debt."),
                new(1,"Carpenter","F",53,"earnest","They asked for relief. They wanted a say."),
                new(0,"Presenter","M",48,"self-satisfied","The pointer measures the space I need for my remarks."),
                new(0,"Presenter","M",48,"hushed","From here I can see everybody's face."),
                new(1,"Carpenter","F",53,"warm","Good. Now talk to them."),
                new(0,"Presenter","M",48,"wounded","My lectern has a handle?"),
                new(1,"Carpenter","F",53,"dry","And a much shorter speech. Milk or sugar?"),
                new(1,"Carpenter","F",53,"unimpressed","You've used up half the county on your introduction.")
            };
            protected override string Offer=>"{Use} Open the farm accounts";
            protected override string Opening=>"Look through the 1786 accounts";
            protected override string EitherEnd=>"Set both outside stools on the brass circles";
            protected override string Hint=>"{Use} Fit the stool";
            protected override string OneLeft=>"[Knock] Fit the other outside stool";
            protected override string Reveal=>"Watch the lectern pointer";
            protected override string DecideAt=>"Make room at the center of the exhibit";
            protected override string Choice=>"{Use} Lower bench   Hold {Use} Flip ledger";
            protected override string Outcome(bool second)=>second?"[Wheels roll] Tea service":"[Clunk] A shorter address";
            protected override void Cast(){
                Actor(-1.45f,-1.23f,-.5f,new Color(.21f,.21f,.32f));
                Actor(1.47f,-1.25f,.55f,new Color(.58f,.33f,.15f));
            }
            protected override void Finale(Homecoming g,bool second){
                if(!second&&Phase==First)Walk(0,Station(0,-1.22f),.95f);
                if(second&&Phase==Second&&Elapsed>1.25f)Walk(1,Station(3.32f,-1.26f),.55f);
                if(second&&Phase==ReplyB)host.events16Folk[1].pace=0;
            }
        }
    }
}
