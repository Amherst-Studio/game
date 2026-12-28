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
        int i4PauseDevice=-1,i4PauseRevision;
        static readonly string[] i4PadDoes={"Walk   /   gas and brake","Run   /   handbrake","Get in or out","Look around","Talk, shop, home   /   horn","Map   /   phone   /   knife",
            "Punch or lights   /   back or view","Action wheel: journal, postcard, recover, time","Radio while driving"};
        string[] i4KeyDoes;

        internal void I4Back(){
            if(I5aKeyboardOpen)return;
            if(typing)typing=false;
            else page=page==I4KeysPage?I4PadPage:page==I4PadPage||page==Valley.PagePlay||page==Coop16PageId?3:0;
        }

        // The pause card names the controls of whatever the player is using.
        void I4PauseUpdate(){
            int device=Pad16.UsingPad?1+Pad16Hints.Kind():0;
            if(device==i4PauseDevice&&i4PauseRevision==Actions.Revision)return;
            var rows=i2Root.Q("shortcuts");
            if(i4PauseDevice<0){
                i4KeyDoes=new string[rows.childCount];
                for(int i=0;i<i4KeyDoes.Length;i++)i4KeyDoes[i]=((Label)rows[i][1]).text;
            }
            i4PauseDevice=device;i4PauseRevision=Actions.Revision;
            if(device>0)i4PadKeys=I4PadNames();
            for(int i=0;i<rows.childCount;i++){
                I5aText((Label)rows[i][0],device>0?i4PadKeys[i]:Pad16Hints.KeyboardText(i4PauseKeys[i])+(i==2?"   /   "+Actions.Label(Cmd.Knife,"H"):""));
                I5aText((Label)rows[i][1],device>0?i4PadDoes[i]:i4KeyDoes[i]);
            }
        }
        static string[] I4PadNames(){
            string a=Pad16Hints.Name("A"),b=Pad16Hints.Name("B"),x=Pad16Hints.Name("X"),y=Pad16Hints.Name("Y");
            string Pair(Cmd first,Cmd second,string label){
                string one=Actions.Label(first,label),two=Actions.Label(second,label);
                return one==two?one:one+" / "+two;
            }
            return Array.ConvertAll(new[]{"Left stick   /   triggers",Pair(Cmd.Sprint,Cmd.Handbrake,a),
                Pair(Cmd.Board,Cmd.Dismount,y),"Right stick",
                Actions.Label(Cmd.Talk,"D-pad right")+" / "+Actions.Label(Cmd.Horn,"L-stick click"),
                Actions.Label(Cmd.OpenMap,Pad16Hints.Name("View"))+" / "+Actions.Label(Cmd.Raise,"D-pad up")+" / "+Actions.Label(Cmd.PadKnife,"down"),
                Pair(Cmd.Punch,Cmd.Headlights,x)+"   /   "+Pair(Cmd.Cancel,Cmd.View,b),
                Actions.Label(Cmd.Wheel,"LB")+" + stick",Actions.Label(Cmd.Tune,"RB")+" + stick"},Pad16Sense.Words);
        }

        void I4PadOpen(){
            var pad=Pad16.Host;
            if(pad==null){page=3;return;}
            I2Bind("keys",()=>page=I4KeysPage);
            I2Bind("pad-back",()=>page=3);
            I4Slider("dead",pad.pad16Dead,v=>pad.pad16Dead=v);
            I4Slider("curve",pad.pad16Curve,v=>pad.pad16Curve=v);
            I4Slider("look-x",pad.pad16LookX,v=>pad.pad16LookX=v);
            I4Slider("look-y",pad.pad16LookY,v=>pad.pad16LookY=v);
            I4Toggle("invert",pad.pad16Invert,v=>pad.pad16Invert=v);
            I4Toggle("rumble",pad.pad16Rumble,v=>pad.pad16Rumble=v);
            I4Toggle("southpaw",pad.pad16Southpaw,v=>pad.pad16Southpaw=v);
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
            I2Bind("keys-back",()=>page=I4PadPage);
            i2Root.Q<UnityEngine.UIElements.Button>("cancel").clicked+=Actions.Cancel;
            i2Root.RegisterCallback<DetachFromPanelEvent>(_=>Actions.Cancel());
            I4KeysShow();
            list[0][1].Focus();
        }
        void I4KeysUpdate(){
            if(i4KeysListening!=Actions.Listening||i4PauseRevision!=Actions.Revision)I4KeysShow();
        }
        void I4KeysShow(){
            i4KeysListening=Actions.Listening;i4PauseRevision=Actions.Revision;i4PauseDevice=-1;
            I5aText(i2Root.Q<Label>("help"),i4KeysListening?"Press a new control on the same device, or wait 8 seconds to cancel":
                "Choose a binding to change it. Orange means a control is used twice.");
            I5aShow(i2Root.Q("cancel"),i4KeysListening);
            I5aShow(i2Root.Q("standard"),!i4KeysListening);
            I5aShow(i2Root.Q("keys-back"),!i4KeysListening);
            foreach(var row in i2Root.Q<ScrollView>("bindings").Children()){
                var action=(InputAction)row.userData;
                var button=(UnityEngine.UIElements.Button)row[1];
                I5aText(button,action.enabled?action.GetBindingDisplayString(0):"Listening…");
                button.EnableInClassList("twice",Actions.Duplicate(action));
            }
        }
        static string I4KeyTitle(InputAction action){
            string device=Actions.Device(action),context=action.actionMap.name;
            string title=System.Text.RegularExpressions.Regex.Replace(action.name,"([a-z])([A-Z])","$1 $2");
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
        static readonly string[] Pad30Groups={"All","Places","Jobs","Racing","People"};
        struct Pad30Mark {
            internal Vector2 point;
            internal int group,id;
            internal string name;
        }
        readonly System.Collections.Generic.List<Pad30Mark> pad30Marks=new System.Collections.Generic.List<Pad30Mark>(64);
        void Pad30Open(){
            pad30Map=i2Root.Q("map");
            pad30Target=i2Root.Q<Label>("pad30-target");
            pad30Controls=i2Root.Q<Label>("pad30-controls");
            pad30Active=false;
            pad30Opening=Pad16.UsingPad;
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
            if(target==PinId)Pad30Add(pin.position,pin.name,1);
            if(selection==PinId&&previewPin!=null&&previewPin!=pin)Pad30Add(previewPin.position,previewPin.name,1);
            if(valleyOn&&On(Valley.Sys.Missions)&&missions13!=null){
                if(missions13.State==Activities.State.Idle){
                    if(CandidoMapVisible)Pad30Add(CandidoSpot,"A man yelling at the CVS",2);
                    for(int i=0;i<missions13HasStart.Length;i++){
                        if(!missions13HasStart[i]||!Missions13Waiting(i))continue;
                        var a=missions13Book.Activities[i];
                        Pad30Add(missions13Starts[i],a.Texts[a.Title],2);
                    }
                }else for(int i=0;i<missions13.MarkerCount;i++){
                    var m=missions13.Markers[i];
                    Pad30Add(new Vector2(m.X,m.Y),"Mission objective",2);
                }
            }
            if(valleyOn){
                Events16Host.Events16Marks(events16MapSpots);
                foreach(var p in events16MapSpots)Pad30Add(p,"Event",2);
            }
            for(int i=0,n=Icons21;i<n;i++)Pad30Add(Icon21(i),event21.IconName(i),3);
            if(Live23Mark){
                Pad30Add(Circuit23.Arch,"Bay Road circuit",3);
                Pad30Add(Organizer30At,"Marge - race organizer",3);
            }
            if(Switch30Lives!=null)for(int i=0;i<CandidoRoster;i++)
                if(i!=traveler)Pad30Add(Switch30Lives[i].map,Switch30Name(i),4);
            if(live14&&meetAt14!=null)Pad30Add(meet14,"Meeting point",4);
            if(live14&&ride14.Wanted&&rideCar14!=null&&!aboard14)Pad30Add(rideCar14.lane,"Your ride",4);
            if(coop16On)for(int i=0;i<coop16Guests.Length;i++)
                if(Coop16Player(i,out var p,out _))Pad30Add(p,"Friend",4);
        }
        void Pad30Hints(){
            string Key(Cmd cmd,string name)=>Actions.Label(cmd,Pad16Hints.Name(name));
            pad30Kind=Pad16Hints.Kind();
            pad30Revision=Actions.Revision;
            i5aMapHint.text=Key(Cmd.Close,"B")+"   CLOSE";
            pad30Controls.text=Pad16Sense.Words(
                "Stick  Move     D-pad  Jump     "+Key(Cmd.Wheel,"LB")+" / "+Key(Cmd.Tune,"RB")+"  Group     Other stick or "+
                Key(Cmd.Brake,"LT")+" / "+Key(Cmd.Gas,"RT")+"  Zoom\n"+
                Key(Cmd.Click,"A")+"  Set / clear     "+Key(Cmd.Pin,"X")+"  Center     "+
                (Coop16Riding||aboard14?"":Key(Pad16Riding?Cmd.Dismount:Cmd.Board,"Y")+"  Guided ride     ")+Key(walking&&!Pad16Riding&&!aboard14&&!Coop16Riding?Cmd.Jump:Cmd.Horn,"L-stick click")+"  Search     "+Key(Cmd.Close,"B")+"  Close");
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
            if(pad30Kind!=Pad16Hints.Kind()||pad30Revision!=Actions.Revision)Pad30Hints();
            if(pad.pad30Find){pad30Search=true;I5aKeys(i5aFinder);return true;}
            // The world continues to move while a guest or host has the map open.
            Pad30Collect();
            if(pad.pad30Center){mapCenter=player;pad30Aim=i4Cursor=view.center;}
            if(pad.pad30Cycle!=0){
                do pad30Group=(pad30Group+pad.pad30Cycle+Pad30Groups.Length)%Pad30Groups.Length;
                while(pad30Group!=0&&!pad30Marks.Exists(Pad30InGroup));
                pad30Caption=null;
            }
            float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
            if(pad.pad16MenuZoom!=0){
                float old=zoom;
                Pad16ZoomBy(-pad.pad16MenuZoom*dt*16);
                Pad16Pan((i4Cursor-view.center)*(1/zoom-1/old));
                pad30Aim=i4Cursor;
            }
            pad30Zoom=zoom;
            Vector2 push=new Vector2(pad.pad16MenuStick.x,-pad.pad16MenuStick.y);
            pad30Held=push==Vector2.zero?0:Mathf.Min(1,pad30Held+dt*5);
            Vector2 requested=pad30Aim;
            if(pad.pad30Jump!=Vector2.zero){
                Vector2 dir=pad.pad30Jump.normalized;
                float best=float.PositiveInfinity;
                foreach(var m in pad30Marks){
                    if(!Pad30InGroup(m))continue;
                    var delta=view.center+(m.point-mapCenter)*zoom-i4Cursor;
                    float along=Vector2.Dot(delta,dir);
                    if(along<.01f)continue;
                    float score=delta.sqrMagnitude/along;
                    if(score<best){best=score;requested=i4Cursor+delta;}
                }
            }else{
                float slow=1;
                if(push!=Vector2.zero)foreach(var m in pad30Marks){
                    if(!Pad30InGroup(m))continue;
                    float d=(view.center+(m.point-mapCenter)*zoom-pad30Aim).sqrMagnitude;
                    if(d<900)slow=Mathf.Min(slow,Mathf.Lerp(.53f,1,d/900));
                }
                requested+=push*(view.width/3*dt*Mathf.Lerp(.18f,1,pad30Held)*slow);
            }
            pad30Aim=new Vector2(Mathf.Clamp(requested.x,view.xMin+24,view.xMax-24),
                Mathf.Clamp(requested.y,view.yMin+72,view.yMax-96));
            if(requested!=pad30Aim)Pad16Pan((pad30Aim-requested)/zoom);
            i4Cursor=pad30Aim;
            float radius=14*14;
            var hit=new Pad30Mark{point=mapCenter+(pad30Aim-view.center)/zoom,id=PinId,name="Custom stop"};
            foreach(var m in pad30Marks){
                if(!Pad30InGroup(m))continue;
                var pixel=view.center+(m.point-mapCenter)*zoom;
                float d=(pixel-pad30Aim).sqrMagnitude;
                if(d>=radius)continue;
                radius=d;hit=m;i4Cursor=pixel;
            }
            i5aCursor.style.left=i4Cursor.x-7;
            i5aCursor.style.top=i4Cursor.y-7;
            bool same=target>=0&&(target==PinId?
                hit.id==PinId&&(hit.point==pin.position||pin==pad30Placed&&hit.point==pad30PinAim):hit.id==target);
            if(pad.pad16MenuPin||pad.pad30Ride){
                if(same&&!pad.pad30Ride){Navigate(-1);preview=null;pad30Placed=null;}
                else{
                    if(hit.id==PinId){
                        if(same)previewPin=pin;
                        else if(previewPin==null||previewPin.position!=hit.point)previewPin=data.Pin(hit.point,hit.name);
                        pad30Placed=previewPin;
                        pad30PinAim=hit.point;
                    }
                    selection=hit.id;
                    if(pad.pad30Ride){I5aRide();return true;}
                    if(selection==PinId)pin=previewPin;
                    Navigate(selection);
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
