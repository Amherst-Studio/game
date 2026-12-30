using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Events16Host {
        // A helper can be on the other beach while the leader chooses a stake.
        internal static bool Woods128RaceOffer(Homecoming game)=>
            Events16Offers&&Live.events16Phase==0&&Live.Now84 is SwimPond84 race&&
            (race.Reach(game)||Live.Events16Asking&&(game.Events16Player-Live.events16At).sqrMagnitude<=64);
    }

    public sealed partial class Homecoming {
        // Optional beach game. The two records never consume a chapter, route,
        // postcard or map flag. Test players never read or write this slot.
        const string SkipKey="amherst.puffers.skips.v1";
        const float PondY=-28.96f; // Neighborhood's Puffer's Pond surface
        enum SkipPhase { Idle, Aim, Flight, Result }
        struct SkipRound {
            public SkipPhase phase;
            public float time;
            public int count;
            public float Mark=>Mathf.PingPong(time*.94f,1);
            public static int Score(float mark){
                float miss=Mathf.Abs(mark-.67f);
                return miss<=.031f?7:miss<=.067f?6:miss<=.11f?5:miss<=.16f?4:
                       miss<=.22f?3:miss<=.31f?2:miss<=.42f?1:0;
            }
            public void TapStone(){
                if(phase==SkipPhase.Flight)return;
                if(phase==SkipPhase.Aim){count=Score(Mark);phase=SkipPhase.Flight;}
                else {count=0;phase=SkipPhase.Aim;}
                time=0;
            }
            public static float Hit(int i)=>.60f+2.8f*(1-Mathf.Pow(.84f,i));
            public bool Tick(float dt){
                time+=dt;
                if(phase==SkipPhase.Flight&&time>=Hit(count)+.45f){
                    phase=SkipPhase.Result;time=0;return true;
                }
                if(phase==SkipPhase.Aim&&time>10||phase==SkipPhase.Result&&time>6)this=default;
                return false;
            }
        }
        SkipRound stone;
        int shoreSide,skipRecords=-1;
        bool newSkipBest;
        Vector2 throwFrom,stoneDir;
        // Shared with the traveler pose. A release is recorded once from the
        // visible fingers. First person has no rendered skeleton.
        const float StoneRelease=.12f;
        bool PondAiming=>stone.phase==SkipPhase.Aim;
        float PondAimTime=>PondAiming?stone.time:-1f;
        float PondThrowTime=>stone.phase==SkipPhase.Flight?stone.time:-1f;
        Vector2 PondThrowDirection=>stoneDir;
        bool handLaunched;
        float castHeight,firstTouch,releaseTime;
        Vector2 releaseFrom;
        Vector3 wristAtRelease;
        Vector3 StoneGrip(){
            var finger=activePerson.right.digits;
            return (finger[1,2].position+finger[2,2].position)*.5f;
        }
        void CapturePondRelease(Vector3 hand){
            // A later camera switch must not relocate a stone in flight.
            if(handLaunched||PondThrowTime<StoneRelease||PondThrowTime-Mathf.Min(.066f,Time.deltaTime)>=StoneRelease||onFootView)return;
            wristAtRelease=hand;
            var grip=StoneGrip();
            releaseFrom=new Vector2(grip.x,-grip.z);
            castHeight=grip.y;
            releaseTime=PondThrowTime;
            handLaunched=true;
        }
        bool BothBeaches=>RecordAt(skipRecords,0)>=5&&RecordAt(skipRecords,1)>=5;
        static int RecordAt(int records,int shore)=>(records>>(shore*4))&7;
        static int KeepRecord(int records,int shore,int score){
            int shift=shore*4;
            return (records&~(7<<shift))|(Mathf.Max(RecordAt(records,shore),score)<<shift);
        }
        void ReadSkips(){
            if(skipRecords<0)skipRecords=int.TryParse(U4Save.Get(SkipKey),out int records)?records&0x77:0;
        }
        int SkipBeach(){
            if(!walking||inspecting||player.x< -400||player.x> -140||player.y< -3040||player.y> -2878)return 0;
            if(!town.OnSand(player))return 0;
            return player.x< -300?2:1;
        }
        static float SkipRange(int i)=>17.5f*(1-Mathf.Pow(.78f,i));
        // Pick a clear line across the actual pond polygon, including every
        // possible impact. The control mesh at these beaches uses Streets.
        bool FindSkipLine(Vector2 origin,int beach,out Vector2 direction,out int distance){
            var axis=beach==2?Vector2.right:new Vector2(-.43f,-.903f).normalized;
            for(int n=0;n<7;n++){
                var dir=WorldData.Direction(WorldData.Heading(axis)+((n+1)/2)*(n%2==0?1:-1)*.24f);
                for(int d=5;d<=9;d++){
                    if(!data.controls.Pond(origin+dir*d)||data.controls.WaterDepth(origin+dir*d)<1.1f)continue;
                    bool wet=true;
                    for(int i=1;i<=7;i++)if(!data.controls.Pond(origin+dir*(d+SkipRange(i)))){wet=false;break;}
                    if(!wet)continue;
                    direction=dir;distance=d;return true;
                }
            }
            direction=default;distance=0;return false;
        }
        bool LineUpStone(int beach){
            if(!FindSkipLine(player,beach,out var dir,out int d))return false;
            stoneDir=dir;firstTouch=d;throwFrom=player;
            releaseFrom=player+new Vector2(-dir.y,dir.x)*.36f+dir*.33f;
            castHeight=data.Height(player)+town.WalkLift(player)+1.21f;
            handLaunched=false;releaseTime=StoneRelease;
            heading=WorldData.Heading(dir);pitch=onFootView?-.52f:.12f;
            return true;
        }
        struct Coop29Flight{
            public Coop29Throw shot;public float age;
            public Rigidbody body;public GameObject view;
        }
        readonly Coop29Flight[] coop29Flights=new Coop29Flight[Net16.Net16Session.MaxPeers];
        bool coop29StoneSent;
        internal void Coop29Launch(int what,Vector3 at,Vector3 velocity,int extra){
            if(!coop16On||coop16ServerOn)return;
            var shot=new Coop29Throw{seat=Coop16Me,stamp=Coop16Stamp,what=what,x=at.x,y=at.y,z=at.z,
                vx=velocity.x,vy=velocity.y,vz=velocity.z,extra=extra};
            if(coop16Client){var w=Coop16Begin16(C29Throw);shot.Write(w);Coop16Send(w);}
            else Coop29HearThrow(Coop16Me,shot);
        }
        partial void Coop29HearThrow(int from,in Coop29Throw thrown){
            var map=new Vector2(thrown.x,-thrown.z);
            var v=new Vector3(thrown.vx,thrown.vy,thrown.vz);
            if(thrown.what>2||v.sqrMagnitude>80*80)return;
            if(Coop29Host){
                if(from!=Coop16Me&&(!coop16Guests[from].heard||(coop16Guests[from].map-map).sqrMagnitude>144))return;
                var w=Coop16Begin16(C29Throw);thrown.Write(w);
                for(int i=1;i<coop16Guests.Length;i++)if(i!=from&&coop16Guests[i].heard&&(coop16Guests[i].map-map).sqrMagnitude<=150*150)
                    coop16.Send(i,w.Data,w.Length,true);
            }
            if(coop16ServerOn||thrown.seat==Coop16Me||(map-player).sqrMagnitude>150*150)return;
            ref var flight=ref coop29Flights[thrown.seat];
            if(flight.shot.what!=0&&!Coop16Newer(thrown.stamp,flight.shot.stamp))return;
            flight.shot=thrown;flight.age=0;
            if(flight.body)flight.body.gameObject.SetActive(false);
            if(thrown.what==1&&Hoops21Host.hoops21Live!=null)
                flight.body=Hoops21Host.hoops21Live.Coop29Shoot(thrown.seat,new Vector3(thrown.x,thrown.y,thrown.z),v);
        }
        void Coop29ForgetFlight(int seat){
            ref var flight=ref coop29Flights[seat];
            if(flight.body)flight.body.gameObject.SetActive(false);
            if(flight.view)Destroy(flight.view);flight=default;
        }
        void Coop29ClearVisuals(){
            for(int i=0;i<coop29Flights.Length;i++)Coop29ForgetFlight(i);
            System.Array.Clear(coop29Solids,0,coop29Solids.Length);coop29SolidCount=0;
            System.Array.Clear(coop29Looks,0,coop29Looks.Length);
            System.Array.Clear(coop29BumpRates,0,coop29BumpRates.Length);
            System.Array.Clear(coop29Bumped,0,coop29Bumped.Length);
        }
        void Coop29Ball(int seat,Vector3 pos){
            ref var f=ref coop29Flights[seat];
            if(!f.view&&Hoops21Host.hoops21Live!=null)f.view=Hoops21Host.hoops21Live.Coop29BallArt();
            if(!f.view)return;
            f.view.SetActive(true);f.view.transform.position=pos;
        }
        void Coop29Flights(float dt){
            for(int i=0;i<coop29Flights.Length;i++){
                ref var f=ref coop29Flights[i];var shot=f.shot;
                if(f.view&&f.view.activeSelf)f.view.SetActive(false);
                if(shot.what==0)continue;
                f.age+=dt;
                if(shot.what==1){
                    if(!f.body||f.age>8||f.age>.35f&&coop16Guests[i].pose.held==5){
                        if(f.body)f.body.gameObject.SetActive(false);f.shot=default;continue;
                    }
                    Coop29Ball(i,f.body.position);if(f.view)f.view.transform.rotation=f.body.rotation;
                }else{
                    var at=new Vector3(shot.x,shot.y,shot.z);var velocity=new Vector3(shot.vx,shot.vy,shot.vz);
                    float span=(velocity.y+Mathf.Sqrt(Mathf.Max(0,velocity.y*velocity.y+19.62f*(at.y-PondY))))/9.81f;
                    float age=f.age;velocity.y=0;
                    int count=shot.extra;
                    if(span<=0||span>1||count>7){f.shot=default;continue;}
                    for(int n=0;age>=span;n++){
                        if(age-dt<span)Ripple82(at+velocity*span,n);
                        if(n>=count){f.shot=default;break;}
                        at+=velocity*span;at.y=PondY;age-=span;
                        span=SkipRound.Hit(n+1)-SkipRound.Hit(n);
                        velocity=velocity.normalized*((SkipRange(n+1)-SkipRange(n))/span);
                    }
                    if(f.shot.what==0)continue;
                    at.y=Mathf.Lerp(at.y,PondY,age/span)+4.905f*age*(span-age);
                    Coop29Stone(at+velocity*age);
                }
            }
        }
        void Coop29Stone(Vector3 at){
            if(street13BoxMesh&&street13Wood)coop16KnifeProps.Put(street13BoxMesh,street13Wood,
                Matrix4x4.TRS(at,Quaternion.identity,new Vector3(.085f,.035f,.075f)));
        }
        void TickPondSkips(){
            bool inThrow=PondAiming||PondThrowTime>=0;
            AdvancePondSkips();
            if(PondThrowTime<0)coop29StoneSent=false;
            if(!coop29StoneSent&&PondThrowTime>=StoneRelease&&(handLaunched||onFootView||PondThrowTime>StoneRelease+.07f)){
                coop29StoneSent=true;
                float span=SkipRound.Hit(0)-releaseTime;
                var v=(throwFrom+stoneDir*firstTouch-releaseFrom)/span;
                Coop29Launch(2,new Vector3(releaseFrom.x,castHeight,-releaseFrom.y),new Vector3(v.x,(PondY-castHeight)/span+4.905f*span,-v.y),stone.count);
            }
            // Give the right hand and splashes a clear line beside the player.
            // Normal camera smoothing also eases the return to walking.
            if(PondAiming||PondThrowTime>=0)gaze=onFootView?0:-.26f;
            else if(inThrow&&walking)gaze=0;
            if(PondAiming&&pace<.01f)
                bodyAngle+=Angle(bodyAngle,WorldData.Heading(stoneDir))*Mathf.Clamp01(Time.deltaTime*18);
        }
        void AdvancePondSkips(){
            int beach=SkipBeach();
            if(beach!=shoreSide){stone=default;shoreSide=beach;}
            if(beach==0){
                if(I1Tap(Cmd.Stones)){
                    if(!walking)Hint132Notice(Hint132Walk);
                    else if(inspecting)Hint132Notice("Leave Inspect to skip stones");
                    else Hint132Notice("Stand on the sand at North or South Beach");
                }
                return;
            }
            ReadSkips();
            if(stone.phase==SkipPhase.Aim&&((player-throwFrom).sqrMagnitude>.16f||
               Vector2.Dot(WorldData.Direction(heading),stoneDir)<.78f))stone=default;
            Skip82(Mathf.Min(.066f,Time.deltaTime));
            if(stone.phase!=SkipPhase.Idle&&stone.Tick(Mathf.Min(.066f,Time.deltaTime))){
                int old=skipRecords;
                skipRecords=KeepRecord(old,beach-1,stone.count);
                newSkipBest=old!=skipRecords;
                if(newSkipBest){U4Save.Set(SkipKey,skipRecords.ToString(System.Globalization.CultureInfo.InvariantCulture));U4Save.Flush();}
            }
            if(!I1Tap(Cmd.Stones)||stone.phase==SkipPhase.Flight||RefuseOdd84(LaneOdd84.Stones))return;
            if(stone.phase!=SkipPhase.Aim&&!LineUpStone(beach)){
                Hint132Notice(Pad16Hints.Either("Walk closer to the water   {Stones}","Move closer   /   {Wheel} Stones"));return;
            }
            stone.TapStone();
        }
        Vector2 SkipPixel(Vector2 pos,float y){
            var screen=lens.WorldToViewportPoint(new Vector3(pos.x,y,-pos.y));
            return screen.z<=0?new Vector2(-100,-100):new Vector2(screen.x*W,(1-screen.y)*H);
        }
        // Project the trajectory through the active game camera. The little
        // splash marks are HUD effects. They never change the water material.
        int DrawStoneFlight(){
            float t=stone.time;
            if(t<releaseTime)return 0;
            int contacts=0;
            var across=new Vector2(-stoneDir.y,stoneDir.x);
            for(int i=0;i<=stone.count;i++){
                float age=t-SkipRound.Hit(i);
                if(age<0){
                    float start=i==0?releaseTime:SkipRound.Hit(i-1),span=SkipRound.Hit(i)-start;
                    float u=(t-start)/span;
                    var from=i==0?releaseFrom:throwFrom+stoneDir*(firstTouch+SkipRange(i-1));
                    float h=Mathf.Lerp(i==0?castHeight:PondY,PondY,u)+4.905f*span*span*u*(1-u);
                    var pos=Vector2.Lerp(from,throwFrom+stoneDir*(firstTouch+SkipRange(i)),u);
                    var at=SkipPixel(pos,h);
                    Circle(at,4,Ink,dot);Circle(at,2.6f,Gold,dot);
                    break;
                }
                if(i<stone.count)contacts++;
                if(age>.86f)continue;
                var origin=throwFrom+stoneDir*(firstTouch+SkipRange(i));
                var c=Milk;c.a=.89f*(1-age/.86f);
                for(int k=0;k<26;k++){
                    float a=k*(2*Mathf.PI/26);
                    var p=origin+(across*Mathf.Cos(a)+stoneDir*Mathf.Sin(a))*(.07f+.63f*age);
                    Circle(SkipPixel(p,PondY+.014f),1.48f,c,dot);
                }
                if(age<.32f)for(int j=-2;j<=2;j++){
                    var d=origin+across*(j*.33f*age);
                    float h=age*(1.92f-.19f*Mathf.Abs(j)-4.905f*age);
                    if(h>0)Circle(SkipPixel(d,PondY+h),1.7f,c,dot);
                }
            }
            return contacts;
        }
        (int count,bool both,bool record) skipResultKey;
        string skipResultCaption;
        bool Woods128YieldLesson=>stone.phase==SkipPhase.Idle&&Events16Host.Woods128RaceOffer(this);
        void DrawPondSkips(){
            if(QuestOn84||shoreSide==0||!walking||inspecting||Echo17Host.Staged||Woods128YieldLesson)return;
            int best=RecordAt(skipRecords,shoreSide-1);
            string side=shoreSide==1?"SOUTH BEACH":"NORTH BEACH";
            bool aim=stone.phase==SkipPhase.Aim;
            string caption;
            if(aim)caption=Pad16Hints.Either("{Primary} or {Stones} when the marker hits green","Stones on the {Wheel} wheel when the marker is green");
            else if(stone.phase==SkipPhase.Flight){
                int n=DrawStoneFlight();
                caption=n==0?"Watch the water":n==1?"1 skip":n+" skips";
            }else if(stone.phase==SkipPhase.Result){
                var key=(stone.count,BothBeaches,newSkipBest);
                if(skipResultCaption==null||skipResultKey!=key){
                    skipResultKey=key;
                    skipResultCaption=(stone.count==0?"Splash":stone.count==1?"1 skip":stone.count+" skips")+
                        (BothBeaches?"  /  Both beaches done":newSkipBest?"  /  New best":"")+Pad16Hints.Either("  /  {Stones} retry","  /  {Wheel} + {Look}: retry");
                }
                caption=skipResultCaption;
            }else caption=best>=5?Pad16Hints.Either("{Stones} Skip again    /    {Journal} See both scores","{Wheel} + {Look}: Skip again    /    {Wheel} + {Look}: See both scores"):
                Pad16Hints.Either("{Stones} Line up a stone    /    Try for 5 skips","{Wheel} + {Look}: Line up a stone    /    Try for 5 skips");
            string line=Pad16.Text(caption);
            int capSize=Fitted(line,336,18,13);
            float boxW=fit17Width>336?Mathf.Min(520,Mathf.Ceil(fit17Width)+30):364;
            float x=(W-boxW)*.5f,y=H-135;
            Fill(x,y,boxW,aim?84:64,Ink);Fill(x,y,3,aim?84:64,Gold);
            Text(side+"   /   SKIPPING STONES",x+15,y+4,256,25,14,Mint,bold);
            Right("BEST    "+best,x+boxW-101,y+4,85,25,14,Gold,bold);
            if(aim){
                float bar=boxW-32;
                Fill(x+16,y+63,bar,6,Muted);Fill(x+16+.56f*bar,y+61,.22f*bar,10,Mint);
                Fill(x+14+stone.Mark*bar,y+57,4,18,Gold);
            }
            Text(line,x+15,y+27,boxW-28,31,capSize,Milk,bold);
        }
    }
}
