#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Use the same temporary ProgressFile as the vehicle Inspector. Never seed live saves.
        public static System.Collections.Generic.List<string> MechanicLocations()=>
            new(Array.ConvertAll(MechanicBay.All,b=>b.shop));
        public void GarageVisitMechanic(int index=0){
            if(ClubHatchSession!=this||!ClubHatchAvailable||MechanicOpen)return;
            StartCoroutine(MechanicApproach(MechanicBay.All[index]));
        }
        IEnumerator MechanicApproach(MechanicBay target){
            ClubHatchBusy=true;
            try{
                var start=target.At(0,-target.approach);
                ParkPhysics();
                yield return PreparePlace31(start,target.shop);
                GarageReturnCar();
                if(garageParts.Slot>=0)GarageFitAtStart();
                Place(start,WorldData.Heading(target.In));
                if(garageParts.Slot<0)GarageFitAtStart();
                ClubFreshStart();P1Resume();Engage();
                StreetWallet.RestoreCash(1200);
                var damage=Wreck31Get(Wreck31Here()).damage;
                damage.engine=.31f;damage.cooling=.19f;damage.left=.16f;
                Tell("Test drive   /   $1,200 test cash   /   Pull into the open bay",4);
            }finally{ClubHatchBusy=false;}
        }

        public string MechanicSite=>bay?.id;
        public float DoorTravel=>serviceDoor?.travel??-1f;
        public bool DoorClear=>serviceDoor?.Clear==true;
        public float ToDoor=>bay.Local(player).y;
        public float ExitDistance=>bay.approach;
        public float MechanicRemaining=>MechanicStop-bay.Local(player).y;
        public string MechanicStatus=>$"shop={MechanicSite} door={DoorTravel:F2} car={tune18Key} local={bay.Local(player)} speed={WashSpeed:F2} cash={StreetCash} traffic={traffic.Count} hits={crash8Impacts} staff={mechanic!=null} eligible={MechanicEligible} input={GameOwnsInput} page={page} open={MechanicOpen} window={window16}";
        public int MechanicHits=>crash8Impacts;
        public bool MechanicWindow=>MechanicOpen;
        public bool MechanicAtStop=>DoorClear&&DoorTravel==1&&MechanicParked(bay.Local(player));
        public void MechanicPress(string name){
            var button=mechanicMenu.Root.Q<Button>(name);
            if(button==null||!button.enabledInHierarchy||button.resolvedStyle.display==DisplayStyle.None)
                throw new InvalidOperationException("Unavailable "+name+" "+MechanicStatus);
            using var submit=NavigationSubmitEvent.GetPooled(EventModifiers.None);
            submit.target=button;button.SendEvent(submit);
        }
        string mechanicTestFolder;
        public void MechanicTestSave(){
            if(!Application.isBatchMode||ClubHatchSession!=this)throw new InvalidOperationException();
            mechanicTestFolder=Path.Combine(Environment.GetEnvironmentVariable("AMHERST_OUTPUT"),"shop-test-"+Guid.NewGuid().ToString("N"));
            U4Save=new ProgressFile(()=>mechanicTestFolder,_=>{},U4Validate,Debug.LogError);
            Save();
        }
        static readonly int[] mechanicTestParts={1,2,3,3,4,6,7,8,5,5};
        public int MechanicOrders=>mechanicTestParts.Length;
        int mechanicExpected,mechanicPaid;
        public void MechanicOrder(int index,bool start){
            int part=mechanicTestParts[index];
            if(start){
                MechanicPress("part"+part);
                mechanicExpected=MechanicHave==0?1:part==Upgrades20.Tires?2:0;
                int price=mechanicExpected>0?Skills16.ShopPrice(Upgrades20.Price(part,mechanicExpected)):0;
                int refund=MechanicHave>0?Skills16.ShopPrice(Upgrades20.Price(part,MechanicHave))/2:0;
                mechanicPaid=StreetCash-price+refund;
                MechanicPress("checkout");
                if(!mechanicConfirm||mechanicOption!=mechanicExpected)throw new Exception("Bad quote for "+part);
            }else{
                MechanicPress("checkout");
                var c=Upgrades20Current;
                if(StreetCash!=mechanicPaid||mechanicConfirm||Upgrades20.Get(c,part)!=mechanicExpected||
                    c.engine!=1||!Mathf.Approximately(chassis.mass,tune18.Mass)||
                    !Mathf.Approximately(tires[0].suspensionSpring.spring,tune18.Spring[0])||
                    !Mathf.Approximately(Upgrades20Grip(Drive10Surface.Mud),Upgrades20.Grip(c,Drive10Surface.Mud)))
                    throw new Exception("Incorrect fit for "+part+" "+MechanicStatus);
                Debug.Log("MECHANIC ORDER "+mechanicNames[part]+" "+mechanicExpected+" $"+StreetCash);
            }
        }
        int mechanicTestCash,mechanicTestCost;
        float mechanicTestPower;
        public void MechanicCheck(string action){
            var root=mechanicMenu.Root;
            void Check(bool ok){
                if(!ok)throw new InvalidOperationException("Failed "+action+" "+MechanicStatus);
            }
            switch(action){
            case "open":
                Check(root.Q<Button>("leaveBay").worldBound.xMax<=root.worldBound.xMax&&mechanic!=null&&MechanicOpen&&traffic.Count>0&&MechanicDamaged&&mechanicPart==-1);
                mechanicTestCash=StreetCash;mechanicTestCost=mechanicCost;
                break;
            case "confirm":
                Check(mechanicConfirm&&StreetCash==mechanicTestCash&&MechanicDamaged);break;
            case "repair":
                Check(!MechanicDamaged&&StreetCash==mechanicTestCash-mechanicTestCost&&!root.Q<Button>("checkout").enabledSelf);
                mechanicTestCash=StreetCash;mechanicTestPower=tune18.Torque;
                break;
            case "inspect":
                for(int i=0;i<Upgrades20.Parts;i++){
                    MechanicPress("part"+i);
                    Check(mechanicPart==i);
                    bool differs=false;
                    for(int j=0;j<5;j++)if(root.Q<Label>("now"+j).text!=root.Q<Label>("after"+j).text)differs=true;
                    Debug.Log("WORK ORDER "+mechanicNames[i]+" "+root.Q<Label>("now1").text+" / "+root.Q<Label>("after1").text+" • "+root.Q<Label>("metric4").text+" "+root.Q<Label>("now4").text+" / "+root.Q<Label>("after4").text);
                    Check(differs||mechanicPart==Upgrades20.Manual&&MechanicBuiltManual);
                }
                MechanicPress("part3");MechanicPress("next");
                Check(mechanicOption==2&&StreetCash==mechanicTestCash&&tune18.Torque==mechanicTestPower&&MechanicHave==0);
                break;
            case "cancel":
                Check(!mechanicConfirm&&StreetCash==mechanicTestCash&&MechanicHave==0&&tune18.Torque==mechanicTestPower);
                break;
            case "poor":
                StreetWallet.RestoreCash(1);MechanicPress("part0");MechanicBuy();
                Check(!root.Q<Button>("checkout").enabledSelf&&!mechanicConfirm&&StreetCash==1&&MechanicHave==0);
                StreetWallet.RestoreCash(mechanicTestCash);MechanicPress("part0");mechanicTestCost=mechanicCost;
                break;
            case "fit":
                Check(StreetCash==mechanicTestCash-mechanicTestCost&&Upgrades20Current.engine==1&&tune18.Torque>mechanicTestPower&&
                    !root.Q<Button>("checkout").enabledSelf&&!mechanicConfirm);
                U4Save.Finish();
                var disk=new ProgressFile(()=>mechanicTestFolder,_=>{},U4Validate,Debug.LogError);
                var book=JsonUtility.FromJson<Car20Book>(disk.Get(Upgrades20Key));
                var saved=new Valley.Store();saved.FromJson(disk.Get(ExtrasKey));
                Check(book.cars.Exists(c=>c.own==GarageSlot78&&c.engine==1)&&saved.GetInt(Street13CashKey,-1)==StreetCash);
                break;
            case "exit":
                Check(!MechanicOpen&&ToDoor< -4&&DoorTravel==0&&!DoorClear&&Upgrades20Current.engine==1&&GameOwnsInput);break;
            }
            Debug.Log("MECHANIC PASS "+action+" "+MechanicStatus);
        }
        RenderTexture mechanicPanelTarget,mechanicPreviousTarget;
        Color mechanicClearValue;
        bool mechanicClear;
        public void MechanicPictureStart(){
            if(Valley.Headless)return;
            lens.targetTexture=auditTarget=TestPicture(1280,720);
        }
        public void MechanicPicturePanel(){
            if(Valley.Headless)return;
            var panel=Resources.Load<PanelSettings>("AmherstPanel");
            mechanicPreviousTarget=panel.targetTexture;mechanicClear=panel.clearColor;mechanicClearValue=panel.colorClearValue;
            mechanicPanelTarget=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);
            panel.targetTexture=mechanicPanelTarget;
            panel.clearColor=true;panel.colorClearValue=Color.clear;
        }
        public void MechanicPicture(string name){
            if(Valley.Headless||!auditTarget)return;
            var shot=CaptureView();
            if(mechanicPanelTarget){
                var overlay=new Texture2D(1280,720,TextureFormat.RGBA32,false);
                var last=RenderTexture.active;RenderTexture.active=mechanicPanelTarget;
                overlay.ReadPixels(new Rect(0,0,1280,720),0,0);overlay.Apply();RenderTexture.active=last;
                var top=overlay.GetPixels32();var bottom=shot.GetPixels32();
                for(int i=0;i<top.Length;i++){
                    var t=top[i];var b=bottom[i];
                    if(t.a==0)continue;
                    int Mix(int value,int bg)=>Math.Min(255,value+(255-t.a)*bg/255);
                    bottom[i]=new Color32((byte)Mix(t.r,b.r),(byte)Mix(t.g,b.g),(byte)Mix(t.b,b.b),255);
                }
                shot.SetPixels32(bottom);shot.Apply();Destroy(overlay);
            }
            File.WriteAllBytes(Path.Combine(Environment.GetEnvironmentVariable("AMHERST_OUTPUT"),MechanicSite+"-"+name+".png"),shot.EncodeToPNG());
            Destroy(shot);
        }
        public void MechanicPictureEnd(){
            if(!mechanicPanelTarget){
                if(auditTarget){lens.targetTexture=null;Destroy(auditTarget);auditTarget=null;}
                return;
            }
            var panel=Resources.Load<PanelSettings>("AmherstPanel");
            panel.targetTexture=mechanicPreviousTarget;panel.clearColor=mechanicClear;panel.colorClearValue=mechanicClearValue;
            Destroy(mechanicPanelTarget);
            lens.targetTexture=null;Destroy(auditTarget);auditTarget=null;
        }
    }
}
#endif
