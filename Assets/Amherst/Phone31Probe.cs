#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using Amherst.Net16;
using A13=Amherst.Activities;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int failures47,limit47;
        void Check47(bool ok,string numbers){
            if(!ok)failures47++;
            Debug.Log((ok?"PROBE PASS phone31 ":"PROBE FAIL phone31 ")+numbers);
        }
        IEnumerator PadPress47(GamepadButton button){
            // Several test games run at once; only one of them has the focus.
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var pad=Pad16.Host.pad16Virtual;
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(button));
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return null;
        }
        void AuditJobs47(){
            int count=JournalCount31(),open=0,bad=0,closed=0;
            for(int i=0;i<missions13.Open.Length;i++){
                int copies=0;
                foreach(var m in journal31)if(m.id==missions13Book.Activities[i].Id)copies++;
                if(missions13.Open[i]){open++;if(copies!=1)bad++;}
                else closed+=copies;
            }
            int order=0;
            for(int k=1;k<count;k++)if(JournalAfter31(journal31[k-1],journal31[k]))order++;
            Check47(open>0&&bad+closed+order==0&&count>0,
                $"rows={count} open={open} wrong copies={bad} closed={closed} order={order}");
        }
        void Snapshot47(){
            var w=new Net16Writer(4096);
            missions13.Coop16Write(w);
            w.Byte((int)stage46);w.Byte(0);
            var guest=new A13.Engine(missions13Book,1);
            var r=new Net16Reader();
            int accepted=0;
            for(int n=0;n<w.Length;n++){
                if(guest.Coop16Read(r.Set(w.Data,0,n),(int)Start46.Free,4)||guest.Offered[hattie46])accepted++;
            }
            bool ok=guest.Coop16Read(r.Set(w.Data,0,w.Length),(int)Start46.Free,4);
            int wrong=0;
            for(int i=0;i<guest.Open.Length;i++)
                if(guest.Open[i]!=missions13.Open[i]||guest.Offered[i]!=missions13.Offered[i])wrong++;
            Check47(ok&&w.Ok&&accepted==0&&wrong==0&&guest.Offered[hattie46]&&guest.Open[hattie46],
                $"guest bytes={w.Length} cut packets accepted={accepted} mismatches={wrong}");
        }
        IEnumerator Picture47(string tag,Screen14 screen){
            yield return Settle(6);
            while(up14&&lift14<1)yield return null;
            Check47(up14&&i5bApp!=null&&Showing14==screen,$"{tag} screen={(int)Showing14} expected={(int)screen}");
            yield return Shot("phone31-"+tag);
        }
        void Bounds47(){
            int labels=0,bad=0,measured=0;
            if(i5bApp!=null)foreach(var child in i5bApp.Children()){
                if(!(child is Label label)||label.resolvedStyle.display==DisplayStyle.None)continue;
                var box=label.layout;
                if(box.y<72||box.y>=450)continue;
                labels++;
                if(box.x<10||box.xMax>227||box.yMax>446)bad++;
                if(box.x!=41||box.height!=24)continue;
                foreach(var a in missions13Book.Activities){
                    string title=a.Texts[a.Title];
                    var size=label.MeasureTextSize(title,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
                    measured++;
                    if(size.y>box.height+1||size.x>box.width&&label.resolvedStyle.whiteSpace!=WhiteSpace.PreWrap&&
                        (label.resolvedStyle.overflow!=Overflow.Hidden||label.resolvedStyle.textOverflow!=TextOverflow.Ellipsis))bad++;
                }
            }
            Check47(labels>=21&&measured>0&&bad==0,$"row labels={labels} title measurements={measured} overflow={bad}");
        }
        IEnumerator PhoneProbe47(){
            page=0;cleanFrame=false;
            yield return Settle(36);
            bool ready47=auditTarget==null&&live14&&missions13!=null&&hattie46>=0&&CanHold14;
            Check47(ready47,$"window={(auditTarget==null?1:0)} phone={(live14?1:0)} Hattie={hattie46}");
            if(!ready47)yield break;
            Lower14();
            var e=missions13;
            e.Load(new A13.Engine(missions13Book,1).Save());
            missions13Offer=missions13Later=missions13Tracked=-1;
            e.In.Request46=hattie46;e.In.HoldCalls36=false;
            e.Step(.01f);Missions13Drain();
            float began=Time.time;
            bool rang=missions13Offer==hattie46;
            while(missions13Offer>=0&&Time.time-began<26)yield return null;
            Check47(rang&&missions13Offer<0&&Missions13Turned(hattie46)&&Missed47(hattie46)&&Time.time-began>=21,
                $"timeout seconds={Time.time-began:F2} card={missions13Offer} calls={Calls47()}");
            int runs=hudRuns14;long heap=0;
            for(int i=0;i<60;i++){yield return null;heap+=hudHeap14+heap14;}
            Check47(!up14&&lift14<=0&&hudRuns14>runs&&heap==0,$"pocket frames={hudRuns14-runs} bytes={heap}");
            int cash=e.Cash;
            Missions13Ask(hattie46);
            yield return Missions13Press(missions13Digits[1]);
            Check47(missions13Offer<0&&e.Cash==cash&&Missed47(hattie46),
                $"later card={missions13Offer} cash delta={e.Cash-cash} missed={MissedCount47()}");
            Snapshot47();
            Raise14();
            yield return Picture47("home",Screen14.Home);
            int presses=0;
            foreach(var key in new[]{Key.RightArrow,Key.Enter,Key.Enter}){
                presses++;yield return Key14(key);
            }
            yield return Picture47("message",Screen14.Giver);
            Check47(giver47==hattie46&&Available47(giver47),$"message={giver47} expected={hattie46}");
            presses++;yield return Key14(Key.Enter);
            yield return Settle(4);
            Check47(presses<=4&&Aim46&&Guide46==hattie46&&missions13Route.Count>0,
                $"keyboard presses={presses} guide={Guide46} points={missions13Route.Count}");
            StreetSetStars(1);
            yield return null;
            Check47(StreetStars>0&&!Calm31&&Aim46&&Guide46==hattie46&&Missed47(hattie46),
                $"wanted stars={StreetStars} guide={Guide46} missed={MissedCount47()}");
            StreetSetStars(0);
            Go14(Screen14.Map,true);
            yield return Picture47("map",Screen14.Map);
            Go14(Screen14.Journal,true);
            Tab74(1);AuditJobs47();
            focus14[(int)Screen14.Journal]=journal31.FindIndex(m=>Index47(m)==hattie46);
            yield return Key14(Key.Enter);
            Check47(missions13Tracked<0&&target<0,$"clear tracked={missions13Tracked} target={target}");
            Go14(Screen14.Home,true);
            yield return Settle(4);
            void ClickSheet(Vector2 point)=>I5bClick(glass14.position+(point+Vector2.one*Rim14)*(glass14.width/PhoneWide14));
            ClickSheet(Phone14ComputeAppLayout(9).touch.center);
            yield return Settle(4);
            int wanted=journal31.FindIndex(m=>Index47(m)==hattie46);
            focus14[(int)Screen14.Journal]=wanted;yield return Settle(3);
            var hit=new Vector2(120,161+62*(wanted-Mathf.Clamp(wanted-2,0,Mathf.Max(0,journal31.Count-5))));
            ClickSheet(hit);
            yield return Settle(4);
            Check47(Showing14==Screen14.Journal&&Aim46&&Guide46==hattie46,
                $"mouse clicks=2 guide={Guide46} screen={(int)Showing14}");
            ClickSheet(hit);
            Check47(missions13Tracked<0,$"mouse clear tracked={missions13Tracked}");
            foreach(int rows in new[]{1,9}){
                limit47=rows;
                focus14[(int)Screen14.Journal]=rows-1;
                yield return Picture47("jobs-"+rows,Screen14.Journal);
                Check47(JournalCount31()==rows,$"rows={JournalCount31()} expected={rows}");
                if(rows==9)Bounds47();
            }
            limit47=0;
            Lower14();
            string saved=e.Save();
            missions13=new A13.Engine(missions13Book,1);
            missions13.Can.Clear();foreach(var capability in e.Can)missions13.Can.Add(capability);
            bool empty=Calls47()==0;
            string error=missions13.Load(saved);
            missions13.Still(240);
            yield return Settle(30);
            Check47(empty&&error==null&&Missed47(hattie46)&&CallAt47(0)==hattie46,
                $"reload calls={Calls47()} first={CallAt47(0)} errors={(error==null?0:1)}");
            var host=Pad16.Host;
            host.pad16ProbeStarted=host.pad16Probe=true;
            host.pad16Virtual=InputSystem.AddDevice<Gamepad>();
            Raise14();yield return Settle(24);
            presses=0;
            foreach(var button in new[]{GamepadButton.DpadLeft,GamepadButton.South}){
                presses++;yield return PadPress47(button);
            }
            yield return Picture47("pad",Screen14.Journal);
            AuditJobs47();
            focus14[(int)Screen14.Journal]=journal31.FindIndex(m=>Index47(m)==hattie46);
            presses++;yield return PadPress47(GamepadButton.South);
            yield return Settle(4);
            Check47(Pad16.UsingPad&&presses<=4&&Aim46&&Guide46==hattie46&&missions13Route.Count>0,
                $"pad presses={presses} guide={Guide46} points={missions13Route.Count}");
            yield return PadPress47(GamepadButton.South);
            Check47(missions13Tracked<0,$"pad clear tracked={missions13Tracked}");
            InputSystem.RemoveDevice(host.pad16Virtual);host.pad16Virtual=null;
            host.pad16Probe=false;
            Check47(failures47==0,$"failures={failures47}");
        }
        int failures74;
        bool finished74;
        float deadline74;
        void Check74(bool ok,string detail){
            if(!ok)failures74++;
            Debug.Log((ok?"PROBE PASS quest74 ":"PROBE FAIL quest74 ")+detail);
        }
        IEnumerator Input74(bool pad,Cmd key,GamepadButton button){
            if(pad)yield return PadPress47(button);
            else if(window16){
                // Hold through one full Update and LateUpdate, even without a screenshot.
                var tap=Actions.Legacy(key);
                yield return new WaitForEndOfFrame();
                castTaps.Add(tap);
                yield return null;
                yield return new WaitForEndOfFrame();
                castTaps.Remove(tap);
            }else yield return Key14(Actions.Legacy(key));
            yield return null;
        }
        string State74(UIDocument doc,VisualElement root){
            string state=doc?$"{doc.name} enabled={doc.enabled} active={doc.gameObject.activeInHierarchy} root={doc.rootVisualElement!=null}":"missing";
            return $"panel={root?.panel!=null} display={root?.resolvedStyle.display.ToString()??"missing"} document={state} page={page} window={window16} clean={cleanFrame} phone={up14} lift={lift14}";
        }
        IEnumerator Picture74(string name,bool capture,I3Menu menu=null,bool pageView=false){
            for(int i=0;i<4;i++)yield return null;
            // Closing a document during layout discards its tree.
            var doc=menu!=null?menu.Document74:pageView?i2Document:i5bDocument;
            var root=menu!=null?menu.Root:pageView?i2Root:i5bApp;
            bool attached=doc&&doc.isActiveAndEnabled&&root?.panel!=null&&
                (root==doc.rootVisualElement||doc.rootVisualElement?.Contains(root)==true);
            int labels=0,bad=0;
            void Measure(VisualElement v){
                if(v==null||!v.visible||v.resolvedStyle.display==DisplayStyle.None||v.resolvedStyle.opacity==0)return;
                if(v is TextElement t&&!string.IsNullOrEmpty(t.text)&&t.layout.width>0&&t.layout.height>0){
                    var r=t.contentRect;
                    var size=t.MeasureTextSize(t.text,r.width,t.resolvedStyle.whiteSpace==WhiteSpace.Normal||
                        t.resolvedStyle.whiteSpace==WhiteSpace.PreWrap?VisualElement.MeasureMode.AtMost:VisualElement.MeasureMode.Undefined,
                        0,VisualElement.MeasureMode.Undefined);
                    labels++;
                    if(size.x>r.width+2||size.y>r.height+2||t.isElided){
                        bad++;
                        Debug.Log($"quest74 {name} overflow {t.name} {t.text} need {size} room {r.size}");
                    }
                }
                for(int i=0;i<v.hierarchy.childCount;i++)Measure(v.hierarchy[i]);
            }
            if(attached)Measure(root);
            Check74(labels>0&&bad==0,$"{name} labels={labels} clipped={bad}"+(labels==0?" "+State74(doc,root):""));
            if(capture||labels==0||bad>0)yield return Shot("quest74-"+name);
            if(Time.realtimeSinceStartup>deadline74){
                Check74(false,"timeout seconds=440");
                throw new System.TimeoutException();
            }
        }
        void Audit74(){
            int rows=JournalCount31(),wrong=0,open=0,guestWrong=0;
            var w=new Net16Writer(16384);missions13.Coop16Write(w);w.Byte((int)stage46);w.Byte(0);
            var guest=new A13.Engine(missions13Book,1);
            bool read=guest.Coop16Read(new Net16Reader().Set(w.Data,0,w.Length),(int)Start46.Free,4);
            for(int i=0;i<missions13.Open.Length;i++){
                int copies=0;
                foreach(var m in journal31)if(Index47(m)==i)copies++;
                if(missions13.Open[i])open++;
                if(copies!=(missions13.Open[i]?1:0))wrong++;
                if(guest.Open[i]!=missions13.Open[i])guestWrong++;
            }
            for(int i=1;i<rows;i++)if(journal31[i-1].d2>journal31[i].d2)wrong++;
            Check74(w.Ok&&read&&open>0&&wrong==0&&guestWrong==0,$"host={open} rows={rows} guest bytes={w.Length} wrong={wrong} guestWrong={guestWrong}");
        }
        Label HudWord74(string word){
            var layer=FindAnyObjectByType<Hud>()?.Document?.rootVisualElement?.Q("missions");
            if(layer?.panel==null||layer.resolvedStyle.opacity<=0||layer.resolvedStyle.display==DisplayStyle.None)return null;
            foreach(var child in layer.Children())
                if(child is Label label&&label.text==word&&label.resolvedStyle.display!=DisplayStyle.None&&label.worldBound.width>0){
                    var bounds=label.worldBound;
                    var viewport=layer.panel.visualTree.worldBound;
                    if(bounds.xMin>=viewport.xMin-1&&bounds.yMin>=viewport.yMin-1&&
                        bounds.xMax<=viewport.xMax+1&&bounds.yMax<=viewport.yMax+1)return label;
                }
            return null;
        }
        IEnumerator QuestProbe74(){
            deadline74=Time.realtimeSinceStartup+440;
            page=0;cleanFrame=false;
            for(int k=0;k<40;k++)yield return null;
            bool ready74=auditTarget==null&&live14&&CanHold14&&missions13!=null&&Pad16.On;
            Check74(ready74,$"phone={live14} pad={Pad16.On} size={Screen.width}");
            if(!ready74)yield break;
            var host=Pad16.Host;
            host.pad16ProbeStarted=host.pad16Probe=true;
            host.pad16Virtual=InputSystem.AddDevice<Gamepad>();
            var old=new Vector2Int(Screen.width,Screen.height);
            var shops=FindAnyObjectByType<Shops15Host>();
            var homes=FindAnyObjectByType<Homes16Host>();
            var skills=FindAnyObjectByType<Skills16>();
            var saved=new Valley.Store();SaveQuest74(saved);
            try{
                foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(2560,1440),new Vector2Int(3440,1440)}){
                    bool resizing=size.x!=1280;
                    Screen.SetResolution(size.x,size.y,false);
                    for(int k=0;k<12;k++)yield return null;
                    Check74(Screen.width==size.x&&Screen.height==size.y,$"requested={size} actual={Screen.width}x{Screen.height}");
                    if(resizing){
                        Check74(up14&&Showing14==Screen14.Home&&lift14>=1,$"resize {size} phone={up14} screen={Showing14} lift={lift14}");
                        yield return Picture74(size.x+"-resize-home",true);
                    }
                    foreach(bool pad in new[]{false,true}){
                        host.pad16UsingPad=pad;
                        string tag=size.x+(pad?"-pad-":"-keys-");
                        bool capture=pad||size.x<=2560;
                        SetQuest74(default);filter74=0;Lower14();page=0;banner14=null;
                        yield return Input74(pad,Cmd.Phone,GamepadButton.DpadUp);
                        for(int k=0;k<90&&lift14<1;k++)yield return null;
                        yield return Picture74(tag+"home",capture);
                        yield return Input74(pad,Cmd.Previous,GamepadButton.DpadLeft);
                        yield return Input74(pad,Cmd.Select,GamepadButton.South);
                        bool finding=up14&&Showing14==Screen14.Journal&&tab74==1;
                        Check74(finding,$"{tag} find presses=2 phone={up14} screen={Showing14} tab={tab74}");
                        yield return Picture74(tag+"find",capture);
                        // Active counts actions, so only compare missions on Find.
                        if(!finding){
                            Lower14();page=0;Window16Shut();
                            if(pad&&size.x!=3440){Raise14();yield return null;}
                            continue;
                        }
                        Audit74();
                        int chosen=journal31.FindIndex(m=>Index47(m)>=0);
                        if(chosen<0){Check74(false,"trackable missions=0");yield break;}
                        var selected=journal31[chosen];
                        focus14[(int)Screen14.Journal]=chosen;
                        yield return Input74(pad,Cmd.Select,GamepadButton.South);
                        var store=new Valley.Store();SaveQuest74(store);string json=store.ToJson();
                        LoadQuest74(new Valley.Store());
                        Check74(!HasQuest74,"legacy save tracked=0");
                        store.FromJson(json);LoadQuest74(store);yield return null;yield return null;Collect31();
                        Check74(IsQuest74(selected)&&present74&&Guide46==Index47(selected),$"reload bytes={json.Length} guide={Guide46} expected={Index47(selected)}");
                        yield return Input74(pad,Cmd.Next,GamepadButton.RightShoulder);
                        Check74(tab74==2,$"done tab={tab74}");
                        yield return Picture74(tag+"done",capture);
                        yield return Input74(pad,Cmd.Next,GamepadButton.RightShoulder);
                        Check74(tab74==0&&JournalCount31()>=3,$"active tab={tab74} actions={JournalCount31()}");
                        yield return Picture74(tag+"active",capture);
                        yield return Input74(pad,Cmd.Select,GamepadButton.South);
                        yield return Picture74(tag+"quest-map",capture,pageView:true);
                        var point=i5aView.Project(selected.at);
                        int leader=marks31.FindIndex(m=>m.tracked74&&!m.grouped);
                        float radius=leader>=0&&map31!=null?map31.Radius74(MapPoint31(leader)):0;
                        Check74(page==1&&Vector2.Distance(point,i5aView.mid)<30&&radius>=17,$"map point={point} center={i5aView.mid} radius={radius}");
                        yield return Input74(pad,Cmd.Pause,GamepadButton.East);
                        Check74(up14&&Showing14==Screen14.Journal,$"return depth={depth14} page={page}");
                        Lower14();page=0;
                        // Offers and conversations temporarily own the quest space.
                        float until=Time.realtimeSinceStartup+25;
                        while((!SideTask46||SceneBox46||Side15Host.Events16SideBusy||lift14>0)&&Time.realtimeSinceStartup<until)yield return null;
                        yield return null;yield return null;
                        int dir=Mathf.RoundToInt(WorldData.Heading(selected.at-player)*4/Mathf.PI)&7;
                        var direction=HudWord74(directions31[dir]);
                        var distance=HudWord74(missions13Distance);
                        var title=HudWord74(selected.name);
                        if(direction==null||distance==null||title==null){
                            var doc=FindAnyObjectByType<Hud>()?.Document;
                            Debug.Log($"quest74 HUD {State74(doc,doc?.rootVisualElement?.Q("missions"))} offer={missions13Offer} task={SideTask46} scene={SceneBox46} aiming={missions13Aiming} tracked={present74}");
                        }
                        Check74(direction!=null&&distance!=null&&title!=null&&direction.worldBound.x>distance.worldBound.x&&title.worldBound.y<distance.worldBound.y,
                            $"HUD heading={dir} distance={Mathf.Sqrt(selected.d2):F0} bearingX={direction?.worldBound.x} distanceX={distance?.worldBound.x}");
                        if(capture||direction==null||distance==null||title==null)yield return Shot("quest74-"+tag+"hud");
                        foreach(Screen14 screen in System.Enum.GetValues(typeof(Screen14))){
                            if(screen==Screen14.Home||screen==Screen14.Journal)continue;
                            up14=true;Caller14(0);giver47=Index47(selected);
                            Go14(screen,true);
                            if(screen==Screen14.Giver){Go14(Screen14.Journal,true);Go14(screen);}
                            for(int k=0;k<90&&lift14<1;k++)yield return null;
                            yield return Picture74(tag+screen,capture);
                            if(screen==Screen14.Market){
                                for(int n=1;n<=3;n++){
                                    yield return Input74(pad,Cmd.Next,GamepadButton.RightShoulder);
                                    yield return Picture74(tag+"market-"+n,capture);
                                }
                                focus14[(int)screen]=Market15ListTop;
                                yield return Input74(pad,Cmd.Select,GamepadButton.South);
                                Check74(market15Page==1,$"company={market15Page}");
                                yield return Picture74(tag+"company",capture);
                                yield return Input74(pad,Cmd.Back,GamepadButton.East);
                            }
                            if(screen==Screen14.Feed){
                                yield return Input74(pad,Cmd.Next,GamepadButton.RightShoulder);
                                yield return Picture74(tag+"reminders",capture);
                                yield return Input74(pad,Cmd.Next,GamepadButton.RightShoulder);
                            }
                            if(screen==Screen14.Feed&&Rows14()>FeedTop21+1){
                                focus14[(int)screen]=FeedTop21+1;
                                yield return Input74(pad,Cmd.Select,GamepadButton.South);
                                Check74(feedPage21==1,$"post page={feedPage21}");
                                yield return Picture74(tag+"post",capture);
                                yield return Input74(pad,Cmd.Back,GamepadButton.East);
                            }
                            int before=depth14;
                            yield return Input74(pad,Cmd.Back,GamepadButton.East);
                            Check74(depth14<before||!up14,$"{screen} back={depth14} from={before}");
                        }
                        Lower14();
                        lastPause74=null;
                        yield return Input74(pad,Cmd.Pause,GamepadButton.Start);
                        yield return null;yield return null;
                        Check74(page==3&&I2FocusedMenuButton=="resume",$"{tag} pause={page} focus={I2FocusedMenuButton}");
                        if(pad){
                            foreach(string target74 in new[]{"map74","quests74","save74","options74"}){
                                yield return PadPress47(GamepadButton.DpadRight);
                                Check74(I2FocusedMenuButton==target74,$"{tag} expected={target74} focus={I2FocusedMenuButton}");
                            }
                            if(I2FocusedMenuButton=="options74"){
                                yield return PadPress47(GamepadButton.South);
                                Check74(page==Options74,$"options page={page}");
                            }
                        }
                        page=0;yield return null;
                        foreach(var (id,label) in new[]{(3,"pause"),(Options74,"options"),(Gfx15Page,"picture"),(1,"map"),(2,"journal"),(Coop16PageId,"friends"),(I4PadPage,"controls"),(I4KeysPage,"keys")}){
                            if(id==1)OpenMap();else page=id;
                            yield return null;yield return null;
                            yield return Picture74(tag+label,capture,pageView:true);
                            Check74(page==id,$"{label} page={page} expected={id}");
                            yield return Input74(pad,Cmd.Pause,GamepadButton.East);
                            Check74(page!=id,$"{label} back={page} from={id}");
                            page=0;yield return null;
                        }
                        var seen=new System.Collections.Generic.HashSet<int>();
                        for(int i=0;shops!=null&&i<Shops15Places.All.Length;i++){
                            int kind=Shops15Places.All[i].kind;
                            if(!seen.Add(kind))continue;
                            shops.Tour21(i);yield return null;
                            yield return Picture74(tag+"shop-"+kind,capture,shops.Menu74);
                            if(window16)yield return Input74(pad,Cmd.Pause,GamepadButton.East);
                            Check74(page==0&&!window16&&!Pad16.OverMenu,$"shop={kind} open={Pad16.OverMenu}");shops.Shops15Close();page=0;
                        }
                        Check74(seen.Count>=5,$"shop types={seen.Count}");
                        if(Shops15Host.Store30Open("Counter")){
                            yield return Picture74(tag+"counter",capture,shops.Counter74);
                            if(window16)yield return Input74(pad,Cmd.Pause,GamepadButton.East);
                            Check74(page==0&&!window16&&!Shops15Host.Store30Up,"counter back=1");shops.Shops15Close();page=0;
                        }else Check74(false,"counter open=0");
                        homes.Tour21(0);yield return null;
                        yield return Picture74(tag+"house",capture,homes.Menu74);
                        if(window16)yield return Input74(pad,Cmd.Pause,GamepadButton.East);
                        Check74(page==0&&!window16&&!Pad16.OverMenu,"home back=1");homes.Homes16Close();page=0;
                        skills.Skills16OpenPage();yield return null;
                        yield return Picture74(tag+"skills",capture,skills.Menu74);
                        if(window16)yield return Input74(pad,Cmd.Pause,GamepadButton.East);
                        Check74(page==0&&!window16&&skills.Menu74.Root?.panel==null,"skills back=1");skills.Skills16ClosePage();page=0;
                        Switch30Show(true);
                        yield return Picture74(tag+"characters",capture,Switch30Menu);
                        yield return Input74(pad,Cmd.Back,GamepadButton.East);
                        Check74(!Switch30Open&&up14&&Showing14==Screen14.Home,$"characters back=1 strip={Switch30Open} phone={up14} screen={Showing14}");
                        if(!pad||size.x==3440)Lower14();
                        else for(int k=0;k<90&&lift14<1;k++)yield return null;
                    }
                }
                if(HasQuest74&&Index47(quest74)>=0&&Missions13Begin(Index47(quest74))){
                    for(int k=0;k<6;k++)yield return null;
                    var notice=HudWord74("New step");var goal=HudWord74(missions13.GoalText);
                    Check74(notice!=null&&goal!=null&&notice.worldBound.y<goal.worldBound.y,$"new step y={notice?.worldBound.y} goal y={goal?.worldBound.y}");
                    yield return Shot("quest74-new-step");
                    float start=Time.unscaledTime;
                    while(Time.unscaledTime-start<3.2f)yield return null;
                    Check74(HudWord74("New step")==null,$"notice cleared seconds={Time.unscaledTime-start:F1}");
                    OpenQuests74();
                    for(int k=0;k<90&&lift14<1;k++)yield return null;
                    yield return Picture74("running",true);
                    missions13.Quit();Missions13Drain();Lower14();
                }else Check74(false,"running quest started=0");
                finished74=true;
            }finally{
                LoadQuest74(saved);Screen.SetResolution(old.x,old.y,false);
                InputSystem.RemoveDevice(host.pad16Virtual);host.pad16Virtual=null;
                Check74(finished74&&failures74==0,$"finished={finished74} failures={failures74}");
            }
        }
    }
}
#endif
