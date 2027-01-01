#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst
{
    // -phoneProbe  rides from six places and everything that can go wrong; PASS or FAIL per check. Run with -batchmode.
    // -phoneShots  pictures of the screens and the ride by day and by night, and what the drawing costs. Needs a window.
    public sealed partial class Homecoming
    {
        int passed14,failed14;string place14="";
        void Check14(string what,bool ok,string detail=""){
            if(ok)passed14++;else failed14++;
            Debug.Log("AMHERST phone14 "+(ok?"PASS":"FAIL")+"  "+place14+": "+what+(detail.Length>0?"  ("+detail+")":""));
        }
        static string F14(float v)=>v.ToString("F1",System.Globalization.CultureInfo.InvariantCulture);
        // The car drives on while a key goes down: those frames are looked at too.
        IEnumerator Key14(Key k){Watch14();castTaps.Add(k);yield return null;Watch14();castTaps.Remove(k);yield return null;Watch14();}
        IEnumerator Hold14(Key k,float seconds){Watch14();castHeld.Add(k);for(float t=0;t<seconds;t+=Time.deltaTime){yield return null;Watch14();}castHeld.Remove(k);}
        IEnumerator Wait14(Func<bool> until,float seconds){
            for(float t=0;t<seconds&&!until();t+=Time.deltaTime){Watch14();yield return null;while(town.Queued>12){Watch14();yield return null;}}
        }
        // Looked at every frame of a ride.
        int hitCar14,hitParked14,hitWall14,hitWalker14,jump14;Vector2 lastLane14;int lastUid14;string firstHit14="";
        void Fresh14(){hitCar14=hitParked14=hitWall14=hitWalker14=jump14=0;firstHit14="";locked14="";lastUid14=0;spawnSeen14=vanishSeen14=0;vanished14="";}
        void Watch14(){
            var c=rideCar14;
            if(c==null){lastUid14=0;return;}
            float length=body14.length-.16f,width=body14.width-.16f;
            void Hit(ref int n,string what){if(n++==0)firstHit14+=FormattableString.Invariant($"{what} at {c.lane.x:F0},{c.lane.y:F0} v {c.speed:F1} s {s14:F0} side {sideNow14:F1} {ride14.state}; ");}
            for(int i=0;i<traffic.Count;i++)if(traffic[i]!=c&&traffic[i].deck==c.deck&&
                Overlap(c.lane,c.forward,length,width,traffic[i].lane,traffic[i].forward,BodyLength(traffic[i])-.16f,BodyWidth(traffic[i])-.16f)){Hit(ref hitCar14,"car");break;}
            if(ParkedHitsCar(c.lane,c.forward,length,width)||walking&&Overlap(c.lane,c.forward,length,width,shellMap,shellForward,shellLength-.1f,shellWidth-.1f))Hit(ref hitParked14,"parked car");
            var right=Right14(c.forward);
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)if(town.Tile(c.lane)!=null&&town.InBuilding(c.lane+right*(x*width*.5f)+c.forward*(z*length*.5f))){Hit(ref hitWall14,"building");x=z=2;}
            for(int i=0;i<Valley.WalkerCount&&i<Valley.Walkers.Length;i++){
                var d=Valley.Walkers[i].map-c.lane;
                if(Mathf.Abs(Vector2.Dot(d,right))<width*.5f&&Mathf.Abs(Vector2.Dot(d,c.forward))<length*.5f){
                    if(hitWalker14==0||hitWalker14%10==0)Debug.Log(FormattableString.Invariant($"AMHERST phone14 person {Vector2.Dot(d,c.forward):F2} ahead {Vector2.Dot(d,right):F2} right, walks {Valley.Walkers[i].vel.magnitude:F2} m/s, on the road {Valley.Walkers[i].crossing}; car {c.speed:F2} m/s, still for {block14:F1} s"));
                    Hit(ref hitWalker14,"person");break;}
            }
            if(!aboard14&&walking){
                var d=player-c.lane;
                if(Mathf.Abs(Vector2.Dot(d,right))<width*.5f&&Mathf.Abs(Vector2.Dot(d,c.forward))<length*.5f)Hit(ref hitWalker14,"player");
            }
            if(lastUid14==c.uid&&!skipping14&&(c.lane-lastLane14).magnitude>c.speed*Valley.Dt*1.25f+.22f)Hit(ref jump14,"jump "+F14((c.lane-lastLane14).magnitude));
            lastLane14=c.lane;lastUid14=c.uid;
        }
        // For the test's log: why a car that should be driving off is still here.
        string Why14(){
            var c=rideCar14;var d=player-c.lane;
            string way="";for(int i=0;track14!=null&&i<track14.legs.Count&&i<3;i++){var l=track14.legs[i];Vector2 b=roads14.Begin(l),e=roads14.End(l);way+=FormattableString.Invariant($" leg {l.road} ({b.x:F1},{b.y:F1})-({e.x:F1},{e.y:F1})");}
            if(track14!=null&&track14.turns.Count>0)way+=FormattableString.Invariant($" turn at {track14.turns[0].x:F1},{track14.turns[0].y:F1}");
            return way+" "+FormattableString.Invariant($"at {c.lane.x:F1},{c.lane.y:F1} v {c.speed:F2} s {s14:F1} of {stop14:F1}, stands {stand14}, replanning {replanning14}, {ride14.state}, player {Vector2.Dot(d,c.forward):F2} ahead {Vector2.Dot(d,Right14(c.forward)):F2} right, on foot {walking}, halt '{halt14}', turns round {track14?.turns.Count}")+Near14(c);
        }
        // For the test's log: every car within 15 m of the friend's, with place, heading and speed.
        string Near14(Neighbor car){
            var text=new System.Text.StringBuilder(" near:");
            void Say(string what,Vector2 at,Vector2 forward,float v){
                if((at-car.lane).sqrMagnitude<15*15)text.Append(FormattableString.Invariant($" [{what} at {at.x:F1},{at.y:F1} heading {Heading(forward):F2} v {v:F1}]"));
            }
            foreach(var o in traffic)if(o!=car)Say("car "+o.uid,o.lane,o.forward,o.speed);
            foreach(var p in parkedNear)Say("parked",p.map,p.forward,0);
            if(walking)Say("own",shellMap,shellForward,0);
            return text.ToString();
        }
        // Without driving: a line along every street with parking, both ways, and the spaces the car's body would touch.
        IEnumerator Lines14(){
            place14="parking streets";
            while(!roadsJob14.IsCompleted)yield return null;
            roads14=roadsJob14.Result;
            if(data.parking17==null){Debug.Log("AMHERST phone14 no parking, no lines to lay");yield break;}
            var spaces=new List<(Vector2 at,Vector2 forward,float length,float width)>();
            foreach(var street in data.parking17.all)foreach(var space in street.spaces){
                var side=new Vector2(-space.along.y,space.along.x)*street.side;
                float width=Valley.CarWidth[space.type];
                spaces.Add((space.point+space.along*space.nudge+side*(space.half-space.gap-width*.5f),space.along*street.side,Valley.CarLength[space.type],width));
            }
            var touched=new HashSet<int>();int lines=0;string first="";
            foreach(var street in data.parking17.all){
                var points=data.roads[street.road].points;
                for(int step=1;step>=-1;step-=2){
                    var legs=new List<Leg14>();
                    for(int i=1;i<points.Length;i++)legs.Add(new Leg14{road=street.road,to=step>0?i:points.Length-1-i,step=step});
                    var track=Track14.Build(this,roads14,points[step>0?0:points.Length-1],legs,points[step>0?points.Length-1:0]);
                    lines++;
                    for(float s=0;s<track.Length;s+=.5f){
                        var p=track.Sample(s,out float yaw,out _,out _);var dir=Direction(yaw);
                        for(int k=0;k<spaces.Count;k++){
                            var c=spaces[k];
                            if(!Overlap(p,dir,body14.length,body14.width,c.at,c.forward,c.length,c.width)||!touched.Add(k))continue;
                            if(first=="")first=FormattableString.Invariant($"first: road {street.road} {data.roads[street.road].name} step {step}, line at {p.x:F1},{p.y:F1}, space at {c.at.x:F1},{c.at.y:F1}");
                        }
                    }
                }
                yield return null;
            }
            Check14("a line along every one touches no parking space",lines>0&&touched.Count==0,
                FormattableString.Invariant($"{data.parking17.all.Count} streets, {lines} lines, {spaces.Count} spaces, body {body14.length:F2}x{body14.width:F2} m, touched {touched.Count}. {first}"));
        }
        // A car that the parking plan knows nothing of, left across the right side of the friend's lane: the ride must not end there.
        IEnumerator Left14(){
            yield return Stand14("car left in the lane",new Vector2(-380,1560),false);
            yield return Ask14(1);yield return Wait14(()=>ride14.state==Ride14.Waiting||ride14.state==Ride14.Failed,260);
            if(ride14.state!=Ride14.Waiting){Check14("the car came",false,ride14.state.ToString());yield break;}
            yield return GetIn14();yield return Wait14(()=>!pending14&&s14>150,60);
            var p=track14.Sample(s14+45,out float yaw,out int leg,out _);
            var at=p+Right14(Direction(yaw))*1.2f;
            Park14(at,yaw);
            Debug.Log(FormattableString.Invariant($"AMHERST phone14 car left at {at.x:F1},{at.y:F1}, {Vector2.Distance(rideCar14.lane,at):F0} m ahead"));
            bool held=false;float began=Time.time;
            float nearest=999;
            // Past it or away from it by 40 m. To stand still is to give up: driving around, there is no goal to reach.
            yield return Wait14(()=>{
                if(rideCar14==null)return true;
                held|=halt14=="parked car";float d=Vector2.Distance(rideCar14.lane,at);nearest=Mathf.Min(nearest,d);
                return stand14||nearest<25&&d>40;},150);
            Check14("it came up to the car",nearest<25,F14(nearest)+" m");
            Check14("and got past it or away from it",rideCar14!=null&&!stand14&&nearest<25&&Vector2.Distance(rideCar14.lane,at)>40,
                rideCar14==null?"no car":FormattableString.Invariant($"after {Time.time-began:F0} s {Vector2.Distance(rideCar14.lane,at):F0} m from it, nearest {nearest:F1}, {ride14.state}{(stand14?", stands":"")}{(held?", was halted against it":"")}, pass {pass14:F1} {passWhy14}"));
            Clean14();
            Street13Unlist(at);
            Leave14();aboard14=false;ride14.Clear();
        }
        // A car that the parking plan knows nothing of, to be taken away with Street13Unlist.
        void Park14(Vector2 at,float yaw){
            var slot=new ParkedSlot{map=at,forward=Direction(yaw),type=0,paint=0,roll=0,length=Valley.CarLength[0],width=Valley.CarWidth[0],
                pose=Matrix4x4.TRS(data.spans.Position(at,null,.012f),data.spans.Rotation(at,yaw,null),Vector3.one)};
            var key=WorldData.Cell(at);
            if(!parkedCells.TryGetValue(key,out var list))parkedCells[key]=list=new List<ParkedSlot>();
            list.Add(slot);
        }
        // For the staged checks: no town cars near the friend but the one the check puts there.
        void Alone14(Neighbor keep){
            for(int i=traffic.Count-1;i>=0&&rideCar14!=null;i--){
                var c=traffic[i];
                if(c==rideCar14||c==keep||(c.lane-rideCar14.lane).sqrMagnitude>100*100)continue;
                if(c.crash8!=0)Crash8Release(c.crash8-1);
                traffic.RemoveAt(i);
            }
        }
        // A town car on the friend's street, so many metres up its line, coming the other way in its own lane.
        Neighbor Oncoming14(float ahead,bool same=false){
            var car=FreeCar();
            if(car==null)return null;
            var at=track14.Sample(s14+ahead,out _,out int leg,out _);var l=track14.legs[leg];
            var road=data.roads[l.road];int index=l.step>0?l.to:l.to+1;
            Vector2 a=road.points[index-1],ab=road.points[index]-a;
            car.Fresh();car.uid=NextCar440();
            car.road=road;car.step=same?l.step:-l.step;car.to=car.step>0?index:index-1;
            car.position=a+ab*Mathf.Clamp01(Vector2.Dot(at-a,ab)/Mathf.Max(.01f,ab.sqrMagnitude));
            car.type=2;car.color=4;car.factor=.9f;car.offset=SideOffset(road);
            car.lane=TrafficLane(car,car.position,car.to,out car.forward);
            car.deck=data.spans.ForRoad(car.lane,road.id);
            traffic.Add(car);
            PoseCar(car);
            return car;
        }
        // Driving, with a straight piece of two-way street ahead.
        bool Straight14(){
            if(rideCar14==null||track14==null||stand14||replanning14||rideCar14.deck!=null||rideCar14.speed<3||pass14!=0||passWant14!=0)return false;
            track14.Sample(s14,out float first,out _,out _);
            for(float g=0;g<=80;g+=5){
                track14.Sample(s14+g,out float yaw,out int leg,out bool back);
                if(back||Mathf.Abs(Angle(first,yaw))>.08f||data.controls.direction[track14.legs[leg].road]!=0)return false;
            }
            return true;
        }
        IEnumerator Straight14(string name){
            yield return Stand14(name,new Vector2(662,-1040),false);
            yield return Ask14(1);yield return Wait14(()=>ride14.state==Ride14.Waiting||ride14.state==Ride14.Failed,260);
            if(ride14.state==Ride14.Waiting){yield return GetIn14();yield return Wait14(()=>{Alone14(null);return Straight14();},200);}
            Check14("riding towards a straight two-way street",Straight14(),ride14.state.ToString());
        }
        // A town car face to face with the friend's: one of them is in the other's lane.
        IEnumerator Nose14(bool friendOut){
            yield return Straight14("nose to nose, "+(friendOut?"the friend":"the town car")+" in the wrong lane");
            if(!Straight14())yield break;
            Fresh14();
            track14.Sample(s14+40,out float yaw,out _,out _);
            var parked=track14.Sample(s14+40,out _,out _,out _)+Right14(Direction(yaw))*.1f;
            if(friendOut){Park14(parked,yaw);yield return Wait14(()=>{Alone14(null);return pass14<-1.8f;},30);}
            var along=rideCar14.forward;
            var other=Oncoming14(friendOut?18:24);
            if(other==null){Check14("a town car could be put there",false);yield break;}
            if(!friendOut){
                // Over in the friend's lane, as on a way round something: it eases back as it rolls.
                float off=Vector2.Dot(rideCar14.lane-other.lane,Right14(other.forward));
                other.crash8Swerve=off;other.lane+=Right14(other.forward)*off;
            }
            float stood=0,told=0,began=Time.time;bool met=false;
            yield return Wait14(()=>{
                Alone14(other);
                if(rideCar14==null)return true;
                if(stood==0&&rideCar14.speed<.2f&&other.speed<.2f)stood=Time.time;
                if(Time.time-told>2){told=Time.time;Debug.Log(FormattableString.Invariant($"AMHERST phone14 {place14}: {Time.time-began:F0} s, ")+Nose14(rideCar14,other));}
                met=stood>0&&Vector2.Dot(other.lane-rideCar14.lane,along)<-4&&rideCar14.speed>1;
                return met;
            },45);
            Check14("they stood face to face",stood>0);
            Check14("both drive on within 20 s",met&&stood>0&&Time.time-stood<20,met?F14(Time.time-stood)+" s":rideCar14==null?"no car":Nose14(rideCar14,other));
            Check14("nobody overlaps",hitCar14+hitParked14+hitWall14==0&&jump14==0,$"frames: cars {hitCar14}, parked {hitParked14}, buildings {hitWall14}, jumps {jump14}. {firstHit14}");
            traffic.Remove(other);if(friendOut)Street13Unlist(parked);
            Leave14();aboard14=false;ride14.Clear();
        }
        // No room to pass (the switch says so): the friend turns round short of a parked car and gets away.
        IEnumerator Turn14(){
            yield return Straight14("no room to pass");
            if(!Straight14())yield break;
            Fresh14();turnedAt14=default;noPass14=true;
            var at=track14.Sample(s14+45,out float yaw,out _,out _);at+=Right14(Direction(yaw))*1.2f;
            Park14(at,yaw);
            float nearest=999;
            yield return Wait14(()=>{
                Alone14(null);
                if(rideCar14==null)return true;
                float d=Vector2.Distance(rideCar14.lane,at);nearest=Mathf.Min(nearest,d);
                return turnedAt14!=default&&d>40;},100);
            Check14("turns round short of the parked car",turnedAt14!=default&&nearest<25,"nearest "+F14(nearest)+" m, "+passWhy14);
            Check14("and drives away from it",rideCar14!=null&&turnedAt14!=default&&!stand14&&Vector2.Distance(rideCar14.lane,at)>40,rideCar14==null?"no car":F14(Vector2.Distance(rideCar14.lane,at))+" m from it");
            Clean14();
            noPass14=false;Street13Unlist(at);
            Leave14();aboard14=false;ride14.Clear();
        }
        // A town car ahead that never moves again: the friend turns round short of it.
        IEnumerator Stuck14(){
            yield return Straight14("a car that stays ahead");
            if(!Straight14())yield break;
            Fresh14();turnedAt14=default;
            var other=Oncoming14(22,true);
            if(other==null){Check14("a town car could be put there",false);yield break;}
            other.holdFor=1e9f;other.stuck=50;other.speed=0;var at=other.lane;
            float told=0;
            yield return Wait14(()=>{
                Alone14(other);
                if(rideCar14!=null&&Time.time-told>2&&Vector2.Distance(rideCar14.lane,other.lane)<30){told=Time.time;Debug.Log(FormattableString.Invariant($"AMHERST phone14 {place14}: there {traffic.Contains(other)}, ")+Nose14(rideCar14,other));}
                return rideCar14==null||turnedAt14!=default&&Vector2.Distance(rideCar14.lane,at)>40;},80);
            Check14("turns round and gets away",rideCar14!=null&&turnedAt14!=default&&Vector2.Distance(rideCar14.lane,at)>40,rideCar14==null?"no car":F14(Vector2.Distance(rideCar14.lane,at))+" m from it, still "+F14(block14)+" s");
            Clean14();
            traffic.Remove(other);
            Leave14();aboard14=false;ride14.Clear();
        }
        // The player stands close beside the friend's car as it is to drive off: it gets away and never touches.
        IEnumerator Beside14(){
            var at=new Vector2(-380,1560);
            yield return Stand14("standing beside it",at,false);
            yield return Ask14(1);yield return Wait14(()=>ride14.state==Ride14.Waiting||ride14.state==Ride14.Failed,260);
            if(ride14.state!=Ride14.Waiting){Check14("the car came",false,ride14.state.ToString());yield break;}
            yield return GetIn14();yield return Wait14(()=>!pending14&&s14>80,60);
            yield return Key14(Key.F);yield return Wait14(()=>ride14.state==Ride14.Arriving&&stand14,90);
            Fresh14();
            yield return GetOut14();
            if(rideCar14==null){Check14("a car to stand beside",false);yield break;}
            var c=rideCar14;var from=c.lane;
            player=lastPose=c.lane-c.forward*2.73f+Right14(c.forward)*1.28f;
            float least=99;
            yield return Wait14(()=>{
                if(rideCar14!=null)least=Mathf.Min(least,Skin14(rideCar14,player));
                return rideCar14==null||Vector2.Distance(rideCar14.lane,from)>12;},40);
            Check14("drives off past the player",least<99&&(rideCar14==null||Vector2.Distance(rideCar14.lane,from)>12),rideCar14==null?"gone":F14(Vector2.Distance(rideCar14.lane,from))+" m");
            Check14("and never touches",least>0&&least<99,"least "+least.ToString("F2")+" m");
            Leave14();ride14.Clear();
        }
        // On foot at a place, with the own car parked on the nearest road.
        IEnumerator Stand14(string name,Vector2 at,bool exact){
            if(ride14.Busy||rideCar14!=null){Leave14();ride14.Clear();}
            aboard14=false;up14=false;wished14=false;pending14=false;run14++;replanning14=false;meetAt14=null;
            place14=name;
            var road=data.Snap(at);
            var m=town.Street(road);
            Place(road,m.heading);Navigate(-1);
            yield return Settle(10);
            // At the kerb when there is room, or the town's traffic queues up behind it.
            var lane=data.LanePoint(street.id,street.point,Direction(street.heading));float faces=street.heading;
            while(!roadsJob14.IsCompleted)yield return null;
            roads14=roadsJob14.Result;
            foreach(var spot in Spots14(player,70,true)){
                if(town.Blocked(spot.at,1.1f)||ParkedHitsCar(spot.at,spot.dir,5.4f,2)||data.spans.At(spot.at)!=null)continue;
                lane=spot.at;faces=Heading(spot.dir);break;
            }
            Place(lane,faces);yield return Settle(20);
            yield return Key14(Key.F);
            if(!walking){Debug.Log("AMHERST phone14 "+name+": no room to step out by the car, set on foot");walking=true;parkedHeading=heading;parked=player;parkFloor=floor;}
            if(exact){player=lastPose=at;floor=null;town.Stream(player,true);}
            yield return Settle(20);
            Fresh14();
            Debug.Log(FormattableString.Invariant($"AMHERST phone14 {name}: own car at {shellMap.x:F1},{shellMap.y:F1}, player at {player.x:F1},{player.y:F1}"));
            for(int i=0;i<10;i++)yield return null;
        }
        // A point on a proper street between 'least' and 'most' metres off, as the pin.
        void Pin14(float least,float most){
            float best=float.PositiveInfinity;Vector2 found=player;
            for(int least14=2;least14>=1&&float.IsInfinity(best);least14--){
            var cell=WorldData.Cell(player);int ring=Mathf.CeilToInt(most/WorldData.Size);
            for(int x=-ring;x<=ring;x++)for(int y=-ring;y<=ring;y++){
                if(!roadCells.TryGetValue(cell+new Vector2Int(x,y),out var list))continue;
                foreach(var link in list){
                    var road=data.roads[link.road];
                    if(road.type<least14||string.IsNullOrEmpty(road.name))continue;
                    var p=(road.points[link.index]+road.points[link.index-1])*.5f;
                    float d=Vector2.Distance(p,player);
                    if(d<least||d>most)continue;
                    float score=Mathf.Abs(d-(least+most)*.5f)+60*Valley.Hash01(link.road,link.index);
                    if(score<best&&data.spans.At(p)==null){best=score;found=p;}
                }
            }
            }
            if(float.IsInfinity(best))Debug.Log("AMHERST phone14 "+place14+": no street for the pin");
            pin=data.Pin(found,"Test pin");Navigate(PinId);
        }
        // Out with the phone and through the menus, by keys only.
        IEnumerator Ask14(int whereRow){
            if(!up14)yield return Key14(PhoneKey14);
            Go14(Screen14.Home,true);
            yield return Key14(Key.Enter);          // Contacts
            yield return Key14(Key.Enter);          // the first friend
            yield return Key14(Key.DownArrow);yield return Key14(Key.Enter);     // Ask for a ride
            for(int i=0;i<whereRow;i++)yield return Key14(Key.DownArrow);
            yield return Key14(Key.Enter);
        }
        // How far the knuckles are from the rim of the steering wheel.
        float gripWorst14,gripTurn14,sillWorst14;
        int gripSamples14;
        void Grip14(){
            if(driver14==null||rideCar14==null||driverSeat14==null||!driverSeat14.gameObject.activeSelf||rideCar14.crash8!=0)return;
            var pose=CarPose14(rideCar14);var hub=pose.MultiplyPoint3x4(body14.wheel);
            var axis=pose.rotation*Quaternion.Euler(body14.wheelTilt,0,0)*Vector3.forward;
            gripTurn14=Mathf.Max(gripTurn14,Mathf.Abs(wheelTurn14));
            gripSamples14++;
            if(driverId14==Danny14){
                var wrist=pose.inverse.MultiplyPoint3x4(driver14.left.wrist.position);
                sillWorst14=Mathf.Max(sillWorst14,Vector3.Distance(wrist,Sill14));
            }
            for(int s=driverId14==Danny14?1:0;s<2;s++){
                var side=s==0?driver14.left:driver14.right;
                var at=(side.digits[2,0].position+side.digits[2,1].position)*.5f-hub;
                float along=Vector3.Dot(at,axis),out14=(at-axis*along).magnitude-body14.wheelSize;
                gripWorst14=Mathf.Max(gripWorst14,Mathf.Sqrt(along*along+out14*out14));
            }
        }
        void Clean14(){
            Check14("no overlap with cars, people or buildings",hitCar14+hitParked14+hitWall14+hitWalker14==0,$"frames: cars {hitCar14}, parked {hitParked14}, buildings {hitWall14}, people {hitWalker14}. {firstHit14}");
            Check14("moves without jumps",jump14==0,jump14+" frames");
            Check14("never locked with another car",locked14=="",locked14);
        }
        IEnumerator Fetched14(float seconds=240){
            var from=player;float began=Time.time;
            yield return Wait14(()=>rideCar14!=null&&track14!=null||ride14.state==Ride14.Failed||ride14.state==Ride14.Idle,60);
            Check14("the car starts out of view",rideCar14!=null&&spawnSeen14==0&&spawnFar14>=110,rideCar14==null?"no car, "+ride14.state+" "+ride14.why:F14(spawnFar14)+" m away, "+F14(track14.Length)+" m to drive");
            yield return Wait14(()=>ride14.state!=Ride14.OnTheWay,seconds);
            float d=rideCar14!=null?Vector2.Distance(from,rideCar14.lane):-1;
            Check14("it arrives",ride14.state==Ride14.Waiting,$"{ride14.state} after {Time.time-began:F0} s, respawned {respawns14} times");
            bool meet=meetAt14!=null;
            Check14("it stops within reach",rideCar14!=null&&(d<75||meet),F14(d)+" m from the player"+(meet?", meeting at a corner":""));
            Check14(doubled14?"it stands in the lane, there was no room at the kerb":"it stands at the kerb",rideCar14!=null&&stand14&&(doubled14||sideStop14>0||HalfRoad(rideCar14.road,Mathf.Max(1,rideCar14.step>0?rideCar14.to:rideCar14.to+1),.5f)<3.4f),
                rideCar14==null?"":F14(sideStop14)+" m to the right of the lane, "+rideCar14.road.name);
        }
        IEnumerator GetIn14(){
            if(rideCar14==null)yield break;
            var c=rideCar14;
            player=lastPose=c.lane+Right14(c.forward)*(body14.width*.5f+.9f)+c.forward*body14.frontDoor.z;floor=c.deck;
            for(int i=0;i<4;i++)yield return null;
            yield return Key14(Key.F);
            Check14("F gets in",aboard14&&ride14.state==Ride14.Riding,ride14.state.ToString());
            if(up14)yield return Key14(PhoneKey14);
        }
        IEnumerator GetOut14(){
            if(!aboard14)yield break;
            yield return Key14(Key.F);
            bool ok=!aboard14&&walking;
            Check14("F gets out",ok&&!town.Blocked(player,.2f)&&rideCar14!=null&&Vector2.Distance(player,rideCar14.lane)<4.5f,ok?F14(Vector2.Distance(player,rideCar14.lane))+" m from the middle of the car":ride14.state.ToString());
        }
        IEnumerator Leaves14(){
            yield return Wait14(()=>rideCar14==null,240);
            if(rideCar14!=null){
                // Held up in a queue before the player's eyes: the ride has to be over, and the car goes once nobody looks.
                Check14("held up in sight, the ride is over all the same",ride14.state==Ride14.Idle,ride14.state+", "+F14(Vector2.Distance(player,rideCar14.lane))+" m off: "+stuckWhy14);
                var eye=lens.transform.position;var away=eye-data.spans.Position(rideCar14.lane,rideCar14.deck,.9f);away.y=0;
                HoldCamera(eye,eye+away.normalized*20,45);
                yield return Wait14(()=>rideCar14==null,60);
                ReleaseCamera();
            }
            Check14("it drives off and is gone out of view only",rideCar14==null&&vanishSeen14==0,rideCar14!=null?"still there, "+F14(Vector2.Distance(player,rideCar14.lane))+" m, block "+F14(block14)+"; "+Why14():vanished14);
        }
        IEnumerator Ride14Whole(string name,Vector2 at,bool exact){
            yield return Stand14(name,at,exact);
            Pin14(380,650);
            var goal=pin.position;
            yield return Ask14(0);
            Check14("the call is made with the keys",ride14.state==Ride14.Ringing||ride14.state==Ride14.Talking,ride14.state.ToString());
            yield return Wait14(()=>ride14.state!=Ride14.Ringing&&ride14.state!=Ride14.Talking,10);
            yield return Fetched14();
            if(ride14.state!=Ride14.Waiting)yield break;
            yield return GetIn14();
            float began=Time.time;gripWorst14=gripTurn14=sillWorst14=0;gripSamples14=0;
            if(friend14.id==Danny27Id&&friend14.drives.driver==-1){
                var original=people20.source.hero.prefab.GetComponent<People20Rig>();
                Check14("the Highlander has its own driver",Danny27Prefab()&&driverId14==Danny14&&driver14!=null&&
                    driver14.person.skin.sharedMesh==Danny27Prefab().GetComponent<People20Rig>().skin.sharedMesh&&
                    driver14.person.skin.sharedMesh!=original.skin.sharedMesh);
            }
            float told=0,least=Mathf.Infinity;
            yield return Wait14(()=>{
                Grip14();
                if(Time.time-told>30&&rideCar14!=null){told=Time.time;least=Mathf.Min(least,remain14);Debug.Log(FormattableString.Invariant($"AMHERST phone14 {name}: after {Time.time-began:F0} s at {rideCar14.lane.x:F0},{rideCar14.lane.y:F0}, {remain14:F0} m of way left, {Vector2.Distance(rideCar14.lane,goal):F0} m from the pin, {rideCar14.speed:F1} m/s, still for {block14:F1} s, {rideCar14.road.name}{(block14>.5f?" "+passWhy14:"")}"));}
                return ride14.state!=Ride14.Riding;
            },320);
            if(driverId14==Danny14)
                Check14("left wrist rests on the window sill",gripSamples14>0&&sillWorst14<.04f,F14(sillWorst14*100)+" cm from target");
            Check14(driverId14==Danny14?"right hand stays on the turning wheel":"the friend's hands stay on the turning wheel",gripSamples14>0&&gripWorst14<.07f,"at most "+F14(gripWorst14*100)+" cm off the rim, wheel turned up to "+F14(gripTurn14)+" degrees");
            float d=rideCar14!=null?Vector2.Distance(rideCar14.lane,goal):-1;
            Check14("it reaches the pin",ride14.state==Ride14.Arriving&&d<75,$"{ride14.state}, {F14(d)} m from the pin after {Time.time-began:F0} s"+(doubled14?", stands in the lane":""));
            yield return GetOut14();
            yield return Leaves14();
            Clean14();
        }

        IEnumerator PhoneProbe14(){
            Directory.CreateDirectory(TestFolder);
            mute=true;
            if(!live14){Debug.Log("AMHERST phone14 FAIL  the phone is off");failed14++;yield break;}
            if(Valley.Has("-phoneShots")){yield return Shots14();yield break;}
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;Time.captureDeltaTime=1/20f;
            clearDay=true;weather=0;rain=0;LightingPreset();Valley.RequestHour(12.5f,true);
            Files14();Paint14Check();
            var args=Environment.GetCommandLineArgs();int named=Array.IndexOf(args,"-phoneOnly");
            string only=named>=0&&named+1<args.Length?args[named+1]:null;    // e.g. -phoneOnly mall,lot
            bool Want(string n)=>string.IsNullOrEmpty(only)||only.Contains(n);
            if(Want("lines"))yield return Lines14();
            if(Want("downtown"))yield return Ride14Whole("downtown",new Vector2(-380,1560),false);
            if(Want("umass"))yield return Ride14Whole("UMass",new Vector2(-1155,83),false);
            if(Want("mall"))yield return Ride14Whole("Hampshire Mall",new Vector2(-2689,3491),false);
            if(Want("quiet"))yield return Ride14Whole("quiet street",new Vector2(662,-1040),false);
            if(Want("lot")){
                yield return Stand14("car park",new Vector2(-2689,3491),false);
                var lot=player;bool found=false;
                for(float r=30;r<420&&!found;r+=10)for(int a=0;a<24&&!found;a++){
                    var p=player+Direction(a*Mathf.PI/12)*r;
                    if(town.Paving(p)!=1||town.Blocked(p,.6f)||data.Nearest(town.Tile(p),p).distance<22)continue;
                    lot=p;found=true;
                }
                Debug.Log($"AMHERST phone14 car park at {lot.x:F0},{lot.y:F0} found {found}");
                yield return Ride14Whole("car park",lot,true);
            }
            if(Want("far")){
                yield return Stand14("far from a road",new Vector2(-179,-2921),true);
                var wild=player;bool found=false;
                for(float r=40;r<460&&!found;r+=12)for(int a=0;a<24&&!found;a++){
                    var p=player+Direction(a*Mathf.PI/12)*r;
                    if(town.Tile(p)==null||town.Blocked(p,.5f))continue;
                    var near=Spots14(p,150,true);
                    if(near.Count>0)continue;
                    if(Spots14(p,420,true).Count>0){wild=p;found=true;}
                }
                Debug.Log($"AMHERST phone14 wild place at {wild.x:F0},{wild.y:F0} found {found}");
                yield return Ride14Whole("far from a road",wild,true);
            }
            if(Want("extra")){yield return Extras14();}
            if(Want("corner"))for(int i=0;i<12;i++)yield return Corner14(i);
            if(only!=null&&only.Contains("parked"))yield return Left14();    // only when asked for
            if(Want("nose")){yield return Nose14(true);yield return Nose14(false);}
            if(Want("turn"))yield return Turn14();
            if(Want("stuck"))yield return Stuck14();
            if(Want("beside"))yield return Beside14();
            if(Want("cost"))yield return Cost14();
            Debug.Log($"AMHERST phone14 result: {passed14} passed, {failed14} failed");
        }
        // The corner where the friend's car and a town car once stood body against body. That hangs on the moment, so again
        // and again, a few seconds later each time: by turns getting out on the way and letting the car wait for nobody.
        IEnumerator Corner14(int n){
            string name="corner "+(n+1)+(n%2==0?", let me out here":", walking away");
            var at=new Vector2(-399,1592);float near=999;
            yield return Stand14(name,new Vector2(-380,1560),false);
            yield return Wait14(()=>false,n*3.7f);
            yield return Ask14(1);yield return Wait14(()=>ride14.state==Ride14.Waiting||ride14.state==Ride14.Failed,260);
            if(ride14.state!=Ride14.Waiting){Check14("the car came",false,ride14.state.ToString());yield break;}
            float told=Time.time;
            bool Seen(bool done){
                if(rideCar14!=null&&!stand14)near=Mathf.Min(near,Vector2.Distance(rideCar14.lane,at));
                if(Time.time-told>10&&rideCar14!=null){told=Time.time;Debug.Log(FormattableString.Invariant($"AMHERST phone14 {name}: {ride14.state}, still {block14:F0} s, pass {pass14:F1} {passWhy14} ")+Why14());}
                return done;
            }
            if(n%2==0){
                yield return GetIn14();yield return Wait14(()=>Seen(!pending14&&s14>150),60);
                var asked=player;float metres=s14;yield return Key14(Key.F);
                yield return Wait14(()=>Seen(ride14.state==Ride14.Arriving),60);
                Check14("stops at the next good spot",ride14.state==Ride14.Arriving&&Vector2.Distance(asked,player)<170,ride14.state+", "+F14(metres)+" m driven, then "+F14(Vector2.Distance(asked,player))+" m on"+(metres<150&&rideCar14!=null?"; slow: "+passWhy14+" "+Why14():""));
                yield return GetOut14();
            }else yield return Wait14(()=>Seen(ride14.state!=Ride14.Waiting),200);
            yield return Wait14(()=>Seen(rideCar14==null),n%2==0?1:120);
            yield return Leaves14();Clean14();
            Debug.Log(FormattableString.Invariant($"AMHERST phone14 {name}: came within {near:F1} m of the corner, backed up {backedUp14} times so far"));
        }
        // The paint of friends.json on the model itself, read back from the graphics card; and that another colour would take.
        void Paint14Check(){
            place14="paint";
            void Look(string what,Model14 m,Color want){
                if(m==null){Check14(what,false,"no model");return;}
                Color32 a=m.PaintNow(),b=want;
                Check14(what,Mathf.Abs(a.r-b.r)<=4&&Mathf.Abs(a.g-b.g)<=4&&Mathf.Abs(a.b-b.b)<=4,$"#{ColorUtility.ToHtmlStringRGB(a)} on the car, #{ColorUtility.ToHtmlStringRGB(b)} asked for");
            }
            var f=Friends14.All[0];var body=Body14.Named(f.drives.car);
            models14.TryGetValue(ModelKey14(body,f),out var own);Look("the car has the colour of friends.json",own,f.paint);
            Color other=new Color32(40,70,120,255);var second=Model14.Load(body,other);Look("another friend's colour takes as well",second,other);second?.Release();
        }
        void Files14(){
            place14="friends.json";
            var dir=Path.Combine(TestFolder,"friends");Directory.CreateDirectory(dir);
            string main=Path.Combine(dir,"friends.json"),local=Path.Combine(dir,"friends.local.json");
            var shipped=Friends14.All;
            Check14("the shipped file reads, one entry",shipped.Count==1&&Friends14.trouble==null&&shipped[0].nickname=="Danny",shipped.Count+" "+Friends14.trouble);
            File.Delete(local);
            File.WriteAllText(main,"{\n \"friends\": [\n  { \"id\": \"a\", \"nickname\": \"A\"\n    \"color\": \"#112233\" }\n ]\n}");
            var list=Friends14.Read(dir,true,out string fault);
            Check14("a missing comma is named with its line and a friend remains",list.Count==1&&fault!=null&&fault.Contains("line 3"),fault??"no message");
            File.WriteAllText(main,"{ \"friends\": [ { \"id\":\"a\", \"nickname\":\"A\", \"color\":\"red-ish\" } ] }");
            list=Friends14.Read(dir,true,out fault);Check14("a wrong colour is named",list.Count==1&&fault!=null&&fault.Contains("color"),fault??"no message");
            File.WriteAllText(main,"");list=Friends14.Read(dir,true,out fault);Check14("an empty file is no disaster",list.Count==1&&fault!=null,fault??"no message");
            File.Delete(main);list=Friends14.Read(dir,true,out fault);Check14("a missing file is no disaster",list.Count==1&&fault!=null,fault??"no message");
            File.WriteAllText(main,"{ \"friends\": [ { \"id\":\"a\", \"nickname\":\"A\", \"lines\":{\"outside\":[\"first\"]} } ] }");
            File.WriteAllText(local,"{ \"friends\": [ { \"id\":\"A\", \"nickname\":\"A two\" }, { \"id\":\"b\", \"nickname\":\"B\", \"drives\":{\"car\":\"acura\",\"color\":\"#EEEEEE\"} } ] }");
            list=Friends14.Read(dir,true,out fault);
            Check14("the local file replaces by id and adds",list.Count==2&&fault==null&&list[0].nickname=="A two"&&list[0].lines.outside[0]=="first"&&list[1].drives.car=="acura"&&list[1].lines.greeting.Length>0,list.Count+" "+fault);
            File.WriteAllText(local,"{ \"friends\": [ ");
            list=Friends14.Read(dir,true,out fault);Check14("a broken local file leaves the shipped friend",list.Count==1&&list[0].nickname=="A"&&fault!=null,fault??"no message");
        }
        IEnumerator Extras14(){
            var town0=new Vector2(-380,1560);
            // In the own car.
            place14="calling while driving";
            Leave14();ride14.Clear();up14=false;run14++;replanning14=false;meetAt14=null;
            Place(data.Snap(town0),town.Street(data.Snap(town0)).heading);yield return Settle(20);
            yield return Key14(PhoneKey14);yield return Key14(Key.Enter);yield return Key14(Key.Enter);yield return Key14(Key.Enter);
            yield return Wait14(()=>!ride14.OnCall,12);
            Check14("the friend says that there is a car already",!ride14.Busy&&callLine14.Length>0&&Array.IndexOf(friend14.lines.inCar,callLine14)>=0,callLine14);
            // Calling twice, and calling it off.
            yield return Stand14("calling twice",town0,false);Pin14(300,600);
            yield return Ask14(1);yield return Wait14(()=>ride14.state==Ride14.OnTheWay&&rideCar14!=null,60);
            int uid=rideCar14!=null?rideCar14.uid:0,cars=0;
            Go14(Screen14.Home,true);yield return Key14(Key.Enter);yield return Key14(Key.Enter);yield return Key14(Key.Enter);
            yield return Wait14(()=>false,3);
            for(int i=0;i<traffic.Count;i++)if(traffic[i].ride14)cars++;
            Check14("there is still one car, and an answer",cars==1&&rideCar14!=null&&rideCar14.uid==uid&&Array.IndexOf(friend14.lines.busy,callLine14)>=0,cars+" cars, "+callLine14);
            Go14(Screen14.Home,true);yield return Key14(Key.Enter);yield return Key14(Key.Enter);yield return Key14(Key.DownArrow);yield return Key14(Key.Enter);
            Check14("the ride can be called off",ride14.state==Ride14.Leaving||ride14.state==Ride14.Idle,ride14.state.ToString());
            yield return Leaves14();
            // Skip.
            yield return Stand14("skip",town0,false);Pin14(900,1500);
            yield return Ask14(0);yield return Wait14(()=>ride14.state==Ride14.Waiting||ride14.state==Ride14.Failed,260);
            if(ride14.state==Ride14.Waiting){
                yield return GetIn14();yield return Wait14(()=>!pending14&&s14>30,30);
                float hour=Valley.Hour,left=remain14;
                yield return Hold14(Key.Space,SkipHold14+.4f);
                yield return Wait14(()=>!skipping14&&skips14>0,40);
                Check14("a held key skips to near the end",skips14==1&&remain14<130,F14(left)+" m left before, "+F14(remain14)+" after");
                float moved=Mathf.Repeat(Valley.Hour-hour,24)*60;
                Check14("the clock moves on by the length of the ride",moved>.3f*(left/10.5f*.5f)&&moved<4*(left/10.5f*.5f)+8,F14(moved)+" minutes");
                yield return Wait14(()=>ride14.state!=Ride14.Riding,120);
                Check14("it arrives after that",ride14.state==Ride14.Arriving&&Vector2.Distance(player,pin.position)<75,ride14.state+", "+F14(Vector2.Distance(player,pin.position))+" m");
                yield return GetOut14();yield return Leaves14();Clean14();
            }else Check14("the car came",false,ride14.state.ToString());
            // Driving around, another destination, and out on the way.
            yield return Stand14("let me out here",town0,false);
            yield return Ask14(1);yield return Wait14(()=>ride14.state==Ride14.Waiting||ride14.state==Ride14.Failed,260);
            if(ride14.state==Ride14.Waiting){
                yield return GetIn14();yield return Wait14(()=>!pending14&&s14>150,60);
                Check14("driving around without a destination",roam14&&rideCar14.speed>=0&&ride14.state==Ride14.Riding,F14(s14)+" m driven");
                Change14(new Goal14{at=new Vector2(-1155,83),name="UMass Amherst"});
                yield return Wait14(()=>!pending14&&!replanning14&&!roam14,20);
                Check14("the destination can be changed on the way",!roam14&&track14!=null&&Vector2.Distance(track14.goal,new Vector2(-1155,83))<300,F14(remain14)+" m to go");
                yield return Wait14(()=>false,6);
                var asked=player;yield return Key14(Key.F);
                yield return Wait14(()=>ride14.state==Ride14.Arriving,60);
                Check14("\"let me out here\" stops at the next good spot",ride14.state==Ride14.Arriving&&Vector2.Distance(asked,player)<170,ride14.state+", "+F14(Vector2.Distance(asked,player))+" m on"+(doubled14?", in the lane":", at the kerb"));
                yield return GetOut14();yield return Leaves14();Clean14();
            }else Check14("the car came",false,ride14.state.ToString());
            // Nobody comes.
            yield return Stand14("walking away",town0,false);
            yield return Ask14(1);yield return Wait14(()=>ride14.state==Ride14.Waiting||ride14.state==Ride14.Failed,260);
            if(ride14.state==Ride14.Waiting){
                float began=Time.time;int before=messages14.Count;
                yield return Wait14(()=>ride14.state!=Ride14.Waiting,200);
                float waited=Time.time-began;
                Check14("waits two minutes, writes and leaves",ride14.state==Ride14.Leaving&&waited>110&&waited<135&&messages14.Count>=before+2,F14(waited)+" s, "+(messages14.Count-before)+" messages");
                yield return Leaves14();Clean14();
            }else Check14("the car came",false,ride14.state.ToString());
            // The own car across the road in front of it.
            yield return Stand14("blocked road",town0,false);
            yield return Ask14(1);yield return Wait14(()=>rideCar14!=null&&s14>5||ride14.state==Ride14.Failed,80);
            if(rideCar14!=null){
                float s=Mathf.Min(s14+70,stop14-25);
                var p=track14.Sample(s,out float yaw,out _,out _);
                parked=p;parkedHeading=yaw+Mathf.PI*.5f;parkFloor=null;
                yield return Wait14(()=>ride14.state!=Ride14.OnTheWay,320);
                Check14("comes another way, starts afresh or waits and says so",ride14.state==Ride14.Waiting||ride14.state==Ride14.Failed&&messages14.Count>0,ride14.state+" "+ride14.why+", respawned "+respawns14+" times, last words: "+(messages14.Count>0?messages14[messages14.Count-1].text:"none"));
                Clean14();
            }else Check14("the car came",false,ride14.state.ToString());
        }
        // What it costs, with the clock running freely and the picture drawn.
        // The town goes on filling up for a while after a jump, and the frame grows with it. So: first a long wait,
        // then as many blocks with the phone never touched as are measured later, then down and up in turn.
        struct Sample14 {public double frame,median,worst,logic,logicWorst,hud,hudWorst;public long heap;public int runs;}
        Sample14 block14Now;
        IEnumerator Measure14(string what,int frames=300){
            for(int i=0;i<45;i++){if(Application.isBatchMode)lens.Render();yield return null;}
            var b=new Sample14();var all=new double[frames];long heap=0;int runs=hudRuns14,cars=0,people=0,queued=0;float quality=0;
            var clock=new System.Diagnostics.Stopwatch();
            for(int i=0;i<frames;i++){
                clock.Restart();
                if(Application.isBatchMode)lens.Render();
                yield return null;
                double ms=clock.Elapsed.TotalMilliseconds;all[i]=ms;b.frame+=ms/frames;b.worst=Math.Max(b.worst,ms);
                b.logic+=cost14/frames;b.logicWorst=Math.Max(b.logicWorst,cost14);heap+=heap14;
                if(!Application.isBatchMode){b.hud+=hudCost14/frames;b.hudWorst=Math.Max(b.hudWorst,hudCost14);heap+=hudHeap14;}
                cars+=traffic.Count;people+=Valley.WalkerCount;queued+=town.Queued;quality+=Valley.Quality;
            }
            Array.Sort(all);b.median=all[frames/2];b.heap=heap/frames;b.runs=hudRuns14-runs;block14Now=b;
            Debug.Log(FormattableString.Invariant($"AMHERST phone14 block {what}: frame {b.frame:F2} median {b.median:F2} worst {b.worst:F1} ms; phone logic {b.logic:F3} worst {b.logicWorst:F3}, drawing {b.hud:F3} worst {b.hudWorst:F3} ms in {b.runs}; {b.heap} bytes; cars {cars/(float)frames:F1} people {people/(float)frames:F1} tiles waiting {queued/(float)frames:F1} detail {quality/frames:F2} hour {Valley.Hour:F2}"));
        }
        IEnumerator Cost14(){
            yield return Stand14("cost",new Vector2(-380,1560),false);
            float hour=Valley.Hour;
            Time.captureDeltaTime=0;Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;
            var target=auditTarget;
            if(Application.isBatchMode&&lens.targetTexture==null)lens.targetTexture=TestPicture(1920,1080);
            // From the very start, as the first test did: this shows how the town fills up.
            for(int i=0;i<4;i++)yield return Measure14("filling "+i);
            for(int i=0;i<900;i++){if(Application.isBatchMode)lens.Render();yield return null;}
            double never=0,first=0,last=0;
            for(int i=0;i<8;i++){yield return Measure14("never raised "+i);never+=block14Now.median/8;if(i<2)first+=block14Now.median/2;if(i>5)last+=block14Now.median/2;}
            double down=0,up=0,logic=0,hud=0;long heap=0;int runs=0;
            for(int i=0;i<8;i++){
                bool raise=i%2==1;
                yield return Key14(PhoneKey14);if(up14!=raise)yield return Key14(PhoneKey14);
                yield return Measure14(raise?"phone up":"phone down");
                if(raise){up+=block14Now.median/4;logic+=block14Now.logic/4;hud+=block14Now.hud/4;heap+=block14Now.heap;runs+=block14Now.runs;}else down+=block14Now.median/4;
            }
            if(up14)yield return Key14(PhoneKey14);
            double after=0;
            for(int i=0;i<4;i++){yield return Measure14("after, down");after+=block14Now.median/4;}
            place14="cost";
            Debug.Log(FormattableString.Invariant($"AMHERST phone14 frame: never raised {never:F2} (first two {first:F2}, last two {last:F2}), down {down:F2}, up {up:F2}, after {after:F2} ms"));
            Check14("the phone up costs under 0.5 ms a frame",up-down<.5&&logic+hud<.5,FormattableString.Invariant($"{up-down:F2} ms on the whole frame; own code {logic:F3} logic and {hud:F3} drawing in {runs} drawings"));
            Check14("nothing stays behind when it is lowered",after-down<.5,FormattableString.Invariant($"{after-down:F2} ms against down, {after-never:F2} against never raised"));
            Check14("nothing allocated per frame",heap==0,heap+" bytes");
            // The friend's car, standing in front of the player: its own model against one of the town's bodies.
            Pin14(300,600);yield return Ask14(0);
            Time.captureDeltaTime=1/20f;yield return Wait14(()=>ride14.state==Ride14.Waiting||ride14.state==Ride14.Failed,300);Time.captureDeltaTime=0;
            if(up14)yield return Key14(PhoneKey14);
            if(ride14.state==Ride14.Waiting&&rideCar14!=null){
                var c=rideCar14;var pose=CarPose14(c);
                HoldCamera(pose.MultiplyPoint3x4(new Vector3(3.6f,1.55f,5.6f)),pose.MultiplyPoint3x4(new Vector3(0,.8f,.2f)),42);
                double real=0,plain=0;
                for(int i=0;i<6;i++){
                    plainCar14=i%2==0;ride14.patience=9999;
                    yield return Measure14(plainCar14?"car near, town's body":"car near, own model");
                    if(plainCar14)plain+=block14Now.median/3;else real+=block14Now.median/3;
                }
                plainCar14=false;ReleaseCamera();
                Debug.Log(FormattableString.Invariant($"AMHERST phone14 frame: friend's car close up {real:F2} ms with its own model, {plain:F2} ms with the town's body"));
            }else Debug.Log("AMHERST phone14 cost of the car not measured, "+ride14.state);
            Leave14();aboard14=false;ride14.Clear();
            Application.targetFrameRate=-1;auditTarget=target;
        }
        // ------------------------------------------------------------ pictures
        IEnumerator Photo14(string name){
            yield return new WaitForEndOfFrame();
            var image=CaptureView();
            File.WriteAllBytes(Path.Combine(TestFolder,name+".png"),image.EncodeToPNG());Destroy(image);
            Debug.Log("AMHERST phone14 picture "+name+$" hour {Valley.Hour:F1} state {ride14.state}");
        }
        IEnumerator Still14(int frames){for(int i=0;i<frames||town.Queued>0&&i<900;i++)yield return null;}
        IEnumerator Shots14(){
            if(Application.isBatchMode){Debug.Log("AMHERST phone14 pictures need a window");yield break;}
            Screen.SetResolution(1920,1080,false);
            QualitySettings.vSyncCount=0;Time.captureDeltaTime=1/30f;
            for(int i=0;i<30;i++)yield return null;
            for(int night=0;night<2;night++){
                string tag=night==0?"day-":"night-";
                clearDay=night==0;weather=0;rain=0;LightingPreset();Valley.RequestHour(night==0?14.2f:21.6f,true);
                yield return Stand14("pictures",new Vector2(-380,1560),false);
                heading=town.Street(player).heading+.35f;yield return Still14(120);
                toastUntil=0;
                Navigate(-1);
                yield return Key14(PhoneKey14);yield return Still14(40);toastUntil=0;yield return Photo14(tag+"1-home");
                yield return Key14(Key.Enter);yield return Still14(8);yield return Photo14(tag+"2-contacts");
                yield return Key14(Key.Enter);yield return Still14(8);if(night==0)yield return Photo14(tag+"3-friend");
                Pin14(500,900);
                yield return Key14(Key.Enter);yield return Still14(45);yield return Photo14(tag+"4-ringing");
                yield return Wait14(()=>ride14.state==Ride14.Talking,8);yield return Still14(12);yield return Photo14(tag+"5-call");
                yield return Key14(Key.Enter);yield return Still14(20);if(night==0)yield return Photo14(tag+"6-where");
                yield return Key14(Key.Enter);
                yield return Wait14(()=>rideCar14!=null&&s14>40,60);Go14(Screen14.Map,true);yield return Still14(20);toastUntil=0;yield return Photo14(tag+"7-map");
                yield return Key14(PhoneKey14);
                yield return Wait14(()=>ride14.state==Ride14.Waiting,240);
                if(ride14.state!=Ride14.Waiting){Debug.Log("AMHERST phone14 pictures: no car, "+ride14.state);continue;}
                yield return Still14(24);yield return Photo14(tag+"8-message");
                var c=rideCar14;var right=Right14(c.forward);
                player=lastPose=c.lane+right*4.6f-c.forward*5.2f;if(town.Blocked(player,.3f))player=lastPose=c.lane+right*3f-c.forward*4.2f;
                heading=bodyAngle=Heading(c.lane+c.forward*1.2f-player);yield return Still14(200);
                while(Mathf.Repeat((Valley.Time-hazard14)*1.5f,1)>.3f)yield return null;
                yield return Photo14(tag+"9-kerb");
                // From ahead and the side, as someone passing by would see it.
                var pose=CarPose14(c);
                HoldCamera(pose.MultiplyPoint3x4(new Vector3(3.6f,1.55f,5.6f)),pose.MultiplyPoint3x4(new Vector3(0,.8f,.2f)),42);yield return Still14(60);
                while(Mathf.Repeat((Valley.Time-hazard14)*1.5f,1)>.3f)yield return null;
                yield return Photo14(tag+"10-car");
                HoldCamera(pose.MultiplyPoint3x4(new Vector3(-2.6f,1.6f,1.9f)),pose.MultiplyPoint3x4(new Vector3(-.3f,1.15f,0)),40);yield return Still14(40);yield return Photo14(tag+"11-driver");
                HoldCamera(pose.MultiplyPoint3x4(new Vector3(-2.6f,1.5f,-5.4f)),pose.MultiplyPoint3x4(new Vector3(0,.85f,-.4f)),42);yield return Still14(40);yield return Photo14(tag+"21-tail");
                if(night==0){
                    // Both kerb doors wide open, as the camera of someone about to get in.
                    HoldCamera(pose.MultiplyPoint3x4(new Vector3(3.9f,1.6f,1.2f)),pose.MultiplyPoint3x4(new Vector3(.3f,.9f,-.3f)),46);
                    for(int door=0;door<2;door++){doorSide14=door;for(int i=0;i<50;i++){doorTime14=.6f;yield return null;}yield return Photo14(tag+(door==0?"22-door-front":"23-door-rear"));}
                    doorTime14=9;doorSide14=-1;
                }
                ReleaseCamera();
                yield return Key14(PhoneKey14);Go14(Screen14.Thread,true);yield return Still14(30);if(night==0)yield return Photo14(tag+"12-thread");
                yield return Key14(PhoneKey14);
                yield return GetIn14();yield return Still14(50);yield return Photo14(tag+"13-seat-kerb");
                yield return Wait14(()=>!pending14&&s14>90&&c.speed>6,60);toastUntil=0;Speak14(L=>L.quiet);yield return Still14(12);yield return Photo14(tag+"14-seat");
                heading-=1.05f;yield return Still14(6);yield return Photo14(tag+"15-seat-left");
                if(driverId14==Danny14){
                    yield return Wait14(()=>glance14<.02f,5);
                    float savedLook=look14;
                    heading+=-1.21f-look14;
                    yield return Still14(5);
                    // Photo mode freezes the world, so aim first.
                    cleanFrame=true;
                    try{yield return Photo14(tag+"15-danny");}
                    finally{cleanFrame=false;}
                    heading+=savedLook-look14;
                    yield return null;
                }
                heading+=1.05f+1.2f;yield return Still14(6);if(night==0)yield return Photo14(tag+"16-seat-right");
                heading-=1.2f;rear14=true;yield return Still14(10);yield return Photo14(tag+"17-back-seat");
                if(night==0){yield return Wait14(()=>Mathf.Abs(wheelTurn14)>28,90);yield return Photo14(tag+"24-back-seat-bend");}
                rear14=false;
                yield return Key14(Key.C);yield return Still14(40);yield return Photo14(tag+"18-behind");
                if(night==0){
                    yield return Key14(PhoneKey14);Go14(Screen14.Vehicles,true);yield return Still14(30);yield return Photo14(tag+"19-vehicles");
                    Go14(Screen14.Settings,true);yield return Still14(10);yield return Photo14(tag+"20-settings");
                    yield return Key14(PhoneKey14);
                }
                Leave14();aboard14=false;ride14.Clear();
            }
            yield return Cost14();
        }
    }
}
#endif
