#if AMHERST_TESTS
using System.Collections;
using Amherst.Net16;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int summon124Fails;
        void Summon124Check(bool ok,string label){
            if(!ok)summon124Fails++;
            Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+"summon124 "+label);
        }

        // Add -coop16Probe to run this on both machines, or on the server and its two guests.
        IEnumerator Summon124Pair(bool lead){
            if(!coop16ServerOn){
                Coop16OnRoad(coop16Town+Vector2.right*(500+Coop16Me*30),0);
                Missions13StepOut();
                yield return Missions13Frames(20);
                player=lastPose=Missions13Beside(coop16Town+Vector2.right*(Coop16Me*8),0,6);
                floor=null;town.Stream(player,true);
                yield return Settle(35);
            }
            for(int pass=0;pass<2;pass++){
                yield return Coop16Stage(10+pass*2);
                if(!coop16ServerOn&&lead==(pass==0)){
                    summon124Ready=0;
                    Summon124Press(OwnRow78);
                    yield return Coop16Until(()=>Summon124Moving,24);
                    Coop16Check(coop16Waited,"summon124 owner saw dispatch");
                    yield return Coop16Until(()=>!summon124Active,95);
                    Coop16Check(coop16Waited&&(parked-player).sqrMagnitude<100*100,"summon124 owner has car");
                }else{
                    int seat=-1;
                    bool moving=false,driver=false,exited=false;
                    Vector3 start=default;
                    float until=Time.time+110;
                    while(Time.time<until){
                        for(int i=0;i<summon124Peers.Length;i++){
                            var p=summon124Peers[i];
                            if(p==null||!p.active)continue;
                            if(seat<0){start=p.packet.at;seat=i;}
                            moving|=(p.packet.at-start).sqrMagnitude>20*20;
                            for(int k=0;k<rideCount23;k++)driver|=rides23[k].key==Summon124First-i;
                            exited|=p.packet.phase==Summon124Phase.Exiting;
                        }
                        if(seat>=0&&!summon124Peers[seat].active)break;
                        yield return null;
                    }
                    Coop16Check(moving&&exited&&(coop16ServerOn||driver),"summon124 observer saw moving car, driver and exit");
                    if(seat>=0){
                        var end=summon124Peers[seat].packet;
                        yield return Coop16Until(()=>(coop16Guests[seat].flags&F16Parked)!=0&&
                            (coop16Guests[seat].parkedMap-Move10Map(end.at)).sqrMagnitude<1,5);
                        Coop16Check(coop16Waited&&end.phase==Summon124Phase.Delivered,"summon124 same parked car");
                    }
                }
                yield return Coop16Stage(11+pass*2);
            }
            yield return Summon133Repairs();
        }
        bool summon133Hold;
        Summon124Packet summon133Held;
        IEnumerator Summon133Repairs(){
            const int owner=1;
            long key=Wreck31Own(owner);
            if(!coop16Client){
                var r=Wreck31Get(new Wreck31Car(key,data.World(coop16Guests[owner].parkedMap),Quaternion.identity));
                r.damage.engine=.95f;
                Wreck31Send(r);
            }
            yield return Coop16Until(()=>Wreck31Dead(key),8);
            Coop16Check(coop16Waited,"repair starts with a disabled car");
            for(int pass=0;pass<3;pass++){
                yield return Coop16Stage(14+pass*2);
                bool success=pass==2;
                if(Coop16Me==owner){
                    parked=data.Snap(player+Vector2.right*650);parkFloor=null;
                    yield return Settle(5);
                    StreetPay(100,"Repair probe");
                    summon124Ready=0;summon133Hold=true;summon133Held=default;
                    Summon124Press(OwnRow78);
                    yield return Coop16Until(()=>summon133Held.Done||!summon124Active,100);
                    summon133Hold=false;
                    yield return Coop16Wait(.35f);
                    Coop16Check(summon133Held.phase==Summon124Phase.Delivered&&summon133Held.repair&&
                        summon128Pending==summon133Held.stamp&&Wreck31Dead(key),"provisional receipt keeps damage "+pass);
                    if(pass==0)StreetSetStars(3);
                    if(pass==1)StreetPay(-StreetCash,"Repair probe");
                    int cash=StreetCash;
                    Summon133Receipt(summon133Held);
                    Summon133Receipt(summon133Held);
                    if(pass==0)StreetSetStars(0);
                    Coop16Check(!summon124Active&&StreetCash==cash-(success?50:0)&&Wreck31Dead(key)!=success,
                        "duplicate receipt and repair charge "+pass);
                    if(summon124Active)Summon124End("Test reset",false);
                }
                yield return Coop16Stage(15+pass*2);
                if(Coop16Me!=owner){
                    yield return Coop16Until(()=>summon124Peers[owner] is Summon124Peer p&&p.summon133Due==0&&
                        p.packet.Done&&(p.packet.phase==Summon124Phase.Delivered)==success&&Wreck31Dead(key)!=success,8);
                    Coop16Check(coop16Waited,"shared repair decision "+pass);
                }
            }
        }
        IEnumerator Summon124Probe(){
            while(!ready||!street13On||!folkReady)yield return null;
            testThrottle=false;page=0;mute=true;
            yield return Stand14("summon street",new Vector2(-380,1560),false);
            StreetSetStars(2);
            Summon124Check(Summon124Reason()==null,"two stars allowed");
            StreetSetStars(3);
            Summon124Check(Summon124Reason()=="Lose the police first.","three stars refused");
            StreetSetStars(0);
            if(!Owned78(0))Grant124(0,0,0);
            parked=data.Snap(player+Vector2.right*650);parkFloor=null;
            yield return Settle(5);
            Summon124Press(0);
            yield return Coop16Until(()=>Summon124Moving||!summon124Active,22);
            bool dispatched=Summon124Moving;
            if(dispatched){
                var body=Wreck31Lane(rideCar14);
                Wreck31Hit(body,body.at,.04f,Coop16Me,true);
                yield return Settle(3);
            }
            Summon124Check(dispatched&&!summon124Active&&car.gameObject.activeSelf,"shot stops delivery and releases car");
            if(summon124Active)Summon124End("Test reset",false);
            yield return Summon124Trip(-1,false);
            var d=Wreck31Get(Wreck31Here()).damage;
            d.engine=1;d.exploded=true;
            StreetPay(Summon124Fee,"Insurance test");
            int cash=StreetCash;
            Summon124Check(Summon124Wreck(-1),"burnt hatch needs insurance");
            yield return Summon124Trip(-1,false);
            Summon124Check(!Summon124Wreck(-1)&&StreetCash==cash-Summon124Fee,"wreck repaired once");
            yield return Stand14("summon woods",new Vector2(-179,-2921),true);
            Vector2 origin=player;
            for(int i=0;i<80;i++){
                var q=origin+Direction(i*2.4f)*(40+i*4);
                if(town.Tile(q)==null||town.Blocked(q,.5f)||Spots14(q,120,true).Count!=0)continue;
                player=lastPose=q;break;
            }
            Summon124Check(Spots14(player,90,true).Count==0,"wood pickup off road");
            yield return Summon124Trip(0,true);
            Summon124Check(OwnModel78==0&&Owned78(-1)&&rideCar14==null&&car.gameObject.activeSelf,"second car replaces first");
            Debug.Log("PROBE summon124 failures "+summon124Fails);
        }
        IEnumerator Summon124Trip(int model,bool wood){
            // Put the previous car outside the camera and keep the same street for the pickup.
            parked=data.Snap(player+Vector2.right*650);parkFloor=null;
            yield return Settle(5);
            summon124Ready=0;
            int row=0;
            while(row<OwnCount78&&ModelAt78(row)!=model)row++;
            yield return Key14(Actions.Legacy(Cmd.Summon124));
            Summon124Check(up14&&Showing14==Screen14.Vehicles,"quick command opens Vehicles");
            Press14(row);
            float start=Time.time;
            bool moving=false,hidden=false,guest=false,exit=false;
            Vector2 drop=default;
            while(summon124Active&&Time.time-start<100){
                if(Summon124Moving){
                    var c=rideCar14;
                    if(!moving){
                        hidden=!car.gameObject.activeSelf&&!Valley.Visible(CarPose14(c).GetPosition(),3);
                        moving=true;
                        float range=Vector2.Distance(c.lane,(track14.goal-player).sqrMagnitude>200*200?track14.goal:player);
                        Summon124Check(range>=80&&range<=200,"spawn range "+range.ToString("F1")+" m");
                    }
                    if(!guest&&((c.lane-player).sqrMagnitude<55*55||stand14)){
                        var send=new Summon124Packet{seat=1,stamp=Coop16Stamp,model=model,paint=Dealer126DeliveryPaint,
                            at=CarPose14(c).GetPosition(),yaw=Coop16Wrap(Heading(c.Facing)),speed=c.speed};
                        var w=new Net16Writer(64);send.Write(w);
                        var r=new Net16Reader();var got=new Summon124Packet();
                        guest=got.Read(r.Set(w.Data,0,w.Length))&&got.model==model&&got.seat==1&&got.paint==Dealer126DeliveryPaint&&
                            (got.at-send.at).magnitude<.01f&&Mathf.Abs(got.yaw-send.yaw)<.001f&&
                            !got.Read(r.Set(w.Data,0,w.Length-1));
                    }
                    if(stand14){drop=c.lane;exit|=summon124Exit>0;}
                }
                yield return null;
            }
            Summon124Check(moving&&hidden,"only the delivery car out, spawn unseen");
            Summon124Check(guest,"guest pose and model round trip, truncated packet refused");
            Summon124Check(exit&&OwnModel78==model&&parked==drop&&rideCar14==null,"handoff in "+(Time.time-start).ToString("F1")+" s");
            if(wood)Summon124Check(pin!=null&&(pin.position-parked).sqrMagnitude<100,"roadside pin");
        }
    }
}
#endif
