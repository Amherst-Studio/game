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
        double i5bTime;
        long i5bBytes;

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
            i5bApp=i5bThread=i5bBack=i5bBar=i5bParent=null;
            i5bClock=i5bSilent=null;
            glass14=i5bDisplay=default;
            i5bTime=0;i5bBytes=0;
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
            long began=System.Diagnostics.Stopwatch.GetTimestamp(),bytes=testing?GC.GetAllocatedBytesForCurrentThread():0;
            if(!I5bOpen())return;
            // The phone already consumed its Actions in Update, including pad repeat.
            if(Pad16.On&&!Pad16.Lost&&!Pad16.Host.pad16Settings&&!Pad16.OverMenu)
                Pad16.Host.pad16Focus.Pad16Pad(default,default,false,false,false,0,0,false,page);

            float unit=Mathf.Min(Screen.width/1280f,Screen.height/720f)*1.06f;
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
            if(testing)i5bBytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            i5bTime=(System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000.0/System.Diagnostics.Stopwatch.Frequency;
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
            if(hit==i5bBack){Click14(.5f);Back14();}
            else if(hit==i5bBar){
                Click14(.5f);
                if(Showing14==Screen14.Home)Lower14();
                else if(!ride14.OnCall)Go14(Screen14.Home);
            }else if(hit is I5bChoice choice&&choice.row<Rows14()){
                focus14[(int)Showing14]=choice.row;
                Click14(.7f);
                Press14(choice.row);
            }
        }

        // Reuse the visible rows in order, including when a list scrolls. A sheet
        // can contain one clipped viewport for a list or map.
        VisualElement i5bParent;
        int i5bIndex,i5bResume;

        static void I5bVisible(VisualElement element,bool show){
            var display=show?DisplayStyle.Flex:DisplayStyle.None;
            if(element.style.display.keyword!=StyleKeyword.Undefined||element.style.display.value!=display)
                element.style.display=display;
        }
        static void I5bText(Label label,string value){
            if(label.text!=value)label.text=value;
        }
        // Keep steady screens out of the inline style setters. Each slot belongs
        // to one element for its lifetime, even while scrolled out of view.
        sealed class I5bSlot {
            internal Rect bounds;
            internal Color color;
            internal Texture2D image;
            internal float radius,line,size;
            internal TextAnchor align;
            internal bool strong,wrap,ellipsis,styled;
        }
        T I5bElement<T>(float x,float y,float w,float h) where T:VisualElement,new(){
            int index=i5bIndex++;
            var old=index<i5bParent.childCount?i5bParent[index]:null;
            T element;
            if(old!=null&&old.GetType()==typeof(T)){
                element=(T)old;
                I5bVisible(element,true);
            }else{
                if(old!=null)i5bParent.RemoveAt(index);
                element=new T{userData=new I5bSlot()};
                element.style.position=Position.Absolute;
                element.pickingMode=element is I5bChoice?PickingMode.Position:PickingMode.Ignore;
                if(element is Label label)label.enableRichText=false;
                i5bParent.Insert(index,element);
            }
            var slot=(I5bSlot)element.userData;
            var bounds=new Rect(x,y,w,h);
            if(slot.bounds!=bounds){
                slot.bounds=bounds;
                var style=element.style;
                style.left=x;style.top=y;style.width=w;style.height=h;
            }
            return element;
        }
        void I5bFinish(){
            for(int i=i5bIndex;i<i5bParent.childCount;i++)I5bVisible(i5bParent[i],false);
        }
        sealed class I5bViewport : VisualElement {}
        void Open14(float x,float y,float w,float h){
            var viewport=I5bElement<I5bViewport>(x,y,w,h);
            viewport.style.overflow=Overflow.Hidden;
            i5bResume=i5bIndex;
            i5bParent=viewport;i5bIndex=0;
        }
        void I5bEndViewport(){
            I5bFinish();
            i5bParent=i5bApp;i5bIndex=i5bResume;
        }
        void Touch14(int row,float x,float y,float w,float h){
            I5bElement<I5bChoice>(x,y,w,h).row=row;
        }
        void Block14(float x,float y,float w,float h,float r,Color c,Texture2D t=null,float line=0){
            var element=I5bElement<VisualElement>(x,y,w,h);
            var slot=(I5bSlot)element.userData;
            if(slot.styled&&slot.radius==r&&slot.line==line&&slot.color==c&&ReferenceEquals(slot.image,t))return;
            slot.styled=true;slot.radius=r;slot.line=line;slot.color=c;slot.image=t;
            var style=element.style;
            style.borderTopLeftRadius=style.borderTopRightRadius=style.borderBottomLeftRadius=style.borderBottomRightRadius=r;
            style.borderTopWidth=style.borderBottomWidth=style.borderLeftWidth=style.borderRightWidth=line;
            if(line>0)style.borderTopColor=style.borderBottomColor=style.borderLeftColor=style.borderRightColor=c;
            style.backgroundColor=(line>0||t!=null)?Color.clear:c;
            style.backgroundImage=t?new StyleBackground(t):new StyleBackground(StyleKeyword.None);
            if(t)style.unityBackgroundImageTintColor=c;
        }
        void Mark14(Texture2D t,float x,float y,float size,Color c)=>Block14(x,y,size,size,0,c,t);
        void Word14(string s,float x,float y,float w,float h,float size,Color c,bool strong=false,TextAnchor align=TextAnchor.MiddleLeft,bool wrap=false,bool ellipsis=false){
            var label=I5bElement<Label>(x,y,w,h);
            I5bText(label,s);
            var slot=(I5bSlot)label.userData;
            if(slot.styled&&slot.size==size&&slot.color==c&&slot.strong==strong&&slot.align==align&&slot.wrap==wrap&&slot.ellipsis==ellipsis)return;
            slot.styled=true;slot.size=size;slot.color=c;slot.strong=strong;slot.align=align;slot.wrap=wrap;slot.ellipsis=ellipsis;
            label.EnableInClassList("heavy",strong);
            var style=label.style;
            style.fontSize=size;style.color=c;style.unityTextAlign=align;
            style.whiteSpace=wrap?WhiteSpace.Normal:WhiteSpace.NoWrap;
            style.textOverflow=ellipsis?TextOverflow.Ellipsis:TextOverflow.Clip;
        }
    }
}
