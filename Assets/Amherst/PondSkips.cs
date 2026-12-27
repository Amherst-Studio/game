using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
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
        void TickPondSkips(){
            bool inThrow=PondAiming||PondThrowTime>=0;
            AdvancePondSkips();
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
            if(beach==0)return;
            ReadSkips();
            if(stone.phase==SkipPhase.Aim&&((player-throwFrom).sqrMagnitude>.16f||
               Vector2.Dot(WorldData.Direction(heading),stoneDir)<.78f))stone=default;
            if(stone.phase!=SkipPhase.Idle&&stone.Tick(Mathf.Min(.066f,Time.deltaTime))){
                int old=skipRecords;
                skipRecords=KeepRecord(old,beach-1,stone.count);
                newSkipBest=old!=skipRecords;
                if(newSkipBest){U4Save.Set(SkipKey,skipRecords.ToString(System.Globalization.CultureInfo.InvariantCulture));U4Save.Flush();}
            }
            if(!Tap(Key.U)||stone.phase==SkipPhase.Flight)return;
            if(stone.phase!=SkipPhase.Aim&&!LineUpStone(beach)){
                Tell("Walk closer to the water, then press U");return;
            }
            stone.TapStone();
        }
        void DrawSkipJournal(float left,float top){
            ReadSkips();
            string goal=BothBeaches?"Both beaches done":RecordAt(skipRecords,0)>=5?"Skip 5 at North Beach":
                RecordAt(skipRecords,1)>=5?"Skip 5 at South Beach":"Skip 5 at both beaches";
            Center("PUFFER’S POND     /     U on the sand     /     "+goal+"       South "+RecordAt(skipRecords,0)+"       North "+RecordAt(skipRecords,1),
                left+40,top+496,646,25,14,Mint,bold);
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
        void DrawPondSkips(){
            if(shoreSide==0||!walking||inspecting||Echo17Host.Staged||Event.current.type!=EventType.Repaint)return;
            int best=RecordAt(skipRecords,shoreSide-1);
            string side=shoreSide==1?"SOUTH BEACH":"NORTH BEACH";
            bool aim=stone.phase==SkipPhase.Aim;
            string caption;
            if(aim)caption="Press U when the marker hits green";
            else if(stone.phase==SkipPhase.Flight){
                int n=DrawStoneFlight();
                caption=n==0?"Watch the water":n==1?"1 skip":n+" skips";
            }else if(stone.phase==SkipPhase.Result){
                caption=(stone.count==0?"Splash":stone.count==1?"1 skip":stone.count+" skips")+
                    (BothBeaches?"  /  Both beaches done":newSkipBest?"  /  New best":"")+"  /  U retry";
            }else caption=best>=5?"U   Skip again    /    J   See both scores":"U   Line up a stone    /    Try for 5 skips";
            string line=Pad16.Text(caption);
            int capSize=Fitted(line,336,18,13,bold);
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
