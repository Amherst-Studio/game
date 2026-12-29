using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool I3MenuTap(Cmd command)=>I1Tap(command);
        internal bool I3WindowTap(Cmd command)=>Window16Tap(Actions.Legacy(command));
    }

    // One instance per window. Only the child document is disabled on close.
    internal sealed class I3Menu
    {
        UIDocument document;
#if AMHERST_TESTS
        internal UIDocument Document74=>document;
#endif
        StyleSheet styles;
        bool missing;
        Label hint;
        string hintText;
        int stamp,opened57,padFrame57;
        NavigationSubmitEvent submit57;
        internal VisualElement Root { get; private set; }
        internal Action Refresh;

        internal bool Open(Transform parent,string layoutName,string prompt=null)
        {
            if(missing)return false;
            if(!document)
            {
                var panel=Resources.Load<PanelSettings>("AmherstPanel");
                var layout=Resources.Load<VisualTreeAsset>(layoutName);
                styles=Resources.Load<StyleSheet>(layoutName+"Styles");
                if(!panel||!panel.themeStyleSheet||!layout||!styles||!Resources.Load<StyleSheet>("Screens")
                    ||!Resources.Load<Font>("barlow600")
                    ||!Resources.Load<Font>("barlow800")||!Resources.Load<Font>("yellowtail400"))
                {
                    Debug.LogError("Cannot open "+layoutName+". Check UI/Resources for AmherstPanel, theme, layout, styles and menu fonts.");
                    missing=true;
                    return false;
                }
                var child=new GameObject(layoutName);
                child.SetActive(false);
                child.transform.SetParent(parent,false);
                document=child.AddComponent<UIDocument>();
                document.panelSettings=panel;
                document.visualTreeAsset=layout;
                // Window16 and the pause page are mutually exclusive.
                document.sortingOrder=0;
            }
            document.gameObject.SetActive(true);
            Root=document.rootVisualElement;
            Root.styleSheets.Add(styles);
            opened57=Time.frameCount;
            Root.RegisterCallback<NavigationSubmitEvent>(Submit57,TrickleDown.TrickleDown);
            Root.RegisterCallback<NavigationMoveEvent>(Move57,TrickleDown.TrickleDown);
            hint=Root.Q<Label>("close-hint");
            hintText=prompt??Pad16Hints.Either("{Select} Choose   {Pause} Back","{Click} Choose   {Close} Back");
            stamp=-1;
            return true;
        }

        // The rebound command owns South. Do not let the panel buy a second time.
        void Submit57(NavigationSubmitEvent ev)
        {
            if(Pad16.UsingPad&&Pad16.OverMenu&&ev!=submit57)
                ev.StopImmediatePropagation();
        }

        void Pad57()
        {
            if(!Pad16.OverMenu||!Pad16.UsingPad||Pad16.Lost||Time.frameCount==opened57||padFrame57==Time.frameCount)return;
            padFrame57=Time.frameCount;
            var button=Root.focusController?.focusedElement as Button;
            if(button==null||!Root.Contains(button)||!button.canGrabFocus||!button.visible||button.layout.width<=0)
            {
                // The button they stood on is gone after a deal. The next press finds another one and does no more.
                if(Actions.Tap(Cmd.Click)||Actions.Tap(Cmd.DownStep)||Actions.Tap(Cmd.UpStep)||Actions.Tap(Cmd.RightStep)||Actions.Tap(Cmd.LeftStep))
                    First62(Root)?.Focus();
                return;
            }
            if(Actions.Tap(Cmd.Click))Press57(button);
            else if(Actions.Tap(Cmd.DownStep))Step57(button,false,1);
            else if(Actions.Tap(Cmd.UpStep))Step57(button,false,-1);
            else if(Actions.Tap(Cmd.RightStep))Step57(button,true,1);
            else if(Actions.Tap(Cmd.LeftStep))Step57(button,true,-1);
        }

        static Button First62(VisualElement node)
        {
            if(!node.enabledInHierarchy||node.resolvedStyle.display==DisplayStyle.None)return null;
            if(node is Button button)return button.canGrabFocus&&button.visible&&button.layout.width>0?button:null;
            for(int i=0;i<node.childCount;i++)
            {
                var found=First62(node[i]);
                if(found!=null)return found;
            }
            return null;
        }

        void Press57(Button button)
        {
            using var submit=NavigationSubmitEvent.GetPooled(EventModifiers.None);
            submit57=submit;
            submit.target=button;
            try{button.SendEvent(submit);}
            finally{submit57=null;}
        }

        // Side steps stay on a row. Vertical steps take the nearest row first.
        void Move57(NavigationMoveEvent ev)
        {
            if(!(ev.target is Button from))return;
            bool horizontal=ev.direction==NavigationMoveEvent.Direction.Left||ev.direction==NavigationMoveEvent.Direction.Right;
            if(!horizontal&&ev.direction!=NavigationMoveEvent.Direction.Up&&ev.direction!=NavigationMoveEvent.Direction.Down)return;
            int sign=ev.direction==NavigationMoveEvent.Direction.Left||ev.direction==NavigationMoveEvent.Direction.Up?-1:1;
            Root.focusController.IgnoreEvent(ev);
            ev.StopPropagation();
            // Leave stick repeats and keyboard arrows to the panel.
            if(Pad16.OverMenu&&Pad16.UsingPad&&
                (Time.frameCount==opened57||Actions.Tap(Cmd.DownStep)||Actions.Tap(Cmd.UpStep)||Actions.Tap(Cmd.LeftStep)||Actions.Tap(Cmd.RightStep)))return;
            Step57(from,horizontal,sign);
        }

        void Step57(Button from,bool horizontal,int sign)
        {
            Button best=null;
            float step=float.PositiveInfinity,offset=float.PositiveInfinity;
            Find57(Root,from.worldBound,horizontal,sign,ref best,ref step,ref offset);
            best?.Focus();
        }

        static void Find57(VisualElement node,Rect origin,bool horizontal,int sign,ref Button best,ref float step,ref float offset)
        {
            if(!node.enabledInHierarchy||node.resolvedStyle.display==DisplayStyle.None)return;
            if(node is Button button){
                if(!button.canGrabFocus||!button.visible)return;
                var box=button.worldBound;
                var delta=box.center-origin.center;
                bool sameRow=Mathf.Abs(delta.y)<Mathf.Min(box.height,origin.height)*.5f;
                if(horizontal!=sameRow)return;
                float distance=sign*(horizontal?delta.x:delta.y);
                float across=Mathf.Abs(horizontal?delta.y:delta.x);
                if(distance>0&&(distance<step||distance==step&&across<offset)){
                    best=button;step=distance;offset=across;
                }
                return;
            }
            for(int i=0;i<node.childCount;i++)Find57(node[i],origin,horizontal,sign,ref best,ref step,ref offset);
        }

        internal Button Bind(string name,Action action)=>Bind(Root.Q<Button>(name),action);

        internal Button Bind(Button button,Action action)
        {
            button.clicked+=()=>{
                if(Root==null||Pad16.Lost||Actions.Blocked)return;
                action();
                Refresh?.Invoke();
            };
            return button;
        }

        internal void Sync()
        {
            if(stamp!=Pad16Hints.Stamp)
            {
                stamp=Pad16Hints.Stamp;
                Text(hint,Pad16.Text(hintText));
            }
            Refresh?.Invoke();
            if(Root!=null)Pad57();
        }

        internal void Close()
        {
            Refresh=null;
            Root=null;
            hint=null;
            if(document)document.gameObject.SetActive(false);
        }

        // A newly revealed purchase or sleep row may still be hidden until layout runs.
        internal static void FocusShown(Button button)
        {
            if(button.canGrabFocus&&button.layout.width>0)button.Focus();
            else button.RegisterCallbackOnce<GeometryChangedEvent>(_=>button.Focus());
        }

        internal static void Text(TextElement label,string value)
        {
            if(label.text!=value)label.text=value;
        }

        internal static void Show(VisualElement element,bool visible)
        {
            var display=visible?DisplayStyle.Flex:DisplayStyle.None;
            if(element.style.display.value!=display)element.style.display=display;
        }

#if AMHERST_TESTS
        // Exercise the same Button submit path as keyboard and controller in the window probes.
        internal void ProbeSubmit(string name)
        {
            var button=Root.Q<Button>(name);
            button.Focus();
            Press57(button);
        }
#endif
    }
}
