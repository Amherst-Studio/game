using System;
using UnityEngine;
using UnityEngine.UIElements;

// Factions28: the warning page (UI/Resources/Factions28Hud.uxml and .uss), spoken lines (drawn by Talk22's bubble),
// the prompts GREET or PAY and INSULT, and the yards on the three maps. Words are built when they change. Nothing
// flashes and the camera never moves.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        UIDocument factions28Screen;
        VisualElement factions28Root,factions28Warning,factions28Arrow;
        Label factions28Clock,factions28Way,factions28AskLine;
        bool factions28HudMissing,factions28HudBroken,factions28Offering;
        int factions28ClockShown=-1,factions28WayShown=-1,factions28AskShown=int.MinValue,factions28DownFrom=-1;
        float factions28Turn=999,factions28DownSince;
        string factions28Said;
        int factions28SaidBy=-1;
        float factions28SaidAt,factions28SaidFor;

        void Factions28HudStart(){}                                            // the page is made when first shown
        bool Factions28HudOpen(){
            if(factions28Screen)return true;
            if(factions28HudMissing)return false;
            var panel=Resources.Load<PanelSettings>("AmherstPanel");
            var layout=Resources.Load<VisualTreeAsset>("Factions28Hud");
            if(!panel||!layout){factions28HudMissing=true;Debug.LogError("AMHERST factions28: UI/Resources/Factions28Hud.uxml or the panel is missing");return false;}
            var host=new GameObject("Factions28 HUD");
            host.SetActive(false);
            host.transform.SetParent(transform,false);
            factions28Screen=host.AddComponent<UIDocument>();
            factions28Screen.panelSettings=panel;factions28Screen.visualTreeAsset=layout;factions28Screen.sortingOrder=-1;
            host.SetActive(true);
            factions28Screen.rootVisualElement.StretchToParentSize();
            factions28Screen.rootVisualElement.pickingMode=PickingMode.Ignore;
            factions28Root=factions28Screen.rootVisualElement.Q("factions28");
            factions28Warning=factions28Root.Q("warning");factions28Arrow=factions28Root.Q("arrow");
            factions28Clock=factions28Root.Q<Label>("clock");factions28Way=factions28Root.Q<Label>("way");
            factions28AskLine=factions28Root.Q<Label>("ask");
            factions28Arrow.generateVisualContent+=Factions28DrawArrow;
            factions28Warning.style.display=factions28AskLine.style.display=DisplayStyle.None;
            factions28ClockShown=factions28WayShown=-1;factions28AskShown=int.MinValue;factions28Turn=999;
            return true;
        }
        // Points up; the element is turned to where the way out lies.
        static void Factions28DrawArrow(MeshGenerationContext context){
            var p=context.painter2D;
            p.fillColor=new Color(87/255f,231/255f,208/255f);
            p.BeginPath();
            p.MoveTo(new Vector2(22,2));p.LineTo(new Vector2(40,24));p.LineTo(new Vector2(29,24));p.LineTo(new Vector2(29,42));
            p.LineTo(new Vector2(15,42));p.LineTo(new Vector2(15,24));p.LineTo(new Vector2(4,24));
            p.ClosePath();p.Fill();
        }
        static void Factions28Show(VisualElement part,bool on){
            var want=on?DisplayStyle.Flex:DisplayStyle.None;
            if(part.style.display!=want)part.style.display=want;
        }
        void Factions28HudReset(){                                             // any teleport
            factions28Said=null;factions28SaidBy=-1;factions28DownFrom=-1;
            Factions28HudHide();
            // A fault resets this page and then nothing is drawn again: take the yards' things away with it.
            if(Valley.Failed("factions28"))Factions28YardHide();
        }
        void Factions28HudHide(){
            factions28Offering=false;
            if(!factions28Screen)return;
            Factions28Show(factions28Warning,false);Factions28Show(factions28AskLine,false);
        }
        void Factions28HudDispose(){
            Factions28HudReset();
            if(factions28Screen)Destroy(factions28Screen.gameObject);
            factions28Screen=null;factions28HudBroken=false;
            factions28MapSeen[0]=factions28MapSeen[1]=false;
        }
        void Factions28HudLate(float dt){
            if(factions28HudBroken||Valley.Headless)return;
            try{Factions28HudDraw(dt);}
            catch(Exception e){
                factions28HudBroken=true;
                Debug.LogException(e);
                try{Factions28HudHide();}catch(Exception again){Debug.LogException(again);}
                Factions28Fault(e);
            }
        }
        void Factions28HudDraw(float dt){
            int yard=(player-Factions28Page.Centre[0]).sqrMagnitude<(player-Factions28Page.Centre[1]).sqrMagnitude?0:1;
            float far=(player-Factions28Page.Centre[yard]).sqrMagnitude;
            if(far>200*200){Factions28HudHide();return;}
            if(far<60*60)factions28MapSeen[yard]=true;
            var mood=factions28Mood[yard,Factions28Me];
            bool warned=(mood.state==Faction28State.First||mood.state==Faction28State.Last)&&
                !Valley.Paused&&page==0&&!cleanFrame&&!window16&&!Pad16.OverMenu;
            int speaker=TalkHidden22||Valley.Paused||mood.state==Faction28State.Hostile||mood.state==Faction28State.Searching?-1:Factions28Speaker(yard,mood);
            factions28Offering=speaker>=0;
            if(!warned&&!factions28Offering){Factions28HudHide();return;}
            if(!Factions28HudOpen())return;
            Factions28Show(factions28Warning,warned);
            if(warned)Factions28Warn(mood);
            Factions28Show(factions28AskLine,factions28Offering);
            if(factions28Offering)Factions28Prompt(yard,mood,dt);
            else factions28DownFrom=-1;
        }
        void Factions28Warn(Faction28Mood mood){
            factions28Warning.EnableInClassList("last",mood.state==Faction28State.Last);
            int seconds=Mathf.Max(0,Mathf.CeilToInt(mood.clock));
            if(seconds!=factions28ClockShown){factions28ClockShown=seconds;factions28Clock.text=seconds.ToString();}
            var to=mood.exit-player;
            int metres=Mathf.RoundToInt(to.magnitude);
            if(metres!=factions28WayShown){factions28WayShown=metres;factions28Way.text="way out "+metres+" m";}
            if(!lens)return;
            var ahead=lens.transform.forward;ahead.y=0;
            float turn=Vector3.SignedAngle(ahead,new Vector3(to.x,0,-to.y),Vector3.up);
            if(Mathf.Abs(Mathf.DeltaAngle(turn,factions28Turn))>2){
                factions28Turn=turn;
                factions28Arrow.style.rotate=new Rotate(new UnityEngine.UIElements.Angle(turn));
            }
        }
        // The lead, or whoever walked up to warn: standing, and within 8 m.
        int Factions28Speaker(int yard,Faction28Mood mood){
            if(Factions28Near(yard*6))return yard*6;
            int w=mood.warner;
            return (uint)w<12&&w/6==yard&&Factions28Near(w)?w:-1;
        }
        bool Factions28Near(int member){
            var m=factions28Members[member];
            return m.present&&!m.down&&!m.dead&&!m.outOfFight&&(m.map-player).sqrMagnitude<=8*8;
        }
        void Factions28Prompt(int yard,Faction28Mood mood,float dt){
            // What GREET would do, as Factions28Ask answers it: nothing, a visit, or a payment.
            int offer=Fix126Offer(yard,Factions28Me);
            int price=offer==Fix126Ready&&mood.grudge>0?Fix126Price(mood):0;
            bool visit=offer==Fix126Ready&&mood.grudge==0;
            bool pad=Pad16.UsingPad;
            int stamp=((Pad16Hints.Stamp*4+(pad?walking?1:2:0))*4+offer)*512+price;
            if(stamp!=factions28AskShown){
                factions28AskShown=stamp;
                string greet=visit?"GREET":price>0?"PAY $"+price:null,line;
                if(pad&&!walking)line=Pad16.Text("{DriveTalk}")+(greet!=null?"    TAP   "+greet+"     /     HOLD   INSULT":"    HOLD   INSULT");
                else{
                    string hello=pad?Pad16.Text("{PadGreet}"):Pad16.Text("{Greet}");
                    string rude=pad?Pad16.Text("{PadInsult}"):Pad16.Text("{Insult}");
                    line=(greet!=null?hello+"   "+greet+"      /      ":"")+rude+"   INSULT";
                }
                if(offer==Fix126Tomorrow)line=(mood.grudge>0?"PAY TOMORROW":"VISIT TOMORROW")+"      /      "+line;
                if(offer==Fix126Welcome)line="WELCOME IN      /      "+line;
                factions28AskLine.text=line;
            }
            factions28AskLine.EnableInClassList("above",prompt22>=0);
            if(dt<=0)return;
            bool hail=I1Tap(Cmd.Greet)||walking&&!wheelOpen70&&pad&&Actions.Tap(Cmd.PadGreet);
            bool insult=I1Tap(Cmd.Insult);
            if(!walking&&pad){
                if(Actions.Tap(Cmd.DriveTalk)){factions28DownFrom=yard;factions28DownSince=Valley.Time;}
                if(factions28DownFrom==yard){
                    if(Valley.Time-factions28DownSince>=.55f&&(Actions.Held(Cmd.DriveTalk)||Actions.Released(Cmd.DriveTalk))){insult=true;factions28DownFrom=-1;}
                    else if(Actions.Released(Cmd.DriveTalk)){hail=true;factions28DownFrom=-1;}
                }
            }else factions28DownFrom=-1;
            // A talk with a passer-by that shares the key has its own prompt below; these go to the yard.
            if(hail&&(visit||price>0))Factions28Ask((byte)(visit?0:2));
            else if(insult)Factions28Ask(1);
        }
        void Factions28Spoken(int member,string line){                         // on every machine that hears it
            if((uint)member>=12||string.IsNullOrEmpty(line))return;
            factions28SaidBy=member;factions28Said=line;
            factions28SaidAt=Valley.Time;factions28SaidFor=Mathf.Clamp(1.8f+line.Length*.055f,2.5f,4.5f);
            var m=factions28Members[member];
            if(Factions28Whose(m.slot)!=m)return;
            var f=folks[m.slot];
            bool female=folk9Female[f.rig]!=0;
            int voice=member<6?(female?305:306+member%2):(!female?308:309+member%2);
            factions28SaidFor=Named76(voice,line,factions28SaidFor,data.World(m.map,1.55f),false,f.id);
        }
        // Asked by DrawTalk22 (also twice a frame): no garbage.
        internal bool Factions28Bubble(out Vector3 head,out string line,out float alpha){
            head=default;line=null;alpha=0;
            if(factions28HudBroken||factions28Said==null||cleanFrame||!lens)return false;
            float since=Valley.Time-factions28SaidAt;
            if(since<0||since>=factions28SaidFor)return false;
            var m=factions28Members[factions28SaidBy];
            if(m==null||!m.present||m.dead)return false;
            Folk f=(uint)m.slot<(uint)folks.Length?folks[m.slot]:null;
            if(f!=null&&(!f.alive||f.faction28!=factions28SaidBy+1))f=null;
            if(f!=null&&folkReady&&f.near>=0&&folkPool[f.near].head)head=folkPool[f.near].head.position+Vector3.up*.34f;
            else head=data.World(m.map,m.seated?1.6f:2.05f);
            if((head-lens.transform.position).sqrMagnitude>35*35)return false;
            line=factions28Said;
            alpha=Mathf.SmoothStep(0,1,Mathf.Min(since/.16f,(factions28SaidFor-since)/.26f));
            return true;
        }
        bool Factions28Offers=>factions28Offering;                             // GREET, INSULT or PAY is on the screen

        // ------------------------------------------------------------ the maps
        readonly bool[] factions28MapSeen=new bool[2];         // the player has been within 60 m
        static readonly string[] factions28MapNames={"The Overdues","Loose Gravel"};
        static readonly Color[] factions28MapColours={new Color(.27f,.72f,.70f),new Color(.87f,.84f,.74f)};
        static readonly Color factions28MapRed=new Color(1,.33f,.27f);
        static readonly string[] factions28States=System.Enum.GetNames(typeof(Faction28State));
        // Iterate from zero until false. State belongs to the local player.
        internal bool Factions28Marker(int yard,out Vector2 centre,out string name,out string state){
            centre=default;name=state=null;
            if((uint)yard>=factions28MapNames.Length||Valley.Failed("factions28"))return false;
            centre=Factions28Page.Centre[yard];name=factions28MapNames[yard];
            state=factions28States[(int)(factions28Mood[yard,Factions28Me]?.state??Faction28State.Unaware)];
            return true;
        }
        internal bool Factions28Known(int yard)=>(factions28MapSeen[yard]||factions28Seen[yard])&&!Valley.Failed("factions28");   // seen: saved
        internal Color Factions28Colour(int yard)=>factions28Mood[yard,Factions28Me]?.state==Faction28State.Hostile?
            factions28MapRed:factions28MapColours[yard];
        // Corner k (0 to 3, around) of a yard's rectangle.
        internal static Vector2 Factions28Corner(int yard,int k)=>Factions28Page.Centre[yard]+
            new Vector2(k==1||k==2?Factions28Page.Half.x:-Factions28Page.Half.x,k>=2?Factions28Page.Half.y:-Factions28Page.Half.y);
        void Factions28Map(in Valley.MapView view){             // the full map: a named dot
            for(int y=0;y<2;y++){
                if(!Factions28Known(y))continue;
                var p=view.Project(Factions28Page.Centre[y]);
                if(view.Inside(p,-6))I5aDot(p,6,Factions28Colour(y),factions28MapNames[y]);
            }
        }
        void Factions28MapOutline(Painter2D painter){          // the full map: the thin edge of the yard
            for(int y=0;y<2;y++){
                if(!Factions28Known(y)||!i5aView.Inside(i5aView.Project(Factions28Page.Centre[y])))continue;
                painter.strokeColor=Factions28Colour(y);
                painter.lineWidth=1;
                painter.BeginPath();
                painter.MoveTo(i5aView.Project(Factions28Corner(y,0)));
                for(int k=1;k<4;k++)painter.LineTo(i5aView.Project(Factions28Corner(y,k)));
                painter.ClosePath();
                painter.Stroke();
            }
        }
    }
}
