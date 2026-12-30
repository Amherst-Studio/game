using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Amherst
{
    // The controller in the full-screen pages: its list on the pause card, its settings, the key bindings and the map cursor.
    public sealed partial class Homecoming
    {
        internal const int I4PadPage=32,I4KeysPage=33;

        string[] i4PauseKeys,i4PadKeys;
        int i4PauseDevice=-1,i4KeysStamp;
        static readonly string[] i4PadDoes={"Walk   /   gas and brake","Jump   /   handbrake","Get in or out","Look around","Talk, shop, home   /   run or horn","Map   /   phone   /   hold for weapons",
            "Punch or lights   /   back or view","Action wheel on foot / driving","Radio while driving"};
        string[] i4KeyDoes;

        internal void I4Back(){
            if(I5aKeyboardOpen)return;
            if(page!=0)MenuCue76(page==3&&!typing?"close":"back");
            if(typing)typing=false;
            else if(page==1&&fromQuest74){fromQuest74=false;OpenQuests74();}
            else if(page==1&&fromPhoneMap74){
                page=0;fromPhoneMap74=false;returnFrame74=Time.frameCount;
                if(CanHold14){up14=true;Go14(Screen14.Home,true);focus14[0]=2;}
            }
            else if(page==Talk132Page)page=Options74;
            else if(page==Coop16PageId)Coop16ClosePage(fromOptions74?Options74:3);
            else if(page==I4KeysPage&&Pad16.On)page=I4PadPage;
            else if(page==I4PadPage||page==I4KeysPage||page==Gfx15Page)page=fromOptions74?Options74:3;
            else page=page==Options74||fromPause74&&page!=3?3:0;
        }

        // The pause card names the controls of whatever the player is using.
        void I4PauseUpdate(){
            int device=Pad16.UsingPad?1:0,stamp=Pad16Hints.Stamp;
            if(i4PauseDevice==stamp)return;
            var rows=i2Root.Q("shortcuts");
            i4PauseDevice=stamp;
            if(device>0)i4PadKeys=I4PadNames();
            for(int i=0;i<rows.childCount;i++){
                I5aText((Label)rows[i][0],device>0?i4PadKeys[i]:Pad16.Text(i4PauseKeys[i]));
                I5aText((Label)rows[i][1],device>0?i4PadDoes[i]:Pad16.Text(i4KeyDoes[i]));
            }
        }
        static string[] I4PadNames(){
            string Pair(string first,string second){
                string one=Pad16.Text(first),two=Pad16.Text(second);
                return one==two?one:one+" / "+two;
            }
            return new[]{Pad16.Text("{Move}   /   {Brake} {Gas}"),Pair("{Jump}","{Handbrake}"),Pair("{Board}","{Dismount}"),Pad16.Text("{Look}"),
                Pad16.Text("{Talk} / ")+Pair("{Sprint}","{Horn}"),Pad16.Text("{OpenMap} / {Raise} / {PadKnife}"),Pair("{Punch}","{Headlights}")+"   /   "+Pair("{Cancel}","{View}"),
                Pair("{Tune}","{Wheel}")+Pad16.Text(" + {Look}"),Pad16.Text("{Tune} + {Look}")};
        }

        void I4PadOpen(){
            var pad=Pad16.Host;
            if(pad==null){page=3;return;}
            I2Bind("keys",()=>page=I4KeysPage);
            I2Bind("pad-back",I4Back);
            I4Slider("dead",pad.pad16Dead,v=>pad.pad16Dead=v);
            I4Slider("curve",pad.pad16Curve,v=>pad.pad16Curve=v);
            I4Slider("look-x",pad.pad16LookX,v=>pad.pad16LookX=v);
            I4Slider("look-y",pad.pad16LookY,v=>pad.pad16LookY=v);
            I4Toggle("invert",pad.pad16Invert,v=>pad.pad16Invert=v);
            I4Slider("mouse132",pad.mouse132Speed,v=>pad.mouse132Speed=v);
            I4Toggle("mouse-invert132",pad.mouse132Invert,v=>pad.mouse132Invert=v);
            I4Toggle("rumble",pad.pad16Rumble,v=>pad.pad16Rumble=v);
            I4Toggle("southpaw",pad.pad16Southpaw,v=>pad.pad16Southpaw=v);
            I4Toggle("hold81",pad.hold81,v=>pad.hold81=v);
            I4Toggle("shift-for-me",pad.pad20ShiftForMe,v=>pad.pad20ShiftForMe=v);
            i2Root.RegisterCallback<DetachFromPanelEvent>(_=>pad.Pad16Save());
            i2Root.Q("dead").Focus();
        }
        void I4Slider(string name,float value,Action<float> change){
            var slider=i2Root.Q<Slider>(name);
            slider.SetValueWithoutNotify(value);
            slider.RegisterValueChangedCallback(ev=>change(ev.newValue));
            // Unity's own step for a stick or an arrow key is about a hundredth of the range.
            slider.RegisterCallback<NavigationMoveEvent>(ev=>{
                int step=ev.direction==NavigationMoveEvent.Direction.Right?1:ev.direction==NavigationMoveEvent.Direction.Left?-1:0;
                if(step==0)return;
                slider.value+=step*slider.range*.05f;
                slider.focusController.IgnoreEvent(ev);
                ev.StopImmediatePropagation();
            },TrickleDown.TrickleDown);
        }
        void I4Toggle(string name,bool value,Action<bool> change){
            var toggle=i2Root.Q<Toggle>(name);
            toggle.SetValueWithoutNotify(value);
            toggle.RegisterValueChangedCallback(ev=>change(ev.newValue));
        }

        bool i4KeysListening;
        void I4KeysOpen(){
            var list=i2Root.Q<ScrollView>("bindings");
            foreach(var action in Actions.Buttons){
                var row=new VisualElement{userData=action};
                row.AddToClassList("binding");
                row.Add(new Label(I4KeyTitle(action)));
                var button=new UnityEngine.UIElements.Button();
                button.clicked+=()=>Actions.Listen(action);
                button.RegisterCallback<FocusInEvent>(_=>list.ScrollTo(row));
                row.Add(button);
                list.Add(row);
            }
            I2Bind("standard",()=>Actions.Standard());
            I2Bind("keys-back",I4Back);
            i2Root.Q<UnityEngine.UIElements.Button>("cancel").clicked+=Actions.Cancel;
            i2Root.RegisterCallback<DetachFromPanelEvent>(_=>Actions.Cancel());
            I4KeysShow();
            list[0][1].Focus();
        }
        void I4KeysUpdate(){
            if(i4KeysListening!=Actions.Listening||i4KeysStamp!=Pad16Hints.Stamp)I4KeysShow();
        }
        void I4KeysShow(){
            i4KeysListening=Actions.Listening;i4KeysStamp=Pad16Hints.Stamp;i4PauseDevice=-1;
            I5aText(i2Root.Q<Label>("help"),i4KeysListening?"Press a new control on the same device, or wait 8 seconds to cancel":
                "Choose a binding to change it. Orange means a control is used twice.");
            I5aShow(i2Root.Q("cancel"),i4KeysListening);
            I5aShow(i2Root.Q("standard"),!i4KeysListening);
            I5aShow(i2Root.Q("keys-back"),!i4KeysListening);
            foreach(var row in i2Root.Q<ScrollView>("bindings").Children()){
                var action=(InputAction)row.userData;
                var button=(UnityEngine.UIElements.Button)row[1];
                I5aText(button,!action.enabled?"Listening…":PadGlyph.Path(action.bindings[0].effectivePath)??action.GetBindingDisplayString(0));
                button.EnableInClassList("twice",Actions.Duplicate(action));
            }
        }
        static string I4KeyTitle(InputAction action){
            string device=Actions.Device(action),context=action.actionMap.name;
            string title=System.Text.RegularExpressions.Regex.Replace(action.name,"([a-z])([A-Z])","$1 $2");
            if(action.name=="Talk132")title="Push to talk";
            if(action.name=="PadTalk132")title="Push to talk / first button";
            if(action.name=="PadTalk132Hold")title="Push to talk / second button";
            if(device=="Mouse")context="Gameplay";
            if(device=="Keyboard"){
                switch(action.name){
                    case "Forward":title="Forward / Gas";context="Movement";break;
                    case "ReverseDrop":title="Reverse / Drop";context="Movement";break;
                    case "Left":case "Right":context="Movement";break;
                    case "JumpBrake":title="Jump / Brake / Skip";context="Movement";break;
                    case "Run":case "RunAlt":title+=" / Push";context="Movement";break;
                    case "Interact":title="Interact / Horn";context="General";break;
                    case "Up":case "Down":case "Previous":case "Next":context="Phone + movement";break;
                }
            }
            return device+"    /    "+context+"    /    "+title;
        }

        // Keep the free aim separate from the snapped cursor so small movements can escape a marker.
        internal Vector2 i4Cursor;
        Vector2 pad30Aim,pad30PinAim;
        WorldData.Stop pad30Placed;
        bool pad30Search;
        float pad30Zoom=.14f,pad30Held;
        bool pad30Active,pad30Opening;
        int pad30Group,pad30Kind,pad30Revision,pad30Metres;
        string pad30Caption;
        VisualElement pad30Map;
        Label pad30Target,pad30Controls;
        static readonly string[] Pad30Groups={"All","Places","Mission","Set-up","Job","Race","Rally","Event","Game","Shop","Goal","Bus","People"};
        struct Pad30Mark {
            internal Vector2 point;
            internal int group,id,row;
            internal string name;
        }
        readonly System.Collections.Generic.List<Pad30Mark> pad30Marks=new System.Collections.Generic.List<Pad30Mark>(64);
        void Pad30Open(){
            pad30Map=i2Root.Q("map");
            pad30Target=i2Root.Q<Label>("pad30-target");
            pad30Controls=i2Root.Q<Label>("pad30-controls");
            pad30Active=false;
            pad30Opening=Pad16.UsingPad&&!fromQuest74;
            pad30Search=false;
            pad30Group=0;
            pad30Kind=-1;
            pad30Caption=null;
            i2Root.RegisterCallback<NavigationMoveEvent>(ev=>{
                if(Pad30OwnsInput()){i2Root.focusController.IgnoreEvent(ev);ev.StopImmediatePropagation();}
            },TrickleDown.TrickleDown);
            i2Root.RegisterCallback<NavigationSubmitEvent>(ev=>{
                if(Pad30OwnsInput())ev.StopImmediatePropagation();
            },TrickleDown.TrickleDown);
        }
        bool Pad30OwnsInput()=>Pad16.UsingPad&&!typing&&i5aEditing==null;
        void Pad30Add(Vector2 point,string name,int group,int id=PinId){
            pad30Marks.Add(new Pad30Mark{point=point,name=name,group=group,id=id});
        }
        void Pad30Collect(){
            pad30Marks.Clear();
            for(int i=0;i<data.stops.Length;i++)Pad30Add(data.stops[i].position,data.stops[i].name,1,i);
            if(target==PinId&&!Pin31(pin.position))Pad30Add(pin.position,pin.name,1);
            if(selection==PinId&&previewPin!=null&&previewPin!=pin)Pad30Add(previewPin.position,previewPin.name,1);
            for(int i=0;i<marks31.Count;i++){
                var m=marks31[i];
                if(Visible31(m))pad30Marks.Add(new Pad30Mark{point=m.at,name=m.name,group=Group31(m),id=PinId,row=i+1});
            }
            if(Switch30Lives!=null)for(int i=0;i<CandidoRoster;i++)
                if(i!=traveler)Pad30Add(Switch30Lives[i].map,Switch30Name(i),People31);
            if(live14&&meetAt14!=null)Pad30Add(meet14,"Meeting point",People31);
            if(live14&&ride14.Wanted&&rideCar14!=null&&!aboard14)Pad30Add(rideCar14.lane,"Your ride",People31);
            if(coop16On)for(int i=0;i<coop16Guests.Length;i++)
                if(Coop16Player(i,out var p,out _))Pad30Add(p,coop16Guests[i].name,People31);
        }
        void Pad30Hints(){
            pad30Kind=Pad16Hints.Kind();
            pad30Revision=Pad16Hints.Stamp;
            i5aMapHint.text=Pad16.Text("{Close}   BACK");
            pad30Controls.text=Pad16.Text(
                "{Move} Move   {LeftStep}{UpStep}{DownStep}{RightStep} Jump   {Wheel} / {Tune} Prev / next   {Glance} Filter   {Brake} / {Gas} Zoom\n"+
                "{Click} Set / clear   {Pin} Center   "+
                (Pad16Riding?"{Dismount} ":"{Board} ")+(Coop16Riding||aboard14?"Hold to go there   ":"Ride / hold to go there   ")+
                (walking&&!Pad16Riding&&!aboard14&&!Coop16Riding?"{Sprint} Search   ":"{Horn} Search   ")+"{Close} Back");
        }
        bool Pad30Update(){
            bool active=Pad30OwnsInput();
            var view=i5aViewport.layout;
            I5aShow(i5aCursor,active);
            I5aShow(pad30Target,active);
            I5aShow(pad30Controls,active);
            if(active!=pad30Active){
                pad30Active=active;
                pad30Map.EnableInClassList("pad30",active);
                if(active){
                    if(pad30Opening){mapCenter=player;zoom=pad30Zoom;}
                    pad30Aim=i4Cursor=view.center;
                    pad30Held=0;
                    pad30Kind=-1;
                    if(pad30Search&&selection==PinId&&previewPin!=null){
                        mapCenter=previewPin.position;
                        pad30Group=0;
                    }
                    pad30Search=false;
                    pad30Caption=null;
                }
            }
            pad30Opening=false;
            if(!active)return false;
            var pad=Pad16.Host;
            if(pad30Kind!=Pad16Hints.Kind()||pad30Revision!=Pad16Hints.Stamp)Pad30Hints();
            if(pad.pad30Find){pad30Search=true;I5aKeys(i5aFinder);return true;}
            // The world continues to move while a guest or host has the map open.
            Pad30Collect();
            if(pad.pad30Center){mapCenter=player;pad30Aim=i4Cursor=view.center;}
            if(pad.filter31){
                int group=pad30Group;
                do{
                    group=(group+1)%Pad30Groups.Length;
                    if(group==0)break;
                    bool any=false;
                    foreach(var m in pad30Marks)if(m.group==group){any=true;break;}
                    if(any)break;
                }while(true);
                Filter31(group);
            }
            if(pad.pad30Cycle!=0)Step31(pad.pad30Cycle);
            float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
            if(pad.pad16MenuZoom!=0){
                float old=zoom;
                Pad16ZoomBy(-pad.pad16MenuZoom*dt*16);
                Pad16Pan((i4Cursor-view.center)*(1/zoom-1/old));
                pad30Aim=i4Cursor;
            }
            pad30Zoom=zoom;
            Arrange31();
            Vector2 push=new Vector2(pad.pad16MenuStick.x,-pad.pad16MenuStick.y);
            pad30Held=push==Vector2.zero?0:Mathf.Min(1,pad30Held+dt*5);
            Vector2 requested=pad30Aim;
            if(pad.pad30Jump!=Vector2.zero){
                Vector2 dir=pad.pad30Jump.normalized;
                float best=float.PositiveInfinity;
                foreach(var m in pad30Marks){
                    if(!Pad30InGroup(m))continue;
                    var delta=view.center+(m.point-mapCenter)*zoom+Shift31(m.row-1)-i4Cursor;
                    float along=Vector2.Dot(delta,dir);
                    if(along<.01f)continue;
                    float score=delta.sqrMagnitude/along;
                    if(score<best){best=score;requested=i4Cursor+delta;}
                }
            }else{
                float slow=1;
                if(push!=Vector2.zero)foreach(var m in pad30Marks){
                    if(!Pad30InGroup(m))continue;
                    float d=(view.center+(m.point-mapCenter)*zoom+Shift31(m.row-1)-pad30Aim).sqrMagnitude;
                    if(d<900)slow=Mathf.Min(slow,Mathf.Lerp(.53f,1,d/900));
                }
                requested+=push*(view.width/3*dt*Mathf.Lerp(.18f,1,pad30Held)*slow);
            }
            pad30Aim=new Vector2(Mathf.Clamp(requested.x,view.xMin+24,view.xMax-24),
                Mathf.Clamp(requested.y,view.yMin+126,view.yMax-96));
            if(requested!=pad30Aim)Pad16Pan((pad30Aim-requested)/zoom);
            i4Cursor=pad30Aim;
            float radius=14*14;
            var hit=new Pad30Mark{point=mapCenter+(pad30Aim-view.center)/zoom,id=PinId,name="Custom stop"};
            foreach(var m in pad30Marks){
                if(!Pad30InGroup(m))continue;
                var pixel=view.center+(m.point-mapCenter)*zoom+Shift31(m.row-1);
                float d=(pixel-pad30Aim).sqrMagnitude;
                if(d>radius||d==radius&&m.row!=hover31+1)continue;
                radius=d;hit=m;i4Cursor=pixel;
            }
            hover31=hit.row-1;
            i5aCursor.style.left=i4Cursor.x-7;
            i5aCursor.style.top=i4Cursor.y-7;
            bool same=target>=0&&(target==PinId?
                hit.id==PinId&&(hit.point==pin.position||pin==pad30Placed&&hit.point==pad30PinAim):hit.id==target);
            if(pad.pad16MenuPin||pad.pad30Ride||pad.map126Go){
                if(same&&!pad.pad30Ride&&!pad.map126Go){Navigate(-1);MenuCue76("back");preview=null;pad30Placed=null;}
                else{
                    if(hit.id==PinId){
                        if(same)previewPin=pin;
                        else if(previewPin==null||previewPin.position!=hit.point)previewPin=data.Pin(hit.point,hit.name);
                        pad30Placed=previewPin;
                        pad30PinAim=hit.point;
                    }
                    selection=hit.id;
                    if(pad.map126Go){Map126Go();return true;}
                    if(pad.pad30Ride){I5aRide();return true;}
                    if(selection==PinId)pin=previewPin;
                    Navigate(selection);MenuCue76("waypoint");
                    preview=route;tripLength=remaining;
                }
                pad30Caption=null;
                same=target>=0;
            }
            int metres=hit.group==0?-1:Mathf.RoundToInt(Vector2.Distance(player,hit.point));
            if(pad30Caption!=hit.name||pad30Metres!=metres||pad30Same!=same){
                pad30Caption=hit.name;pad30Metres=metres;pad30Same=same;
                pad30Target.text=Pad30Groups[pad30Group]+"    /    "+hit.name+(metres<0?"":"    "+DistanceText(metres))+(same?"    /    Waypoint":"");
            }
            return true;
        }
        bool pad30Same;
        bool Pad30InGroup(Pad30Mark m)=>pad30Group==0||m.group==pad30Group;
    }
}
