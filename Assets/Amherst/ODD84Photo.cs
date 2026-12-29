using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool FramedOdd84(){
            var man=PerformerOdd84(1,-1);
            if(!Valley.Cam||man==null||!man.body.gameObject.activeInHierarchy)return false;
            var chest=man.spine.position;
            var p=Valley.Cam.WorldToViewportPoint(chest);
            return p.z>0&&Mathf.Abs(p.x-.5f)<.21f&&Mathf.Abs(p.y-.5f)<.26f&&!Cover42(chest);
        }
        internal void MissedOdd84()=>Tell("Center him in the picture with a clear view.",3);
        internal void SnapOdd84(){
            if(!cleanFrame)StartCoroutine(Postcard());
        }
    }

    public sealed partial class Events16Host
    {
        internal int FrameOdd84=>events16LiveOn&&events16Kind==37&&events16Phase is >=1 and <=3?events16Phase:0;
        internal bool ReadyOdd84(Homecoming g,int frame)=>
            frame==FrameOdd84&&g.FramedOdd84()&&((PhotoOdd84)Now84).Ready(g);

        // Only a saved picture can advance the quest.
        internal void ExposureOdd84(Homecoming g){
            if(coop29Mirror>=0)g.Coop29Assist(coop29Mirror,0,2);
            else ((PhotoOdd84)Now84).Print(g);
        }

        sealed class PhotoOdd84:Quest84
        {
            // Stay on the continuous west sidewalk across from Spring Street.
            internal static readonly Vector2 Start=new(-409.25f,1700);
            static readonly Vector2 Studio=new(Start.x,1617);
            static readonly string[] Shots={"0/3   Leaving","1/3   Halfway","2/3   Dance lesson"};
            static readonly string[] Clock=Clocks();
            static string[] Clocks(){
                var a=new string[181*3];
                for(int i=0;i<a.Length;i++)a[i]=Shots[i/181]+"   {Use} Photo   "+i%181+" s";
                return a;
            }
            internal override string Id=>"photo";
            internal override string Title=>"Sweaty Tuesdays";
            internal override int Weight(Homecoming g,int band,float hour,int weather,int rep)=>
                g!=null&&hour>=8&&hour<19&&(g.Events16Player-Start).sqrMagnitude<225*225?15:0;
            internal override bool Place(Homecoming g,out Vector2 at,out float face){
                at=Start;face=WorldData.Heading(Vector2.up);return true;
            }
            internal override int Body(Homecoming g,int folk,byte role)=>g.Events16Body(746+folk*8,folk==0);
            float end,seen,beat;
            int pick;
            bool greeted,explained;
            static readonly string[] BackOff=ClockOdd84("Back off! Stay 8 to 32 m away",180);
            static readonly string[] Hidden=ClockOdd84("Get behind him! Stay out of sight",180);
            static readonly string[] GetCloser=ClockOdd84("Close in to 32 m",180);
            static readonly string[] Halfway=ClockOdd84("Follow to halfway   Stay 8 to 32 m back",180);
            static readonly string[] Lesson=ClockOdd84("Follow him to class   Stay back",180);
            internal override void Begin(Homecoming g,Vector2 at,float face){
                end=seen=beat=0;pick=-1;greeted=explained=false;
                host.Events16FolkAdd(0,at,face,new Color(.55f,.19f,.23f));
                host.Events16FolkAdd(1,at+Vector2.down*13,WorldData.Heading(Vector2.down),new Color(.2f,.35f,.56f));
                host.Events16FolkAdd(2,Studio,face,new Color(.35f,.27f,.17f));
                host.events16GoalLine="Talk to the woman across from the common";
            }
            internal override void Greet(Homecoming g){
                if(greeted||(g.Events16Player-Start).sqrMagnitude>400)return;
                greeted=true;host.SayOdd84(373,0);
            }
            internal override bool HasAlt=>false;
            internal override bool Reach(Homecoming g)=>host.events16Phase switch{
                0 or 4=>(g.Events16Player-Start).sqrMagnitude<36,
                1 or 2 or 3=>true,
                _=>false
            };
            internal override string Prompt(Homecoming g)=>host.events16Phase switch{
                0=>Reach(g)?"{Use} Tail her husband   $200":"Get closer to the woman",
                4=>Reach(g)?"{Use} Show her the pictures":"Go back to the woman",
                _=>host.events16GoalLine
            };
            internal override void Use(Homecoming g){
                if(!Reach(g))return;
                switch(host.events16Phase){
                    case 0:
                        host.events16Joined=true;host.events16Phase=1;
                        break;
                    case 4:
                        host.events16Phase=5;
                        host.Ask84("What did he do?","Dance lessons","Sell proof   $300","Lie about a family");
                        host.events16GoalLine="";
                        break;
                    default:
                        if(!g.coop29Helper.HasValue)g.SnapOdd84();
                        break;
                }
            }
            bool InSight(Homecoming g){
                ref var man=ref host.events16Folk[1];
                Vector2 to=g.Events16Player-man.at;
                // During the lesson his attention is on his partner.
                if(man.act84!=0||to.sqrMagnitude>22*22||Vector2.Dot(to.normalized,WorldData.Direction(man.face))<.55f)return false;
                for(int i=1;i<8;i++)if(g.Events16Indoors(man.at+to*(i*.125f)))return false;
                return true;
            }
            internal bool Ready(Homecoming g){
                ref var man=ref host.events16Folk[1];
                float d=(g.Events16Player-man.at).sqrMagnitude;
                if(d<64||d>32*32||InSight(g))return false;
                int stage=host.events16Phase;
                return stage==1||stage==2&&man.at.y<=1657||stage==3&&man.act84==1;
            }
            internal void Print(Homecoming g){
                if(!Ready(g))return;
                if(++host.events16Phase==4){
                    host.events16Mark=host.events16Goal=Start;
                    host.events16GoalLine="3/3   Go back to the woman";
                }
            }
            internal override void Answer(Homecoming g,int choice){
                if(host.events16Phase!=5||choice<0||choice>2)return;
                host.events16GoalLine=choice==0?"Told the truth   +$200":choice==1?"Sold the proof   +$300":"Lied   +$75";
                pick=choice;host.events16Phase=6;end=host.events16Play+5;
                host.SayOdd84(373,2+choice);
            }
            internal override int Reward(Prize prize,int number)=>prize switch{
                Prize.Complete=>200,Prize.Keep=>300,Prize.Blame=>75,_=>0
            };
            internal override void Hit(Homecoming g,int folk,float harm)=>host.Events16FailKind(g,"assault");
            internal override void Failed(Homecoming g,string why){
                host.SayOdd84(373,5);g.FailedOdd84();
            }
            internal override void Tick(Homecoming g,float dt){
                int phase=host.events16Phase;
                if(phase==0){Greet(g);return;}
                if(phase==5)return;
                if(phase<4&&!explained&&host.events16SayLeft<=0){explained=true;host.SayOdd84(373,1);}
                if(phase==6){
                    if(host.events16Play>=end)host.Events16Finish(g,pick==0?Prize.Complete:pick==1?Prize.Keep:Prize.Blame,pick==0?2:-2,Title);
                    return;
                }
                ref var man=ref host.events16Folk[1];
                ref var coach=ref host.events16Folk[2];
                if(phase<4){
                    float gap=(g.Events16Player-man.at).sqrMagnitude;
                    bool exposed=InSight(g);
                    seen=gap<64||exposed?seen+dt:Mathf.Max(0,seen-2*dt);
                    if(seen>1.3f||host.events16Play>=180||gap>70*70){host.Events16FailKind(g,"lost");return;}
                    host.events16Mark=host.events16Goal=man.at;
                    int left=Mathf.CeilToInt(180-host.events16Play);
                    host.events16GoalLine=gap<64?BackOff[left]:exposed?Hidden[left]:gap>32*32?GetCloser[left]:
                        phase==2&&man.at.y>1657?Halfway[left]:phase==3&&man.act84==0?Lesson[left]:Clock[(phase-1)*181+left];
                }
                if(man.act84==0){
                    var target=phase==1?new Vector2(Start.x,1673):phase==2?new Vector2(Start.x,1639):Studio+Vector2.up*1.45f;
                    man.goal=target;man.pace=(target-man.at).sqrMagnitude>.25f?1.28f:0;
                    if(phase!=3||man.pace>0)return;
                    man.act84=coach.act84=1;host.SayOdd84(377,0);
                }
                // The ordinary gait supplies the footwork. Face the partner as the box closes.
                man.face=WorldData.Heading(coach.at-man.at);
                coach.face=WorldData.Heading(man.at-coach.at);
                beat+=dt;
                var offset=Vector2.right*(Mathf.Sin(beat*2)*.57f)+Vector2.up*(Mathf.Sin(beat*4)*.22f);
                // Both steps must clear the ground before either partner advances.
                if(!host.Foot42(g,Studio+offset)||!host.Foot42(g,Studio+offset+Vector2.up*1.45f)){
                    coach.pace=man.pace=0;return;
                }
                coach.goal=Studio+offset;man.goal=coach.goal+Vector2.up*1.45f;
                coach.pace=man.pace=1.1f;
            }
        }
    }
}
