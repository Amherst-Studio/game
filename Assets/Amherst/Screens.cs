using UnityEngine;
using UnityEngine.UIElements;
using UiButton=UnityEngine.UIElements.Button;

namespace Amherst
{
    // Keep the driver alive while the document is detached from the player loop.
    [DefaultExecutionOrder(-100)]
    public sealed class Screens : MonoBehaviour
    {
        internal Homecoming game;
        void Update()=>game.I5aKeyboardBack();
        void LateUpdate()=>game.I2SyncScreens();
    }

    public sealed partial class Homecoming
    {
        UIDocument i2Document;
        VisualElement i2Root;
        Label i2Hint,i2Timings;
        int i2Page,i2Device;
        int menuCueFrame76=-1;
        void MenuCue76(string key){
            // A single selection can both set a route and close the menu.
            if(menuCueFrame76==Time.frameCount)return;
            menuCueFrame76=Time.frameCount;
            Ui76(key);
        }
        sealed class I5aScreen {
            internal readonly string asset;
            internal readonly System.Action open,refresh;
            internal UIDocument document;
            internal StyleSheet style;
            internal bool missing;
            internal I5aScreen(string asset,System.Action open,System.Action refresh=null){
                this.asset=asset;this.open=open;this.refresh=refresh;
            }
        }
        System.Collections.Generic.Dictionary<int,I5aScreen> i5aPages;
        System.Collections.Generic.Dictionary<int,I5aScreen> I5aPages=>i5aPages??=new System.Collections.Generic.Dictionary<int,I5aScreen>{
            [Talk132Page]=new I5aScreen("I5aActivities",Talk132Options,Talk132OptionsUpdate),
            [Options74]=new I5aScreen("I5aActivities",OptionsOpen74,OptionsUpdate74),
            [Coop16PageId]=new I5aScreen("I5aCoop",I5aCoopOpen,I5aCoopUpdate),
            [1]=new I5aScreen("I5aMap",I5aMapOpen,I5aMapUpdate),
            [2]=new I5aScreen("I5aJournal",Journal,I5aJournalUpdate),
            [3]=new I5aScreen("AmherstMenus",PauseMenu,I4PauseUpdate),
            [Gfx15Page]=new I5aScreen("AmherstMenus",()=>PlayPage(Gfx15Page),I5aGraphicsUpdate),
            [I4PadPage]=new I5aScreen("Pad16Menu",I4PadOpen),
            [I4KeysPage]=new I5aScreen("Pad16Keys",I4KeysOpen,I4KeysUpdate)
        };

        bool I2OpenDocument(I5aScreen screen){
            if(screen.missing)return false;
            if(!screen.document){
                var panel=Resources.Load<PanelSettings>("AmherstPanel");
                var layout=Resources.Load<VisualTreeAsset>(screen.asset);
                bool own=screen.asset!="AmherstMenus";
                // A name of its own: a layout carries a style sheet too, and Resources.Load may answer with that one.
                screen.style=own?Resources.Load<StyleSheet>(screen.asset+"Styles"):null;
                if(!panel||!panel.themeStyleSheet||!layout||!normal||!bold||!script||(own&&!screen.style)){
                    Debug.LogError("Missing Amherst panel, theme, layout, styles or fonts for "+screen.asset+". Check UI/Resources.");
                    screen.missing=true;
                    return false;
                }
                var host=new GameObject(screen.asset);
                host.SetActive(false);
                host.transform.SetParent(transform,false);
                screen.document=host.AddComponent<UIDocument>();
                screen.document.panelSettings=panel;
                screen.document.visualTreeAsset=layout;
                // These pages replace one another and share pause's sorting order.
                screen.document.sortingOrder=0;
            }
            i2Document=screen.document;
            i2Document.gameObject.SetActive(true);
            i2Root=i2Document.rootVisualElement;
            if(screen.style)i2Root.styleSheets.Add(screen.style);
            return true;
        }

        internal void I2SyncScreens(){
            if(page==0){fromPhoneMap74=fromQuest74=fromOptions74=false;if(!up14)fromPause74=false;if(i2Page==0)return;}
            int next=ready&&!cleanFrame&&auditTarget==null&&I5aPages.ContainsKey(page)?page:0;
            if(next==Gfx15Page&&!I2GraphicsAvailable)next=page=0;
            if(Pad16.Lost)next=0;
            if(next!=i2Page){
                if(page==0&&!up14)MenuCue76("close");
                else if(next==1)MenuCue76("map");
                else if(i2Page==0&&next!=0)MenuCue76("open");
                if(i2Page!=0){
                    i5aKeyboard=null;i5aEditing=null;
                    i2Document.gameObject.SetActive(false);
                    i2Root=null;i2Hint=null;i2Timings=null;
                    i2Page=0;
                }
                if(next==0||!I2OpenDocument(I5aPages[next]))return;
                i2Page=next;
                i2Device=-1;
                if(next==3||next==Gfx15Page){
                    bool pause=next==3;
                    i2Root.Q(pause?"graphics":"pause").style.display=DisplayStyle.None;
                    i2Hint=i2Root.Q<Label>(pause?"pause-hint":"graphics-hint");
                }
                I5aPages[next].open();
            }
            if(i2Page==0||page!=i2Page)return;
            int device=Pad16.UsingPad?1+Pad16Hints.Kind():0;
            if(i2Hint!=null)I5aText(i2Hint,MenuHint74());
            I5aPages[i2Page].refresh?.Invoke();
            i2Device=device;
        }
        void I5aGraphicsUpdate(){
            Gfx15Measured();
            I5aText(i2Timings,gfx15Live);
        }
        static void I5aText(TextElement element,string value){
            if(element.text!=value)element.text=value;
        }
        static void I5aShow(VisualElement element,bool show){
            var display=show?DisplayStyle.Flex:DisplayStyle.None;
            if(element.style.display.value!=display||element.style.display.keyword==StyleKeyword.Null)element.style.display=display;
        }

