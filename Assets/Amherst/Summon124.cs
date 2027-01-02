using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Summon124Fee=50;
        const float Summon124Exit=Open18Long+Climb18Long+Shut18Long;
        bool summon124Active,summon124Blocked,summon124Repair,summon124Holding;
        float summon124Held,summon124Elapsed,summon124Ready,summon124Exit;
        int summon124Model,summon124Paint,summon124Traveler,summon124Prior;
        int summon128Pending=-1;
        Body14 summon124PreviousBody;
        Stop summon124Pin,summon124LastPin;
        int summon124LastTarget;
        static readonly string Summon124Price="Repair & deliver  $"+Summon124Fee;
        static readonly string Summon124Short="You need $"+Summon124Fee+" for repairs.";
        bool Summon124Moving=>summon124Active&&rideCar14!=null;
        static int Summon124Shape(int id)=>id>=100?id-100:id==-1?Cars18.Hatchback:Cars18.Muscle;
        static long Summon124Key(int seat,int model)=>DamageKey78(seat,Slot124(model));
        int dealer126Tint,dealer126Coat;
        float dealer126Lift;
        int Dealer126DeliveryPaint=>summon124Model==0||summon124Model==1?summon124Paint:dealer126Tint;
        void Dealer126Dispatch(int model){
            summon124Model=model;
            summon124Paint=Paint124(model);
            var parts=Dealer126Parts(Slot124(model));
            int coat=parts?.coat78??0;
            int spray=Mathf.Clamp(coat&255,0,Shops15Places.Paints);
            dealer126Coat=spray==0?0:spray|(Mathf.Min(2,(coat>>8)&3)<<8)|(coat&0x30000)|
                ((((coat>>24)&255)%Shops15Places.Cloth.Length)<<24);
            dealer126Tint=spray>0?5+spray:summon124Paint+(TitleFor124(model)?.wear>0?Faded124:0);
            dealer126Lift=Upgrades20.On?Upgrades20.Lift(parts):0;
        }
        static int Dealer126Top(int focus,int count)=>Mathf.Clamp(focus-3,0,Mathf.Max(0,count+1-6));
        bool Summon124Wreck(int model)=>Wreck31Dead(Summon124Key(Coop16Me,model));

        // A tap still opens the phone. Holding the same button goes straight to Vehicles.
        bool Summon124Shortcut(float dt){
            if(Window16InSession||Switch30Mask||openingOn)return false;
            if(!Actions.Held(Cmd.PadSummon124)){summon124Holding=false;summon124Held=0;}
            else if(!up14&&Actions.Tap(Cmd.PadSummon124))summon124Holding=true;
            bool quick=summon124Holding&&(summon124Held+=dt)>=.42f;
            if(!quick&&!I1Phone(Cmd.Summon124))return false;
            summon124Holding=false;
            if(ride14.OnCall){Tell("Finish your call first.");return true;}
            if(!up14)Raise14();
            if(up14){Go14(Screen14.Vehicles,true);focus14[(int)Screen14.Vehicles]=OwnRow78;}
            return true;
        }
        void Summon124List(){
            Head14("My vehicles");
            int count=OwnCount78,focus=focus14[(int)Screen14.Vehicles];
            int top=Dealer126Top(focus,count);
            for(int row=top;row<=count&&row<top+6;row++){
                float y=74+(row-top)*64;
                bool find=row==count;
                int id=find?OwnModel78:ModelAt78(row);
                Row14(row,y,58,focus==row);
                Block14(20,y+10,38,38,10,id==OwnModel78?AppColor14[4]:new Color(.27f,.32f,.40f),Icons14.Shade);
                Mark14(find?Icons14.Pin:Icons14.Car,28,y+18,22,Color.white);
                Word14(find?"Find my car":NameOf78(id),68,y+9,find?150:116,21,14,White14,true,ellipsis:true);
                if(!find){
                    var stock=id==0?VehicleTables.Coupe:id==1?VehicleTables.Roadster:tune18Kind[ShapeOf78(id)];
                    Word14(stock.DriveLabel,185,y+9,33,21,11.5f,Dim14,true,TextAnchor.MiddleRight);
                }
                string action=find?"Show on map":summon124Active&&id==summon124Model?
                    (summon128Pending>=0?"Confirming delivery":"Cancel delivery"):
                    Summon124Wreck(id)?Summon124Price:"Deliver to me";
                Word14(action,68,y+29,150,18,11.5f,Dim14);
            }
            Word14(Pad16.Text(Pad16Hints.Either("{Summon124} Vehicles    {Select} Choose","Hold {PadSummon124} Vehicles    {Accept} Choose")),
                8,462,SheetWide14-16,24,11.5f,Dim14,false,TextAnchor.MiddleCenter);
        }
        string Summon124Reason(){
            if(StreetStars>2)return "Lose the police first.";
            if(Scene94||street13Outcome==2)return "The police have your car.";
            if(rooms19Room!=null||BoltwoodBelow)return "Step outside first.";
            if(Heist29Running||Heist29NoRide!=null)return "Finish the heist first.";
            if(RaceBusy23||Side15Host.Score17Racing)return "Finish the race first.";
            if(missions13Lent||missions13LoanActor>=0||Missions13OnJob||loaned78||Side15Host.Events16SideBusy)return "A job needs the car.";
            if(aboard14||Coop16Riding||ride14.Busy||bus30Seat!=null)return "Finish your ride first.";
            if(!walking||street13Other||Bike29Riding||TriumphRiding||Board18Busy||bailRoll70)return "Get out first.";
            if(street13Outcome!=0||Move10Limp||Switch30Locked)return "Try again in a moment.";
            return null;
        }
        void Summon124Press(int row){
            if(row==OwnCount78){
                pin=data.Pin(Radar15OwnCar,OwnName78);Navigate(PinId);Lower14();return;
            }
            if((uint)row>=OwnCount78)return;
            if(summon128Pending>=0){Tell("Waiting for delivery confirmation.");return;}
            int model=ModelAt78(row);
            if(summon124Active&&summon124Model==model){Lower14();Summon124End("Delivery canceled.",false);return;}
            var reason=Summon124Reason();
            if(summon124Active||rideCar14!=null)reason="A driver is already out.";
            else if(!Owned78(model))reason="You don't own that car.";
            else if(Time.time<summon124Ready)reason="Give the driver a few seconds.";
            else if(Wreck31At(Summon124Key(Coop16Me,model))?.Burning==true)reason="Wait for the fire to go out.";
            else if(Summon124Wreck(model)&&StreetCash<Summon124Fee)reason=Summon124Short;
            if(reason!=null){PhoneCue76("error");Tell(reason);return;}
            Lower14();
            touch14=0;tooted14=false;
            summon124Active=true;summon124Blocked=false;summon124Elapsed=summon124Exit=0;
            summon124Traveler=traveler;summon124Prior=OwnModel78;Dealer126Dispatch(model);
            summon124Repair=Summon124Wreck(model);
            summon124PreviousBody=body14;
            int shape=Summon124Shape(model);
            var spec=Cars18.Body(shape);
            float width=model==0?1.98f:model==1?2.03f:spec.width*2;
            body14=new Body14{shape=shape,width=width,length=model==0?4.46f:model==1?4.22f:spec.length*2,
                frontDoor=new Vector3(width*.5f+.55f,0,0),cruise=.60f,turnFront=new Vector3(.78f,.62f,1.9f),turnRear=new Vector3(.78f,.62f,-1.9f)};
            Tell(Summon124ParkedSeen()?"Look away from your parked car so the garage can collect it.":"Looking for a place to pull over.",5);
            StartCoroutine(Summon124Fetch(++run14,player));
        }

        bool Summon124ParkedSeen(){
            if(!boltwoodParked&&Summon124Seen(parked,parkFloor))return true;
            if(summon124Model>=0&&Switch30Lives!=null)for(int i=0;i<Switch30Lives.Length;i++){
                var s=Switch30Lives[i];
                if(i!=traveler&&s!=null&&s.selection78==summon124Model+1&&(s.car-player).sqrMagnitude<100*100&&
                   Summon124Seen(s.car,s.deck>0?data.spans.At(s.car):null))return true;
            }
            return false;
        }
        bool Summon124Seen(Vector2 at,Overpasses.Deck deck){
            if(Valley.Visible(data.spans.Position(at,deck,.9f),3.5f)&&(at-player).sqrMagnitude<400*400)return true;
            if(coop16On)for(int i=0;i<coop16Guests.Length;i++){
                var g=coop16Guests[i];
                if(i==Coop16Me||!g.here||!g.heard)continue;
                var d=at-g.map;
                if(d.sqrMagnitude<12*12||d.sqrMagnitude<300*300&&Vector2.Dot(d.normalized,Direction(g.heading))>.52f)return true;
            }
            return false;
        }
        bool Summon124Hidden(in Source14 source,Vector2 curb){
            var l=source.leg;
            var dir=roads14.Dir(l);
            var lane=Lane14(l.road,source.centre,dir);
            // Far out on the lake the nearest road can itself be over 200 m away.
            float d=(lane-((curb-player).sqrMagnitude>200*200?curb:player)).sqrMagnitude;
            if(d<80*80||d>200*200||(lane-player).sqrMagnitude<80*80||Summon124Seen(lane,data.spans.ForRoad(lane,l.road)))return false;
            if(roads14.Junction(roads14.Node(l.road,l.to))&&(source.centre-roads14.End(l)).sqrMagnitude<14*14)return false;
            foreach(var c in traffic)if((c.lane-lane).sqrMagnitude<15*15)return false;
            return !ParkedHitsCar(lane,dir,body14.length+1,body14.width)&&!town.InBuilding(lane);
        }
        IEnumerator Summon124Fetch(int run,Vector2 near){
            while(run==run14&&!roadsJob14.IsCompleted)yield return null;
            if(run!=run14)yield break;
            if(roadsJob14.IsFaulted){Summon124End("No road is available.",false);yield break;}
            roads14=roadsJob14.Result;
            var spots=Spots14(near,90,true);
            if(spots.Count==0){
                yield return null;
                if(run!=run14)yield break;
                var road=data.Pin(near,"Pickup").position;
                spots=Spots14(road,120,false);
                for(int i=0;i<spots.Count;i++){
                    var s=spots[i];s.score=(s.at-near).sqrMagnitude;spots[i]=s;
                }
                spots.Sort((a,b)=>a.score.CompareTo(b.score));
            }
            var tried=new HashSet<(int,int,int)>();
            var nextLeg=new Dictionary<int,int>();
            for(int i=0;i<spots.Count&&tried.Count<12&&run==run14;i++){
                var stop=spots[i];
                if(!tried.Add((stop.road,stop.to,stop.step)))continue;
                var job=Task.Run(()=>roads14.Before(stop,80,300,nextLeg,true));
                while(!job.IsCompleted)yield return null;
                if(run!=run14)yield break;
                if(job.IsFaulted)break;
                var starts=job.Result;
                starts.Sort((a,b)=>Mathf.Abs(a.metres-188).CompareTo(Mathf.Abs(b.metres-188)));
                for(int j=0;j<starts.Count;j++){
                    if(j%24==0)yield return null;
                    if(run!=run14)yield break;
                    var start=starts[j];
                    if(!Summon124Hidden(start,stop.at))continue;
                    var legs=roads14.Follow(start.id,nextLeg);
                    var path=Task.Run(()=>Track14.Build(this,roads14,start.centre,legs,stop.centre));
                    while(!path.IsCompleted)yield return null;
                    if(run!=run14)yield break;
                    if(path.IsFaulted||path.Result.Length<70)continue;
                    while(run==run14&&Summon124ParkedSeen())yield return null;
                    if(run!=run14)yield break;
                    if(!Summon124Hidden(start,stop.at))continue;
                    if(traffic.Count>=PoolCars&&!Summon124Room())continue;
                    string why=Summon128StopReason();
                    if(why!=null){Summon124End(why,false);yield break;}
                    car.gameObject.SetActive(false);
                    Enter14(path.Result);
                    if(summon124Model==0||summon124Model==1)Summon124PeerAt(Coop16Me);
                    Summon124Send(Summon124Phase.Driving,true);
                    if((near-stop.at).sqrMagnitude>40*40){
                        summon124LastPin=pin;summon124LastTarget=target;
                        pin=summon124Pin=data.Pin(stop.at,NameOf78(summon124Model));Navigate(PinId);
                        Tell("Meet the driver at the road marked on your map.",6);
                    }else Tell(NameOf78(summon124Model)+" is on the way.",4);
                    yield break;
                }
            }
            if(run==run14)Summon124End("No clear route. Try facing the other way.",false);
        }
        bool Summon124Room(){
            foreach(var c in traffic)if(!Valley.Visible(data.spans.Position(c.lane,c.deck,.9f),5))return true;
            return false;
        }
        void Summon124Tick(float dt){
            if(summon128Pending>=0){
                if(Coop16Now>=summon133Deadline)Summon124End("Delivery canceled.",false);
                return;
            }
            summon124Elapsed+=dt;
            string why=Summon128StopReason();
            if(why!=null){Summon124End(why,false);return;}
            if(rideCar14==null){
                if(summon124Elapsed>20)Summon124End("The driver needs a clear pickup spot. Try again.",false);
                return;
            }
            if(stand14){
                if(summon124Exit==0)Summon124Send(Summon124Phase.Exiting,true);
                summon124Exit+=dt;
                if(summon124Exit>=Summon124Exit){
                    if(summon124Repair&&StreetCash<Summon124Fee){Summon124End(Summon124Short,false);return;}
                    if(coop16Client){Summon124Send(Summon124Phase.Delivered,true);return;}
                    Summon124End(null,true);return;
                }
            }
            if(coop16On&&Coop16Now>=summon124Next)Summon124Send(stand14?Summon124Phase.Exiting:Summon124Phase.Driving,false);
        }
        string Summon128StopReason(){
            string why=Summon124Reason();
            if(why!=null)return why;
            if(traveler!=summon124Traveler||OwnModel78!=summon124Prior||!Owned78(summon124Model))return "Delivery canceled.";
            // The parked car can still take damage while the driver waits.
            var damage=Wreck31At(Summon124Key(Coop16Me,summon124Model));
            if(damage!=null&&damage.Burning)return "Wait for the fire to go out.";
            if((damage!=null&&damage.Dead)!=summon124Repair)return "Repair cost changed. Request delivery again.";
            var c=rideCar14;
            if(c!=null&&(c.crash8!=0||!traffic.Contains(c)||summon124Blocked||block14>8||touch14>3||summon124Elapsed>90||
               Wreck31At(Wreck31Traffic(c)) is Wreck31Damage hit&&!hit.Empty))return "The driver was stopped. You can call again.";
            return null;
        }
        void Summon124End(string why,bool arrived){
            if(!summon124Active)return;
            var c=rideCar14;
            bool waiting=summon128Pending>=0;
            // A delayed receipt cannot charge a different traveler or spend missing cash.
            if(waiting&&arrived){
                why=c==null||!stand14||Coop16Now>=summon133Deadline?"Delivery canceled.":Summon128StopReason();
                if(why==null&&summon124Repair&&StreetCash<Summon124Fee)why=Summon124Short;
                arrived=why==null;
            }
            if(waiting&&summon124Repair&&!Summon133Confirm(arrived)){
                arrived=false;why="Delivery canceled.";
            }
            run14++;
            summon128Pending=-1;
            if(c!=null){
                if(!waiting)Summon124Send(arrived?Summon124Phase.Delivered:Summon124Phase.Canceled,true);
                if(arrived){
                    if(summon124Repair){
                        StreetPay(-Summon124Fee,"Car insurance");
                        if(coop16Client)cleared85|=1<<Slot124(summon124Model);
                        Wreck31Forget(Summon124Key(Coop16Me,summon124Model));
                    }
                    ClaimModel78(summon124Model);
                    SelectOwn78(summon124Model,summon124Paint);
                    if(summon124Repair)Wreck31Mend();
                    parked=c.lane;parkedHeading=Heading(c.Facing);parkFloor=c.deck;boltwoodParked=false;
                    car.SetPositionAndRotation(data.spans.Position(parked,parkFloor,-.012f),data.spans.Rotation(parked,parkedHeading,parkFloor));
                    pin=data.Pin(parked,OwnName78);Navigate(PinId);
                    PhoneNote78("Your "+OwnName78+" is ready at the curb. The pickup is marked on your map.");
                }
                Summon124Release(Coop16Me,c.lane,Heading(c.Facing),c.type,arrived);
                Leave14();car.gameObject.SetActive(true);
            }
            if(!arrived&&summon124Pin!=null&&pin==summon124Pin&&target==PinId){
                pin=summon124LastPin;Navigate(summon124LastTarget);
            }
            summon124LastPin=summon124Pin=null;
            body14=summon124PreviousBody;summon124Active=false;
            summon124Ready=Time.time+(arrived?12:3);
            if(why!=null)Tell(why,5);
        }
    }
}
