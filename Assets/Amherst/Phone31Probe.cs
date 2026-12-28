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
            Check47(open>0&&bad+closed+order==0&&count>0&&Index47(journal31[0])==hattie46,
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
                if(box.x!=46||box.height!=21)continue;
                foreach(var a in missions13Book.Activities){
                    string title=a.Texts[a.Title];
                    var size=label.MeasureTextSize(title,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
                    measured++;
                    if(size.y>box.height+1||size.x>box.width&&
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
            AuditJobs47();
            yield return Key14(Key.Enter);
            Check47(missions13Tracked<0&&target<0,$"clear tracked={missions13Tracked} target={target}");
            Go14(Screen14.Home,true);
            yield return Settle(4);
            void ClickSheet(Vector2 point)=>I5bClick(glass14.position+(point+Vector2.one*Rim14)*(glass14.width/PhoneWide14));
            ClickSheet(Phone14ComputeAppLayout(9).touch.center);
            yield return Settle(4);
            ClickSheet(new Vector2(120,96));
            yield return Settle(4);
            Check47(Showing14==Screen14.Journal&&Aim46&&Guide46==hattie46,
                $"mouse clicks=2 guide={Guide46} screen={(int)Showing14}");
            ClickSheet(new Vector2(120,96));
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
    }
}
#endif
