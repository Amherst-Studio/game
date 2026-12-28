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
        static readonly string[] i4PadDoes={"Walk   /   gas and brake","Jump   /   handbrake","Get in or out","Look around","Talk, shop, home   /   run or horn","Map   /   phone   /   knife",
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
            return Array.ConvertAll(new[]{"Left stick   /   triggers",Pair(Cmd.Jump,Cmd.Handbrake,a),
                Pair(Cmd.Board,Cmd.Dismount,y),"Right stick",
                Actions.Label(Cmd.Talk,"D-pad right")+" / "+Pair(Cmd.Sprint,Cmd.Horn,"L-stick click"),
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

        // The stick moves the map's cursor and pans at the edges, the triggers or the other stick zoom, X sets the pin.
        internal Vector2 i4Cursor=new Vector2(640,360);
        void I4MapPad(Pad16Host pad,float dt){
            var size=i2Root.contentRect.size;
            var push=new Vector2(pad.pad16MenuStick.x,-pad.pad16MenuStick.y);
            i4Cursor+=push*(dt*420);
            i4Cursor.x=Mathf.Clamp(i4Cursor.x,8,size.x-8);
            i4Cursor.y=Mathf.Clamp(i4Cursor.y,8,size.y-8);
            var view=i5aViewport.layout;
            if(!view.Contains(i4Cursor))return;
            if(push.sqrMagnitude>.2f&&(i4Cursor.x<view.x+47||i4Cursor.x>view.xMax-40||i4Cursor.y<40||i4Cursor.y>view.yMax-40))
                Pad16Pan(push*(-dt*180/Mathf.Max(.02f,zoom)));
            if(Mathf.Abs(pad.pad16MenuZoom)>.05f)Pad16ZoomBy(pad.pad16MenuZoom*dt*60);
            if(pad.pad16MenuPin)Pad16PinAt(mapCenter+(i4Cursor-view.center)/zoom);
        }
    }
}
