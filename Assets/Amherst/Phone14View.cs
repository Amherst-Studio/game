using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Amherst
{
    public sealed class Phone14View : MonoBehaviour
    {
        internal Homecoming game;
        void LateUpdate()=>game.I5bSyncPhone();
    }

    public sealed partial class Homecoming
    {
        // The texture includes the case and shadows. The hand samples just the glass.
        const float I5bWidth=272,I5bHeight=560,I5bLeft=10,I5bTop=14;
        UIDocument i5bDocument;
        RenderTexture i5bTexture;
        VisualElement i5bApp,i5bThread,i5bBack,i5bBar;
        Label i5bClock,i5bSilent;
        Rect i5bDisplay;
        bool i5bMissing;
#if AMHERST_TESTS
        double i5bTime;
        long i5bBytes;
#endif

        bool I5bOpen(){
            if(i5bMissing)return false;
            if(!i5bDocument){
                var settings=Resources.Load<PanelSettings>("Phone14Panel");
                var layout=Resources.Load<VisualTreeAsset>("Phone14");
                if(!settings||!settings.themeStyleSheet||!layout||!Resources.Load<StyleSheet>("Phone14Styles")
                    ||!normal||!bold){
                    Debug.LogError("Missing phone panel, theme, layout, styles or fonts. Check UI/Resources and run Amherst/Prepare menu panel.");
                    i5bMissing=true;
                    return false;
                }
                var host=new GameObject("Phone display");
                host.SetActive(false);
                host.transform.SetParent(transform,false);
                i5bTexture=new RenderTexture(Mathf.RoundToInt(I5bWidth*settings.scale),Mathf.RoundToInt(I5bHeight*settings.scale),24,RenderTextureFormat.ARGB32){
                    name="Phone display",wrapMode=TextureWrapMode.Clamp
                };
                i5bDocument=host.AddComponent<UIDocument>();
                var panel=Instantiate(settings);
                panel.targetTexture=i5bTexture;
                panel.SetScreenToPanelSpaceFunction(I5bToTexture);
                i5bDocument.panelSettings=panel;
                i5bDocument.visualTreeAsset=layout;
            }
            if(i5bDocument.gameObject.activeSelf)return true;
            i5bDocument.gameObject.SetActive(true);
            var root=i5bDocument.rootVisualElement;
            i5bApp=root.Q("app");
            i5bSheet=new ScreenLayer(i5bApp);
            i5bThread=root.Q("thread");
            i5bBack=root.Q("back");
            i5bBar=root.Q("home-bar");
            i5bClock=root.Q<Label>("clock");
            i5bSilent=root.Q<Label>("silent");
            return true;
        }

        void I5bClose(){
            if(!i5bDocument||!i5bDocument.gameObject.activeSelf)return;
            i5bDocument.gameObject.SetActive(false);
            i5bApp=i5bThread=i5bBack=i5bBar=null;i5bSheet=null;
            i5bClock=i5bSilent=null;
            glass14=i5bDisplay=default;
#if AMHERST_TESTS
            i5bTime=0;i5bBytes=0;
#endif
        }

        void I5bDispose(){
            I5bClose();
            if(i5bDocument){
                Destroy(i5bDocument.panelSettings);
                Destroy(i5bDocument.gameObject);
            }
            if(i5bTexture)Destroy(i5bTexture);
        }

        internal void I5bSyncPhone(){
            if(lift14<=0&&i5bApp==null)return;
            if(lift14<=0||!live14||!ready||!valleyOn||!On(Valley.Sys.Errands)||page!=0||inspecting||cleanFrame||auditTarget!=null){
                I5bClose();
                return;
            }
#if AMHERST_TESTS
            long began=System.Diagnostics.Stopwatch.GetTimestamp(),bytes=testing?GC.GetAllocatedBytesForCurrentThread():0;
#endif
            if(!I5bOpen())return;

            float unit=Mathf.Min(Screen.width/1280f,Screen.height/720f)*(Showing14==Screen14.Talk132&&talk132Video!=0?1.25f:1.06f);
            float ease=1-Mathf.Pow(1-lift14,3);
            float x=Screen.width-(PhoneWide14+34)*unit,y=Screen.height-(PhoneHigh14+22)*unit*ease;
            glass14=new Rect(x,y,PhoneWide14*unit,PhoneHigh14*unit);
            i5bDisplay=new Rect(x-I5bLeft*unit,y-I5bTop*unit,I5bWidth*unit,I5bHeight*unit);
            // Hold14 caches the wallpaper index. Keep it current when the wallpaper changes.
            if(slabGlass14&&slabGlass14.GetTexture("_EmissionMap")!=i5bTexture){
                slabGlass14.SetTexture("_EmissionMap",i5bTexture);
                slabGlass14.SetTextureScale("_BaseMap",new Vector2(SheetWide14/I5bWidth,SheetHigh14/I5bHeight));
                slabGlass14.SetTextureOffset("_BaseMap",new Vector2((I5bLeft+Rim14)/I5bWidth,(I5bTop+Rim14)/I5bHeight));
            }
            glassPaper14=paper14;
            Phone14();
#if AMHERST_TESTS
            if(testing)i5bBytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            i5bTime=(System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000.0/System.Diagnostics.Stopwatch.Frequency;
#endif
        }

        // Only the Actions pointer can submit a choice. Use Toolkit picking so that
        // scroll clipping and hit testing use the same geometry as the rendered sheet.
        sealed class I5bChoice : VisualElement { internal int row; }
        Vector2 I5bToTexture(Vector2 at){
            if(!glass14.Contains(at))return new Vector2(float.NaN,float.NaN);
            return (at-i5bDisplay.position)*(i5bTexture.width/i5bDisplay.width);
        }
        void I5bClick(Vector2 at){
            if(i5bApp?.panel==null)return;
            var local=RuntimePanelUtils.ScreenToPanel(i5bApp.panel,at);
            var hit=i5bApp.panel.Pick(local);
            if(hit==i5bBack){Back14();}
            else if(hit==i5bBar){
                if(Showing14==Screen14.Home)Lower14();
                else if(!ride14.OnCall){Go14(Screen14.Home);PhoneCue76("back");}
            }else if(hit is I5bChoice choice&&choice.row<Rows14()){
                if(choice.row>=0)focus14[(int)Showing14]=choice.row;
                ChoosePhone76(choice.row);
            }
        }

        ScreenLayer i5bSheet;
        void Open14(float x,float y,float w,float h)=>i5bSheet.Open(x,y,w,h);
        void I5bEndViewport()=>i5bSheet.Close();
        void Touch14(int row,float x,float y,float w,float h)=>i5bSheet.Element<I5bChoice>(x,y,w,h,PickingMode.Position).row=row;
        void Block14(float x,float y,float w,float h,float r,Color c,Texture t=null,float line=0)=>i5bSheet.Block(x,y,w,h,r,c,t,line);
        void Mark14(Texture t,float x,float y,float size,Color c)=>i5bSheet.Block(x,y,size,size,0,c,t);
        void Word14(string s,float x,float y,float w,float h,float size,Color c,bool strong=false,TextAnchor align=TextAnchor.MiddleLeft,bool wrap=false,bool ellipsis=false)=>
            i5bSheet.Word(s,x,y,w,h,size,c,strong?"heavy":null,align,wrap,ellipsis);
        static void I5bVisible(VisualElement element,bool show)=>ScreenLayer.Show(element,show);
        static void I5bText(Label label,string value)=>ScreenLayer.Say(label,value);
    }
}
