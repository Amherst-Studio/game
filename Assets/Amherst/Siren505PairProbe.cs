#if AMHERST_TESTS
using System.Collections;
using Amherst.Net16;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // pair.sh <build> siren505 240 -siren505Pair
        bool checkingPair505;

        IEnumerator SirenDeadline505(){
            double end=Coop16Now+215;
            while(Coop16Now<end)yield return null;
            Coop16Check(false,"siren505Pair timeout");Application.Quit(3);
        }

        bool SirenWire505(){
            var w=new Net16Writer(Net16Session.Part);
            var r=new Net16Reader();
            var crowd=new Coop29Folk{keeper=1,group=2,n=Coop29FolkLimit,people=new Coop29Person[Coop16FolkMost]};
            for(int i=0;i<crowd.n;i++)crowd.people[i]=new Coop29Person{
                slot=FolkCapacity-1-i,id=100+i,aid505=i==0?128:64,damage505=40+i,act=(int)Doing.Bus};
            w.Byte(C16Folk);crowd.Write(w);
            var copy=new Coop29Folk{people=new Coop29Person[Coop16FolkMost]};
            if(!w.Ok||!copy.Read(r.Set(w.Data,1,w.Length-1))||copy.n!=crowd.n||copy.group!=2)return false;
            for(int i=0;i<copy.n;i++){
                var q=copy.people[i];
                if(q.slot!=FolkCapacity-1-i||q.act!=(int)Doing.Bus||q.aid505!=(i==0?128:64)||q.damage505!=40+i)return false;
            }
            int bytes=w.Length;
            if(copy.Read(r.Set(w.Data,1,bytes-2)))return false;
            var police=new Coop29Police{mask=63,blocks505=63,men=15,mask73=31,stars=3,
                cars=new Coop29Unit[Street13CopCount],officers=new Coop29Unit[Street13OfficerCount],
                air73=new AirWire73[Net16Session.MaxPeers],heat=new Coop29Heat{status=16,bits=8,n=2}};
            for(int i=0;i<police.cars.Length;i++)police.cars[i].cop=i%Net16Session.MaxPeers;
            w.Reset().Byte(C16Police);police.Write(w);
            var read=new Coop29Police{cars=new Coop29Unit[Street13CopCount],officers=new Coop29Unit[Street13OfficerCount],
                air73=new AirWire73[Net16Session.MaxPeers]};
            if(!w.Ok||!read.Read(r.Set(w.Data,1,w.Length-1))||read.blocks505!=63||read.mask73!=31)return false;
            for(int i=0;i<read.cars.Length;i++)if(read.cars[i].cop!=police.cars[i].cop)return false;
            Debug.Log($"AMHERST siren505Pair full crowd={bytes} police={w.Length} limit={Net16Session.Part}");
            if(read.Read(r.Set(w.Data,1,w.Length-2)))return false;
            police.cars[0].cop=Net16Session.MaxPeers;
            w.Reset().Byte(C16Police);police.Write(w);
            return w.Ok&&!read.Read(r.Set(w.Data,1,w.Length-1));
        }

        static bool Unit505(Neighbor unit,Job22 job,Service505 state,bool empty){
            return unit!=null&&unit.type==(job==Job22.Fire?Cars18.BoxTruck:Cars18.Ambulance)&&
                unit.manners22.job==job&&unit.manners22.service505==state&&unit.manners22.Priority==(state!=Service505.Quiet)&&
                unit.manners22.Siren505==(state==Service505.Responding)&&DriverOut23(unit)==empty;
        }

        IEnumerator PullOver505(int stage,Road road,Vector2 f,Job22 job){
            Neighbor car=null,unit=null;
            if(!coop16Client){
                ClearRoad440();
                car=Fixture22(road,2,78,Job22.Car,6);
                unit=Fixture22(road,2,42,job,10);
                Require(car!=null&&unit!=null,"siren505Pair yield fixture");
            }
            yield return Picture440(stage,car,unit,true);
            car=LocalCar440(firstUid440);unit=LocalCar440(secondUid440);
            Require(car!=null&&Unit505(unit,job,Service505.Responding,false),"siren505Pair responding unit");
            var origin=car.lane;
            var side=Right22(f);
            frozenTraffic=false;
            bool Same()=>LocalCar440(firstUid440)==car&&LocalCar440(secondUid440)==unit&&Unit505(unit,job,Service505.Responding,false);
            float Shift()=>Vector2.Dot(car.lane-origin,side);
            float Ahead()=>Vector2.Dot(unit.lane-car.lane,f);
            yield return Coop16Until(()=>Same()&&Shift()>.4f&&Ahead()<0&&
                (coop16Client||car.manners22.move==Move22.GiveWay&&car.manners22.passing==unit.uid),8);
            Coop16Check(coop16Waited,"siren505Pair pulled right",$"car={firstUid440} unit={secondUid440} shift={Shift():F2}");
            yield return Picture440(stage+2,car,unit,false,.5f);
            yield return Coop16Until(()=>Same()&&car.speed<.1f&&Shift()>.4f&&Ahead()<0,6);
            bool held=coop16Waited;
            var stopped=car.lane;
            yield return Picture440(stage+4,car,unit,false,.5f);
            float seconds=0;
            while(Same()&&Ahead()<6&&seconds<14){
                held&=Shift()>.4f&&(car.lane-stopped).sqrMagnitude<=.25f&&Mathf.Abs(car.speed)<.1f;
                seconds+=Time.deltaTime;
                yield return null;
            }
            Coop16Check(held&&seconds>=.25f&&Ahead()>=6,"siren505Pair held until passed",$"seconds={seconds:F2}");
            yield return Coop16Until(()=>Same()&&Ahead()>7&&car.speed>1&&Mathf.Abs(Shift())<.15f&&
                (coop16Client||car.manners22.move==Move22.Lane),12);
            Coop16Check(coop16Waited,"siren505Pair merged behind "+job,$"car={firstUid440} shift={Shift():F2}");
            yield return Picture440(stage+6,car,unit,false,.5f);
        }

        Folk Person505(int id){
            int slot=Coop29FolkSlot(id);
            return slot<0?null:folks[slot];
        }

        bool Patient505(int id,bool treated){
            var p=Person505(id);
            return p!=null&&p.hurt!=treated&&p.treated505==treated&&p.guns27HurtId==p.id&&
                p.guns27Hurt==(treated?Guns27Body*.5f:Guns27Body);
        }

        bool Tending505(int worker,int patient,Vector2 at){
            var w=Person505(worker);var p=Person505(patient);
            return w!=null&&p!=null&&w.act==Doing.Bus&&(w.wear&(Worker22|Bag22))==(Worker22|Bag22)&&
                w.life21Pose==Life21Pose.Crouch&&(w.map-at).sqrMagnitude<=.25f&&(p.map-w.map).sqrMagnitude<=1.5f*1.5f;
        }

        IEnumerator RescuePair505(Road road,Vector2 scene){
            Neighbor medic=null;
            var call=sirenCalls505[0];
            if(!coop16Client){
                ClearRoad440();MannersEmpty22();Valley.CarCount=0;
                medic=Fixture22(road,2,44,Job22.Ambulance,8);
                SirenCall505(scene,false);
                Require(medic!=null&&call.expires>Valley.Time,"siren505Pair ambulance dispatch");
                call.uid=medic.uid;medic.manners22.call505=call;
            }
            yield return Picture440(20,medic,null,true);
            int ambulance=firstUid440;
            medic=LocalCar440(ambulance);
            Require(Unit505(medic,Job22.Ambulance,Service505.Responding,false),"siren505Pair ambulance lights and siren");
            frozenTraffic=false;
            int patient=-1,worker=-1;
            Vector2 at=default,where=default;
            if(!coop16Client){
                yield return Coop16Until(()=>medic.manners22.move==Move22.Dwell&&medic.speed<.04f,22);
                Require(coop16Waited,"siren505Pair ambulance stop");
                int slot=SirenPatientFixture505(medic);
                Require(slot>=0,"siren505Pair patient slot");
                patient=folks[slot].id&65535;
                yield return Coop16Until(()=>SirenVisit505(Job22.Ambulance).tending505,14);
                var v=SirenVisit505(Job22.Ambulance);
                Require(coop16Waited&&v.uid==medic.uid&&v.patientId505==folks[slot].id,"siren505Pair assigned patient");
                worker=v.person&65535;at=folks[v.slot].map;where=folks[slot].map;
                // Identify the two people independently of the crowd stream.
                Claim440(Coop16Stamp,worker,at,patient,where);
            }else{
                yield return Coop16Until(()=>coop16ClaimCars==2,40);
                Require(coop16Waited,"siren505Pair crew identity");
                worker=coop16ClaimCar[0];patient=coop16ClaimCar[1];
                at=coop16ClaimAtCar[0];where=coop16ClaimAtCar[1];coop16ClaimCars=0;
            }
            bool Parked()=>Unit505(LocalCar440(ambulance),Job22.Ambulance,Service505.Scene,true)&&
                LocalCar440(ambulance).speed==0;
            bool AtScene()=>Parked()&&Tending505(worker,patient,at)&&Patient505(patient,false)&&
                (Person505(patient).map-where).sqrMagnitude<=.25f;
            yield return Coop16Until(AtScene,4);
            Coop16Check(coop16Waited,"siren505Pair lights on, siren off, medic beside patient",
                $"ambulance={ambulance} worker={worker} patient={patient}");
            yield return Picture440(22,medic,null,false,.5f);
            // Rejoin while the host is still treating the patient.
            if(coop16Client){
                yield return Coop16Wait(.25f);
                Coop16Stop();coop16PeerStage=-1;
                Coop16Check(CleanPair505(),"siren505Pair cleared old mirrors");
                yield return Coop16Wait(.75f);
                yield return Coop29Connect();
                // The medic may already be walking back by the time the new street loads.
                yield return Coop16Until(()=>Coop29Connected()&&coop16CarsHeard&&coop16FolkHeard&&
                    (AtScene()||Parked()&&Patient505(patient,true)&&Person505(worker)!=null),15);
            }else{
                yield return Coop16Until(()=>!Coop29Connected(),8);
                Coop16Check(coop16Waited&&AtScene(),"siren505Pair host kept the visit");
                yield return Coop16Until(Coop29Connected,18);
            }
            Coop16Check(coop16Waited,"siren505Pair late join sees current visit");
            Require(Coop29Connected(),"siren505Pair failed to reconnect");
            yield return Coop16Until(()=>Patient505(patient,true)&&Person505(worker)!=null&&
                Person505(worker).life21Pose==Life21Pose.None&&Unit505(LocalCar440(ambulance),Job22.Ambulance,Service505.Scene,true),10);
            Coop16Check(coop16Waited,"siren505Pair medic returning after one treatment");
            if(!coop16Client&&coop16Waited){
                var v=SirenVisit505(Job22.Ambulance);
                Coop16Check(v.boarding&&v.tended505>=5,"siren505Pair finished care before boarding");
                SirenAid505(in v,Person505(worker));
            }
            bool once=true;
            yield return Coop16Until(()=>{
                once&=Patient505(patient,true);
                var c=LocalCar440(ambulance);
                return Unit505(c,Job22.Ambulance,Service505.Quiet,false)&&c.speed>1&&Person505(worker)==null;
            },18);
            Coop16Check(coop16Waited&&once&&call.uid==0,"siren505Pair crew aboard, lights off, damage halved once");
            yield return Picture440(24,LocalCar440(ambulance),null,false,.5f);
        }

        bool CleanPair505(){
            if(coop16On||coop16!=null||coop16CarTracks.Count!=0||coop16CarCount!=0||coop16FolkHeard)return false;
            foreach(var call in sirenCalls505)if(call.uid!=0||call.expires!=0)return false;
            foreach(var v in mannersVisits22)if(v.rescue505)return false;
            foreach(var c in street13Cops)if(c.block505>0)return false;
            return true;
        }

        int DispatchBlock505(int seat,Vector2 f){
            var k=Coop29As(seat);
            try{
                if(!k.active)return -1;
                var guest=Coop29Guest;
                float was=guest==null?speed:guest.speed;
                float bearing=heading;
                try{
                    // Drive toward the empty stretch while both cameras look back.
                    speed=12;if(guest!=null)guest.speed=12;
                    heading=Heading(f);
                    StreetSetStars(2);street13Seen=true;street13Searching=false;street13Alert=0;
                    for(int i=0;i<64&&Valley.Hash01(street13Serial,505)>.32f;i++)street13Serial++;
                    if(SirenBlock505(f,out _,out _))return -1;
                    StreetSetStars(3);street13Seen=true;street13Look_=street13Spawn=20;
                    if(!Street13SpawnCop())return -1;
                    for(int i=0;i<street13Cops.Length;i++){
                        var c=street13Cops[i];
                        if(c.on&&c.who==seat&&c.block505>0&&SirenHold505(c,.05f))return i;
                    }
                    return -1;
                }finally{
                    heading=bearing;speed=was;if(guest!=null)guest.speed=was;
                }
            }finally{Coop29Back(k);}
        }

        IEnumerator BlockPair505(int stage,int seat,Vector2 f){
            int index=-1;Vector2 point=default;
            if(!coop16Client){
                index=DispatchBlock505(seat,f);
                Require(index>=0,"siren505Pair three-star dispatch seat "+seat);
                point=street13Cops[index].map;
                Claim440(Coop16Stamp,index,point);
            }else{
                yield return Coop16Until(()=>coop16ClaimCars==1,6);
                Require(coop16Waited,"siren505Pair roadblock claim");
                index=coop16ClaimCar[0];point=coop16ClaimAtCar[0];coop16ClaimCars=0;
            }
            var cop=street13Cops[index];
            bool Holding()=>cop.on&&cop.who==seat&&cop.block505>0&&Mathf.Abs(cop.speed)<.1f&&
                (cop.map-point).sqrMagnitude<=.25f&&Vector2.Dot(cop.forward,f)>.94f&&
                street13Stars==(seat==Coop16Me?3:0)&&(coop16Client||Coop29Stars(1)==(seat==1?3:0));
            yield return Coop16Until(Holding,5);
            bool held=coop16Waited;
            yield return Coop16Wait(.4f);
            Coop16Check(held&&Holding(),"siren505Pair three-star roadblock",$"seat={seat} car={index} ownStars={street13Stars}");
            yield return Coop16Stage(stage,10);
            if(seat==0){
                if(!coop16Client)Coop29LawSet(seat,0);
                yield return Coop16Until(()=>!cop.on&&cop.block505==0&&street13Stars==0,5);
                Coop16Check(coop16Waited,"siren505Pair block cleared with stars");
                yield return Coop16Stage(stage+1,10);
            }
        }

        IEnumerator SirenPair505(){
            StartCoroutine(SirenDeadline505());
            while(!ready)yield return null;
            yield return null;
            mute=true;testThrottle=false;page=0;checkingPair505=true;
            Require(coop16Probing&&Living&&folkReady&&street13On&&Valley.Has("-detail"),"siren505Pair needs -coop16Probe -detail");
            bool guest=Valley.Has("-coop16Join");
            if(guest)yield return Coop29Connect();
            yield return Coop16Until(Coop29Connected,35);
            Require(coop16Waited&&Coop16Me==(guest?1:0),"siren505Pair host and guest connected");
            CheckHello440("siren505Pair");
            Coop16Check(SirenWire505(),"siren505Pair bounded snapshots","version="+Net16Session.Version);
            crash8Scripted=true;trafficNone=false;street13Health=Street13MaxHealth;
            var road=data.roads[2036];var a=road.points[1];var f=(road.points[2]-a).normalized;
            yield return Site440(1,a+f*92,f);
            yield return Settle(25);
            yield return PullOver505(2,road,f,Job22.Fire);
            yield return PullOver505(10,road,f,Job22.Ambulance);
            yield return RescuePair505(road,a+f*115);
            // Start the chase on the same straight, out of view of the block.
            var start=a+f*4;
            Teleport(start+Right22(f)*(guest?4:-4),Heading(-f));
            yield return Settle(25);
            if(!guest)ClearRoad440();
            yield return Coop16Stage(30,20);
            yield return Coop16Until(()=>(coop16Guests[Coop16Other()].map-start).sqrMagnitude<100&&
                (guest||Vector2.Dot(Direction((coop16Guests[1].pose.menClear>>4)*Mathf.PI/8),f)<-.5f),5);
            Require(coop16Waited,"siren505Pair both at chase start");
            yield return BlockPair505(31,0,f);
            yield return BlockPair505(33,1,f);
            if(guest){
                yield return Coop16Until(()=>!coop16On,12);
                Coop16Check(coop16Waited&&CleanPair505()&&street13Stars==0,"siren505Pair host left, guest back in solo");
            }else{
                yield return Coop16Wait(.4f);
                Coop16Stop();
                Coop16Check(CleanPair505(),"siren505Pair guest pursuit retired on host exit");
            }
            Debug.Log($"AMHERST siren505Pair {(coop16Fails==0?"PASS":"FAIL")} failures={coop16Fails}");
        }
    }
}
#endif
