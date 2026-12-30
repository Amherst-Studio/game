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
        // Flights and conversations can hand off without flashing the game display.
        static readonly List<VisualElement> faded=new List<VisualElement>();
        static VisualElement caption36,switch36;
        internal static float GameOpacity36{get;private set;}=1;
        static float fade=1;
        internal static float Fade{
            get=>fade;
            set{fade=value;ApplyOpacity36();}
        }
        static void ApplyOpacity36(){
            foreach(var layer in faded)layer.style.opacity=fade*GameOpacity36;
            if(switch36!=null)switch36.style.opacity=GameOpacity36;
            if(caption36!=null)caption36.style.opacity=fade;
        }
#if AMHERST_TESTS
        internal static string VisibleLayers36(out bool words,string heading,string line){
            words=false;
            string visible="";
            if(caption36==null)return "missing caption layer";
            var root=caption36.parent;
            for(int i=0;i<root.childCount;i++){
                var layer=root[i];
                if(!layer.ClassListContains("layer")||layer.resolvedStyle.opacity<=0||layer.resolvedStyle.display==DisplayStyle.None)continue;
                for(int j=0;j<layer.childCount;j++){
                    var child=layer[j];
                    if(child.resolvedStyle.display==DisplayStyle.None||child.resolvedStyle.opacity<=0)continue;
                    visible+=(visible.Length==0?"":",")+layer.name;
                    break;
                }
            }
            words=!string.IsNullOrEmpty(line)&&!string.IsNullOrEmpty(heading)&&heading.Contains("Skip")&&
                caption36.childCount==2&&caption36.resolvedStyle.opacity>=.99f&&
                caption36[0] is Label a&&a.text==heading&&a.resolvedStyle.display!=DisplayStyle.None&&
                caption36[1] is Label b&&b.text==line&&b.resolvedStyle.display!=DisplayStyle.None;
            return visible;
        }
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
            layers.Clear();faded.Clear();fade=GameOpacity36=1;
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
                if(layer.name=="switch")switch36=layer;
                else if(layer.name=="caption36")caption36=layer;
                else faded.Add(layer);
            });
            ruler=root.Q<Label>("ruler");
            heavyRuler=root.Q<Label>("heavy-ruler");
        }
        void LateUpdate(){
            var game=Homecoming.Game;
            float next=game&&game.Cine132Active?0:
                Mathf.MoveTowards(GameOpacity36,game&&(game.InTalk36||game.InDefeat36)?0:1,Time.unscaledDeltaTime/.2f);
            if(next!=GameOpacity36){
                GameOpacity36=next;
                ApplyOpacity36();
            }
            document.sortingOrder=Pad16.Lost?10:-10;      // "Controller disconnected" covers any menu
            Scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            foreach(var layer in layers.Values)layer.Begin();
            try{Paint?.Invoke();}
            finally{
                foreach(var layer in layers.Values)layer.End();
                if(game)game.FadePages36(fade*next);
            }
        }
    }
}
