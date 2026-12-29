using UnityEngine;
using UnityEngine.UIElements;

// The rally's HUD (UI/Resources/Rally21Hud.uxml and .uss): the card, the lights, the clock and splits, pace notes,
// Marge, the result and the fade. Words are built when they change, not every frame.
namespace Amherst
{
    public sealed class Rally21Hud
    {
        static readonly Color Gold=new Color(1,.745f,.234f),Red=new Color(1,.33f,.27f),Green=new Color(.36f,.92f,.42f);
        readonly Homecoming g;readonly Rally21Event e;
        UIDocument page;
        VisualElement root,run,noteBox,nextBox,lampRow,offerBox,offerBar,card,result,marge,fade;
        readonly VisualElement[] icons=new VisualElement[2],lamps=new VisualElement[3];
        readonly Label[] grades=new Label[2],places=new Label[4];
        Label clock,tenth,penalty,split,gap,call,nextCall,go,offer,damage,sky,margeText;
        bool missing;
        readonly Texture2D[] corners=new Texture2D[12];
        readonly Texture2D[] signs=new Texture2D[10];  // hairpin L R, square L R, crest, jump, mud, narrow

        // the card
        int cardStamp=-1,cardKeys=-1;
        // the run
        int clockStamp=-1,penaltyStamp=-1,gapStamp=int.MinValue,damageStamp=-1;
        int secondStamp=-1,noteStamp=-2,offerStamp=-1;
        static readonly string[] Tenths={".0",".1",".2",".3",".4",".5",".6",".7",".8",".9"};
        // the result
        int resultStamp=-1;

        public Rally21Hud(Homecoming game,Rally21Event owner){
            g=game;e=owner;
        }

        bool Open(){
            if(page)return true;
            if(missing||Valley.Headless)return false;
            var panel=Resources.Load<PanelSettings>("AmherstPanel");
            var layout=Resources.Load<VisualTreeAsset>("Rally21Hud");
            if(!panel||!layout){missing=true;Debug.LogError("AMHERST rally: UI/Resources/Rally21Hud.uxml or the panel is missing");return false;}
            var host=new GameObject("Rally HUD");
            host.SetActive(false);
            host.transform.SetParent(g.transform,false);
            page=host.AddComponent<UIDocument>();
            page.panelSettings=panel;page.visualTreeAsset=layout;page.sortingOrder=-1;      // the menus lie over it
            host.SetActive(true);
            page.rootVisualElement.StretchToParentSize();       // by itself it is as large as what flows in it: nothing does
            root=page.rootVisualElement.Q("rally");
            run=root.Q("run");noteBox=root.Q("note");nextBox=root.Q("next");lampRow=root.Q("lamps");offerBox=root.Q("offer");offerBar=root.Q("offer-bar");
            card=root.Q("stage-card");result=root.Q("result-card");marge=root.Q("marge");fade=root.Q("fade");
            icons[0]=root.Q("icon-a");icons[1]=root.Q("icon-b");grades[0]=L("grade-a");grades[1]=L("grade-b");
            for(int i=0;i<3;i++)lamps[i]=root.Q("lamp-"+i);
            for(int i=0;i<4;i++)places[i]=L("place-"+(i+1));
            clock=L("clock");tenth=L("tenth");penalty=L("penalty");split=L("split");gap=L("gap");call=L("call");nextCall=L("next-call");
            go=L("go");offer=L("offer-text");damage=L("damage");sky=L("card-sky");margeText=L("marge-text");
            foreach(var part in new[]{root,run,card,result,marge,fade,noteBox,nextBox,lampRow,offerBox,penalty,split,gap,go,damage})part.style.display=DisplayStyle.None;
            return true;
        }
        Label L(string name)=>root.Q<Label>(name);
        // For the probe: is the clock really laid out on the screen, in its own font?
        internal bool OnScreen(out string how){
            if(!page||root==null){how="no document";return false;}
            var box=clock.worldBound;var all=root.worldBound;var font=clock.resolvedStyle.unityFont;
            how="panel "+root.panel?.visualTree.worldBound.size+", document "+page.rootVisualElement.resolvedStyle.position+" "+page.rootVisualElement.worldBound.size+", page "+all.width.ToString("0")+"x"+all.height.ToString("0")+", clock \""+clock.text+"\" "+box.width.ToString("0")+"x"+box.height.ToString("0")
                +" at "+box.x.ToString("0")+","+box.y.ToString("0")+", font "+(font?font.name:"none")+", "+root.resolvedStyle.display+" "+run.resolvedStyle.display+" opacity "+root.resolvedStyle.opacity;
            return root.panel!=null&&box.width>40&&box.height>20&&all.width>1000&&font&&root.resolvedStyle.display==DisplayStyle.Flex&&run.resolvedStyle.display==DisplayStyle.Flex;
        }
        static void Show(VisualElement part,bool on){
            var want=on?DisplayStyle.Flex:DisplayStyle.None;
            if(part.style.display!=want)part.style.display=want;
        }