        VisualElement i5aKeyboard;
        TextField i5aEditing;

        internal bool I5aKeyboardOpen=>i5aEditing!=null;
        // While entering text, Back means DEL.
        internal void I5aKeyboardBack(){
            if(i5aEditing==null||!Actions.Tap(Cmd.Close))return;
            I5aKey("DEL");
        }
        void I5aPadField(TextField field){
            field.RegisterCallback<NavigationSubmitEvent>(ev=>{
                if(!Pad16.UsingPad)return;
                ev.StopImmediatePropagation();
                I5aKeys(field);
            },TrickleDown.TrickleDown);
        }
        void I5aKeys(TextField field){
            if(i5aEditing!=null)return;
            i5aEditing=field;
            if(page==1)typing=true;
            if(i5aKeyboard==null){
                i5aKeyboard=new VisualElement();
                i5aKeyboard.AddToClassList("i5a-keys");
                const string letters="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.:- ";
                for(int i=0;i<letters.Length+2;i++){
                    var button=new UiButton{text=i<letters.Length?letters[i].ToString():i==letters.Length?"DEL":"OK"};
                    button.clicked+=()=>I5aKey(button.text);
                    button.style.left=16+i%10*62;
                    button.style.top=16+i/10*48;
                    i5aKeyboard.Add(button);
                }
                i5aKeyboard.RegisterCallback<NavigationMoveEvent>(ev=>{
                    if(!(ev.target is UiButton key))return;
                    int i=i5aKeyboard.IndexOf(key);
                    int col=i%10,row=i/10;
                    switch(ev.direction){
                        case NavigationMoveEvent.Direction.Up:row=(row+4)%5;break;
                        case NavigationMoveEvent.Direction.Down:row=(row+1)%5;break;
                        case NavigationMoveEvent.Direction.Left:col=(col+9)%10;break;
                        case NavigationMoveEvent.Direction.Right:col=(col+1)%10;break;
                        default:return;
                    }
                    // The grid wraps. Don't let spatial navigation move focus a second time.
                    i2Root.focusController.IgnoreEvent(ev);
                    ev.StopImmediatePropagation();
                    i5aKeyboard[Mathf.Min(row*10+col,i5aKeyboard.childCount-1)].Focus();
                },TrickleDown.TrickleDown);
                var overlay=new VisualElement();
                overlay.AddToClassList("i5a-key-overlay");
                overlay.Add(i5aKeyboard);
            }
            if(field==name132Field)Name132Keys(true);
            var parent=field==name132Field?name132Card:i2Root;
            if(i5aKeyboard.parent.parent!=parent)parent.Add(i5aKeyboard.parent);
            I5aShow(i5aKeyboard.parent,true);
            i5aKeyboard[0].Focus();
        }
        void I5aKey(string key){
            var field=i5aEditing;
            if(field==null)return;
            if(key=="OK"){
                I5aShow(i5aKeyboard.parent,false);
                i5aEditing=null;
                if(field==name132Field)Name132Keys(false);
                field.Focus();
                return;
            }
            if(field==name132Field){Name132Key(key);return;}
            string value=field.value;
            field.value=key=="DEL"?value.Substring(0,Mathf.Max(0,value.Length-1)):value+key;
        }

        UiButton I2Bind(string name,System.Action action,bool visible=true){
            var button=i2Root.Q<UiButton>(name);
            if(!visible)button.style.display=DisplayStyle.None;
            else{
                button.RegisterCallback<FocusInEvent>(ev=>{if(ev.relatedTarget is UiButton)MenuCue76("move");});
                button.RegisterCallback<PointerEnterEvent>(ev=>{if(!Pad16.UsingPad)MenuCue76("move");});
                button.clicked+=()=>{
                    if(page!=i2Page||Pad16.Lost||Actions.Blocked)return;
                    action();
                    if(page==i2Page||(page!=0&&page!=1))MenuCue76("choose");
                };
            }
            return button;
        }
    }
}
