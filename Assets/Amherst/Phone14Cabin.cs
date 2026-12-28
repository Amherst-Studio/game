using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst
{
    // Riding along: getting in and out, the view from the seat or from behind, what is said on the way,
    // falling asleep until the end, and the friend at the wheel. The player stays "on foot" for the rest of
    // the game, so the own car waits where it was parked; only the place of the player is that of the car.
    public sealed partial class Homecoming
    {
        bool aboard14,rear14,chase14,skipping14;
        float look14,headingWas14,blend14=1,skipHeld14,fade14,fadeWant14,talk14,idleLook14;
        Vector3 fromEye14,fromAim14,eye14,aim14;float fromFov14,fov14;
        int told14,talked14;float hazard14;
        const float SkipHold14=1.1f;
        // The friend at the wheel: Danny in his Highlander, a traveler in other rides.
        CastRig driver14;Transform driverSeat14;int driverId14=-1;float driverTime14;

        Matrix4x4 CarPose14(Neighbor c)=>c.crash8!=0?Crash8Pose(c):Matrix4x4.TRS(data.spans.Position(c.lane,c.deck,.012f),data.spans.Rotation(c.lane,Heading(c.forward),c.deck),Vector3.one);

        // ------------------------------------------------------------ doors
        // F was pressed. True when it was about the friend's car.
        bool Door14(){
            if(bus30Seat!=null){Bus30Request();return true;}
            if(!live14||!walking||skipping14)return live14&&skipping14;
            if(aboard14){
                if(rideCar14==null||rideCar14.speed<.5f&&(stand14||ride14.state==Ride14.Arriving||pending14||block14>3))StepOut14();
                else LetOut14();
                return true;
            }
            if(!Near14(out bool behind)||(parked-player).sqrMagnitude<(rideCar14.lane-player).sqrMagnitude*.4f)return false;
            Board14(behind);
            return true;
        }
        // Is the player beside a door of the waiting car?
        bool Near14(out bool behind){
            behind=false;
            var c=rideCar14;
            if(c==null||Wreck31Dead(Wreck31Traffic(c))||ride14.state!=Ride14.Waiting||!walking||aboard14||Move10Busy||Move10Limp||c.deck!=floor)return false;
            var rel=player-c.lane;
            float along=Vector2.Dot(rel,c.forward),across=Vector2.Dot(rel,Right14(c.forward));
            float x=Mathf.Max(0,Mathf.Abs(across)-body14.width*.5f),z=Mathf.Max(0,Mathf.Abs(along)-body14.length*.5f);
            if(x*x+z*z>body14.reach*body14.reach)return false;
            // The seat in front on the driver's side is taken.
            behind=across<0||along<(body14.frontDoor.z+body14.rearDoor.z)*.5f;
            return true;
        }
        void Board14(bool behind){
            if(!ride14.Board())return;
            rear14=behind;chase14=false;aboard14=true;
            Swing14Start(!behind?0:Vector2.Dot(player-rideCar14.lane,Right14(rideCar14.forward))<0?2:1);
            fromEye14=lens.transform.position;fromAim14=lens.transform.forward;fromFov14=lens.fieldOfView;blend14=0;
            look14=pitch=gaze=0;skipHeld14=0;told14=0;
            headingWas14=heading;speed=pace=runWeight=0;move10Live=false;onFootView=inspecting=false;
            voice14?.Door(1);
            Ride14Follow();
        }
        void StepOut14(){
            var c=rideCar14;
            if(c==null){Eject14();ride14.Clear();return;}
            var right=Right14(c.forward);
            float z=rear14?body14.rearDoor.z:body14.frontDoor.z,x=body14.frontDoor.x+.15f;
            var spot=player;bool found=false;
            for(int i=0;i<6&&!found;i++){
                var p=c.lane+right*(i%2==0?x:-x)+c.forward*(i<2?z:i<4?-body14.length*.36f:body14.length*.42f);
                if(town.Blocked(p,.26f)||BridgeBarrier(p,.26f)||c.deck!=null&&!c.deck.Contains(p)||ParkedHitsCar(p,c.forward,.5f,.5f))continue;
                bool hit=InParkedCar(p);
                for(int k=0;k<traffic.Count&&!hit;k++)hit=traffic[k]!=c&&Overlap(p,c.forward,.5f,.5f,traffic[k].lane,traffic[k].forward,BodyLength(traffic[k]),BodyWidth(traffic[k]));
                if(hit)continue;
                spot=p;found=true;
            }
            if(!found){Tell("The doors are blocked here");return;}
            aboard14=false;
            float beside=Vector2.Dot(spot-c.lane,right);
            Swing14Start(beside>0?rear14?1:0:rear14?2:-1);
            fromEye14=eye14;fromAim14=(aim14-eye14).normalized;fromFov14=fov14;blend14=0;
            player=lastPose=spot;floor=c.deck;
            heading=Heading(c.forward);bodyAngle=Heading(spot-c.lane);
            gaze=pitch=0;footDistance=3.12f;ResetSlide();
            run14++;replanning14=pending14=false;roam14=false;stand14=true;c.speed=0;
            voice14?.Door(1);
            ride14.StepOut();
        }
        // Out without a choice: the car was wrecked, or the player was taken elsewhere.
        void Eject14(){
            if(bus30Seat!=null){Bus30Leave(false);return;}
            if(!aboard14)return;
            if(walking&&rideCar14!=null&&(rideCar14.lane-player).sqrMagnitude<9){
                bool stood=stand14;stand14=true;
                float was=rideCar14.speed;rideCar14.speed=0;
                aboard14=false;
                var c=rideCar14;var right=Right14(c.forward);
                for(int i=0;i<8;i++){
                    float a=(i%2==0?1:-1)*(i/2)*.7f;
                    var p=c.lane+right*Mathf.Cos(a)*2.1f+c.forward*Mathf.Sin(a)*2.6f;
                    if(i<7&&town.Blocked(p,.26f))continue;
                    player=lastPose=p;break;
                }
                floor=c.deck;stand14=stood;rideCar14.speed=was;
                footDistance=3.12f;ResetSlide();
                return;
            }
            aboard14=false;ride14.Clear();
        }
        void LetOut14(){
            if(!aboard14||soon14)return;
            if(stand14&&rideCar14.speed<.1f){StepOut14();return;}
            run14++;replanning14=false;roam14=false;soon14=true;fitted14=false;fitAt14=-1;fitClock14=0;
            Speak14(L=>L.letOut);
        }
        void Change14(Goal14 goal){
            if(!ride14.Onward())return;
            goalOf14=goal;soon14=false;pending14=true;
            shutRiding14=0;Speak14(L=>L.change);
            StartCoroutine(Way14(goal,false));
        }

        // ------------------------------------------------------------ once a frame
        void Ride14Follow(){
            var c=rideCar14;
            player=lastPose=c.lane;floor=c.deck;
            // The mouse and Q and E have turned 'heading' as they do on foot: that is the head's turn here.
            float car=Heading(c.forward);
            float turned=Angle(headingWas14,heading);
            look14=chase14?look14+turned:Mathf.Clamp(look14+turned,-2.7f,2.7f);
            idleLook14=Mathf.Abs(turned)>.0004f?0:idleLook14+Valley.Dt;
            if(c.speed>1.5f&&idleLook14>3.5f)look14+=Angle(look14,0)*Mathf.Min(1,Valley.Dt*1.6f);
            heading=headingWas14=bodyAngle=car+look14;
            pace=runWeight=0;speed=0;move10Live=false;
        }
        void SeatKeys14(float dt){
            if(Raw14(Key.C)){chase14=!chase14;look14=pitch=0;CutHistory();blend14=1;}
            bool may=ride14.state==Ride14.Riding&&!skipping14&&!pending14&&!soon14&&(roam14||stop14-s14>170);
            skipHeld14=may&&RawHeld14(Key.Space)?skipHeld14+dt:0;
            if(skipHeld14>SkipHold14){skipHeld14=0;StartCoroutine(Skip14());}
        }
        void Aboard14(float dt){
            blend14=Mathf.MoveTowards(blend14,1,dt/.7f);
            fade14=Mathf.MoveTowards(fade14,fadeWant14,dt/.45f);
            voice14?.Hum(aboard14&&!skipping14?.6f:0,rideCar14!=null?rideCar14.speed:0);
            if(aboard14){
                if(rideCar14==null){Eject14();return;}
                Ride14Follow();
                if(!stand14&&!skipping14&&(talk14-=dt)<=0){talk14=24+22*Valley.Hash01(++talked14,57);Talk14Now();}
            }
            if(doorTime14<DoorLong14)doorTime14+=dt;else doorSide14=-1;
            Driver14(dt);
        }
        // Something about where they are, the weather or the hour; quiet for the rest.
        void Talk14Now(){
            for(int i=0;i<data.stops.Length;i++){
                if((told14&1<<i)!=0||(data.stops[i].position-player).sqrMagnitude>150*150)continue;
                if(!goalOf14.roam&&(data.stops[i].position-goalOf14.at).sqrMagnitude<200*200)continue;
                told14|=1<<i;Speak14(L=>L.passing,data.stops[i].name);return;
            }
            int bit=Valley.Rain>.4f?16:Valley.Hour>21||Valley.Hour<4.5f?17:Valley.Hour<8.5f?18:19;
            if((told14&1<<bit)!=0){
                if(bit==19||(told14&1<<19)!=0)return;
                bit=19;
            }
            told14|=1<<bit;
            if(bit==16)Speak14(L=>L.rain);else if(bit==17)Speak14(L=>L.night);else if(bit==18)Speak14(L=>L.morning);else Speak14(L=>L.quiet);
        }

        // ------------------------------------------------------------ the lens
        partial void ErrandsCamera(float dt,int view,ref Vector3 eye,ref Vector3 aim,ref float fov,ref bool handled){
            if(bus30Seat!=null){
                var bus=CarPose14(bus30Seat);
                eye=bus.MultiplyPoint3x4(Bus30Place(Coop16Me)+Vector3.up*.75f);
                aim=eye+bus.rotation*Quaternion.Euler(-pitch*12,look14*Mathf.Rad2Deg,0)*Vector3.forward*8;
                fov=73;handled=true;return;
            }
            if(!live14||!aboard14&&blend14>=1)return;
            if(aboard14&&rideCar14!=null){
                var pose=CarPose14(rideCar14);
                if(chase14)Chase14(pose);
                else{
                    // The body gives a little when the car brakes, and the road is felt.
                    float sway=.0035f*Mathf.Sin(rideCar14.traveled*.9f)*Mathf.Clamp01(rideCar14.speed/9);
                    var passenger=rear14?body14.rearEye:body14.frontEye;
                    passenger.y+=(passenger.y-(rear14?body14.rearSeat:body14.frontSeat).y)*(PlayerSize-1);
                    eye14=pose.MultiplyPoint3x4(passenger+new Vector3(Mathf.Abs(look14)>1.5f?-.10f:0,sway,0));
                    var turn=pose.rotation*Quaternion.Euler((rear14?4:7)-pitch*12,look14*Mathf.Rad2Deg,0);
                    aim14=eye14+turn*Vector3.forward*8;fov14=64;
                }
                eye=eye14;aim=aim14;fov=fov14;
            }
            if(blend14<1){
                float t=blend14*blend14*(3-2*blend14);
                var way=Vector3.Slerp(fromAim14,(aim-eye).normalized,t);
                eye=Vector3.Lerp(fromEye14,eye,t);aim=eye+way*8;fov=Mathf.Lerp(fromFov14,fov,t);
            }
            handled=true;
        }
        void Chase14(in Matrix4x4 pose){
            float yawNow=Heading(rideCar14.forward)+look14;
            if(blend14>=1&&chaseReady14){
                // The lens comes round after the car rather than with it.
                chaseYaw14+=Angle(chaseYaw14,yawNow)*(1-Mathf.Exp(-Valley.Dt*5.5f));
            }else chaseYaw14=yawNow;
            chaseReady14=true;
            var back=Direction(chaseYaw14);
            float range=6.5f+rideCar14.speed*.045f;
            var at=player-back*range;
            for(float i=1.2f;i<range;i+=.4f)if(town.InBuilding(player-back*i)){at=player-back*Mathf.Max(1.4f,i-.5f);break;}
            Vector3 centre=pose.GetColumn(3);
            eye14=centre+new Vector3(at.x-player.x,2.45f+pitch,player.y-at.y);
            eye14.y=Mathf.Max(eye14.y,data.Height(at)+1.2f);
            eye14.y=data.shelter.CameraHeight(at,eye14.y);
            aim14=centre+new Vector3(back.x*5,1.05f+Mathf.Max(0,-pitch-.9f)*1.6f,-back.y*5);
            fov14=55+rideCar14.speed*.25f;
        }
        float chaseYaw14;bool chaseReady14;

        // ------------------------------------------------------------ asleep until the end
        IEnumerator Skip14(){
            if(skipping14||rideCar14==null||track14==null)yield break;
            skipping14=true;fadeWant14=1;
            while(fade14<1&&aboard14)yield return null;
            if(aboard14&&rideCar14!=null&&track14!=null&&!stand14){
                float end=roam14?Mathf.Min(track14.Length-160,s14+900):goal14-85;
                float to=Mathf.Max(s14,end);
                for(int guard=0;guard<30&&to>s14+4;guard++){
                    bool clear=true;
                    for(int i=0;i<track14.junctions.Count;i++)clear&=Mathf.Abs(track14.junctions[i].s-to)>14;
                    track14.Sample(to,out _,out _,out bool back);
                    if(clear&&!back)break;
                    to-=4;
                }
                float metres=to-s14;
                s14=to;slip14=default;slipYaw14=0;sideFrom14=0;pass14=passWant14=0;junction14=0;fitted14=false;fitAt14=-1;block14=0;
                rideCar14.driver.Reset();rideCar14.holding=rideCar14.want=-1;rideCar14.speed=7;
                Pose14(rideCar14);Ride14Follow();
                if(!coop16Client)Valley.RequestHour(Valley.Hour+metres/10.5f*.5f/60,true);   // a minute on the clock of the wall is half an hour here
                town.Stream(player,true);street=town.Street(player,floor);
                if(!coop16Client)ResetTraffic();    // a guest's traffic is the host's
                Pose(1);ResetHooks();
                float until=Time.realtimeSinceStartup+8;int calm=0;
                while(calm<6&&Time.realtimeSinceStartup<until){calm=town.Queued>0?0:calm+1;yield return null;}
                CutHistory();
                skips14++;
                Speak14(L=>L.skip);
            }
            skipping14=false;fadeWant14=0;
        }
        int skips14;

        // ------------------------------------------------------------ over the picture
        void Pill14(string text,float y,bool bright){
            float w=Mathf.Ceil(Hud.Measure(text,14,true).x)+34,x=W*.5f-w*.5f;
            i4Layer.Block(x,y,w,31,15.5f,new Color(.04f,.05f,.07f,.80f));
            i4Layer.Word(text,x,y,w,31,14,bright?Gold:Milk,"heavy",TextAnchor.MiddleCenter);
        }
        void SeatHud14(){
            if(Bus30Hud())return;
            if(fade14>0)I4Black(Mathf.SmoothStep(0,1,fade14));
            if(!aboard14&&ride14.state==Ride14.Waiting&&Near14(out bool behind))Pill14(Pad16.Text(behind?Pad16Hints.Either("{EnterExit} Get in, back seat","{Board} Get in, back seat"):Pad16Hints.Either("{EnterExit} Get in, front seat","{Board} Get in, front seat")),H-132,true);
            if(sayTime14<sayLong14&&fade14<.6f){
                float t=Mathf.Clamp01(sayTime14*5)*Mathf.Clamp01((sayLong14-sayTime14)*3);
                float w=Mathf.Clamp(say14.Length*8.6f+60,240,640),x=(W-w)*.5f,y=H-(aboard14?118:92);
                i4Layer.Block(x,y,w,50,14,new Color(.03f,.04f,.06f,.74f*t));
                i4Layer.Word(sayWho14,x,y+5,w,16,11.5f,new Color(1,.745f,.234f,t),"heavy",TextAnchor.MiddleCenter);
                i4Layer.Word(say14,x+12,y+20,w-24,25,16,new Color(1,.97f,.90f,t),null,TextAnchor.MiddleCenter);
            }
            if(!aboard14||fade14>.6f)return;
            if(ride14.state==Ride14.Arriving||stand14&&!pending14)Pill14(Pad16.Text(Pad16Hints.Either("{EnterExit} Get out","{Board} Get out")),H-54,true);
            else{
                Pill14(Pad16.Text(ride14.state==Ride14.Riding&&(roam14||remain14>170)&&!soon14?
                    Pad16Hints.Either("{EnterExit} Let me out        {Camera} View        hold {JumpBrake} Skip ahead","{Board} Let me out        {View} View        hold {Handbrake} Skip ahead"):
                    Pad16Hints.Either("{EnterExit} Let me out        {Camera} View","{Board} Let me out        {View} View")),H-54,false);
                if(skipHeld14>.06f){
                    float w=220,x=(W-w)*.5f;
                    i4Layer.Block(x,H-64,w,4,2,new Color(1,1,1,.25f));i4Layer.Block(x,H-64,Mathf.Max(4,w*skipHeld14/SkipHold14),4,2,Gold);
                }
            }
        }
        string Hint14=>!live14?null:up14?"":aboard14?Pad16.Text(Pad16Hints.Either("{Phone} PHONE     {Map} MAP     {Pause} MENU","{Raise} PHONE     {OpenMap} MAP     {Menu} MENU")):null;

        // ------------------------------------------------------------ lamps
        // Hazards while standing, and the indicator when it pulls in or out. Called while the lamps are gathered.
        bool Blink14(out bool right,out bool left){
            bool both=stand14&&(ride14.state==Ride14.Waiting||ride14.state==Ride14.Arriving);
            right=both||!stand14&&sideStop14>.5f&&stop14-s14<34;left=both||sideFrom14>1&&s14-depart14<9;
            if(Mathf.Repeat((Valley.Time-hazard14)*1.5f,1)>=.55f)right=left=false;
            return right||left;
        }
        void Ride14Hazards(){
            var c=rideCar14;
            if(c==null||c.crash8!=0||(c.lane-player).sqrMagnitude>250*250)return;
            if(!Blink14(out bool right,out bool left))return;
            var pose=CarPose14(c);var turn=pose.rotation;
            for(int s=-1;s<=1;s+=2){
                if(s>0?!right:!left)continue;
                var f=body14.turnFront;var r=body14.turnRear;
                lampGlowAmber.Add(Matrix4x4.TRS(pose.MultiplyPoint3x4(new Vector3(f.x*s,f.y,f.z)),turn*Quaternion.Euler(0,35*s,0),Vector3.one));
                lampGlowAmber.Add(Matrix4x4.TRS(pose.MultiplyPoint3x4(new Vector3(r.x*s,r.y,r.z)),turn*Quaternion.Euler(0,180-35*s,0),Vector3.one));
            }
        }

        // ------------------------------------------------------------ at the wheel
        void Driver14(float dt){
            var c=rideCar14;
            bool show=c!=null&&!Wreck31Dead(Wreck31Traffic(c))&&friend14!=null&&(aboard14||(c.lane-player).sqrMagnitude<48*48&&Valley.Visible(data.spans.Position(c.lane,c.deck,.9f),3));
            if(!show){if(driverSeat14!=null&&driverSeat14.gameObject.activeSelf)driverSeat14.gameObject.SetActive(false);return;}
            int want=friend14.drives.driver;
            bool danny=Danny27Friend(friend14);
            if(danny)want=Danny14;
            else if(want<0||want>=CandidoRoster)want=driverId14>=0&&driverId14!=traveler?driverId14:(traveler+1)%CandidoRoster;
            if(driver14==null||driverId14!=want){
                CabinDispose14();
                driverSeat14=new GameObject("Friend at the wheel").transform;
                driver14=danny?new CastRig(danny27Model,driverSeat14,want):new CastRig(want,driverSeat14);driver14.body.gameObject.SetActive(true);driverId14=want;
            }
            if(!driverSeat14.gameObject.activeSelf)driverSeat14.gameObject.SetActive(true);
            var rig=driver14;
            var pose=CarPose14(c);var turn=pose.rotation;
            Vector3 right=turn*Vector3.right,up=turn*Vector3.up,ahead=turn*Vector3.forward;
            driverSeat14.localScale=danny?Vector3.one:Vector3.one*body14.driverSize;
            driverSeat14.SetPositionAndRotation(pose.MultiplyPoint3x4(body14.driverSeat+Stature27.SeatShift(rig.stature)),turn*Quaternion.Euler(danny?Danny27Recline:-6,0,0));
            driverTime14=Mathf.Repeat(driverTime14+dt,rig.seat.duration);
            rig.body.localPosition=Vector3.zero;
            rig.seat.Apply(driverTime14/rig.seat.duration,1,.32f);
            rig.body.position+=driverSeat14.position-rig.pelvis.position;
            if(!danny&&body14.roof18>0)driverSeat14.position-=up*Over18(rig,pose.GetPosition(),up,.24f*body14.driverSize*rig.stature,body14.roof18);
            // Eyes on the road; a glance across when there is something to say.
            glance14=Mathf.MoveTowards(glance14,aboard14&&sayTime14<Mathf.Min(1.6f,sayLong14)&&!rear14?1:0,dt*2.6f);
            float g=glance14*glance14*(3-2*glance14);
            rig.head.rotation=Quaternion.AngleAxis(38*g,up)*Quaternion.AngleAxis(4,right)*rig.head.rotation;
            float steer=0;
            if(track14!=null&&!stand14){
                track14.Sample(s14+3.2f,out float then,out _,out _);track14.Sample(s14,out float now,out _,out _);
                steer=Mathf.Clamp(Angle(now,then)*160,-75,75);
            }
            wheelTurn14=Mathf.Lerp(wheelTurn14,steer,1-Mathf.Exp(-dt*7));
            var frame=turn*Quaternion.Euler(body14.wheelTilt,0,0)*Quaternion.AngleAxis(-wheelTurn14,Vector3.forward);
            var hub=pose.MultiplyPoint3x4(body14.wheel);
            if(danny)driverSeat14.position-=up*Over18(rig,pose.GetPosition(),up,Danny27Crown,Danny27Roof);
            HoldWheel27(rig,hub,frame,right,up,ahead,body14.wheelSize,danny);
            if(danny)RestOnSill14(rig.left,pose);
            for(int s=-1;s<=1;s+=2){
                var side=s<0?rig.left:rig.right;
                var foot=pose.MultiplyPoint3x4(danny?Danny27Foot(s):new Vector3(body14.driverSeat.x+s*.12f,body14.driverSeat.y-.50f,body14.driverSeat.z+.62f));
                Reach(side.thigh,side.knee,side.ankle,foot,up+.1f*s*right);
                side.ankle.rotation=turn*Quaternion.Euler(-32,s*4,0)*side.restFoot;
            }
        }
        void HoldWheel27(CastRig rig,Vector3 hub,Quaternion frame,Vector3 right,Vector3 up,Vector3 ahead,float radius,bool sill=false){
            // As far forward as the arms need to hold the wheel, with the head kept level.
            for(int k=0;k<2;k++){
                float reach=Short14(rig.right,hub,frame,radius);
                if(!sill)reach=Mathf.Max(reach,Short14(rig.left,hub,frame,radius));
                float need=Mathf.Clamp(reach/.40f*Mathf.Rad2Deg,0,16);
                if(need<.2f)break;
                rig.spine.rotation=Quaternion.AngleAxis(need,right)*rig.spine.rotation;
                rig.head.rotation=Quaternion.AngleAxis(-need*.8f,right)*rig.head.rotation;
            }
            if(!sill)Hands14(rig.left,hub,frame,right,up,ahead,radius);
            Hands14(rig.right,hub,frame,right,up,ahead,radius);
        }
        float glance14,wheelTurn14;
        // By how much an arm is too short for its place on the rim.
        float Short14(BodySide side,Vector3 hub,Quaternion frame,float wheelSize){
            float arm=(side.lower.position-side.upper.position).magnitude+(side.wrist.position-side.lower.position).magnitude;
            var goal=hub+frame*Vector3.right*(side.sign*(wheelSize+.026f))-frame*Vector3.forward*((side.digits[2,0].position-side.wrist.position).magnitude-.01f);
            return (goal-side.upper.position).magnitude-arm*.985f;
        }
        void Hands14(BodySide side,Vector3 hub,Quaternion frame,Vector3 right,Vector3 up,Vector3 ahead,float wheelSize){
            var hand=side.wrist;var fingers=side.digits;
            Vector3 middle=fingers[2,0].position-hand.position,index=fingers[1,0].position-fingers[4,0].position;
            var palm=Quaternion.LookRotation(middle,index);
            Vector3 outward=frame*Vector3.right*side.sign,forward=frame*Vector3.forward,top=frame*Vector3.up;
            var grip=hub+outward*wheelSize;
            var way=(forward-.11f*outward).normalized;
            var hold=Quaternion.LookRotation(way,top)*Quaternion.Inverse(palm)*hand.rotation;
            Reach(side.upper,side.lower,hand,grip+.026f*outward-way*(middle.magnitude-.01f),right*(.64f*side.sign)-up-ahead*.32f);
            hand.rotation=hold;
            for(int i=1;i<=4;i++){
                Transform a=fingers[i,0],b=fingers[i,1],c=fingers[i,2];
                a.rotation=Quaternion.FromToRotation(b.position-a.position,.35f*forward-outward)*a.rotation;
                b.rotation=Quaternion.FromToRotation(c.position-b.position,-forward-.79f*outward)*b.rotation;
                c.rotation=Quaternion.AngleAxis(-side.sign*23,top)*c.rotation;
            }
        }
        void CabinDispose14(){
            if(driverSeat14!=null)Destroy(driverSeat14.gameObject);
            driverSeat14=null;driver14=null;driverId14=-1;
        }
    }
}
