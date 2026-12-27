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
        StyleSheet styles;
        bool missing;
        Label hint;
        string hintText;
        int device,revision;
        internal VisualElement Root { get; private set; }
        internal Action Refresh;

        internal bool Open(Transform parent,string layoutName,string prompt="ESC   CLOSE")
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
            hint=Root.Q<Label>("close-hint");
            hintText=prompt;
            device=-1;
            return true;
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
            // Pad16 has already handled Back. Clear the IMGUI submit before OnGUI.
            ClearPad();
            int next=Pad16.UsingPad?1+Pad16Hints.Kind():0;
            if(next!=device||revision!=Actions.Revision)
            {
                device=next;revision=Actions.Revision;
                Text(hint,Pad16.Text(hintText));
            }
            Refresh?.Invoke();
        }

        static void ClearPad()
        {
            if(Pad16.On)Pad16.Host.pad16Focus.Pad16Pad(default,default,false,false,false,0,0,false,Valley.Page);
        }

        internal void Close()
        {
            ClearPad();
            Refresh=null;
            Root=null;
            hint=null;
            if(document)document.gameObject.SetActive(false);
        }

        // A newly revealed purchase or sleep row may still be hidden until layout runs.
        internal static void FocusShown(Button button)
        {
            if(button.canGrabFocus)button.Focus();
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
            using(var submit=NavigationSubmitEvent.GetPooled(EventModifiers.None))
            {
                submit.target=button;
                button.SendEvent(submit);
            }
        }
#endif
    }
}
