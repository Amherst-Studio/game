using UnityEngine;
using UnityEngine.UIElements;

// The live races' screen (UI/Resources/Live23Hud.uxml and .uss): the card at the grid, the lights, place, lap and gap,
// names over the two nearest cars at a pass, a driver's line, the results and the fade. Words are built when they change.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed partial class Live23Hud
        {
            readonly Homecoming g;readonly Live23 e;
            UIDocument page;
            VisualElement root,card,run,lampRow,result,say,fade;
            readonly VisualElement[] lamps=new VisualElement[5];
            readonly Label[] rows=new Label[6],names=new Label[2];
            Label place,lap,gap,go,who,said;
            bool missing;
            int cardStamp=-1,resultStamp=-1,subStamp=-1,placeStamp=int.MinValue,lapStamp=-1,gapStamp=int.MinValue,lit=-1,keyStamp=-1;
            public Live23Hud(Homecoming game,Live23 owner){g=game;e=owner;}

            bool Open(){
                if(page)return true;
                if(missing||Valley.Headless)return false;
                var panel=Resources.Load<PanelSettings>("AmherstPanel");
                var layout=Resources.Load<VisualTreeAsset>("Live23Hud");
                if(!panel||!layout){missing=true;Debug.LogError("AMHERST live races: UI/Resources/Live23Hud.uxml or the panel is missing");return false;}
                var host=new GameObject("Circuit HUD");
                host.SetActive(false);
                host.transform.SetParent(g.transform,false);
                page=host.AddComponent<UIDocument>();
                page.panelSettings=panel;page.visualTreeAsset=layout;page.sortingOrder=-1;
                host.SetActive(true);
                page.rootVisualElement.StretchToParentSize();
                root=page.rootVisualElement.Q("live");
                card=root.Q("card");run=root.Q("run");lampRow=root.Q("lamps");result=root.Q("result");say=root.Q("say");fade=root.Q("fade");
                for(int i=0;i<5;i++)lamps[i]=root.Q("lamp-"+i);
                for(int i=0;i<6;i++)rows[i]=L("row-"+(i+1));
                names[0]=L("name-a");names[1]=L("name-b");
                place=L("place");lap=L("lap");gap=L("gap");go=L("go");who=L("who");said=L("said");
                foreach(var part in new VisualElement[]{root,card,run,lampRow,result,say,fade,go,names[0],names[1]})part.style.display=DisplayStyle.None;
                return true;
            }
            Label L(string name)=>root.Q<Label>(name);
            static void Show(VisualElement part,bool on){
                var want=on?DisplayStyle.Flex:DisplayStyle.None;
                if(part.style.display!=want)part.style.display=want;
            }
            public void Hide(){if(page)Show(root,false);}
            public void Drop(){if(page)Object.Destroy(page.gameObject);page=null;}
            // For the probe: is the card really laid out?
            public bool CardOnScreen=>page&&card.resolvedStyle.display==DisplayStyle.Flex&&card.worldBound.width>100;

            public void Sync(){
                bool speaking=e.SaidLeft>0||e.Offer30;
                bool on=!g.cleanFrame&&Valley.Page==0&&(e.Now!=Live23.State.Idle||e.Fade>0||speaking);
                if(!on){Hide();return;}
                if(!Open())return;
                Show(root,true);
                bool asks=e.Now==Live23.State.Card,running=e.Now==Live23.State.Count||e.Now==Live23.State.Run,done=e.Now==Live23.State.Results;
                Show(card,asks);Show(run,running);Show(result,done);Show(say,speaking);Show(fade,e.Fade>0);
                if(e.Fade>0)fade.style.opacity=e.Fade;
                if(e.Offer30)Organizer30Hint();
                else if(speaking&&subStamp!=e.SubStamp){subStamp=e.SubStamp;who.text=e.Who.ToUpperInvariant();said.text=e.Said;}
                if(asks&&cardStamp!=e.CardStamp){
                    cardStamp=e.CardStamp;
                    L("card-mode").text=e.StagePick>=0?"Stage": "< >  "+(e.Timed?"Timed: best of three laps":"Race: 3 laps, five drivers");
                    L("card-car").text=e.StagePick>=0?Rally21.Stages[e.StagePick].name:"< >  "+(e.Choice==0?"Your own car":Rally21.Cars[e.Choice-1].name+", on loan");
                    L("card-best").text=e.StagePick>=0?"Mark the start and get directions":e.Record>0?"Your best lap "+Rally21Hud.Time(e.Record):"No lap timed yet";
                }
                // The keys as the player has them now: rebound ones, or the pad's.
                int keys=Actions.Revision*16+(Pad16.UsingPad?1:0)+(e.Organizer?2:0)+(g.walking?4:0)+(e.StagePick>=0?8:0);
                if(keyStamp!=keys){
                    keyStamp=keys;
                    L("card-keys").text=e.Organizer?Organizer30Keys():Pad16.UsingPad?"D-pad left car    right mode    Left stick click take part":
                        Actions.Label(Cmd.SignalLeft,"Comma")+": car    "+Actions.Label(Cmd.SignalRight,"Period")+": race or timed    "+Actions.Label(Cmd.Interact,"E")+": take part";
                    L("hint").text=Pad16.UsingPad?Pad16Sense.Words("LB wheel: Recover or Leave race"):
                        Actions.Label(Cmd.Recover,"R")+" back on course      "+Actions.Label(Cmd.LeaveRace,"9")+" leave the race";
                }
                Show(L("hint"),e.Now==Live23.State.Count);
                Show(lampRow,e.Now==Live23.State.Count);
                if(e.Now==Live23.State.Count&&lit!=e.Lamps){
                    lit=e.Lamps;
                    for(int i=0;i<5;i++)lamps[i].EnableInClassList("lit",i<lit);
                }
                Show(go,e.Now==Live23.State.Run&&e.Clock<1.5f);
                if(running)Run();
                if(done&&resultStamp!=e.ResultStamp){resultStamp=e.ResultStamp;Result();}
                Names(running);
            }
            void Run(){
                if(e.Timed){
                    int now=Mathf.RoundToInt(Mathf.Max(0,e.Clock-e.LapStart)*10);
                    if(placeStamp!=-1000-now){placeStamp=-1000-now;place.text=Rally21Hud.Time(now*.1f);}
                    int best=Mathf.RoundToInt(e.BestLap*100);
                    if(gapStamp!=best){gapStamp=best;gap.text=best>0?"Best "+Rally21Hud.Time(e.BestLap):"";}
                    if(lapStamp!=e.LapNow){lapStamp=e.LapNow;lap.text="LAP "+e.LapNow+" / "+Race23.Laps;}
                    return;
                }
                if(e.race==null)return;
                int p=e.race.Cars[e.Coop29Me].place,l=Mathf.Clamp(e.race.Cars[e.Coop29Me].lap,1,Race23.Laps);
                if(placeStamp!=p){placeStamp=p;place.text="P"+p+" / "+Live23.Cars;}
                if(lapStamp!=l){lapStamp=l;lap.text="LAP "+l+" / "+Race23.Laps;}
                int tenths=e.Now==Live23.State.Run?Mathf.RoundToInt(e.GapAhead()*10):0;
                if(gapStamp!=tenths){gapStamp=tenths;gap.text=tenths>0?"+"+(tenths/10)+"."+(tenths%10)+" s":"";}
            }
            // The two cars nearest the player, for a moment after a pass.
            void Names(bool running){
                int a=-1,b=-1;float da=60*60,db=60*60;
                if(running&&e.NamesLeft>0)for(int i=0;i<Live23.Cars;i++){
                    var c=e.cars[i];
                    if(c==null||c.slot<0)continue;
                    float d=(c.map-g.player).sqrMagnitude;
                    if(d<da){b=a;db=da;a=i;da=d;}else if(d<db){b=i;db=d;}
                }
                Name(names[0],a);Name(names[1],b);
            }
            void Name(Label label,int driver){
                bool on=false;
                if(driver>=0){
                    var at=g.GroundPoint(e.cars[driver].map,2.1f);
                    var seen=g.lens.WorldToViewportPoint(at);
                    if(seen.z>1&&seen.x>0&&seen.x<1&&seen.y>0&&seen.y<1){
                        on=true;
                        if(!ReferenceEquals(label.userData,Race23.Drivers[driver])){label.userData=Race23.Drivers[driver];label.text=Race23.Drivers[driver].name;}
                        var size=root.layout.size;
                        label.style.left=seen.x*size.x-90;label.style.top=(1-seen.y)*size.y-22;
                    }
                }
                Show(label,on);
            }
            void Result(){
                bool timed=e.TimedDone;
                L("result-title").text=timed?"TIMED RUN":"BAY ROAD CIRCUIT";
                L("result-time").text=timed?"Best lap "+Rally21Hud.Time(e.BestLap):"Place "+e.Place+" of "+Live23.Cars+(e.BeatDanny?"   Danny beaten":"");
                for(int i=0;i<6;i++){
                    string text="";
                    if(!timed&&e.race!=null){
                        int k=e.race.Order[i];var c=e.race.Cars[k];int id=c.driver;
                        string name=id<0?e.Coop29Name(k):Race23.Drivers[id].name;
                        text=(i+1)+"   "+name+"     "+(c.finish>0?Rally21Hud.Time(c.finish):"lap "+c.lap)+
                            (e.Settled&&(id>=0||k==e.Coop29Me)?"     "+e.Points[id<0?Live23.Cars:id]+" pts":"");      // no totals before the last car is in
                    }
                    rows[i].text=text;
                }
                L("result-paid").text=e.Paid>0?"Prize $"+e.Paid:"No prize";
            }
        }
    }
}