        public void Drop(){
            if(page)Object.Destroy(page.gameObject);
            foreach(var t in corners)if(t)Object.Destroy(t);
            foreach(var t in signs)if(t)Object.Destroy(t);
        }

        public Texture2D Picture(in Rally21Note n){
            if(n.icon==Rally21Icon.Corner){
                int i=(n.grade-1)*2+(n.side>0?1:0);
                return corners[i]?corners[i]:corners[i]=Rally21Notes.Picture(n.icon,n.grade,n.side);
            }
            int k=n.icon==Rally21Icon.Hairpin?(n.side>0?1:0):n.icon==Rally21Icon.Square?(n.side>0?3:2):(int)n.icon+1;
            return signs[k]?signs[k]:signs[k]=Rally21Notes.Picture(n.icon,1,n.side);
        }

        public static string Time(float seconds){
            int cs=Mathf.Max(0,Mathf.RoundToInt(seconds*100));
            return (cs/6000)+":"+(cs/100%60).ToString("00")+"."+(cs%100).ToString("00");
        }

        // Once a frame, after the camera.
        public void Sync(){
            bool on=!g.Clean21&&Valley.Page==0&&(e.Now!=Rally21Event.State.Idle||e.Fade>0);
            if(!on){if(page)Show(root,false);return;}
            if(!Open())return;
            Show(root,true);
            bool stage=e.Stage>=0,running=stage&&(e.Now==Rally21Event.State.Count||e.Now==Rally21Event.State.Run),
                asks=stage&&e.Now==Rally21Event.State.Card,done=stage&&e.Now==Rally21Event.State.Results&&e.Ended.Length==0;
            Show(card,asks);Show(run,running);Show(result,done);
            if(asks)Card();
            if(running)Run();
            if(done)Result();
            bool says=e.RemarkLeft>0&&(running||done);
            Show(marge,says);
            if(says){
                margeText.text=e.Remark;                // the same words again cost nothing
                marge.EnableInClassList("under",done);
            }
            Show(fade,e.Fade>0);
            if(e.Fade>0)fade.style.opacity=e.Fade;
        }

        void Card(){
            if(cardStamp==e.CardStamp&&cardKeys==Pad16Hints.Stamp)return;
            cardStamp=e.CardStamp;cardKeys=Pad16Hints.Stamp;
            var s=Rally21.Stages[e.Stage];var r=e.Records[e.Stage];
            bool mud=false,gravel=false;
            foreach(var part in s.sections){mud|=part.soil==Rally21Soil.Mud;gravel|=part.soil==Rally21Soil.Gravel;}
            L("card-title").text=s.name.ToUpperInvariant()+" STAGE";
            L("card-about").text=s.about;
            int weather=e.Coop29SharedSky?Valley.Weather:e.Sky==1?2:s.weather;float hour=e.Coop29SharedSky?Valley.Hour:e.Sky==2?23:s.hour;
            L("card-facts").text=((s.finish-s.start)/1000).ToString("0.0")+" km    "+(mud&&gravel?"gravel and mud":mud?"mud":"gravel")
                +"    "+(weather==2?"rain":weather==0?"clear":weather==1?"cloudy":"overcast")+", "+((int)hour)+":"+((int)(hour*60)%60).ToString("00");
            L("card-times").text="Three stars "+Time(s.gold)+"    two "+Time(s.silver)+"    one "+Time(s.bronze);
            L("card-best").text=r.best>0?"Best "+Time(r.best)+(r.coop29SharedSky?" (shared sky)":"")+"    "+r.stars+" of 3 stars":"No time yet";
            L("card-car").text=e.Choice==0?"Car:  your own, "+g.Ride21:"Car:  "+Rally21.Cars[e.Choice-1].name+" on loan  ("+Rally21.Cars[e.Choice-1].about.ToLowerInvariant()+")";
            L("card-mode").text=e.Versus?"Mode:  against three rivals (their times)":"Mode:  against the clock";
            sky.text=e.Coop29SharedSky?"Conditions:  shared time and weather":e.First?"Conditions:  set for a first run":"Conditions:  "+Rally21Event.Skies[e.Sky].ToLowerInvariant();
            sky.EnableInClassList("fixed",e.First||e.Coop29SharedSky);
            L("card-keys").text=Pad16.Text(Pad16Hints.Either("{SignalLeft} car      {SignalRight} mode","{IndicateLeft} car      {IndicateRight} mode")+(e.First||e.Coop29SharedSky?"":"      "+Pad16Hints.Either("{Lights}","{Headlights}")+" conditions"));
            L("card-start").text=Pad16.Text(Pad16Hints.Either("{Interact} Start","{Horn} Start"));
        }

