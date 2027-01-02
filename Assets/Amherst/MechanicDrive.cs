using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Amherst
{
    // Use the same input order as the drive-up shops. The menu owns Interact before the horn.
    [DefaultExecutionOrder(-95)]
    public sealed class MechanicDrive : MonoBehaviour
    {
        Homecoming game;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin(){
            var g=FindAnyObjectByType<Homecoming>();
            if(g&&!g.GetComponent<MechanicDrive>())g.gameObject.AddComponent<MechanicDrive>().game=g;
        }
        void Update(){
            if(!game)return;
            try{game.MechanicTick();}
            catch(Exception e){enabled=false;Debug.LogException(e);game.MechanicDispose();}
        }
        void OnDestroy(){if(game)game.MechanicDispose();}
    }

    public sealed partial class Homecoming
    {
        readonly I3Menu mechanicMenu=new();
        internal bool MechanicOpen=>mechanicMenu.Root!=null;
        Transform mechanicRoom;
        CastRig mechanic;
        Folk9Library.Set mechanicClips;
        float mechanicHint;
        bool mechanicCamera;
        long mechanicOwner;
        int mechanicKey;
        Car20 mechanicRecord;
        // A transaction always refers to the exact vehicle and build that was quoted.
        int mechanicPart,mechanicOption,mechanicCost,mechanicCredit,mechanicSnapshot;
        bool mechanicConfirm;
        int mechanicLastFrame;
        MechanicBay bay;
        float MechanicStop=>bay.Stop;
        const int MechanicRepair=-1;
        static readonly string[] mechanicNames={"Engine","Turbo","Brakes","Tires","Shifts","Manual","Weight","Height","Springs"};

        Vector3 MechanicPoint(float x,float y,float z){
            var p=data.World(bay.At(x,z));
            if(bay.Dealer)p.y=town.Floor78;
            return p+Vector3.up*y;
        }
        // In an illuminated service lane, fade the automatic driving beam to
        // parking-light level. Leave the lenses on, and keep manual controls.
        float ServiceBeam(){
            if(bay==null||lampMode!=LampAuto)return 1;
            var local=bay.Local(player);
            if(local.y<=0||local.y>=bay.depth)return 1;
            float into=Vector2.Dot(WorldData.Direction(heading),bay.In);
            float aligned=Mathf.InverseLerp(.65f,.9f,into);
            float lane=1-Mathf.InverseLerp(.95f,bay.width*.5f,Mathf.Abs(local.x));
            float inside=Mathf.InverseLerp(0,bay.Stop-1.4f,local.y);
            return Mathf.SmoothStep(1,.01f,inside*lane*aligned);
        }

        void MechanicBuild(){
            mechanicRoom=new GameObject(bay.shop+" • Service").transform;
            mechanicRoom.position=MechanicPoint(0,0,5);
            // The workshop has strips above the lane at 3.85 and 6.52 m.
            // Keep the two real lights below the fixtures, scaled with the packed bay.
            // The front row lights the side of the mechanic facing the driver.
            float zScale=(bay.depth+1f)/10.62f;
            float height=bay.height*(3.1f/3.54f);
            ServiceLight(0,3.85f,8.5f);
            ServiceLight(bay.ReverseView?-1.25f:1.25f,6.52f,3.4f);
            void ServiceLight(float x,float z,float intensity){
                var fixture=Node78(mechanicRoom,"Service light",Vector3.zero);
                fixture.position=MechanicPoint(x,height,z*zScale);
                var bulb=fixture.gameObject.AddComponent<Light>().TownLight();
                bulb.type=LightType.Point;bulb.range=6.6f;bulb.intensity=intensity;
                bulb.color=new Color(1,.97f,.91f);bulb.shadows=LightShadows.None;
            }
        }
        void MechanicStaff(){
            if(mechanic==null&&folk9Library!=null&&folk9Prefabs!=null){
                int id=Array.FindIndex(folk9Prefabs,p=>p&&p.name=="Omari");
                if(id<0)id=People20Body(289,false);
                mechanic=new CastRig(folk9Prefabs[id],mechanicRoom,id);
                mechanic.body.gameObject.SetActive(true);mechanic.person.Wear(1);
                mechanicClips=folk9Library.sets[folk9Female[id]];
            }
            if(mechanic==null)return;
            float side=bay.ReverseView?1:-1;
            Vector3 at=MechanicPoint(side*(bay.Dealer?1.5f:2.13f),0,bay.Stop+(bay.Dealer?2.38f:1.49f));
            var face=MechanicOpen?bay.At(side*1.45f,4.5f):player;
            RaceSteps59(mechanic,at,WorldData.Heading(face-Move10Map(at)),Time.unscaledTime,Time.unscaledDeltaTime,
                mechanicClips[MechanicOpen?"gestic_talk_relaxed_01":"idle_neutral_01"],0);
        }

        bool MechanicEligible=>WashAvailable&&street13On&&Upgrades20.On&&!Repair128Pending&&
            !Rally21.Is(Body21)&&!loaned78&&upgrades20Forced==null&&upgrades20From!=null;
        bool MechanicParked(Vector2 local)=>Mathf.Abs(local.x)<.94f&&Mathf.Abs(local.y-MechanicStop)<1.43f&&
            chassis.linearVelocity.magnitude<.43f&&Mathf.Abs(Vector2.Dot(WorldData.Direction(heading),bay.In))>.9f;
        bool MechanicSameCar=>MechanicEligible&&Wreck31Active==mechanicOwner&&tune18Key==mechanicKey&&
            Upgrades20Current==mechanicRecord&&MechanicParked(bay.Local(player));
        internal void MechanicTick(){
            if(!ready||data==null||!chassis||coop16ServerOn||!valleyOn)return;
            StreamDoors();
            if(bay==null)return;
            if(!mechanicRoom)MechanicBuild();
            if((player-bay.Door).sqrMagnitude<35*35)MechanicStaff();
            if(MechanicOpen){
                if(!MechanicSameCar||page!=0||!window16||I3WindowTap(Cmd.Pause)||I3WindowTap(Cmd.Interact)){
                    MechanicClose();return;
                }
                mechanicMenu.Sync();
                return;
            }
            var local=bay.Local(player);
            bool approach=!walking&&motoring&&Mathf.Abs(local.x)<1.97f&&local.y>-.6f&&local.y<9.8f&&GameOwnsInput;
            if(approach){
                if(!shotCamera||mechanicCamera){
                    mechanicCamera=true;
                    HoldCamera(MechanicPoint(0,2.53f,-3.2f),MechanicPoint(0,1,5.3f),54);
                }
            }else if(mechanicCamera){ReleaseCamera();mechanicCamera=false;}
            if(!MechanicEligible||!GameOwnsInput||Mathf.Abs(local.x)>3.4f||local.y< -14||local.y>9.7f||
                chassis.linearVelocity.magnitude>9)return;
            bool parkedHere=MechanicParked(local);
            if(parkedHere&&I1Tap(Cmd.Interact)){MechanicTalk();return;}
            if(Time.time<mechanicHint)return;
            mechanicHint=Time.time+1.25f;
            string line=parkedHere?Pad16Hints.Either("{Interact} Talk to the mechanic","{Interact} Talk to the mechanic"):
                local.y<0?bay.shop+(serviceDoor.Clear?"   /   Pull into service":"   /   Approach the shutter slowly"):
                local.y<MechanicStop-1.4f?"Pull forward   /   "+Mathf.CeilToInt(MechanicStop-local.y)+" m to lift":
                local.y>MechanicStop+1.4f?"Back up to the lift":"Center the car and stop";
            Tell(line,1.35f);
        }

        internal void MechanicDispose(){
            MechanicClearRoom();
            if(doors!=null)foreach(var door in doors)door?.Dispose();
            doors=null;serviceDoor=null;bay=null;
        }
        void MechanicClearRoom(){
            MechanicClose();
            if(mechanicCamera){ReleaseCamera();mechanicCamera=false;}
            if(mechanicRoom)Destroy(mechanicRoom.gameObject);
            mechanicRoom=null;mechanic=null;mechanicClips=null;
        }
        internal void MechanicClose(){
            if(!MechanicOpen)return;
            mechanicMenu.Close();Window16Close();
            mechanicRecord=null;mechanicConfirm=false;
            ReleaseCamera();mechanicCamera=false;
            mechanicHint=Time.time+3;
        }
        void MechanicTalk(){
            mechanicOwner=Wreck31Active;mechanicKey=tune18Key;mechanicRecord=Upgrades20Current;
            Window16Open(MechanicClose);
            if(!mechanicMenu.Open(transform,"Mechanic","Select a service or part. Confirm to pay.")){Window16Close();return;}
            mechanicCamera=true;
            if(bay.Dealer)HoldCamera(MechanicPoint(-2.37f,1.51f,7.12f),MechanicPoint(.25f,1.32f,9.17f),68);
            else if(bay.ReverseView)HoldCamera(MechanicPoint(3.32f,1.51f,bay.Stop+.06f),MechanicPoint(2.28f,1.32f,bay.Stop+2.83f),64);
            else HoldCamera(MechanicPoint(-3.7f,1.51f,bay.Stop-.04f),MechanicPoint(0,1.32f,bay.Stop+1.3f),58);
            var root=mechanicMenu.Root;
            root.Q<Label>("shop").text=bay.shop.ToUpperInvariant()+"   /   SERVICE";
            root.Q<Label>("vehicle").text=(street13Other?StreetName124(street13Type):OwnName78)+"   /   "+upgrades20From.DriveLabel;
            for(int i=0;i<Upgrades20.Parts;i++){
                int part=i;
                var button=mechanicMenu.Bind("part"+i,()=>MechanicPick(part));
                button.text=mechanicNames[i];
            }
            mechanicMenu.Bind("repair",()=>MechanicPick(MechanicRepair));
            mechanicMenu.Bind("prev",()=>MechanicStep(-1));
            mechanicMenu.Bind("next",()=>MechanicStep(1));
            mechanicMenu.Bind("checkout",MechanicBuy);
            mechanicMenu.Bind("leaveBay",MechanicClose);
            mechanicMenu.Bind("cancel",()=>{mechanicConfirm=false;MechanicQuote();});
            Fx76("garage",MechanicPoint(-2,1,6));
            MechanicPick(MechanicRepair);
        }

        Car20 MechanicCurrent()=>mechanicRecord??new Car20{
            own=street13Other?-1:GarageSlot78,type=street13Other?street13Type:tune18Key,paint=street13Other?street13Paint:0};
        bool MechanicBuiltManual=>street13Other&&Manual20.Trim(street13Type,street13Paint);
        int MechanicHave=>mechanicRecord==null||mechanicPart<0?0:Upgrades20.Get(mechanicRecord,mechanicPart);
        bool MechanicDamaged=>Wreck31Current?.Empty==false||knife20OwnFlat!=0||
            (!street13Other&&!FleetOwn78&&(Crash8Deepest>0||crash8Bodies[touring?1:0]?.dent187Hits>0))||
            washScuffs.ContainsKey(WashIdentity);

        void MechanicPick(int part){
            mechanicPart=part;mechanicConfirm=false;mechanicOption=MechanicHave;
            if(part>=0&&!(part==Upgrades20.Manual&&MechanicBuiltManual)){
                if(part==Upgrades20.Engine)mechanicOption+=mechanicOption==3?-1:1;
                else mechanicOption=(mechanicOption+1)%Upgrades20.Choices(part);
            }
            MechanicQuote();
            I3Menu.FocusShown(mechanicMenu.Root.Q<Button>(part<0?"repair":"part"+part));
        }
        void MechanicStep(int step){
            if(mechanicPart<0)return;
            int count=Upgrades20.Choices(mechanicPart),have=MechanicHave;
            do{mechanicOption=(mechanicOption+step+count)%count;}
            while(mechanicOption==have||mechanicPart==Upgrades20.Engine&&Math.Abs(mechanicOption-have)!=1);
            mechanicConfirm=false;MechanicQuote();
        }

        VehicleTable MechanicTable(Car20 record){
            var row=Upgrades20.Apply(upgrades20From,record);
#if UNITY_EDITOR
            if(ClubHatchSession==this&&GarageDriving(garageParts))garageParts.FitParts(row,record);
#endif
            return row;
        }
        void MechanicStats(int i,string label,string now,string after,int good=0){
            var root=mechanicMenu.Root;
            root.Q<Label>("metric"+i).text=label;
            root.Q<Label>("now"+i).text=now;
            var value=root.Q<Label>("after"+i);
            value.text=after;
            value.EnableInClassList("gain",good>0&&now!=after);
            value.EnableInClassList("loss",good<0&&now!=after);
        }
        void MechanicMeasure(Car20 current,Car20 trial){
            var a=MechanicTable(current);var b=MechanicTable(trial);
            var now=Upgrades20Estimate(upgrades20From,current,a,26.8224f);
            var after=Upgrades20Estimate(upgrades20From,trial,b,26.8224f);
            void Metric(int i,string name,float x,float y,string format,string unit,int direction=1){
                MechanicStats(i,name,x.ToString(format)+unit,y.ToString(format)+unit,Math.Sign(y-x)*direction);
            }
            Metric(0,"Power",now.horsepower,after.horsepower,"0"," hp");
            string Sprint(float t)=>t>=60?"Over 60 s":t.ToString("0.00")+" s";
            MechanicStats(1,"0–60 mph",Sprint(now.sprint),Sprint(after.sprint),Math.Sign(now.sprint-after.sprint));
            Metric(2,"60–0 mph",now.braking*3.28084f,after.braking*3.28084f,"0.0"," ft",-1);
            bool manualA=current.manual>0||MechanicBuiltManual,manualB=trial.manual>0||MechanicBuiltManual;
            float Shift(VehicleTable row,bool manual){
                if(manual&&!Manual20.ShiftForMe)return row.ShiftCut*.65f;
                float baseCut=tune18Key==-1?coupeGears.cut:tune18Key==-2?gtGears.cut:upgrades20From.ShiftCut;
                return baseCut*row.ShiftCut/upgrades20From.ShiftCut;
            }
            switch(mechanicPart){
                case Upgrades20.Tires:
                    Metric(3,"Dry grip",Upgrades20.Grip(current,Drive10Surface.Asphalt),Upgrades20.Grip(trial,Drive10Surface.Asphalt),"0.00","×");
                    Metric(4,"Loose grip",Upgrades20.Grip(current,Drive10Surface.Mud),Upgrades20.Grip(trial,Drive10Surface.Mud),"0.00","×");
                    break;
                case Upgrades20.Box:case Upgrades20.Manual:
                    Metric(3,"Shift cut",Shift(a,manualA)*1000,Shift(b,manualB)*1000,"0"," ms",-1);
                    MechanicStats(4,"Gearbox",manualA?"Manual":"Auto",manualB?"Manual":"Auto");
                    break;
                case Upgrades20.Stiff:case Upgrades20.Height:
                    Metric(3,"Ride height",now.height*100,after.height*100,"+0;-0;0"," cm",0);
                    Metric(4,"Front spring",a.Spring[0]/1000,b.Spring[0]/1000,"0.0"," kN/m",0);
                    break;
                case Upgrades20.Brakes:
                    Metric(3,"Brake torque",a.Brake,b.Brake,"0"," Nm");
                    Metric(4,"Brake grip",Upgrades20.Bite(current),Upgrades20.Bite(trial),"0.00","×");
                    break;
                default:
                    Metric(3,"Mass",a.Mass,b.Mass,"0"," kg",-1);
                    Metric(4,"Torque",a.Torque,b.Torque,"0"," Nm");
                    break;
            }
        }

        string MechanicAdvice()=>mechanicPart switch{
            Upgrades20.Engine=>"Each stage builds on the last one. More torque helps you pull out of a corner.",
            Upgrades20.Turbo=>"A turbo adds power. If you're fighting wheelspin, look at tires first.",
            Upgrades20.Brakes=>"Sport brakes bite harder. Your tires still limit how quickly you can stop.",
            Upgrades20.Tires=>"Sport tires favor dry roads. Mud tires trade a little asphalt grip for traction on loose ground.",
            Upgrades20.Box=>"A shorter shift cut puts power back to the wheels sooner after each gear change.",
            Upgrades20.Manual=>Manual20.ShiftForMe?"Shift for me is on. Turn it off to operate the clutch and change gears yourself.":"A manual puts you in charge of the clutch and shift timing. Miss a shift and you'll lose time.",
            Upgrades20.Weight=>"Less weight helps acceleration. Notice how much mass comes out of this car.",
            Upgrades20.Height=>"Raising the car gives you more clearance on rough ground. Lowering it brings the body closer to the road.",
            _=>"Soft springs soak up bumps. Stiff springs reduce body movement on smoother roads."
        };
        void MechanicInspection(){
            var damage=Wreck31Current;
            int flats=0;
            int mask=(damage?.Flats??0)|knife20OwnFlat;
            for(int i=0;i<4;i++)if((mask&(1<<i))!=0)flats++;
            string Condition(float value)=>Mathf.RoundToInt((1-value)*100)+"%";
            MechanicStats(0,"Engine health",Condition(damage?.engine??0),"100%",1);
            MechanicStats(1,"Cooling system",Condition(damage?.cooling??0),"100%",1);
            MechanicStats(2,"Fuel system",Condition(damage?.fuel??0),"100%",1);
            MechanicStats(3,"Flat tires",flats.ToString(),"0",1);
            MechanicStats(4,"Steering offset",Mathf.Abs(damage?.steeringOffset??0).ToString("0.0")+"°","0.0°",1);
        }
        void MechanicQuote(string result=null){
            var root=mechanicMenu.Root;
            bool service=mechanicPart<0;
            bool locked=mechanicPart==Upgrades20.Manual&&MechanicBuiltManual;
            var current=MechanicCurrent();
            mechanicSnapshot=Coop29Pack(current);
            int have=MechanicHave;
            bool sell=!service&&have!=mechanicOption&&(mechanicOption==0||mechanicPart==Upgrades20.Engine&&mechanicOption<have);
            bool options=!service&&(mechanicPart==Upgrades20.Engine?have==1||have==2:Upgrades20.Choices(mechanicPart)>2);
            mechanicCost=service?Skills16.RepairPrice(Shops15Places.RepairPrice):
                sell||locked?0:Skills16.ShopPrice(Upgrades20.Price(mechanicPart,mechanicOption));
            mechanicCredit=have!=mechanicOption&&have>0&&!locked&&(sell||mechanicPart!=Upgrades20.Engine)?
                Skills16.ShopPrice(Upgrades20.Price(mechanicPart,have))/2:0;
            int net=mechanicCost-mechanicCredit;
            bool possible=service?MechanicDamaged:!locked&&have!=mechanicOption;
            bool afford=StreetCash>=mechanicCost;
            string action=service?"Repair car":sell?"Remove part":"Buy & fit";
            string bill=net<0?"+$"+(-net):"$"+net;
            root.Q<Label>("cash").text="$"+StreetCash.ToString("N0");
            root.Q<Label>("job").text=service?"Full repair":locked?"Factory manual":
                Upgrades20.Label[mechanicPart]+"   /   "+Upgrades20.Name(mechanicPart,mechanicOption);
            root.Q<Label>("fitted").text=service?"Inspection   /   Includes bodywork":
                "Installed   /   "+(locked?"Factory manual":Upgrades20.Name(mechanicPart,have));
            root.Q<Label>("advice").text=result??(service?(possible?
                "I can fix the mechanical damage and bodywork together. You'll keep the parts you already bought.":
                "Your car checks out. No repair bill today. Want to see what a new part would change?"):
                locked?"This car came with a manual gearbox. You already have it.":MechanicAdvice());
            root.Q<Label>("kind").text=service?"INSPECTION":"PERFORMANCE";
            root.Q<Label>("details").text=service?"Condition now and after a full repair":
                "Dry-road estimates for a healthy car. Your driving and road conditions matter.";
            for(int i=-1;i<Upgrades20.Parts;i++)
                root.Q<Button>(i<0?"repair":"part"+i).EnableInClassList("selected",mechanicPart==i);
            I3Menu.Show(root.Q("prev"),options);
            I3Menu.Show(root.Q("next"),options);
            if(service)MechanicInspection();
            else{
                var trial=JsonUtility.FromJson<Car20>(JsonUtility.ToJson(current));
                Upgrades20.Set(trial,mechanicPart,mechanicOption);
                MechanicMeasure(current,trial);
            }
            root.Q<Label>("bill").text=!possible?service?"No work needed":"Already installed":
                mechanicCredit>0?"Part  $"+mechanicCost+"     Trade-in  +$"+mechanicCredit:
                service?"Parts and labor included":"Installation included";
            root.Q<Label>("balance").text=!possible?"":!afford?"Need $"+(mechanicCost-StreetCash)+" more":
                "Cash after   $"+(StreetCash-net).ToString("N0");
            var buy=root.Q<Button>("checkout");
            buy.SetEnabled(possible&&afford);
            buy.text=!possible?service?"No repair needed":"Installed":!afford?"Not enough cash   /   $"+mechanicCost:
                (mechanicConfirm?"Confirm":action)+"     "+bill;
            I3Menu.Show(root.Q("cancel"),mechanicConfirm);
            I3Menu.Show(root.Q("leaveBay"),!mechanicConfirm);
        }

        void MechanicBuy(){
            if(!MechanicOpen||!MechanicSameCar||mechanicLastFrame==Time.frameCount)return;
            mechanicLastFrame=Time.frameCount;
            int have=MechanicHave;
            bool service=mechanicPart==MechanicRepair;
            if(Coop29Pack(MechanicCurrent())!=mechanicSnapshot||(service?!MechanicDamaged:
                mechanicOption==have||mechanicPart==Upgrades20.Manual&&MechanicBuiltManual||
                mechanicPart==Upgrades20.Engine&&Math.Abs(mechanicOption-have)!=1)){
                MechanicPick(mechanicPart);return;
            }
            int cost=mechanicCost,credit=mechanicCredit;
            MechanicQuote();
            if(cost!=mechanicCost||credit!=mechanicCredit||cost>StreetCash){
                mechanicConfirm=false;MechanicQuote("The quote changed. Take another look before confirming.");return;
            }
            if(!mechanicConfirm){
                mechanicConfirm=true;MechanicQuote("Ready to go ahead? Confirm to do the work, or cancel to keep your current setup.");return;
            }
            mechanicConfirm=false;
            if(cost>0&&!StreetWallet.TrySpend(cost,service?"repair":"upgrade")){MechanicQuote();return;}
            if(service){
                Repair128Order(cost);
                washScuffs.Remove(WashIdentity);WashRub(WashIdentity);
                MechanicQuote("Repairs done. Your parts are still fitted. Want to check any upgrades?");
            }else{
                var c=mechanicRecord;
                if(c==null&&street13Other){
                    var prior=WashIdentity;
                    c=upgrades20Taken=new Car20{type=street13Type,paint=street13Paint,x=player.x,y=player.y,heading=heading,cars128Id=cars128Taken};
                    Upgrades20Cars.Add(c);
                    if(washDust.Remove(prior,out var dust))washDust[WashIdentity]=dust;
                    if(washScuffs.Remove(prior,out var scuff))washScuffs[WashIdentity]=scuff;
                }
                c??=Upgrades20Own(GarageSlot78);
                mechanicRecord=c;
                if(credit>0)StreetPay(credit,"old part");
                Upgrades20.Set(c,mechanicPart,mechanicOption);c.spent+=cost;
                upgrades20Fitted=c;
                Upgrades20Refit();
#if UNITY_EDITOR
                if(ClubHatchSession==this&&GarageDriving(garageParts))GarageApplyOptions(garageParts,c);
#endif
                Street13StageCash();Save();
                string fitted=Upgrades20.Label[mechanicPart]+"   /   "+Upgrades20.Name(mechanicPart,mechanicOption);
                MechanicQuote("Fitted "+fitted+". Pick another part or back out of the bay to try it.");
            }
            LifeFx82("fx.coins",MechanicPoint(-2,1,6),.19f);
            I3Menu.FocusShown(mechanicMenu.Root.Q<Button>(service?"repair":"part"+mechanicPart));
        }
    }
}
