#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    sealed partial class Rooms19Host
    {
        internal IEnumerator Read85(){
            for(int i=0;i<Count;i++){
                var room=Room(i);
                if(!room.Open(Valley.Hour))continue;
                for(int j=0;j<room.actions.Length;j++){
                    var a=room.actions[j];
                    if(!a.label.Contains("time passes"))continue;
                    yield return Arrive(i,0);
                    yield return StepIn(i,0);
                    if(InsideIndex!=i)yield break;
                    game.Store30TestStand(room.Map(a.x,a.y),0);
                    yield return new WaitForSecondsRealtime(1);
                    Act(j);
                    yield return new WaitForSecondsRealtime(2);
                    yield return CoopLeave();
                    yield break;
                }
            }
        }
    }

    public sealed partial class Homecoming
    {
        bool mirror85;
        int herds85;
        IEnumerator Deadline85(){
            yield return Coop16Wait(450);
            Coop16Check(false,"friends85 deadline","450 seconds");
            Coop16Done();
        }

        IEnumerator Arrival85(string name){
            yield return Coop16Until(()=>active72&&!joining72,10);
            yield return new WaitForEndOfFrame();
            int start=Time.frameCount;
            var dark=ScreenCapture.CaptureScreenshotAsTexture();
            bool captured85=dark;
            float peak=0;
            if(dark){
                for(int y=dark.height/5;y<dark.height*4/5;y+=7)
                    for(int x=dark.width/5;x<dark.width*4/5;x+=7)peak=Mathf.Max(peak,dark.GetPixel(x,y).grayscale);
                File.WriteAllBytes(Path.Combine(TestFolder,"friends85-"+name+"-black.png"),dark.EncodeToPNG());
                Destroy(dark);
            }
            Coop16Check(captured85&&active72&&black72==1&&peak<.025f,"friends85 "+name+" black",$"peak={peak:F3} frame={start}");
            yield return Coop16Until(()=>active72&&black72==0,32);
            yield return new WaitForEndOfFrame();
            float high=lens.transform.position.y;
            int open=Time.frameCount;
            ScreenCapture.CaptureScreenshot(Path.Combine(TestFolder,"friends85-"+name+"-high.png"));
            yield return Coop16Until(()=>!active72,10);
            float drop=high-lens.transform.position.y;
            Coop16Check(start<open&&open<Time.frameCount&&drop>15&&!active72,
                "friends85 "+name+" zoom",$"frames={start},{open},{Time.frameCount} drop={drop:F2}");
            use72=false;
        }

        IEnumerator Picture85(string name,Vector3 focus,Vector3 offset,bool fire=false){
            if(coop16ServerOn)yield break;
            frame78=true;aim78=focus;eye78=focus+offset;
            yield return Settle(4);
            yield return new WaitForEndOfFrame();
            var screen=lens.WorldToViewportPoint(focus);
            var image=CaptureView();
            int warm=0;
            float min=1,max=0;
            if(image){
                for(int y=image.height/4;y<image.height*3/4;y+=3)
                    for(int x=image.width/4;x<image.width*3/4;x+=3){
                        var c=image.GetPixel(x,y);
                        min=Mathf.Min(min,c.grayscale);max=Mathf.Max(max,c.grayscale);
                        if(c.r>.6f&&c.r>1.35f*c.g&&c.g>1.3f*c.b)warm++;
                    }
                File.WriteAllBytes(Path.Combine(TestFolder,"friends85-"+name+".png"),image.EncodeToPNG());
                Destroy(image);
            }
            frame78=false;
            Coop16Check(screen.z>0&&Mathf.Abs(screen.x-.5f)<.12f&&Mathf.Abs(screen.y-.5f)<.15f&&
                max-min>.05f&&(!fire||warm>2),"friends85 "+name,
                $"screen={screen:F2} contrast={max-min:F2} warm={warm} frame={Time.frameCount}");
        }

        IEnumerator FriendsProbe85(){
            coop29Part=7;
            bool second=coop16Client&&(coop16Duo==0?Coop16Me==1:coop16Duo==2);
            if(Coop29Host)Valley.RequestHour(11,true);
            if(!coop16ServerOn){
                yield return PreparePlace31(Delivery78,"friends85");
                Place(Delivery78+Vector2.down*24+Vector2.right*Coop16Me*3,0);
                walking=true;Store30TestStand(Desk78+Vector2.down*2+Vector2.right*Coop16Me,Mathf.PI);
            }
            yield return Coop16Until(()=>DealerOpen78&&(coop16ServerOn||site78),15);
            yield return Coop16Wait(1);
            yield return Coop16Stage(233,85);
            bool first85=!coop16ServerOn&&(coop16Duo>0?coop16Duo==1:!coop16Client);
            for(int pass=0;pass<2;pass++){
                bool act=pass==0?first85:second;
                int color=pass==0?4:1;
                int before=coop16ServerOn?0:StreetCash;
                if(act){
                    mirror85=true;
                    Store30TestCash(Prices78[0]+20);
                    OpenDealer78(0);
                    if(DealerUp78){finish78=color-1;Deal78(true);}
                }
                yield return Coop16Until(()=>stockPaint78[0]==color,6);
                Coop16Check(coop16Waited,"friends85 display","paint="+stockPaint78[0]+" expected="+color);
                if(!coop16ServerOn){
                    Coop16Check(act?Owned78(0)&&StreetCash==20:StreetCash==before,
                        "friends85 purchase stays personal",$"pass={pass} cash={StreetCash} owned={Owned78(0)}");
                    if(!act){
                        int source=pass==0?(coop16Duo>0?1:0):(coop16Duo>0?2:1);
                        var other=coop16Guests[source];
                        yield return Coop16Until(()=>other.double85!=null&&other.double85.body.gameObject.activeSelf,4);
                        if(coop16Waited){
                            var body=other.double85.body;
                            var facing=Vector3.Dot(body.forward,Vector3.right);
                            var gap=(Move10Map(body.position)-DealerPin78).magnitude;
                            Coop16Check(facing>.98f&&gap<.15f,"friends85 echo facing",$"dot={facing:F2} gap={gap:F2}");
                            yield return Picture85("echo"+pass,body.position+Vector3.up,new Vector3(3,0,1));
                        }else Coop16Check(false,"friends85 echo visible","pass="+pass);
                    }
                }
                if(!coop16ServerOn&&site78){
                    var left=show78[0].position;var right=show78[1].position;
                    yield return Picture85("stock"+pass,(left+right)*.5f+Vector3.up*.8f,new Vector3(0,.95f,4.75f));
                    var a=lens.WorldToViewportPoint(left);var b=lens.WorldToViewportPoint(right);
                    Coop16Check(a.z>0&&b.z>0&&Mathf.Min(a.x,b.x)>.01f&&Mathf.Max(a.x,b.x)<.99f&&
                        Mathf.Abs(a.x-b.x)>.25f,"friends85 two cars",$"x={a.x:F2},{b.x:F2}");
                }
                yield return Coop16Stage(234+pass,20);
                mirror85=false;
            }
            if(!coop16ServerOn)Store30TestStand(DealerPin78+Vector2.down*18,0);
            if(coop16Client&&guide85!=Coop16Me)
                Coop16Check(herds85>0,"friends85 shared routes",$"guide={guide85} groups={herds85}");
            yield return Coop16Stage(236,15);
            var car85=DisplayTarget78(2);
            var focus=car85.at+Vector3.up;
            var view=new Vector3(4,1.5f,5);
            int blasts=wreck31Blasts;
            if(Coop29Host)Wreck31Apply(car85,Wreck31Damage.Zone.Front,0,.81f,-1);
            yield return Coop16Until(()=>Wreck31At(car85.key)?.Burning==true,4);
            double start=Coop16Now;
            Coop16Check(coop16Waited&&Wreck31At(car85.key).fire>13,"friends85 immediate fire","remaining="+Wreck31At(car85.key)?.fire);
            yield return Picture85("fire",focus,view,true);
            yield return Coop16Stage(237,8);
            if(second){
                // Closing before the other players finish stage 237 can hide the entire absence.
                yield return Coop16Until(()=>coop16PeerStage>=coop29Part*256+238,5);
                Coop16Check(coop16Waited,"friends85 ready to watch departure");
                Coop16Stop();
                // A stale local record cannot resurrect damage already cleared by the host.
                Wreck31Get(new Wreck31Car(DamageKey78(0,1),default,Quaternion.identity)).damage.engine=.5f;coop16PeerStage=-1;
                yield return Coop16Wait(2);
                yield return Coop29Connect();
            }else{
                float watching=Valley.Time;
                Coop16Reached(238);
                yield return Coop16Until(()=>!Coop29Connected(),5);
                Coop16Check(coop16Waited,"friends85 left mid-fire","t="+(Valley.Time-watching));
            }
            yield return Coop16Until(()=>Coop29Connected()&&Wreck31At(car85.key)?.Burning==true&&stockPaint78[0]==1,9);
            float remaining=Wreck31At(car85.key)?.fire??0;
            Coop16Check(coop16Waited&&remaining>0&&remaining<15,"friends85 live join",$"remaining={remaining:F2} paint={stockPaint78[0]}");
            if(second){
                Coop16Check(GarageDamage85(1)==null,"friends85 repaired garage on rejoin","mask="+cleared85);
                Coop16Check(Mathf.Abs((float)(Coop16Now-start)+remaining-15)<1,
                    "friends85 fuse survives rejoin",$"remaining={remaining:F2}");
                walking=true;Store30TestStand(DealerPin78+Vector2.down*18,0);
                yield return Picture85("join",focus,view,true);
            }
            yield return Coop16Until(()=>Wreck31At(car85.key)?.exploded==true,20);
            float elapsed=(float)(Coop16Now-start);
            Coop16Check(coop16Waited&&Mathf.Abs(elapsed-15)<1&&wreck31Blasts==blasts+1,
                "friends85 one explosion",$"seconds={elapsed:F2} blasts={wreck31Blasts-blasts}");
            yield return Picture85("blast",focus,view);
            yield return Coop16Stage(239,25);
            for(int i=0;i<2;i++){
                float before=Valley.Hour;
                yield return Coop16Stage(240+2*i,25);
                if((i==0?first85:second)&&Rooms19Host.Live)yield return Rooms19Host.Live.Read85();
                yield return Coop16Until(()=>Valley.Hour-before>.8f,16);
                Coop16Check(coop16Waited&&Valley.Hour-before<1.7f,"friends85 study",$"pass={i} hours={Valley.Hour-before:F2}");
                yield return Coop16Stage(241+2*i,50);
            }
            if(!coop16ServerOn){
                var stop=bus30Calls[2];
                Teleport(stop.wait+stop.forward*32,Heading(stop.forward));Missions13StepOut();
                Store30TestStand(stop.wait+stop.forward*.95f,Heading(-Right22(stop.forward)));
            }
            yield return Coop16Stage(244,25);
            float nearest85=float.PositiveInfinity;
            int seen85=-1,open85=-1;
            bool WatchBus85(bool done){
                foreach(var bus in traffic){
                    if(bus.manners22.job!=Job22.Bus)continue;
                    float distance=(bus.lane-bus30Calls[2].point).sqrMagnitude;
                    if(distance<nearest85){nearest85=distance;seen85=bus.uid&65535;}
                    if(distance<=121&&Bus30Open(bus))open85=bus.uid&65535;
                }
                return done;
            }
            if(second){
                StreetWallet.RestoreCash(4);
                yield return Coop16Until(()=>WatchBus85(bus30Door!=null),50);
                bool asked=bus30Door!=null&&Bus30Board();
                Coop16Check(asked,"friends85 bus door",$"seen={seen85} nearest={Mathf.Sqrt(nearest85):F2} open={open85} eligible={Bus30CanBoard}");
                yield return Coop16Until(()=>bus30Seat!=null&&bus30Seat.speed>2,18);
                Coop16Check(coop16Waited&&StreetCash==3,"friends85 ride",$"uid={bus30Seat?.uid} cash={StreetCash}");
                if(coop16Waited)yield return Bus30Skip();
                Coop16Check(!aboard14&&StreetCash==3&&(player-bus30Calls[3].wait).sqrMagnitude<9,
                    "friends85 skip",$"cash={StreetCash} distance={(player-bus30Calls[3].wait).magnitude:F2}");
            }else{
                int id=coop16ServerOn||coop16Duo>0?2:1;
                yield return Coop16Until(()=>WatchBus85(coop16Guests[id].bus30Ride>=0),55);
                int uid=coop16Guests[id].bus30Ride;
                Debug.Log($"PROBE INFO friends85 bus seen={seen85} nearest={Mathf.Sqrt(nearest85):F2} open={open85} rider={uid}");
                float boarded=Valley.Time;string held="";
                bool Leaves85(){
                    // What keeps the bus at its stop, once a second.
                    var bus=Bus30Find(uid);
                    if(bus==null||bus.speed>2||held.Length>600)return true;
                    int second=(int)(Valley.Time-boarded);
                    if(!held.Contains($"[{second} ")){
                        int round=0;foreach(var o in traffic)if(o.crash8Past==bus.uid)round=o.uid;
                        held+=$"[{second} {bus.manners22.move} dwell={bus.manners22.dwell:F1} delay={bus.manners22.delay:F1} speed={bus.speed:F1} {bus.waitReason62} {bus.waitUid62} round={round}]";
                    }
                    return false;
                }
                yield return Coop16Until(Leaves85,30);
                Debug.Log($"PROBE INFO friends85 bus left after {Valley.Time-boarded:F1} s {(Valley.Time-boarded>14?held:"")}");
                yield return Coop16Until(()=>coop16Guests[id].bus30Ride<0&&(coop16Guests[id].map-bus30Calls[3].wait).sqrMagnitude<16,22);
                Coop16Check(coop16Waited&&uid>=0&&(!Coop29Host||Bus30Find(uid)!=null),"friends85 rider off, bus stays","uid="+uid);
            }
            yield return Coop16Stage(245,45);
            if(second){
                for(int i=0;i<Shops15Places.All.Length;i++){
                    var place=Shops15Places.All[i];
                    if(place.kind!=Shops15Places.Home)continue;
                    Teleport(place.door+Vector2.down*8,0);Missions13StepOut();
                    Store30TestStand(place.door,0);yield return Coop16Wait(1);
                    Sleep85(0,i,18);break;
                }
            }
            yield return Coop16Until(()=>Mathf.Abs(Valley.Hour-18)<.3f,10);
            Coop16Check(coop16Waited,"friends85 guest sleep","hour="+Valley.Hour);

            yield return Coop16Stage(246,20);
            if(second){
                use72=true;Street13Begin(1);
                yield return Arrival85("respawn");
            }
            yield return Coop16Stage(247,65);
            if(Coop29Host){
                yield return Coop16Wait(.3f);
                missions13HotStars=true;missions13HotGuest=1;coop16Guests[1].stars=3;
                if(coop16ServerOn)Coop16ServerShutdown();else Coop16Stop();
                if(!coop16ServerOn)Coop16Check(StreetStars>=3,"friends85 chase handoff","stars="+StreetStars);
            }else yield return Coop16Until(()=>!coop16On,12);
            Coop16Check(!coop16On,"friends85 session closed","faults="+coop29Faults);
            Application.logMessageReceived-=Coop29Log;
            Coop16Check(coop29Faults==0,"friends85 clean run","faults="+coop29Faults);
            Coop16Done();
        }
    }
}
#endif
