using System;
using UnityEngine;
using A13=Amherst.Activities;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool heist29Taken;
        float heist29RetryAt;
        A13.Activity heist29Activity;
        int heist29TruckId,heist29Arm,heist29Hattie,heist29Candido,heist29Call,heist29LoadStep,heist29Open;
        Vector2 heist29Wait,heist29Garage,heist29Along;
        int heist29Tomas,heist29Side;
        int heist29PreviousStep=-1,heist29Shouts,heist29Pending;
        bool heist29Looking,heist29Standing,heist29Shortcut,heist29Declined;
        float heist29Stop;
        Coroutine heist29Guest;
        string heist29Label,heist29Cargo;
        int heist29Dollars=-1;

        int Heist29Actor(string id){
            for(int i=0;i<heist29Activity.Actors.Length;i++)if(heist29Activity.Actors[i].Id==id)return i;
            throw new InvalidOperationException("Missing heist actor "+id);
        }
        int Heist29Step(string id){
            for(int i=0;i<heist29Activity.Steps.Length;i++)if(heist29Activity.Steps[i].Id==id)return i;
            throw new InvalidOperationException("Missing heist step "+id);
        }
        void Heist29Start(){
            try{
                int i=missions13Book.Find("change_job");
                if(i<0||Valley.Failed("heist29"))return;
                heist29Activity=missions13Book.Activities[i];
                heist29TruckId=Heist29Actor("truck");heist29Arm=Heist29Actor("arm");
                heist29Hattie=Heist29Actor("hattie");heist29Candido=Heist29Actor("candido");
                heist29Call=Heist29Step("call");heist29LoadStep=Heist29Step("load");heist29Open=Heist29Step("open");
                heist29Wait=Missions13Kerb(missions13Book.Places[missions13Book.FindPlace("over_wait")]);
                var cover=missions13Book.Places[missions13Book.FindPlace("cover")];
                heist29Garage=Missions13Kerb(cover);
                heist29Along=WorldData.Direction(cover.Heading*Mathf.Deg2Rad)*1.4f;
                heist29Tomas=Heist29Actor("tomas");
                if(!coop16ServerOn)heist29Guest=StartCoroutine(Heist29GuestPose());
            }catch(Exception ex){Heist29Fault(ex);}
        }
        // Recover and arrest also reset the scene. Keep the chase and the retry deadline.
        void Heist29Reset(){heist29Dollars=-1;}
        void Heist29Dispose(){
            try{
                if(heist29Guest!=null)StopCoroutine(heist29Guest);
                heist29Guest=null;heist29Activity=null;
            }catch(Exception ex){Heist29Fault(ex);}
        }
        bool Heist29Running=>heist29Activity!=null&&missions13?.State==A13.State.Running&&missions13.Now==heist29Activity;
        int Heist29Truck=>Heist29Running?heist29TruckId:-1;
        static bool Heist29Quiet(string model)=>model=="arm"||model=="paybox";
        bool Heist29Fades()=>street13Outcome!=0||Time.unscaledTime<heist29RetryAt;
        string Heist29NoRide=>heist29Activity==null||missions13?.Now!=heist29Activity||missions13.StepIndex<1?null:
            missions13.StepIndex<heist29Call?"Can't right now, bro. Hit me up later.":"Not today, bro. I can hear sirens.";

        void Heist29Fault(Exception ex){
            heist29Activity=null;
            Valley.Disable("heist29",ex.ToString());
            try{Heist29Abort();}catch(Exception cleanup){Debug.LogWarning(cleanup.Message);}
        }
        void Heist29Abort(){
            if(coop16Client||missions13?.Now==null||!missions13.Now.Id.StartsWith("change_",StringComparison.Ordinal))return;
            missions13.Quit();
            if(missions13HotStars){Missions13Heat(0);missions13HotStars=false;}
        }
        void Heist29Sense(){
            try{
                var e=missions13;
                if(!Heist29Running){
                    if(e.Now!=null&&Valley.Failed("heist29"))Heist29Abort();
                    return;
                }
                var w=e.In;
                for(int i=0;i<w.Mates.Length;i++){
                    w.Mates[i]=i<(coop16On?coop16Guests.Length:1)&&Coop16Read(i,out var p)
                        ?new A13.Mate{Here=true,Foot=p.walking,X=p.map.x,Y=p.map.y}:default;
                }
                if(heist29Pending>0)w.Wanted=heist29Pending;
                // Sample before Step and before collisions, including the frame unpaid begins.
                if(heist29PreviousStep!=e.StepIndex||heist29Activity.Steps[e.StepIndex].Id!="unpaid")
                    heist29Standing=!missions13Actors[heist29Arm].down;
            }catch(Exception ex){Heist29Fault(ex);}
        }
        bool Heist29Turns(Missions13Actor a,int k,float dt){
            try{
                if(!Heist29Running)return false;
                var e=missions13;var step=e.Now.Steps[e.StepIndex];
                if(e.Look!=0&&e.LookBy==k){
                    var toward=missions13Actors[step.Looks.At].at-a.at;
                    a.facing+=Mathf.Clamp(Angle(a.facing,WorldData.Heading(toward)),-3*dt,3*dt);
                    return true; // Leave pathAt and the order alone.
                }
                foreach(var c in step.Need){
                    if(c.Is!=A13.Is.Posts||c.Crew!=k)continue;
                    var centre=missions13Actors[c.Actor].at;
                    if(e.Posted==1||e.Posted==2)heist29Side=e.Posted==1?1:0;
                    e.Side(c.Actor,heist29Side,out float x,out float y);
                    var goal=e.Posted==3?heist29Wait:new Vector2(x,y);
                    if(e.Look!=0&&(e.Posted!=3||(a.at-centre).sqrMagnitude<5.29f)){
                        var away=a.at-centre;
                        if(away.sqrMagnitude<.001f)away=goal-centre;
                        var dir=away.normalized;
                        // Clear the catch radius even on the first frame of a turn.
                        if((a.at-centre).sqrMagnitude<5.29f)a.at=centre+dir*2.3f;
                        goal=centre+dir*(A13.Condition.PostSide+2.5f);
                    }
                    if(Missions13Walk(a,goal,2.4f,dt))a.facing=WorldData.Heading(centre-a.at);
                    return true;
                }
            }catch(Exception ex){Heist29Fault(ex);}
            return false;
        }
        void Heist29Tick(float dt){
            try{
                if(!Heist29Running){
                    heist29PreviousStep=-1;heist29Stop=0;heist29Pending=heist29Shouts=0;
                    heist29Looking=heist29Shortcut=heist29Declined=false;
                    return;
                }
                var e=missions13;var s=e.Now.Steps[e.StepIndex];
                if(e.Look!=0&&!heist29Looking&&!coop16ServerOn)Missions13Chime();   // the words are on the bar
                heist29Looking=e.Look!=0;
                if(e.Shouts>heist29Shouts){
                    street13LastSeen=missions13Actors[heist29TruckId].at;street13Hidden=0;
                }
                heist29Shouts=e.Shouts;
                if(s.Shout!=null&&coop16On)Heist29Follow();
                else if(s.Shout==null)heist29Pending=0;
                if(heist29Standing&&(s.Id=="unpaid"||heist29PreviousStep>=0&&e.Now.Steps[heist29PreviousStep].Id=="unpaid")){
                    if(missions13Actors[heist29Arm].down){e.Remark(A13.Bark.Through);heist29Standing=false;}
                    else if(s.Id!="unpaid"){e.Remark(A13.Bark.Round);heist29Standing=false;}
                }
                if(e.StepIndex>heist29LoadStep&&e.StepIndex<heist29Open){
                    var a=missions13Actors[heist29Candido];
                    if(a.aboard){
                        int driver=Heist29Driver();
                        if(driver>=0)coop16Carrier[heist29Candido]=driver;
                    }else if(a.here&&!a.down&&a.fallen<=0&&!heist29Shortcut&&
                        (coop16On?Coop16Nearest2(a.at):(player-a.at).sqrMagnitude)>170*170){
                        Heist29ToGarage(a);
                    }
                }
                // Left far behind (a friend stood by him on the way): he is at the garage when it is time to open.
                if(e.StepIndex==heist29Open){
                    var a=missions13Actors[heist29Candido];
                    if(a.here&&!a.aboard&&!a.down&&a.fallen<=0&&(a.at-heist29Garage).sqrMagnitude>60*60){
                        Heist29ToGarage(a);
                        if(heist29PreviousStep==heist29Open)e.Remark(A13.Bark.Shortcut);
                    }
                }
                if(e.StepIndex==heist29Open&&heist29Shortcut&&heist29PreviousStep!=heist29Open)e.Remark(A13.Bark.Shortcut);
                heist29Stop=s.Ease>=0&&heist29PreviousStep!=e.StepIndex?15:Mathf.Max(0,heist29Stop-dt);
                if(heist29Stop>0&&!coop16ServerOn)Heist29Hand();
                heist29PreviousStep=e.StepIndex;
            }catch(Exception ex){Heist29Fault(ex);}
        }
        void Heist29ToGarage(Missions13Actor a){
            var tomas=missions13Actors[heist29Tomas];
            a.at=a.target=(tomas.at-heist29Garage).sqrMagnitude<1?heist29Garage+heist29Along:heist29Garage;a.liftIn=a.wait=0;heist29Shortcut=true;
        }
        bool Heist29Holds(Vector2 cop){
            try{
                if(!Heist29Running||heist29Stop<=0)return false;
                var a=missions13Actors[heist29Hattie];
                return a.here&&!a.down&&(cop-a.at).sqrMagnitude<=60*60;
            }catch(Exception ex){Heist29Fault(ex);return false;}
        }
        void Heist29Hand(){
            var a=missions13Actors[heist29Hattie];var rig=a.body?.rig;
            if(!a.here||a.down||rig==null||!a.body.root.activeInHierarchy)return;
            var arm=rig.right;var body=rig.body;
            Reach(arm.upper,arm.lower,arm.wrist,arm.upper.position+
                (Vector3.up*.47f+body.forward*.24f+body.right*.12f)*rig.WorldSize,body.right-body.forward*.3f);
        }
        // A guest skips ActorsTick. Apply the gesture after the network pose, before rendering.
        System.Collections.IEnumerator Heist29GuestPose(){
            int last=-1;float until=0;bool looking=false;
            while(heist29Activity!=null){
                yield return null;
                try{
                    if(!coop16Client)continue;
                    if(!Heist29Running){last=-1;until=0;looking=heist29Declined=false;continue;}
                    int i=missions13.StepIndex;
                    if(i!=last&&heist29Activity.Steps[i].Ease>=0)until=Time.time+15;
                    if(i<last){until=0;heist29Declined=false;}
                    last=i;
                    if(missions13.Look!=0&&!looking)Missions13Chime();
                    looking=missions13.Look!=0;
                    if(Time.time<until)Heist29Hand();
                }catch(Exception ex){Heist29Fault(ex);}
            }
        }

        int Heist29Driver(){
            if(missions13LoanActor==heist29TruckId&&!walking&&!Coop16Riding&&!aboard14&&!coop16ServerOn)return Coop16Me;
            if(coop16On)for(int id=0;id<coop16Guests.Length;id++){
                if(id==Coop16Me||id==0&&coop16ServerOn)continue;
                var g=coop16Guests[id];
                if(g.here&&g.heard&&g.loan==heist29TruckId&&(g.flags&(F16Walking|F16Riding))==0)return id;
            }
            return -1;
        }
        bool Heist29InTruck(int id){
            int driver=Heist29Driver();
            if(driver<0)return false;
            if(id==Coop16Me&&!coop16ServerOn)return driver==id||coop16On&&coop16Seat==driver;
            if(!coop16On||id<=0||id>=coop16Guests.Length)return false;
            var g=coop16Guests[id];
            return g.here&&g.heard&&(driver==id||(g.flags&F16Riding)!=0&&g.seat==driver);
        }
        // Use the mission setter for both ends. Its default target is the current
        // subject, which can be a passenger or somebody who just spoke.
        void Heist29Set(int id,int count){
            int subject=coop16Subject;
            try{coop16Subject=missions13HotGuest=id;Missions13Heat(count);}
            finally{coop16Subject=subject;}
        }
        void Heist29Follow(){
            int driver=Heist29Driver();
            if(driver<0||driver==missions13HotGuest&&heist29Pending==0)return;
            int old=missions13HotGuest;
            int count=heist29Pending>0?heist29Pending:old==0?StreetStars:Missions13Stars13();
            if(count<=0)return;
            if(heist29Pending==0){
                // The host's own stars go by their fields: the setter would take the pursuing cars away.
                if(old==0){street13Stars=0;street13Heat=0;street13Searching=street13Changed=false;}
                else Heist29Set(old,0);
            }
            Heist29Set(driver,count);heist29Pending=0;
        }
        void Heist29Left(int id){
            try{
                if(!Heist29Running||id<=0||id!=missions13HotGuest||heist29Activity.Steps[missions13.StepIndex].Shout==null)return;
                heist29Pending=Missions13Stars13();missions13HotGuest=0;
            }catch(Exception ex){Heist29Fault(ex);}
        }
        bool Heist29Fits(int from){
            if(!Heist29Running||missions13.Question!=null)return false;
            var shout=heist29Activity.Steps[missions13.StepIndex].Shout;
            float left=missions13.Hush;
            return shout!=null&&left>=0&&left+A13.ShoutDef.Quiet*missions13.In.Paid<=shout.Every&&Heist29InTruck(from);
        }
        internal bool Heist29CanPay{
            get{try{return StreetCash>0&&Heist29Fits(Coop16Me);}catch(Exception ex){Heist29Fault(ex);return false;}}
        }
        bool Heist29Press(){
            try{
                if(!Heist29Running||!Missions13Digit(0)||!Heist29Fits(Coop16Me))return false;
                if(StreetCash<1){
                    Tell("Card declined. You are using cash.");
                    if(!heist29Declined){
                        heist29Declined=true;
                        Missions13Said(missions13Actors[heist29Candido].name,"Turn in somewhere. Switch off. Be a bush.",4);
                    }
                }else if(coop16Client){
                    if(StreetWallet.TrySpend(1,"pay machine")){
                        var w=Coop16Begin16(C16Act);w.Byte(C16Paid);Coop16Send(w);
                    }
                }else if(Heist29Accept(0)&&!StreetWallet.TrySpend(1,"pay machine"))missions13.In.Paid--;
                return true;
            }catch(Exception ex){Heist29Fault(ex);return false;}
        }
        bool Heist29Accept(int from){
            try{
                if(coop16Client||!Heist29Fits(from))return false;
                missions13.In.Paid++;return true;
            }catch(Exception ex){Heist29Fault(ex);return false;}
        }
        void Heist29HearPay(int from){
            try{
                if(Heist29Accept(from))return;
                var w=Coop16Begin16(C16Event);w.Byte(C16NotTaken);coop16.Send(from,w.Data,w.Length,true);
            }catch(Exception ex){Heist29Fault(ex);}
        }
        void Heist29Refund(){
            try{if(coop16Client)StreetPay(1,"returned");}catch(Exception ex){Heist29Fault(ex);}
        }
        bool Heist29Carrier(int actor,out Vector3 at,out Quaternion turn,out int shape){
            at=default;turn=Quaternion.identity;shape=0;
            try{
                if(!Heist29Running)return false;
                if(actor>=0&&actor<missions13.CastCount&&missions13Actors[actor].aboard&&
                    missions13Actors[actor].order!=A13.Order.Bed)return false;
                var truck=missions13Actors[heist29TruckId];
                shape=Missions13ShapeOf(heist29Activity.Actors[heist29TruckId].Model);
                if(missions13LoanActor==heist29TruckId&&car!=null){
                    at=car.position;turn=car.rotation;return true;
                }
                if(coop16On)for(int id=0;id<coop16Guests.Length;id++){
                    if(id==Coop16Me)continue;
                    var g=coop16Guests[id];
                    if(!g.here||!g.heard||g.loan!=heist29TruckId||(g.flags&F16Walking)!=0)continue;
                    at=g.at;turn=Quaternion.Euler(g.pitch,g.yaw*Mathf.Rad2Deg,g.roll);return true;
                }
                if(!truck.here)return false;
                at=data.World(truck.at,.02f);turn=Quaternion.Euler(0,truck.facing*Mathf.Rad2Deg,0);return true;
            }catch(Exception ex){Heist29Fault(ex);return false;}
        }
        string Heist29Words(string text){
            try{
                if(!Heist29Running||text==null||!text.Contains("<road>"))return text;
                string name="a road";
                if(RoadNear(missions13Actors[heist29TruckId].at,out var road)&&road.distance<22){
                    var n=road.name;
                    if(data.roads[road.id].type==0||road.id==997||n!=null&&n.IndexOf("Rifle",StringComparison.OrdinalIgnoreCase)>=0)
                        name="a very small road";
                    else if(!string.IsNullOrEmpty(n)&&n.IndexOf("University",StringComparison.OrdinalIgnoreCase)<0&&
                        n.IndexOf("UMass",StringComparison.OrdinalIgnoreCase)<0&&n.IndexOf("Forest",StringComparison.OrdinalIgnoreCase)<0)name=n;
                }
                return text.Replace("<road>",name);
            }catch(Exception ex){Heist29Fault(ex);return text;}
        }
        string Heist29Bar(string otherwise){
            try{
                if(Heist29Running)foreach(var c in heist29Activity.Steps[missions13.StepIndex].Need)
                    if(c.Is==A13.Is.Posts&&c.Label>=0)return heist29Activity.Texts[c.Label];
            }catch(Exception ex){Heist29Fault(ex);}
            return otherwise;
        }
        string Heist29Take(string cargo){
            try{
                if(!Heist29Running||heist29Activity.FirstPay<=0)return cargo;
                var a=heist29Activity;
                int amount=a.Cash+Mathf.RoundToInt(a.Tip*missions13.Cargo)+(missions13.Times[a.Index]==0?a.FirstPay:0);
                if(amount!=heist29Dollars||cargo!=heist29Cargo){
                    heist29Dollars=amount;heist29Cargo=cargo;
                    heist29Label=cargo+"  $"+amount.ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
                }
                return heist29Label;
            }catch(Exception ex){Heist29Fault(ex);return cargo;}
        }
    }
}
