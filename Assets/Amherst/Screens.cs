using UnityEngine;
using UnityEngine.UIElements;
using UiButton=UnityEngine.UIElements.Button;

namespace Amherst
{
    // Keep the driver alive while the document is detached from the player loop.
    public sealed class Screens : MonoBehaviour
    {
        internal Homecoming game;
        void LateUpdate()=>game.I2SyncScreens();
    }

    public sealed partial class Homecoming
    {
        UIDocument i2Document;
        VisualElement i2Root;
        Label i2Hint,i2Timings;
        int i2Page,i2Device;
        bool i2Missing;

        bool I2OpenDocument(){
            if(i2Missing)return false;
            if(!i2Document){
                var panel=Resources.Load<PanelSettings>("AmherstPanel");
                var layout=Resources.Load<VisualTreeAsset>("AmherstMenus");
                if(!panel||!panel.themeStyleSheet||!layout||!normal||!bold||!script){
                    Debug.LogError("Missing Amherst menu panel, theme, layout or fonts. Check UI/Resources and run Amherst/Prepare menu panel.");
                    i2Missing=true;
                    return false;
                }
                var host=new GameObject("Amherst menus");
                host.SetActive(false);
                host.transform.SetParent(transform,false);
                i2Document=host.AddComponent<UIDocument>();
                i2Document.panelSettings=panel;
                i2Document.visualTreeAsset=layout;
            }
            i2Document.gameObject.SetActive(true);
            i2Root=i2Document.rootVisualElement;
            return true;
        }

        internal void I2SyncScreens(){
            if(i2Page==0&&page!=3&&page!=Gfx15Page)return;
            int next=ready&&!cleanFrame&&auditTarget==null&&(page==3||page==Gfx15Page)?page:0;
            if(next==Gfx15Page&&!I2GraphicsAvailable)next=page=0;
            bool settings=Pad16.On&&Pad16.Host.pad16Settings;
            if(settings||Pad16.Lost)next=0;

            // Pad16 has already handled Back in Update. Its IMGUI controls entry
            // must not also handle a submit directed to a Toolkit button.
            if(Pad16.On&&(next!=0||i2Page!=0))
                Pad16.Host.pad16Focus.Pad16Pad(default,default,false,false,false,0,0,false,page);

            if(next!=i2Page){
                if(i2Page!=0){
                    i2Document.gameObject.SetActive(false);
                    i2Root=null;i2Hint=null;i2Timings=null;
                    i2Page=0;
                }
                if(next==0||!I2OpenDocument())return;
                i2Page=next;
                bool pause=next==3;
                i2Root.Q(pause?"graphics":"pause").style.display=DisplayStyle.None;
                i2Hint=i2Root.Q<Label>(pause?"pause-hint":"graphics-hint");
                i2Device=-1;
                if(pause)PauseMenu();
                else PlayPage(next);
            }
            if(i2Page==0)return;
            int device=Pad16.UsingPad?1+Pad16Hints.Kind():0;
            if(i2Device!=device){
                i2Device=device;
                i2Hint.text=Pad16.Text(i2Page==3?"PAUSED   /   ESC TO RESUME":"ESC TO RESUME");
            }
            if(i2Page==Gfx15Page){
                Gfx15Measured();
                if(i2Timings.text!=gfx15Live)i2Timings.text=gfx15Live;
            }
        }

        UiButton I2Bind(string name,System.Action action,bool visible=true){
            var button=i2Root.Q<UiButton>(name);
            if(!visible)button.style.display=DisplayStyle.None;
            else button.clicked+=()=>{
                if(page==i2Page&&!Pad16.Lost&&!(Pad16.On&&Pad16.Host.pad16Settings))action();
            };
            return button;
        }
    }
}
