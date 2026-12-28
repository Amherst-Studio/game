using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Amherst
{
    // Everything on screen during play, on the same 1280 x 720 panel as the menus and below them. UI/Resources/Hud.uxml
    // lists the layers from back to front. Each feature draws into its own layer in Paint, after the camera has moved.
    [DefaultExecutionOrder(1000)]
    public sealed class Hud : MonoBehaviour
    {
        static readonly Dictionary<string,ScreenLayer> layers=new Dictionary<string,ScreenLayer>();
        static Label ruler,heavyRuler;
        UIDocument document;
        internal UIDocument Document=>document;
        // 0 hides every layer but "switch", the name shown while flying to another character.
        static readonly List<VisualElement> faded=new List<VisualElement>();
        static float fade=1;
        internal static float Fade{
            get=>fade;
            set{fade=value;foreach(var layer in faded)layer.style.opacity=value;}
        }
#if AMHERST_TESTS
        internal static bool Hidden{
            get{
                foreach(var layer in faded)if(layer.style.opacity.value>0)return false;
                return fade<=0&&faded.Count>0;
            }
        }
#endif
        internal static event Action Paint;
        internal static float Scale{get;private set;}=1;
        internal static float W=>Screen.width/Scale;
        internal static float H=>Screen.height/Scale;
        internal static ScreenLayer Layer(string name)=>layers[name];

        // The width and height a text takes, in panel units.
        internal static Vector2 Measure(string text,float size,bool heavy=false){
            var label=heavy?heavyRuler:ruler;
            if(label.style.fontSize.value.value!=size)label.style.fontSize=size;
            return label.MeasureTextSize(text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
        }

        void Awake(){
            layers.Clear();faded.Clear();fade=1;
            var panel=Resources.Load<PanelSettings>("AmherstPanel");
            var layout=Resources.Load<VisualTreeAsset>("Hud");
            var styles=Resources.Load<StyleSheet>("HudStyles");
            if(!panel||!panel.themeStyleSheet||!layout||!styles){
                Debug.LogError("Cannot show the display. Check UI/Resources for AmherstPanel, theme, Hud and HudStyles.");
                enabled=false;
                return;
            }
            var host=new GameObject("Hud");
            host.SetActive(false);
            host.transform.SetParent(transform,false);
            document=host.AddComponent<UIDocument>();
            document.panelSettings=panel;
            document.visualTreeAsset=layout;
            document.sortingOrder=-10;
            host.SetActive(true);
            var root=document.rootVisualElement;
            root.styleSheets.Add(styles);
            root.Query(className:"layer").ForEach(layer=>{
                layers.Add(layer.name,new ScreenLayer(layer));
                if(layer.name!="switch")faded.Add(layer);
            });
            ruler=root.Q<Label>("ruler");
            heavyRuler=root.Q<Label>("heavy-ruler");
        }
        void LateUpdate(){
            document.sortingOrder=Pad16.Lost?10:-10;      // "Controller disconnected" covers any menu
            Scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            foreach(var layer in layers.Values)layer.Begin();
            try{Paint?.Invoke();}
            finally{foreach(var layer in layers.Values)layer.End();}
        }
    }
}
