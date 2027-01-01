using UnityEngine;
using UnityEngine.UIElements;

namespace Amherst
{
    // Places boxes, pictures and words in one UI Toolkit element, in drawing order. The elements stay from
    // frame to frame and a style or a text is set only when it changes, so a steady screen costs nothing to lay out.
    // Used by the phone and by everything on screen during play (Hud.cs).
    internal sealed class ScreenLayer
    {
        sealed class Slot {
            internal Rect bounds;
            internal Color color;
            internal Texture image;
            internal float radius,line,size;
            internal TextAnchor align;
            internal string face;
            internal bool wrap,ellipsis,styled;
        }
        readonly VisualElement home;
        VisualElement parent;
        int index,resume;

        internal ScreenLayer(VisualElement home){this.home=home;Begin();}
        internal void Begin(){parent=home;index=0;}
        internal void End(){for(int i=index;i<parent.childCount;i++)Show(parent[i],false);}

        // Keep the child inactive until the owner has set its sorting order.
        internal static void CreateDocument(out UIDocument document,Transform parent,string name,PanelSettings panel,VisualTreeAsset layout){
            var host=new GameObject(name);
            host.SetActive(false);
            host.transform.SetParent(parent,false);
            document=host.AddComponent<UIDocument>();
            document.panelSettings=panel;
            document.visualTreeAsset=layout;
        }

        internal static bool OpenHud(ref UIDocument document,ref bool missing,Component owner,string name,string asset,string feature){
            var panel=Resources.Load<PanelSettings>("AmherstPanel");
            var layout=Resources.Load<VisualTreeAsset>(asset);
            if(!panel||!layout){
                missing=true;
                Debug.LogError("AMHERST "+feature+": UI/Resources/"+asset+".uxml or the panel is missing");
                return false;
            }
            CreateDocument(out document,owner.transform,name,panel,layout);
            document.sortingOrder=-1;
            document.gameObject.SetActive(true);
            document.rootVisualElement.StretchToParentSize();
            return true;
        }

        internal static void Show(VisualElement element,bool show){
            var display=show?DisplayStyle.Flex:DisplayStyle.None;
            if(element.style.display.keyword!=StyleKeyword.Undefined||element.style.display.value!=display)
                element.style.display=display;
        }
        internal static void Say(TextElement label,string value){
            if(label.text!=value)label.text=value;
        }

        internal T Element<T>(float x,float y,float w,float h,PickingMode picking=PickingMode.Ignore) where T:VisualElement,new(){
            int at=index++;
            var old=at<parent.childCount?parent[at]:null;
            T element;
            if(old!=null&&old.GetType()==typeof(T)){
                element=(T)old;
                Show(element,true);
            }else{
                if(old!=null)parent.RemoveAt(at);
                element=new T{userData=new Slot(),pickingMode=picking};
                element.style.position=Position.Absolute;
                if(element is Label label)label.enableRichText=false;
                parent.Insert(at,element);
            }
            var slot=(Slot)element.userData;
            var bounds=new Rect(x,y,w,h);
            if(slot.bounds!=bounds){
                slot.bounds=bounds;
                var style=element.style;
                style.left=x;style.top=y;style.width=w;style.height=h;
            }
            return element;
        }

        // A clipped area for a list or a map: everything until Close() goes into it.
        sealed class Viewport : VisualElement {}
        internal void Open(float x,float y,float w,float h){
            var viewport=Element<Viewport>(x,y,w,h);
            viewport.style.overflow=Overflow.Hidden;
            resume=index;
            parent=viewport;index=0;
        }
        internal void Close(){
            End();
            parent=home;index=resume;
        }

        // A filled box, an outline when line is more than 0, or a tinted picture.
        internal void Block(float x,float y,float w,float h,float r,Color c,Texture picture=null,float line=0){
            var element=Element<VisualElement>(x,y,w,h);
            var slot=(Slot)element.userData;
            if(slot.styled&&slot.radius==r&&slot.line==line&&slot.color==c&&ReferenceEquals(slot.image,picture))return;
            slot.styled=true;slot.radius=r;slot.line=line;slot.color=c;slot.image=picture;
            var style=element.style;
            style.borderTopLeftRadius=style.borderTopRightRadius=style.borderBottomLeftRadius=style.borderBottomRightRadius=r;
            style.borderTopWidth=style.borderBottomWidth=style.borderLeftWidth=style.borderRightWidth=line;
            if(line>0)style.borderTopColor=style.borderBottomColor=style.borderLeftColor=style.borderRightColor=c;
            style.backgroundColor=(line>0||picture!=null)?Color.clear:c;
            style.backgroundImage=picture is RenderTexture live?new StyleBackground(Background.FromRenderTexture(live)):
                picture is Texture2D still?new StyleBackground(still):new StyleBackground(StyleKeyword.None);
            if(picture!=null)style.unityBackgroundImageTintColor=c;
        }

        // face is a style class: "heavy", "script" or null for the ordinary weight.
        internal void Word(string s,float x,float y,float w,float h,float size,Color c,string face=null,TextAnchor align=TextAnchor.MiddleLeft,bool wrap=false,bool ellipsis=false){
            var label=Element<Label>(x,y,w,h);
            Say(label,s??"");
            var slot=(Slot)label.userData;
            if(slot.styled&&slot.size==size&&slot.color==c&&slot.face==face&&slot.align==align&&slot.wrap==wrap&&slot.ellipsis==ellipsis)return;
            if(slot.face!=face){
                if(slot.face!=null)label.RemoveFromClassList(slot.face);
                if(face!=null)label.AddToClassList(face);
            }
            slot.styled=true;slot.size=size;slot.color=c;slot.face=face;slot.align=align;slot.wrap=wrap;slot.ellipsis=ellipsis;
            var style=label.style;
            style.fontSize=size;style.color=c;style.unityTextAlign=align;
            style.whiteSpace=wrap?WhiteSpace.PreWrap:WhiteSpace.Pre;
            style.textOverflow=ellipsis?TextOverflow.Ellipsis:TextOverflow.Clip;
        }
    }
}
