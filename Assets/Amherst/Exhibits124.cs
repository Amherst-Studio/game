using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        static partial void Exhibits124(Quest84[] q){
            q[49-Quest84First]=new GrassExhibits124();
            q[50-Quest84First]=new IceExhibits124();
            q[51-Quest84First]=new StrideExhibits124();
        }

        // Recording sheet. Within a pair the caller always speaks first.
        static readonly (string name,string sex,int age,string mood)[] castExhibits124={
            ("Grower","F",47,"conspiratorial"),("Critic","M",52,"rapturous"),
            ("Bellhop","M",29,"ceremonious"),("Historian","F",58,"unimpressed"),
            ("Fitter","F",41,"brisk"),("Technician","M",33,"winded")
        };
        static readonly (int actor,string mood,string text)[] linesExhibits124={
            (0,"beckoning","Quick. He's about to propose to a scoop."),
            (1,"dreamy","Pistachio. I can hear the little shells opening."),
            (0,"whisper","Around back. Fourteen seconds till it's soup."),
            (1,"puzzled","There's a second flavor. Somebody just mowed it."),
            (0,"innocent","Hadley grass. You still giving asparagus a ten?"),
            (1,"chewing","Ten. Is the rest of this ballot edible?"),
            (1,"appalled","My sash has instructions for steaming."),
            (0,"proud","Our first champion who pairs well with butter."),
            (2,"calling","Going up! Puffer's Pond! Next stop, nineteen twelve!"),
            (3,"dry","The original elevator moved ice. No uniforms."),
            (2,"solemn","One passenger. No luggage. Very little time."),
            (3,"impatient","Third floor. Is anybody getting off?"),
            (3,"incredulous","Is that a bed in the icehouse?"),
            (2,"defensive","It's a studio. Heat's extra."),
            (2,"formal","Room service. Your cube, madam."),
            (3,"satisfied","Perfect. I'll take the rest of my drink outside."),
            (4,"urgent","Hold up! I need a second opinion on a toe!"),
            (5,"strained","I'm just turning around. Started Tuesday."),
            (4,"instructive","Heel first. Three toes. Save the middle one for steering."),
            (5,"hopeful","You got anything in a smaller dinosaur?"),
            (4,"delighted","Every print. And she didn't even try them on."),
            (5,"relieved","Give her my shift. I'm keeping the socks."),
            (5,"astonished","Did those boots just curtsy?"),
            (4,"pleased","Window display. Front and center. Sorry, loafers.")
        };

        abstract partial class ShowExhibits124:Quest84
        {
            internal abstract Vector2 Seed{get;}
            protected abstract Vector2 Caller{get;}
            protected abstract Vector2 Partner{get;}
            protected abstract string Offer{get;}
            protected abstract string Action{get;}
            protected abstract string Choice{get;}
            protected abstract void StartShow();
            protected abstract void Press(Homecoming g);
            protected abstract void Advance(Homecoming g,float dt);
            protected abstract void Finale(bool second);
            protected virtual Vector2 Station=>host.events16Mark;
            protected int Phase=>host.events16Phase;
            protected ref Events16Folk CallerFolk=>ref host.events16Folk[0];
            protected ref Events16Folk PartnerFolk=>ref host.events16Folk[1];
            // Picture zero stays in place. Its speed channel gives late arrivals the current beat in tenths.
            protected ref Events16Prop Stage=>ref host.events16Prop[0];
            protected float Beat=>Stage.speed;
            protected Vector2 At(float x,float z){
                var f=WorldData.Direction(Stage.face);
                return host.events16At+new Vector2(-f.y,f.x)*x+f*z;
            }
            protected static bool Near(Vector2 a,Vector2 b,float radius)=>(a-b).sqrMagnitude<=radius*radius;
            Vector2 site;
            float face;
            bool found,called,reply;
            int cursor;


            static float Ground(Homecoming g,Vector2 p)=>g.TownData.Height(p)+g.TownView.WalkLift(p);
            bool Dry(Homecoming g,Vector2 p)=>host.Foot42(g,p)&&g.ClearPond84(p)&&!g.TownView.Swim21Surface(p,out _);
            protected virtual bool Room(Homecoming g,Vector2 at,Vector2 f){
                if(!Dry(g,at)||kind==51&&g.DistrictOf(at)!=Valley.District.College)return false;
                var r=new Vector2(-f.y,f.x);
                float y=Ground(g,at),dx=(Ground(g,at+r*3)-Ground(g,at-r*3))/6;
                float dz=(Ground(g,at+f*2)-Ground(g,at-f*2))/4;
                if(Mathf.Abs(dx)>.12f||Mathf.Abs(dz)>.12f)return false;
                for(int z=-2;z<=2;z++)for(int x=-4;x<=4;x++){
                    var p=at+r*x+f*z;
                    if(!Dry(g,p)||Mathf.Abs(Ground(g,p)-y-dx*x-dz*z)>(kind is 51 or 62?.085f:.19f))return false;
                }
                return g.Events128Room(at,f,2.1f,4.15f)&&g.Events128Room(at+f*3.4f,f,1.3f,.88f);
            }
            internal bool Survey(Homecoming g,int tries){
                host=Live;
                for(int i=0;i<tries;i++){
                    if(kind==63){
                        if(!Events128Plaza(g,Seed,cursor++%512,40,out var plaza,out var front)||!Room(g,plaza,front))continue;
                        site=plaza;face=WorldData.Heading(front);found=true;return true;
                    }
                    int j=cursor++%96;
                    float a=(j/2)*2.4f;
                    var start=Seed+WorldData.Direction(a)*(j/2*1.12f);
                    if(!g.RoadNear(start,out var road))continue;
                    var t=WorldData.Direction(road.heading);
                    var f=new Vector2(-t.y,t.x);
                    if((Vector2.Dot(start-road.point,f)>0)==((j&1)==0))f=-f;
                    var p=road.point-f*(road.width+4.8f+j%3*1.35f);
                    if(!Near(p,Seed,kind==49?36:64)||kind==49&&(p.y<1658||p.y>1698)||!g.Events16Resident(p))continue;
                    var eye=g.TownData.World(road.point,1.4f);
                    var ray=g.TownData.World(p,1.45f)-eye;
                    if(g.TownView.Guns27Built(eye,ray.normalized,0,ray.magnitude)<ray.magnitude||!Room(g,p,f))continue;
                    face=WorldData.Heading(f);site=p;found=true;return true;
                }
                return false;
            }
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep){
                if(g==null||hour<8||hour>=19.5f||weather is 2 or 3||!Near(g.Events16Player,Seed,305)||g.OccupiedOdd84())return 0;
                host=Live;
                if(found&&!Dry(g,site))found=false;
                if(!found&&!Survey(g,5))return 0;
                if(!Near(g.Events16Player,site,240)||Near(g.Events16Player,site,45)||!host.Unseen42(g,site))return 0;
                return 16;
            }
            internal override bool Place(Homecoming g,out Vector2 at,out float turn){
                at=site;turn=face;return true;
            }
            internal override int Body(Homecoming g,int folk,byte role)=>g.Events16Body(12+(kind-49)*4+folk*8,castExhibits124[(kind-49)*2+folk].sex=="F");
            protected virtual string CallerName=>castExhibits124[(kind-49)*2].name;
            protected virtual void Say(int i){
                var row=linesExhibits124[(kind-49)*8+i];
                // Wait for the bellhop's full call before the historian answers.
                var clip=Voice76.Find76(row.text)?.clip;
                host.Events16Say(castExhibits124[row.actor].name,row.text,clip?Mathf.Max(4,clip.length+.12f):4);
            }
            protected void Step(int phase,Vector2 mark,string goal,byte first=0,byte second=0){
                host.events16Phase=phase;Stage.speed=0;
                host.events16Goal=host.events16Mark=mark;host.events16GoalLine=goal;
                CallerFolk.act84=first;PartnerFolk.act84=second;
                host.events16HoldArmed=false;
            }
            protected void Decide(Vector2 p,string goal){
                Step(20,p,goal,3,3);
            }
            internal override void Begin(Homecoming g,Vector2 at,float turn){
                called=reply=false;
                host.events16Limit=0;host.events16AskQ=host.events16Ask0=host.events16Ask1=host.events16Ask2="";
                host.Events16PropAdd(24,at,turn);
                host.Events16FolkAdd(20,Caller,turn,new Color(.78f,.23f,.1f));
                host.Events16FolkAdd(21,Partner,turn,new Color(.08f,.45f,.48f));
                Step(0,Caller,"",1,1);
            }
            internal override void Greet(Homecoming g){
                if(!called&&Near(g.Events16Player,Caller,21)){Say(0);called=true;}
            }
            protected virtual float Radius=>2.5f;
            protected bool Ready=>Phase==0||Phase==20||Action!=null;
            internal override bool Reach(Homecoming g)=>Ready&&(g.coop29Helper.HasValue||g.Events16Afoot)&&Near(g.Events16Player,Station,Radius);
            internal override bool HasAlt=>Phase==20;
            internal override string Prompt(Homecoming g)=>!Reach(g)?"":Phase==0?Offer:Phase==20?Choice:Action;
            internal override void Use(Homecoming g){
                if(!Reach(g))return;
                if(Phase==0){
                    host.events16Joined=true;host.events16Play=0;host.events16Limit=120;
                    if(!called){Say(0);called=true;}
                    Step(1,Caller,"Listen to the demonstration",1,1);
                    return;
                }
                if(Phase==20)Choose(false);
                else Press(g);
            }
            internal override void Alt(Homecoming g){if(Phase==20&&Reach(g))Choose(true);}
            void Choose(bool second){
                Step(second?22:21,host.events16At,Title,second?(byte)5:(byte)4,second?(byte)5:(byte)4);
                host.events16MarkOn=false;
                Finale(second);
            }
            internal override void Tick(Homecoming g,float dt){
                if(Phase==0){Greet(g);return;}
                if(host.events16Play>=120||!Near(g.Events16Player,host.events16At,28)||g.LeavesOdd84()){
                    host.Events16FailKind(g,"demonstration interrupted");return;
                }
                Stage.speed+=dt;
                if(Phase==1){
                    if(!reply&&host.events16SayLeft<=0){Say(1);reply=true;Stage.speed=0;}
                    if(reply&&Beat>=4.2f){reply=false;StartShow();}
                    return;
                }
                if(Phase>=21){
                    bool second=Phase is 22 or 24;
                    if(Phase==22&&Beat>4.25f&&kind==49){
                        PartnerFolk.goal=At(3.96f,1.75f);PartnerFolk.pace=.82f;
                    }
                    if(Phase<=22&&!reply&&Beat>=2.6f){Say(second?6:4);reply=true;}
                    if(Phase<=22&&Beat>=7&&reply){Say(second?7:5);reply=false;host.events16Phase+=2;}
                    // Helpers can already be at the next station when the demo starts.
                    if(Phase>=23&&Beat>=11.5f&&host.events16Play>=30)
                        host.Events16Finish(g,Phase==24?Prize.Answer2:Prize.Answer1,0,Id);
                    return;
                }
                if(Phase<20)Advance(g,dt);
            }
            internal override void Hit(Homecoming g,int folk,float harm)=>host.Events16FailKind(g,"hit");
            internal override void Failed(Homecoming g,string why)=>host.Events16Say(Title,"Demonstration canceled.",3);
            internal override void Cleared(){found=false;ResetArt();}
        }

        sealed partial class GrassExhibits124:ShowExhibits124
        {
            internal override string Id=>"exhibits124grass";
            internal override string Title=>"The Grass Is Cold";
            internal override int Reward(Prize prize,int number)=>prize switch{Prize.Answer1=>20,Prize.Answer2=>23,_=>0};
            internal override Vector2 Seed=>new(-362,1676);
            protected override Vector2 Caller=>At(-.62f,1.13f);
            protected override Vector2 Partner=>At(2.19f,.24f);
            float elapsed;
            Vector2 Drum=>At(-1.76f,.62f);
            protected override string Offer=>"{Use} Help with the blind tasting";
            protected override string Choice=>"{Use} Reveal flavor   Hold {Use} Lock in his ten";
            protected override string Action=>Phase switch{
                2=>"{Use} Turn the freezer crank",7=>"{Use} Serve the critic",_=>null};
            protected override void StartShow(){
                elapsed=0;
                host.Events16PropAdd(25,Drum,0);
                Step(2,Drum,"Crank the red freezer",1,1);
            }
            protected override void Press(Homecoming g){
                if(Phase==2){
                    Say(2);Step(3,Drum,"[Ratchet] Stay by the drum to catch the scoop",2,1);
                }else if(Phase==7){
                    Say(3);Step(9,Partner,"[Click] He gave it a ten. Head to the flagpole",3,2);
                }
            }
            protected override void Advance(Homecoming g,float dt){
                if(Phase==3&&Beat>=4.1f&&g.Events16Afoot&&Near(g.Events16Player,Drum,2.45f)){
                    elapsed=0;Step(4,At(-2.74f,-1.33f),"Carry the curl around the freezer",2,1);
                }
                if(Phase is >=4 and <=7){
                    elapsed+=dt;
                    ref var cup=ref host.events16Prop[1];
                    cup.at=g.Events16Player;cup.face=g.Events16Heading;cup.speed=elapsed;
                    if(elapsed>=14||!g.Events16Afoot){
                        Step(8,Drum,"The curl drooped. Return for a free refill",1,1);return;
                    }
                    if(Phase==4&&Near(g.Events16Player,host.events16Mark,1.3f))
                        Step(5,At(.53f,-1.65f),"Pass behind the striped counter",6,1);
                    else if(Phase==5&&Near(g.Events16Player,host.events16Mark,1.35f))
                        Step(6,Partner,"Bring the curl to the blindfolded critic",7,1);
                    else if(Phase==6&&Near(g.Events16Player,Partner,1.65f))
                        Step(7,Partner,"Serve the critic before it melts",7,2);
                    else if(Phase==7&&!Near(g.Events16Player,Partner,2.5f))
                        Step(6,Partner,"Bring the curl back to the critic",7,1);
                    if(elapsed>10)host.events16GoalLine=Phase==7?"Serve now! The curl is melting":
                        Phase==4?"Melting! Round the freezer":Phase==5?"Melting! Behind the counter":"Melting! Reach the critic";
                }else if(Phase==8&&Beat>=1.8f)Step(2,Drum,"Turn the freezer crank for a free refill",1,1);
                else if(Phase==9&&Beat>=4.3f)Decide(At(1.35f,.94f),"At the pole, reveal the flavor or save his score first");
            }
            protected override void Finale(bool second){
                host.events16GoalLine=second?"[Stamp] Score locked":"[Ratchet] Hadley grass!";
            }
        }

        sealed partial class IceExhibits124:ShowExhibits124
        {
            internal override string Id=>"exhibits124ice";
            internal override string Title=>"Third Floor, Frozen Goods";
            internal override int Reward(Prize prize,int number)=>prize switch{Prize.Answer1=>26,Prize.Answer2=>22,_=>0};
            internal override Vector2 Seed=>new(-390,-2850);
            protected override Vector2 Caller=>At(-3.34f,.68f);
            protected override Vector2 Partner=>At(1.79f,1.32f);
            protected override float Radius=>Phase is 4 or 20?1.38f:2.5f;
            Vector2 Brake=>At(-.88f,.83f);
            protected override string Offer=>"{Use} Take the elevator job";
            protected override string Choice=>"{Use} Icehouse   Hold {Use} Room service";
            protected override string Action=>Phase switch{
                2=>"{Use} Load the ice",4=>Catch>0?"[Bell] {Use} Brake now!":"{Use} Brake at either stripe",_=>null};
            // Each painted index has a two-second catch. The return trip cannot catch a stale tap.
            int Catch=>Beat>=2.9f&&Beat<=4.9f?1:Beat>=6.9f&&Beat<=8.9f?2:0;
            protected override void StartShow()=>Step(2,At(-2.65f,.48f),"Load the block at the low end",1,1);
            protected override void Press(Homecoming g){
                if(Phase==2){
                    Say(2);Step(3,Brake,"[Ratchet] Walk up to the red brake",2,1);
                }else if(Phase==4){
                    if(Catch==0){Return();return;}
                    Step(Catch==1?6:7,At(.6f,.58f),Catch==1?"[Bell] First catch. Follow to the fork":"[Bell] Second catch. Follow to the fork",3,2);
                    Say(3);
                }
            }
            void Return(){
                host.events16Home=At(-2.65f+3.3f*Mathf.Clamp01(Beat/10),0);
                Step(5,Brake,"[Ratchet] Missed. Wait by the brake",6,1);
            }
            protected override void Advance(Homecoming g,float dt){
                if(Phase==3&&Beat>=4.8f||Phase==5&&Beat>=4.6f)
                    Step(4,Brake,"Brake on either red stripe",2,1);
                else if(Phase==4){
                    if(Beat>=10){Return();return;}
                    host.events16GoalLine=Catch==1?"[Bell] First stripe! Brake now":Catch==2?"[Bell] Second stripe! Brake now":"Brake on either red stripe";
                }else if(Phase is 6 or 7&&Beat>=6.3f)
                    Decide(At(.6f,.58f),"Choose a chute at the top fork");
            }
            protected override void Finale(bool second){
                host.events16GoalLine=second?"[Bell] Room service":"[Bell] Icehouse";
            }
        }

        sealed partial class StrideExhibits124:ShowExhibits124
        {
            internal override string Id=>"exhibits124stride";
            internal override string Title=>"Size Twelve, Jurassic";
            internal override int Reward(Prize prize,int number)=>prize switch{Prize.Answer1=>25,Prize.Answer2=>23,_=>0};
            internal override Vector2 Seed=>new(-211,2077);
            protected override Vector2 Caller=>At(3.77f,-.71f);
            protected override Vector2 Partner=>At(-3.82f,.2f);
            Vector2 Rail=>At(0,-1.4f);
            internal Vector2 Print(int i)=>At(i-2.5f,(i&1)==0?-.4f:.4f);
            static readonly string[] instructions={
                "Walk left 1 of 6 or tap the rail","Walk right 2 of 6 or tap the rail",
                "Walk left 3 of 6 or tap the rail","Walk right 4 of 6 or tap the rail",
                "Walk left 5 of 6 or tap the rail","Walk right 6 of 6 or tap the rail"};
            protected override string Offer=>"{Use} Try the track exhibit";
            protected override string Choice=>"{Use} Wind bird   Hold {Use} Run shoes";
            bool Feed=>Phase is >=4 and <=14&&(Phase&1)==0;
            protected override Vector2 Station=>Feed?Rail:base.Station;
            protected override string Action=>Phase==2?"{Use} Release roller":Feed?"{Use} Feed one print at rail":null;
            protected override float Radius=>Feed?1.35f:2.5f;
            protected override void StartShow()=>Step(2,At(-3,0),"Release the roller by the wooden boot",1,1);
            protected override void Press(Homecoming g){
                if(Phase==2){Say(2);Step(3,Print(0),"[Ratchet] Watch the first print",2,1);}
                else if(Feed)Stamp();
            }
            void Stamp(){
                if(Phase==14){
                    Say(3);Step(15,At(3,-1.3f),"[Stamp] Six prints. Find the crank",3,2);
                }else Step(Phase+1,Print((Phase-2)/2),"[Stamp] Watch the roller",2,2);
            }
            protected override void Advance(Homecoming g,float dt){
                if(Phase==15){
                    if(Beat>=4.8f)Decide(At(3,-1.3f),"Use the crank or handles at the rail end");
                    return;
                }
                if(Phase<3)return;
                int i=(Phase-3)/2;
                if(!Feed){
                    if(Beat>=(Phase==3?4.2f:2.25f))Step(Phase+1,Print(i),instructions[i],2,1);
                    return;
                }
                if(!g.Events16Afoot)return;
                if(Near(g.Events16Player,Print(i),.52f)){Stamp();return;}
                for(int j=0;j<6;j++)if(j!=i&&Near(g.Events16Player,Print(j),.5f)){
                    PartnerFolk.act84=6;PartnerFolk.face=WorldData.Heading(Print(i)-Partner);
                    host.events16GoalLine="Wrong foot. Follow the point or tap the rail";
                    return;
                }
                PartnerFolk.act84=1;host.events16GoalLine=instructions[i];
            }
            protected override void Finale(bool second){
                host.events16GoalLine=second?"[Ratchet] Window tryouts":"[Ratchet] Watch her feet";
                if(!second){PartnerFolk.goal=At(-3.82f,-1.15f);PartnerFolk.pace=.52f;}
            }
        }
    }
}
