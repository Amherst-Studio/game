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
            Load13.Hitch130Begin(Load13.Measure419);
            var taken=label.MeasureTextSize(text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
            Load13.Hitch130End(Load13.Measure419);
            return taken;
        }

        // A font file has no letters ready: Unity draws each one the first time a text shows it, in the middle of that
        // frame. Do it once for all of them behind the black loading screen.
        bool letters419;
        void Letters419(){
            if(letters419||!ruler.resolvedStyle.unityFont||!heavyRuler.resolvedStyle.unityFont)return;
            letters419=true;
#if AMHERST_TESTS
            if(Valley.Has("-coldLetters419"))return;
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            const string more="\u2018\u2019\u201c\u201d\u2013\u2014\u2026\u2022\u00b7\u00d7\u00b0\u00e1\u00e9\u00ed\u00f1\u00f3\u00fa\u00fc";
            int count=0;
            foreach(var label in new[]{ruler,heavyRuler}){
                var font=label.resolvedStyle.unityFont;
                var all=new System.Text.StringBuilder();
                for(char c='!';c<='~';c++)all.Append(c);
                foreach(char c in more)if(font.HasCharacter(c))all.Append(c);
                count+=all.Length;
                label.MeasureTextSize(all.ToString(),0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined);
            }
#if AMHERST_TESTS
            Debug.Log(FormattableString.Invariant($"AMHERST letters419 {count} letters ready in {(System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000.0/System.Diagnostics.Stopwatch.Frequency:F1} ms, frame {Time.frameCount}"));
#endif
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
            Letters419();
            Load13.Hitch130Begin(Load13.Hud419);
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
#if AMHERST_TESTS
            try{
                // Name the part of the display that makes a frame long.
                if(!Load13.Hitch130Active||Paint==null)Paint?.Invoke();
                else foreach(Action part in Paint.GetInvocationList()){
                    long began=System.Diagnostics.Stopwatch.GetTimestamp();
                    part();
                    double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                    if(ms>1)Debug.Log(FormattableString.Invariant($"AMHERST hud419 {part.Method.DeclaringType?.Name}.{part.Method.Name} {ms:F2} ms, frame {Time.frameCount}"));
                }
            }
#else
            try{Paint?.Invoke();}
#endif
            finally{
                foreach(var layer in layers.Values)layer.End();
                if(game)game.FadePages36(fade*next);
                Load13.Hitch130End(Load13.Hud419);
            }
        }
    }
}
