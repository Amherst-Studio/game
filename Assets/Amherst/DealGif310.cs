#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool deal310Passed;
        const int Deal310Intro=30,Deal310Tail=140,Deal310Frames=Deal310Intro+Deal310Tail;

        IEnumerator DealGifs310(){
            while(!ready||!street13On||!folkReady)yield return null;
            // Leaving cleanFrame on sets World16Frozen, which halts input, Pose, and timeScale.
            page=0;testThrottle=false;mute=true;cleanFrame=false;
            Valley.RequestWeather(0,true);Valley.RequestHour(13,true);
            ChooseTraveler(0);
            var prior=auditTarget;
            var priorLens=lens.targetTexture;
            var priorTime=Time.captureDeltaTime;
            float fov=lens.fieldOfView;
            var target=TestPicture(1280,720);
            var frames=new Texture2D[Deal310Frames];
            var end=new WaitForEndOfFrame();
            deal310Passed=true;
            try{
                auditTarget=lens.targetTexture=target;
                // Reuse the same CPU images for both takes. Compress only after the action.
                for(int i=0;i<frames.Length;i++){
                    frames[i]=new Texture2D(1280,720,TextureFormat.RGB24,false);
                    if(i%5==4)yield return null;
                }
                Time.captureFramerate=20;
                yield return Deal310Buy();
                yield return Deal310Phone();
            }finally{
                castHeld.Clear();castTaps.Clear();board18Shown=cleanFrame=false;
                CloseDealer78();
                P1Resume();
                if(summon124Active)Summon124End("Test reset",false);
                ReleaseCamera();
                Time.captureDeltaTime=priorTime;
                auditTarget=prior;lens.targetTexture=priorLens;lens.fieldOfView=fov;
                target.Release();Destroy(target);
                foreach(var frame in frames)if(frame)Destroy(frame);
            }

            bool LotClear310(int idx,bool mappedPaving){
                var s=dealers124[idx];
                var b=BayAt85(0,idx);
                var a=b-s.across*1.65f;
                // Reject grass lots and raised Lots10 turf islands.
                bool Paved(Vector2 p)=>(!mappedPaving||town.Paving(p)>0)&&town.WalkLift(p)<.05f&&
                    (GroundKind(p) is Valley.Ground.Asphalt or Valley.Ground.Concrete);
                if(!Paved(s.Spot(s.count-1))||!Paved(s.Spot(s.count-2))||!Paved(b)||!Paved(a+s.front*2))return false;
                for(float d=.6f;d<=5;d+=.6f){
                    var p=a+s.front*d;
                    if(town.Blocked(p,.35f)||ParkedHitsCar(p,s.front,.8f,.8f))return false;
                }
                for(float d=2.5f;d<=12;d+=1.5f){
                    var p=b+s.front*d;
                    if(town.Blocked(p,1.1f)||ParkedHitsCar(p,s.front,4.8f,2.1f))return false;
                }
                return true;
            }

            IEnumerator SaveTake(string name,int count,int oldest,bool ok,string outcome){
                string path=Path.Combine(TestFolder,name);
                Directory.CreateDirectory(path);
                foreach(var file in Directory.GetFiles(path,"*.jpg"))
                    if(int.TryParse(Path.GetFileNameWithoutExtension(file),out int id)&&id>count&&
                        Path.GetFileName(file)==$"{id:0000}.jpg")File.Delete(file);
                int written=0;
                for(int i=0;i<count;i++){
                    int slot=i<Deal310Intro?i:Deal310Intro+(oldest+i-Deal310Intro)%Deal310Tail;
                    var jpg=frames[slot].EncodeToJPG(94);
                    if(jpg==null||jpg.Length==0)break;
                    File.WriteAllBytes(Path.Combine(path,$"{i+1:0000}.jpg"),jpg);
                    written++;
                    if(i%4==3)yield return null;
                }
                ok&=written==Deal310Frames;
                deal310Passed&=ok;
                Debug.Log($"PROBE {(ok?"PASS":"FAIL")} {name} frames={written} {outcome}");
            }

            IEnumerator Deal310Buy(){
                // Prefer paved non-counter lots with an open front aisle; keep lot 4 only as last fallback.
                int[] order={7,9,8,3,5,1,6,2,10,4};
                int index=-1,fallback=-1;
                for(int k=0;k<order.Length;k++){
                    int candidate=order[k];
                    var s=dealers124[candidate];
                    yield return PreparePlace31(s.Pin,"deal-buy");
                    Place(BayAt85(2,candidate),s.yaw);
                    if(LotClear310(candidate,true)){index=candidate;break;}
                    if(fallback<0&&LotClear310(candidate,false))fallback=candidate;
                }
                if(index<0){
                    index=fallback>=0?fallback:4;
                    var s=dealers124[index];
                    yield return PreparePlace31(s.Pin,"deal-buy");
                    Place(BayAt85(2,index),s.yaw);
                }
                var shop=dealers124[index];
                int row=shop.count-1;
                var bay=BayAt85(0,index);
                // The last display and the first pickup bay share a driver's aisle.
                var aisle=bay-shop.across*1.65f;
                walking=true;Store30TestStand(aisle+shop.front*4.6f,shop.yaw+Mathf.PI);
                Store30TestCash(350000);
                // Reparent the traveler onto walker immediately instead of waiting for the next frame.
                Pose(1);
                yield return Settle(45);
                dealer124=index;
                if(!Ready124(index)||!DisplayBody78(row)){
                    yield return SaveTake("deal-buy",0,0,false,"purchase=false lot unavailable");
                    yield break;
                }
                int model=Id124(row),cost=Price124(row),cash=StreetCash;
                bool fresh=!Owned78(model),bought=false,entered=false,approached=false,counterOpened=false;
                var start=player;
                var forward=new Vector3(shop.front.x,0,-shop.front.y);
                var right=new Vector3(shop.across.x,0,-shop.across.y);
                var origin=data.World(aisle,1);
                var focus=origin-right+forward*2.97f;
                board18Shown=true;
                var gas=Actions.Legacy(Cmd.Forward);
                var enter=Actions.Legacy(Cmd.EnterExit);
                castHeld.Add(gas);
                for(int i=0;i<Deal310Frames;i++){
                    if(i<60&&(Vector2.Dot(player-aisle,shop.front)<.65f||i==59))castHeld.Remove(gas);
                    if(i==60){
                        approached=(player-start).sqrMagnitude>4&&near78==row;
                        if(approached)OpenDealer78(row);
                        counterOpened=DealerUp78;
                    }
                    if(i==67&&DealerUp78){
                        counter78.ProbeSubmit("buy78");
                        // Window16Close clears cleanFrame immediately; resume timeScale before frame 67 Update.
                        P1Resume();
                        bought=fresh&&Owned78(model)&&OwnModel78==model&&StreetCash==cash-cost;
                        if(bought)castTaps.Add(enter);
                    }
                    if(i==68)castTaps.Remove(enter);
                    if(i==0||i==59||i==60||i==67)
                        Debug.Log($"deal-buy f={i} lot={index}({shop.name}) pos={player.x:F1},{player.y:F1} walking={walking} near78={near78} counter={(DealerUp78?"open":counterOpened?"closed":"none")} own={OwnModel78}");
                    float pan=Mathf.SmoothStep(0,1,Mathf.Clamp01((i-46)/42f));
                    float travel=Mathf.Max(0,Vector2.Dot(player-bay,shop.front));
                    var aim=origin+right*Mathf.Lerp(-1,1.65f,pan)+forward*(walking?travel*.55f:travel);
                    focus=Vector3.Lerp(focus,aim,.18f);
                    // HoldCamera runs in LateHooks before town.Draw so frustum culling matches the rendered view.
                    HoldCamera(focus+forward*(6.8f-i*.013f)-right*(1.6f+pan*3)+Vector3.up*3.2f,focus,43);
                    yield return null;
                    entered|=board18In&&Playing55&&!walking;
                    if(entered&&!Board18Busy&&speed<8)castHeld.Add(gas);
                    else if(i>67)castHeld.Remove(gas);
                    yield return end;
                    ReadPicture(target,frames[i]);
                }
                castHeld.Clear();castTaps.Clear();board18Shown=false;
                CloseDealer78();
                ReleaseCamera();
                bool drove=entered&&!walking&&!street13Other&&OwnModel78==model&&Vector2.Dot(player-bay,shop.front)>9;
                yield return SaveTake("deal-buy",Deal310Frames,0,approached&&bought&&drove,
                    $"approach={approached} purchase={bought} entered={entered} drove={drove}");
            }

            IEnumerator Deal310Phone(){
                // Keep deal-phone independent of deal-buy by granting an owned car if needed.
                int model=OwnModel78>=0?OwnModel78:0;
                if(!Owned78(model))Grant124(model,0,0);
                yield return Stand14("deal-phone",new Vector2(-380,1560),false);
                parked=data.Snap(player+Vector2.right*650);parkFloor=null;
                summon124Ready=0;
                yield return Settle(10);
                int row=0;
                while(row<OwnCount78&&ModelAt78(row)!=model)row++;
                yield return Key14(Actions.Legacy(Cmd.Summon124));
                var face=walker.rotation;
                var chest=walker.position+Vector3.up*1.27f;
                float side=1.45f;
                var probe=chest+face*new Vector3(side,.43f,1.65f);
                if(town.InBuilding(new Vector2(probe.x,-probe.z)))side=-side;
                for(int i=0;i<Deal310Intro;i++){
                    HoldCamera(chest+face*new Vector3(side-Mathf.Sign(side)*i*.012f,.43f,1.65f),chest,36);
                    yield return null;
                    yield return end;
                    ReadPicture(target,frames[i]);
                }
                bool phone=up14&&Showing14==Screen14.Vehicles&&slab14&&slab14.gameObject.activeInHierarchy;
                if(up14&&Showing14==Screen14.Vehicles&&row<OwnCount78)Press14(row);
                bool ordered=summon124Active&&summon124Model==model;
                bool moving=false,exited=false;
                Vector2 drop=default;
                Vector3 focus=chest,offset=default;
                int n=0,after=0;
                // Keep seven seconds ending just after handoff, regardless of dispatch distance.
                for(int tick=0;ordered&&tick<2000;tick++){
                    if(Summon124Moving){
                        var c=rideCar14;
                        if(!moving){
                            // Frame the driver's door on the final street, even after a turn.
                            int last=track14.Count-1;
                            var dir=(track14.Point(last)-track14.Point(last-1)).normalized;
                            offset=new Vector3(dir.x*4+dir.y*7,3.4f,-dir.y*4+dir.x*7);
                            moving=true;
                        }
                        var at=CarPose14(c).GetPosition()+Vector3.up;
                        var aim=Vector3.Lerp(chest,at,Mathf.Lerp(.55f,1,Mathf.InverseLerp(6,15,Vector3.Distance(chest,at))));
                        focus=Vector3.Lerp(focus,aim,.23f);
                        if(stand14&&summon124Exit>0){drop=c.lane;exited=true;}
                    }
                    if(!summon124Active&&(!exited||++after>14))break;
                    if(moving){
                        HoldCamera(focus+offset*Mathf.Lerp(1.15f,.86f,Mathf.Clamp01(n/250f)),focus,47);
                        yield return null;
                        yield return end;
                        ReadPicture(target,frames[Deal310Intro+n%Deal310Tail]);
                        n++;
                    }else yield return null;
                }
                ReleaseCamera();
                bool handed=exited&&!summon124Active&&rideCar14==null&&parked==drop&&OwnModel78==model&&car.gameObject.activeSelf;
                yield return SaveTake("deal-phone",Deal310Intro+Mathf.Min(n,Deal310Tail),n<Deal310Tail?0:n%Deal310Tail,
                    phone&&ordered&&handed,$"phone={phone} ordered={ordered} handover={handed}");
            }
        }
    }
}
#endif
