using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        internal Vector2 Campus124Library{
            get{
                if(!collegeMeshes[0])return Vector2.positiveInfinity;
                var p=collegeMeshes[0].bounds.center;
                return new Vector2(p.x,-p.z);
            }
        }
    }

    public sealed partial class Events16Host
    {
        // University walks don't appear in the car network. Sample the paving itself.
        static bool Events128Plaza(Homecoming g,Vector2 center,int index,float radius,out Vector2 p,out Vector2 front){
            // Cover the outer walks in the first batch instead of starting inside the library.
            index=index*149%512;
            var ray=WorldData.Direction(index*2.399963f);
            p=center+ray*(radius*Mathf.Sqrt(index/512f));
            front=default;
            if(g.TownView.Paving(p)!=2)return false;
            // Face an open approach along the walk, leaving space for passersby.
            for(int i=0;i<8;i++){
                var f=WorldData.Direction(((i+index)&7)*(Mathf.PI/4));
                var walk=p+f*4;
                if(g.TownView.Paving(walk)!=2||!g.ClearPond84(walk)||!g.Civic124View(walk,p))continue;
                front=f;return true;
            }
            return false;
        }

        static partial void Campus124(Quest84[] q){
            q[46-Quest84First]=new StampCampus124();
            q[47-Quest84First]=new HayCampus124();
            q[48-Quest84First]=new TowerCampus124();
        }

        // Recording sheet. The text is also the Voice76 lookup key on each peer.
        static readonly (string name,bool female,int age)[] castCampus124={
            ("Clerk",true,42),("Administrator",false,56),
            ("Marshal",true,35),("Living statue",false,29),
            ("Guide",false,38),("Alum",true,63)
        };
        static readonly (int speaker,string mood,string text)[][] linesCampus124={
            new (int,string,string)[]{
                (0,"urgent","Pick that up before it costs another ounce!"),
                (1,"defensive","I left a very short message."),
                (0,"flat","You breathed for eleven inches."),
                (1,"prim","I was finding a considerate way to say shut up."),
                (0,"businesslike","Return address is your pants."),
                (1,"flustered","Can you tell them I'm in a meeting?"),
                (0,"whisper","Hear that? That's the part we sent."),
                (1,"wistful","Can I get a roll of those for the office?"),
                (0,"resigned","Fine. I'll put it in lost and found."),
                (1,"recorded","Quiet, please. This is a quiet floor."),
                (0,"brisk","Other end of the desk. Print his call.")
            },
            new (int,string,string)[]{
                (2,"grand","The guest of honor is in one of these."),
                (3,"offended","I'm standing right here."),
                (2,"patient","The other guest. The one with a base."),
                (3,"dry","Look for the square. My feet do curves."),
                (3,"impressed","Oh, that's good. Who taught it to bow?"),
                (2,"proud","Loose bolt. We've decided to keep it."),
                (2,"hushed","Hold it. Hold it. Beautiful."),
                (3,"congested","I told you I can do bronze or hay fever. Pick one."),
                (2,"weary","That's a wrap. Someone water the talent."),
                (2,"delighted","That's just hay. Quite a range, though."),
                (3,"suspicious","Are those my good leaves?"),
                (2,"ceremonial","Presenting the bronze turnip of Amherst.")
            },
            new (int,string,string)[]{
                (4,"showman","Watch the roof when I add chapter six."),
                (5,"quiet","Watch his left foot."),
                (4,"solemn","This is a very sensitive scientific instrument."),
                (5,"amused","It's got your sock caught in it."),
                (4,"puzzled","Remarkable. The whole thing has stabilized."),
                (5,"deadpan","Put that dictionary down as a structural expense."),
                (4,"strained","We seem to have acquired a floor."),
                (5,"hopeful","Keep reading. I want an apartment with a view."),
                (4,"brisk","The tour will now skip the science."),
                (4,"earnest","It's a souvenir. The sinking part's a campus legend."),
                (5,"conspiratorial","Round the back. See the red lace?")
            }
        };

        abstract partial class StoryCampus124:Quest84
        {
            internal abstract Vector2 Center(Homecoming g);
            protected abstract Vector2 Entry{get;}
            protected abstract Vector2 Second{get;}
            protected abstract Vector2 Decision{get;}
            protected abstract string Hint{get;}
            protected abstract string Objective{get;}
            protected abstract void Cast();
            protected abstract void Act();
            protected abstract void Animate(StageCampus124 stage,Homecoming g);
            protected abstract string Model{get;}
            protected int Phase=>host.events16Phase;
            protected Vector2 At=>host.events16At;
            protected ref Events16Prop Rig=>ref host.events16Prop[0];
            protected float T=>Rig.speed;
            protected Vector2 Front=>WorldData.Direction(Rig.face);
            protected Vector2 Side=>new(-Front.y,Front.x);
            protected Vector2 Point(float x,float z)=>At+Side*x+Front*z;
            protected int Bale=>Rig.kind-30;
            protected bool Finale=>Phase is 5 or 6;
            protected bool Searching=>Phase is 2 or 10;
            protected bool Open=>Phase is 0 or 2 or 4 or 10;
            protected ref Events16Folk Person(int i)=>ref host.events16Folk[i];
            internal StageCampus124 stage;
            Vector2 site;
            float yaw;
            bool found,called;
            int cursor,spoken;
            string heard;
            const float Show=15;
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep){
                if(hour<8||hour>=20||weather is 2 or 3||g.OccupiedOdd84()||
                    (g.Events16Player-Center(g)).sqrMagnitude>380*380)return 0;
                host=Live;
                if(found&&!Valid(g,site,yaw))found=false;
                if(!found&&!Survey(g,24))return 0;
                float d=(g.Events16Player-site).sqrMagnitude;
                return d>=45*45&&d<=240*240&&host.Unseen42(g,site)?17:0;
            }
            internal override bool Place(Homecoming g,out Vector2 at,out float face){
                at=site;face=yaw;return found;
            }
            // Sample both verges of the public drives, keeping the approach clear from the curb.
            internal bool Survey(Homecoming g,int budget){
                host=Live;
                var center=Center(g);
                if(float.IsInfinity(center.x))return false;
                for(int k=0;k<budget;k++){
                    if(kind==48){
                        if(!Events128Plaza(g,center,cursor++%512,129,out var plaza,out var front))continue;
                        float bearing=WorldData.Heading(front);
                        if(!Valid(g,plaza,bearing))continue;
                        site=plaza;yaw=bearing;found=true;return true;
                    }
                    int n=cursor++%256;
                    var seed=center+WorldData.Direction(n*2.399963f)*(6*Mathf.Sqrt(n));
                    if(!g.RoadNear(seed,out var road)||road.type>3||road.width<1.2f)continue;
                    if((road.point-center).sqrMagnitude>130*130)continue;
                    var along=WorldData.Direction(road.heading);
                    var normal=new Vector2(-along.y,along.x);
                    for(int sign=-1;sign<=1;sign+=2){
                        var f=normal*sign;
                        for(int j=0;j<4;j++){
                            float gap=(kind==47?4.3f:2.8f)+j*1.65f;
                            var p=road.point-f*(road.width+gap);
                            float face=WorldData.Heading(f);
                            if(!Valid(g,p,face))continue;
                            site=p;yaw=face;found=true;return true;
                        }
                    }
                }
                return false;
            }
            bool Valid(Homecoming g,Vector2 p,float face){
                var town=g.TownView;
                bool lawn=kind==47;
                if(!g.Events16Resident(p)||town.Paving(p)!=(lawn?0:2)||!host.Foot42(g,p))return false;
                var f=WorldData.Direction(face);
                var r=new Vector2(-f.y,f.x);
                float height=g.TownData.Height(p)+town.WalkLift(p);
                int span=lawn?4:3;
                for(int x=-span;x<=span;x++)for(int z=lawn?-3:-2;z<=2;z++){
                    var v=p+r*x+f*z;
                    if(town.Paving(v)==1||!host.Foot42(g,v)||
                        Mathf.Abs(g.TownData.Height(v)+town.WalkLift(v)-height)>.12f+.041f*Mathf.Abs(x))return false;
                }
                if(!g.Events128Room(p,f,lawn?2.8f:2,span+.2f))return false;
                if(kind==48){
                    for(int z=3;z<=5;z++)if(!host.Foot42(g,p+f*z))return false;
                    return g.Civic124View(p+f*5,p);
                }
                // The audience in a passing car should see the whole prop.
                for(int z=3;z<=9;z++){
                    var v=p+f*z;
                    if(!g.Events16Clear(v))return false;
                    if(host.Events20OnRoad(g,v))return true;
                }
                return false;
            }
            internal sealed override void Begin(Homecoming g,Vector2 at,float face){
                called=false;heard=null;spoken=-1;
                host.events16Limit=0;
                host.Events16PropAdd((byte)(30+(kind==47?Valley.HashInt(Valley.Frame+124,3):0)),at,face);
                host.events16Home=Entry;host.events16Goal=Second;
                Cast();
                Set(0);
            }
            protected void Add(int role,float x,float z,float turn,Color tint){
                host.Events16FolkAdd((byte)(30+role),Point(x,z),Rig.face+turn,tint);
            }
            protected void Acts(byte first,byte second,float turnA=0,float turnB=0){
                Person(0).act84=first;Person(1).act84=second;
                Person(0).face=Rig.face+turnA;Person(1).face=Rig.face+turnB;
            }
            internal override int Body(Homecoming g,int folk,byte role){
                int who=(kind-46)*2+folk;
                return g.Events16Body(114+who*10,castCampus124[who].female);
            }
            internal void Say(int index){
                if(spoken==index)return;
                spoken=index;
                var row=linesCampus124[kind-46][index];
                var clip=Voice76.Find76(row.text)?.clip;
                host.Events16Say(castCampus124[row.speaker].name,row.text,clip?Mathf.Max(3.55f,clip.length):3.55f);
            }
            internal override void Greet(Homecoming g){
                if(!called&&!host.events16Joined&&(g.Events16Player-At).sqrMagnitude<22*22){
                    called=true;Say(0);
                }
            }
            protected void Set(int phase){
                host.events16Phase=phase;
                Rig.speed=0;
                host.events16Mark=phase==0?Entry:phase<=2||phase>=7?Second:Decision;
                host.events16MarkOn=!Finale;
                host.events16Near="";
                Act();
                host.events16GoalLine=Objective;
            }
            internal override bool HasAlt=>Phase==4;
            internal override bool Reach(Homecoming g){
                if(!Open)return false;
                var p=g.Events16Player;
                float depth=Vector2.Dot(p-At,Front);
                if(kind==47&&Searching)return Track(p)>=0;
                if(kind==48&&Phase!=0&&depth>-.55f)return false;
                if(kind==46&&Vector2.Dot(p-At,Side)*(Phase==0?-1:1)<.12f)return false;
                return (p-host.events16Mark).sqrMagnitude<=2.35f*2.35f;
            }
            protected int Track(Vector2 p){
                int i=Mathf.Clamp(Mathf.RoundToInt(Vector2.Dot(p-At,Side)/1.85f)+1,0,2);
                return Vector2.Dot(p-At,Front)<-.85f&&(p-Point((i-1)*1.85f,-1.76f)).sqrMagnitude<1.18f*1.18f?i:-1;
            }
            internal override string Prompt(Homecoming g)=>Reach(g)?Hint:"";
            internal override void Use(Homecoming g){
                if(!Reach(g))return;
                if(Phase==0){
                    host.events16Joined=true;host.events16Play=0;host.events16Limit=120;
                    Set(1);
                }else if(Searching){
                    int pick=kind==47?Track(g.Events16Player):Bale;
                    Set(pick==Bale?3:7+pick);
                }else if(Phase==4)Set(5);
            }
            internal override void Alt(Homecoming g){
                if(HasAlt&&Reach(g))Set(6);
            }
            internal override void Failed(Homecoming g,string why)=>Say(8);
            internal override void Ignored(Homecoming g){if(called)Say(8);}
            internal override void Hit(Homecoming g,int folk,float harm){
                if(harm>0)host.Events16FailKind(g,"campus hit");
            }
            internal override void Tick(Homecoming g,float dt){
                if(!host.events16Joined)Greet(g);
                else if(host.events16Play>=host.events16Limit){host.Events16FailKind(g,"campus timeout");return;}
                Rig.speed+=dt;
                if(Open&&T>=24)Rig.speed-=24;
                if(Phase==1&&T>=(kind==46?6.6f:7.6f))Set(2);
                else if(Phase==3&&T>=(kind==46?11.4f:7.6f))Set(4);
                else if(Phase is >=7 and <=9&&T>=4.5f)Set(10);
                else if(Finale&&T>=Show){
                    host.Events16Finish(g,Phase==5?Prize.Answer1:Prize.Answer2,0,Id);return;
                }else{
                    Act();
                    host.events16GoalLine=Objective;
                }
            }
            internal override void Draw(Homecoming g,WorldData data){
                if(Valley.Headless||g.Events16Server||host.events16PropN==0)return;
                if(host.coop29Mirror>=0)host.events16Near=host.Events16KeyTaken(g)?"":Prompt(g);
                if(host.events16SayLeft>0&&heard!=host.events16Say){
                    heard=host.events16Say;
                    var line=Voice76.Find76(heard);
                    if(line!=null){
                        // A quick interaction can advance the scene before the greeting ends.
                        Voice76.Hush76(124046);
                        int i=host.events16Who==castCampus124[(kind-46)*2].name?0:1;
                        g.RigPond84(i,out _,out var head);
                        Voice76.Play76(line,124046,3,head?head.position:data.World(Person(i).at,1.6f),follow:head);
                    }
                }
                stage??=new StageCampus124(Model);
                if(!stage.Ready())return;
                stage.Place(data.World(At,g.TownView.WalkLift(At)),Rig.face,Phase,T);
                Animate(stage,g);
            }
            internal override void Cleared(){
                stage?.Hide();Voice76.Hush76(124046);heard=null;called=false;
            }
        }

        sealed partial class StampCampus124:StoryCampus124
        {
            internal override string Id=>"campus124stamp";
            internal override string Title=>"Postage Due on Line Two";
            protected override string Model=>"stamp";
            internal override Vector2 Center(Homecoming g)=>new(-864,324);
            protected override Vector2 Entry=>Point(-1.38f,.77f);
            protected override Vector2 Second=>Point(1.35f,.8f);
            protected override Vector2 Decision=>Point(.91f,.8f);
            internal override int Reward(Prize p,int number)=>p==Prize.Answer1?18:p==Prize.Answer2?20:0;
            protected override string Hint=>Phase switch {
                0=>"{Use} Answer line two",2=>"{Use} Print the voicemail",
                _=>"{Use} Ring his pocket   Hold {Use} Mail five seconds of silence"
            };
            protected override string Objective=>Phase switch {
                0=>"Answer the ringing desk phone",
                1=>"Walk to the wheel at the other end of the desk",
                2=>"Turn the wheel to print his voicemail",
                3=>T<4?"Watch the message unroll":"That long blank stretch is one breath",
                4=>"At the slot, send back the call or just the silence",
                5=>T<3?"Returning the call":"[Ringing in his pocket]",
                _=>T<2?"[Perforator clicks]":T<3?"Quiet   5":T<4?"Quiet   4":T<5?"Quiet   3":
                    T<6?"Quiet   2":T<7?"Quiet   1":"One pause delivered"
            };
            protected override void Cast(){
                Add(0,-1.55f,-.66f,0,new Color(.16f,.51f,.56f));
                Add(1,1.12f,-.76f,-.36f,new Color(.37f,.27f,.4f));
            }
            protected override void Act(){
                Acts(Phase==0?(byte)1:Phase==6&&T>=2&&T<7?(byte)3:(byte)2,
                    Phase==5&&T>=3?(byte)4:Phase==6&&T>=2&&T<7?(byte)3:(byte)0,Phase==0?0:.66f,-.56f);
                if(Phase==1)Say(T<3?1:10);
                if(Phase==3)Say(T<3.8f?9:T<7.6f?2:3);
                if(Phase==5&&T>=2)Say(T<7?4:5);
                if(Phase==6&&T>=7)Say(T<10.4f?6:7);
            }
        }

        sealed partial class HayCampus124:StoryCampus124
        {
            internal override string Id=>"campus124hay";
            internal override string Title=>"A Very Still Parade";
            protected override string Model=>"hay";
            internal override Vector2 Center(Homecoming g)=>new(-176,2167);
            protected override Vector2 Entry=>Point(0,1.17f);
            protected override Vector2 Second=>Point(0,-1.76f);
            protected override Vector2 Decision=>Point((Bale-1)*1.85f,-1.42f);
            internal override int Reward(Prize p,int number)=>p==Prize.Answer1?25:p==Prize.Answer2?21:0;
            protected override string Hint=>Phase switch {
                0=>"{Use} Rehearse the bow",4=>"{Use} Lift hay   Hold {Use} Crown performer",_=>"{Use} Stop this dolly"
            };
            protected override string Objective=>Phase switch {
                0=>"Cue the parade from the front",
                1=>"Walk behind the three bales",
                2 or 10=>"Stop the dolly with the square print",
                3=>"Watch for leaves on the winning dolly",
                4=>"At the square, lift the hay or crown the performer",
                5=>"A bow for the guest of honor",
                6=>T<8?"A royal procession":"[Sneeze]",
                _=>"Solo bow! Try the square track next"
            };
            protected override void Cast(){
                Add(2,-3.25f,.15f,1.21f,new Color(.72f,.18f,.1f));
                Add(3,3.27f,-.12f,-1.34f,new Color(.59f,.37f,.14f));
            }
            protected override void Act(){
                Acts(Phase==6?(byte)7:(byte)2,
                    Phase==5?(byte)5:Phase==6?(byte)6:(byte)8,1.22f,-1.48f);
                if(Phase==1)Say(T<3.8f?1:2);
                if(Phase==2&&T<1)Say(3);
                if(Phase is >=7 and <=9)Say(9);
                if(Phase==3)Say(T<3.8f?10:11);
                if(Phase==5&&T>=5.5f)Say(T<9.5f?4:5);
                if(Phase==6&&T>=3)Say(T<8.5f?6:7);
            }
        }

        sealed partial class TowerCampus124:StoryCampus124
        {
            internal override string Id=>"campus124tower";
            internal override string Title=>"The Library Is Sinking";
            protected override string Model=>"tower";
            internal override Vector2 Center(Homecoming g)=>g.TownView.Campus124Library;
            protected override Vector2 Entry=>Point(-.74f,1);
            protected override Vector2 Second=>Point(.53f,-1.38f);
            protected override Vector2 Decision=>Second;
            internal override int Reward(Prize p,int number)=>p is Prize.Answer1 or Prize.Answer2?20:0;
            protected override string Hint=>Phase switch {
                0=>"{Use} Add a paperback",2=>"{Use} Tug the shoelace",
                _=>"{Use} Wedge pedal   Hold {Use} Reverse linkage"
            };
            protected override string Objective=>Phase switch {
                0=>"Add a book to the souvenir tower",
                1 or 2=>"Go behind the table and pull the red lace",
                3=>"Look under the skirt at the pedal",
                4=>"At the pedal, wedge it or reverse the linkage",
                5=>"Watch the roof under a full encyclopedia",
                _=>"Count the new floors"
            };
            protected override void Cast(){
                Add(4,1.19f,-.73f,-.65f,new Color(.25f,.47f,.56f));
                Add(5,-1.69f,-.32f,1.52f,new Color(.64f,.27f,.25f));
            }
            protected override void Act(){
                Acts(Phase==6?(byte)11:(byte)9,Phase<4?(byte)10:(byte)2,-.87f,1.44f);
                if(Phase==1)Say(T<3.8f?9:1);
                if(Phase==2&&T<1)Say(10);
                if(Phase==3)Say(T<3.8f?2:3);
                if(Finale&&T>=5.6f)Say((Phase==5?4:6)+(T>=9.6f?1:0));
            }
        }
    }
}