        void Run(){
            int stamp=Mathf.FloorToInt(Rally21.Clock*10);
            if(stamp!=clockStamp){
                clockStamp=stamp;tenth.text=Tenths[stamp%10];
                if(stamp/10!=secondStamp){secondStamp=stamp/10;clock.text=(secondStamp/60)+":"+(secondStamp%60).ToString("00");}
            }
            int p=Mathf.RoundToInt(e.Penalties);
            if(p!=penaltyStamp){penaltyStamp=p;penalty.text="+"+p+" s";Show(penalty,p>0);}
            bool splits=e.SplitShown>0&&e.Gate>0;
            if(splits){
                int g2=e.HasGap?Mathf.RoundToInt(e.Gap*100):int.MaxValue;
                int key=g2==int.MaxValue?g2-e.Gate:g2*16+e.Gate*4+e.Place;
                if(key!=gapStamp){
                    gapStamp=key;
                    split.text=(e.Gate==1?"Split 1   ":"Split 2   ")+Time(e.Split[e.Gate-1])+(e.Versus?"   "+Ordinal(e.Place):"");
                    if(e.HasGap){gap.text=(e.Gap<=0?"-":"+")+Mathf.Abs(e.Gap).ToString("0.00");gap.style.color=e.Gap<=0?Green:Red;}
                }
            }
            Show(split,splits);Show(gap,splits&&e.HasGap);
            // pace notes: the one called, with what it runs into, and what has been called since
            var notes=e.Notes[e.Stage];
            int mark=e.Shown<0?-1:(e.Stage*1000+e.Shown)*1000+e.Called;
            if(mark!=noteStamp){
                noteStamp=mark;
                Show(noteBox,e.Shown>=0);
                bool then=false;
                if(e.Shown>=0){
                    var n=notes[e.Shown];int second=e.Shown+1,after=e.Shown+Mathf.Max(1,n.covers);
                    Icon(0,in n);
                    bool pair=n.covers>1&&second<notes.Length;
                    Show(icons[1],pair);
                    if(pair)Icon(1,in notes[second]);
                    call.text=n.call;
                    then=after<e.Called&&after<notes.Length;
                    if(then)nextCall.text=notes[after].call;
                }
                Show(nextBox,then);
            }
            bool count=e.Now==Rally21Event.State.Count;
            Show(lampRow,count);
            if(count)for(int i=0;i<3;i++)lamps[i].EnableInClassList("lit",i<e.Lamps);
            Show(go,!count&&Rally21.Clock<1.2f);
            Show(offerBox,e.Offer);
            if(e.Offer){
                int kind=(e.Missed?1:0)+Pad16Hints.Stamp*2;
                if(kind!=offerStamp){
                    offerStamp=kind;
                    offer.text=Pad16.Text((e.Missed?"Missed gate.  Hold "+Context+" to go back":"Stuck or off the stage.  Hold "+Context+" to be put back")+"  (+10 s)");
                }
                offerBar.style.width=520*Mathf.Clamp01(e.HoldTime/Rally21Event.HoldFor);
            }
            int d=Mathf.RoundToInt(e.Damage*100);
            if(d!=damageStamp){damageStamp=d;damage.text="Damage: "+d+" % less power";Show(damage,d>0);}
        }
        static string Context=>Pad16Hints.Either("{Interact}","{Horn}");

        void Icon(int slot,in Rally21Note n){
            bool corner=n.icon<=Rally21Icon.Square;
            var box=icons[slot];
            box.style.backgroundImage=Picture(in n);
            box.style.unityBackgroundImageTintColor=!corner?Gold:n.icon==Rally21Icon.Hairpin||n.grade<=2?Red:n.grade<=4?Gold:Green;
            bool number=n.icon==Rally21Icon.Corner;
            grades[slot].text=number?Digit[n.grade]:"";
            grades[slot].style.left=n.side>0?0:40;
        }
        static readonly string[] Digit={"","1","2","3","4","5","6"};
        static string Ordinal(int place)=>place==1?"1st":place==2?"2nd":place==3?"3rd":"4th";

        void Result(){
            L("result-go").text=Pad16.Text(Pad16Hints.Either("{Interact} Continue","{Horn} Continue"));
            if(resultStamp==e.CardStamp)return;
            resultStamp=e.CardStamp;
            L("result-title").text=Rally21.Stages[e.Stage].name.ToUpperInvariant()+" STAGE    "+e.Stars+" of 3 stars";
            L("result-time").text=Time(e.FinishTime)+(e.NewBest?"    new best":e.MissedGates>0?"    missed gate, no record":"");
            L("result-splits").text="Splits  "+Time(e.Split[0])+"    "+Time(e.Split[1])+(e.Penalties>0?"    penalties "+Mathf.RoundToInt(e.Penalties)+" s":"");
            L("result-paid").text="Paid  $"+e.Money;
            foreach(var line in places)line.text="";
            if(e.Versus){
                // the three and the player, fastest first
                int row=0;
                for(int place=1;place<=4;place++){
                    if(place==e.Place){places[row++].text=place+".  You    "+Time(e.FinishTime);continue;}
                    for(int r=0;r<3;r++){
                        int at=1;for(int o=0;o<3;o++)if(e.RivalTime[o]<e.RivalTime[r])at++;
                        if(e.FinishTime<=e.RivalTime[r])at++;
                        if(at==place&&row<4)places[row++].text=place+".  "+Rally21Event.Rivals[r]+"    "+Time(e.RivalTime[r]);
                    }
                }
            }
        }
    }
}
