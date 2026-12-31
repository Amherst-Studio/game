#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using A13=Amherst.Activities;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int cine132Failures;
        void Cine132Check(bool ok,string label){
            if(!ok)cine132Failures++;
            Debug.Log("PROBE "+(ok?"PASS ":"FAIL ")+"cine132 "+label);
        }

        void Cine136MissionProbe(){
            var original=missions13;
            var seen=cine132Seen;
            int day=cine132Day,stamp=coop16MissionStamp;
            bool heard=coop16MissionHeard;
            var peer=coop16Guests[1];
            try{
                var engine=missions13=new A13.Engine(missions13Book,1);
                int job=missions13Book.Find("gameday"),key=2*Cine132Find("gameday");
                Missions13Unlock(job);
                Require(engine.Start(job),"gameday start");
                int walk=Array.FindIndex(engine.Now.Steps,s=>s.Id=="walk");
                Require(walk>0,"gameday walk");
                var start=new A13.Event{Kind=A13.EventKind.Goal,B=job+1,C=100,Heading=3,Seconds=4};
                var advance=new A13.Event{Kind=A13.EventKind.Goal,A=walk};
                cine132Seen=null;
                Cine132Event(start);
                bool queued=cine132Row>=0;
                engine.TestEnter(walk);
                Cine132Event(advance);
                Cine132Check(queued&&cine132Row<0,"05 first approach on walk has no opening");

                engine.TestEnter(0);
                Cine132Event(start);
                cine132Body=new Missions13Body();cine132Own=false;
                engine.TestEnter(walk);
                Cine132Event(advance);
                float left=engine.TimeLeft,bonus=engine.Seconds;
                engine.Step(Cine136MissionDelta(.2f));
                Cine132Check(left>0&&engine.TimeLeft==left&&engine.Seconds==bonus,"05 solo walk and bonus held");
                coop16On=true;
                engine.Step(Cine136MissionDelta(.2f));
                Cine132Check(engine.TimeLeft<left&&engine.Seconds>bonus,"05 shared clocks advance");
                Cine132Stop();

                engine.TestEnter(0);
                coop16Client=true;
                coop16MissionHeard=true;coop16MissionStamp=99;cine136SnapshotAt=Coop16Now;
                Cine132Event(start);cine132Wait=2;
                Cine132Check(!Cine136OpeningReady()&&cine132Row>=0,"05 same job from older snapshot waits");
                coop16MissionStamp=101;
                Cine132Check(Cine136OpeningReady(),"05 fresh matching snapshot admits opening");
                engine.TestEnter(walk);
                Cine132Check(!Cine136OpeningReady()&&cine132Row<0,"05 advanced snapshot retires opening");
                coop16MissionHeard=false;
                Cine132Event(start);cine132Wait=6;
                Cine132Check(!Cine136OpeningReady()&&cine132Row<0,"05 missing snapshot expires");
                Cine132Event(start);
                Cine132Event(new A13.Event{Kind=A13.EventKind.Quit});
                Cine132Check(cine132Row<0&&cine132RemoteUntil==0,"05 quit before snapshot");
                Cine132Event(start);
                Cine132Event(new A13.Event{Kind=A13.EventKind.Done,A=job,Heading=3,X=player.x,Y=player.y});
                Cine132Check(cine132Row>=0&&cine132End&&cine136StartStamp<0,"05 finish replaces pending opening");
                Cine132Stop();

                engine.TestEnter(0);
                coop16Client=false;
                var guest=coop16Guests[1]=new Coop16Guest{here=true,heard=true,flags=F16Safe,last=Coop16Now};
                var actor=new Missions13Actor();
                Cine132Event(start);
                bool Protected()=>Cine132Brake(Vector2.down,Vector2.up,5)&&Cine132ProtectedCast(actor);
                bool Clear()=>!Cine132Brake(Vector2.down,Vector2.up,5)&&!Cine132ProtectedCast(actor);
                Cine132Check(Protected(),"06 nearby crew during presentation");
                cine132Crew|=4;
                Cine132Check((cine136RemoteCrew&4)==0,"06 later drivers stay outside opening crew");
                guest.last-=2;
                Cine132Check(Clear(),"06 stale pose releases traffic and cast");
                guest.last=Coop16Now;guest.map=Vector2.right*61;
                Cine132Check(!Cine132Remote(1),"06 distant safe pose");
                guest.map=default;
                cine132RemoteUntil-=18;
                Cine132Check(Clear(),"06 map after presentation releases traffic and cast");
                Cine132Event(start);Cine132Event(advance);
                Cine132Check(Clear(),"06 objective change clears remote window");

                foreach(int hostDay in new[]{4,9}){
                    cine132Day=4;cine132Seen=new int[2*Cine132Book.Length];
                    cine132Seen[key]=4;cine132Seen[key+1]=3;
                    var store=new Valley.Store();
                    MissionsSave(store);
                    coop16Client=true;Cine136Visit(true);
                    start.Seconds=hostDay;Cine132Event(start);
                    Cine132Check(cine132Seen==null&&cine132Row>=0&&cine132Day==hostDay,"09 independent guest day "+hostDay);
                    cine132Seen=new int[2*Cine132Book.Length];
                    cine132Seen[key]=cine132Seen[key+1]=hostDay;
                    MissionsSave(store);
                    Cine132Stop();coop16Client=false;Cine136Visit(false);
                    Cine132Check(cine132Day==4&&cine132Seen[key]==4&&cine132Seen[key+1]==3,"09 solo stamps restored");
                    Cine132Store(store,false);
                    Cine132Check(cine132Seen[key]==4&&cine132Seen[key+1]==3,"09 solo stamps survive reload");
                }
            }finally{
                Cine132Stop();Cine136Visit(false);
                coop16On=coop16Client=false;coop16Guests[1]=peer;
                coop16MissionHeard=heard;coop16MissionStamp=stamp;
                cine132Crew=0;cine132RemoteUntil=0;
                missions13=original;cine132Seen=seen;cine132Day=day;
            }
        }

        // Visit both marks without completing jobs, paying the player or changing the clock.
        IEnumerator Cine132Probe(){
            Require(missions13!=null,"cine132 mission book missing");
            string[] args=Environment.GetCommandLineArgs();
            int option=Array.IndexOf(args,"-cine132Only");
            string only=option>=0&&option+1<args.Length?args[option+1]:null;
            string folder=Path.Combine(TestFolder,"cine132");
            Directory.CreateDirectory(folder);
            page=0;
            Cine136MissionProbe();
            Array.Fill(missions13.Offered,true);
            missions13.Still(3600);
            int pictures=0,scenes=0;
            foreach(var activity in missions13Book.Activities)
                Cine132Check(Cine132Find(activity.Id)>=0,activity.Id+" in shot table");
            for(int i=0;i<Cine132Book.Length;i++){
                var row=Cine132Book[i];
                if(only!=null&&only!=row.id)continue;
                int job=missions13Book.Find(row.id);
                var a=job<0?null:missions13Book.Activities[job];
                if(a==null&&row.id!="cvs"){Cine132Check(false,row.id+" missing");continue;}
                for(int phase=0;phase<2;phase++){
                    bool end=phase==1;
                    string name=row.id+(end?"-end":"-open");
                    var at=CandidoSpot;
                    if(a!=null){
                        int place=missions13Book.FindPlace(end?row.finish:row.start);
                        if(place<0){Cine132Check(false,name+" place");continue;}
                        at=Missions13Kerb(missions13Book.Places[place]);
                    }
                    Cine132Stop();StopTalk32();
                    introShotVisited=true;introShotSite=at;
                    missions13Offer=missions13Later=-1;
                    missions13SaidLeft=0;
                    Place(at,0);
                    yield return Settle(6);
                    bool placed=false;
                    for(int take=0;take<8&&!placed;take++){
                        var look=WorldData.Direction(take*Mathf.PI/4);
                        var stand=at-look*2.15f;
                        if(!Missions13Free(stand)||ParkedAt(stand,.4f))continue;
                        Place(stand,WorldData.Heading(look));
                        ParkAside(stand-look*14,look);
                        walking=true;SetView33(0);Pose(1);
                        yield return Settle(5);
                        if(cine132Seen!=null)cine132Seen[2*i+phase]=0;
                        Cine132Queue(i,end,at);
                        yield return null;
                        placed=Cine132Active;
                        if(!placed)Cine132Stop();
                    }
                    if(!placed){Cine132Check(false,name+" no clear pair");continue;}
                    scenes++;
                    yield return new WaitForEndOfFrame();
                    Cine132Check(cine134CutFrame!=Time.frameCount&&
                        Hud.GameOpacity36==0&&Hud.VisibleLayers36(out _,"","")=="caption36",name+" first frame");
                    if(a==null){
                        Missions13Said(cine132Who,end?Cine132CandidoEnd:Cine132CandidoHello,5);
                    }else if(end||row.step){
                        var line=end?a.Ending[0]:a.Steps[0].Lines[0];
                        string text=a.Texts[line.Text];
                        foreach(var pick in a.Picks)
                            for(int n=0;n<pick.Count;n++)
                                text=text.Replace("{"+pick.Id+"."+(n+1)+"}",missions13Book.Places[pick.From[n]].Label);
                        Missions13Said(cine132Who,text,A13.Engine.Reading(text));
                    }
                    for(int n=0;n<150&&Cine132Active&&
                        (blendTime278<easeTalk32||Vector3.Distance(lastTalk32.eye,cine132Shots[0].view.eye)>.01f);n++)
                        yield return null;
                    var saved=parked;
                    int weapon=arms29Held,count=cine132Count;
                    float health=street13Health;
                    Street13Hurt(1);
                    Cine132Check(street13Health==health&&!GameOwnsInput&&cine132Length>=5&&cine132Length<=12,name+" protection and duration");
                    for(int cut=0;cut<count;cut++){
                        if(!Cine132Active)break;
                        float fraction=cut==0?.16f:cut==count-1?1-1/cine132Length:cine132End?.52f:.38f;
                        cine132Time=fraction*cine132Length;
                        yield return null;
                        yield return new WaitForEndOfFrame();
                        if(!Cine132Active||cine132Cut!=cut){Cine132Check(false,name+" missed cut "+cut);break;}
                        Cine132Check(Hud.GameOpacity36==0&&(cut==0||
                            Time.frameCount==cine134CutFrame),name+" HUD and cut "+cut);
                        var uv=lens.WorldToViewportPoint(EyesTalk32(cine132Body.rig));
                        string file=name+"-"+cut+"-"+cine132Shots[cut].angle+".png";
                        Cine132Check(uv.z>0&&uv.x>.04f&&uv.x<.96f&&uv.y>.09f&&uv.y<.91f&&
                            Cine132Clear(new ViewTalk32(lens),cine132Shots[cut].angle),file+" sight and framing");
                        var image=CaptureView();
                        if(!image){Cine132Check(false,file+" no image");continue;}
                        try{File.WriteAllBytes(Path.Combine(folder,file),image.EncodeToPNG());pictures++;}
                        finally{Destroy(image);}
                    }
                    if(scenes<=2&&Cine132Active){
                        cine132Time=cine132Length-2;
                        yield return Cine132SkipProbe(end);
                    }
                    Cine132Stop();
                    Cine132Queue(i,end,at);
                    Cine132Check(cine132Row<0&&!shotCamera&&weapon==arms29Held&&saved==parked,name+" repeat and release");
                    yield return null;
                }
            }
            Cine132Check(scenes==(only==null?Cine132Book.Length*2:2)&&pictures>=2*scenes,"coverage");
            yield return Cine351StripProbe(only);
            Debug.Log($"AMHERST cine132 done scenes={scenes} pictures={pictures} failures={cine132Failures} folder={folder}");
        }
        readonly int[] cine351Kept=new int[3];
        bool Cine351Kept(int id)=>id!=0&&System.Array.IndexOf(cine351Kept,id)>=0;
        IEnumerator Cine351StripProbe(string only){
            if(!folkReady){Cine132Check(false,"wide351 folk not ready");yield break;}
            string[] candidates=only!=null?new[]{only,"leaves","overdue","slice"}:new[]{"leaves","overdue","slice","gourd"};
            bool ClearWalkLine(Vector2 a,Vector2 b){
                var d=b-a;float len=d.magnitude;
                if(len<.5f)return false;
                int steps=Mathf.CeilToInt(len/.35f);
                var prev=a;
                for(int k=0;k<=steps;k++){
                    var p=Vector2.Lerp(a,b,k/(float)steps);
                    if(folkWalks.Kind(p)==FolkWalks.None||ParkedAt(p,.35f)||town.Blocked(p,.25f))return false;
                    if(k>0&&FolkBumps(prev,p))return false;
                    prev=p;
                }
                return true;
            }
            // Both lines count, to the speaker and to the player. A walker needs room to come up to either.
            float Away(Vector2 p){
                float near=float.MaxValue;
                for(int z=0;z<cine351Count;z++)near=Mathf.Min(near,Cine351ZoneDist2(in cine351Zones[z],p,out _));
                return Mathf.Sqrt(near);
            }
            bool readyWide=false;
            int wideCut=-1;
            float wideFraction=.16f,farHeading=0;
            Vector2 leftAt=default,rightAt=default,farAt=default;
            for(int c=0;c<candidates.Length&&!readyWide;c++){
                int rowIdx=Cine132Find(candidates[c]);
                if(rowIdx<0)continue;
                var row=Cine132Book[rowIdx];
                int job=missions13Book.Find(row.id);
                var a=job<0?null:missions13Book.Activities[job];
                var at=CandidoSpot;
                if(a!=null){
                    int place=missions13Book.FindPlace(row.start);
                    if(place<0)continue;
                    at=Missions13Kerb(missions13Book.Places[place]);
                }
                Cine132Stop();StopTalk32();
                introShotVisited=true;introShotSite=at;
                missions13Offer=missions13Later=-1;missions13SaidLeft=0;
                Place(at,0);
                yield return Settle(6);
                for(int take=0;take<8&&!readyWide;take++){
                    var look=WorldData.Direction(take*Mathf.PI/4);
                    var stand=at-look*2.15f;
                    if(!Missions13Free(stand)||ParkedAt(stand,.4f))continue;
                    Place(stand,WorldData.Heading(look));
                    ParkAside(stand-look*14,look);
                    walking=true;SetView33(0);Pose(1);
                    yield return Settle(5);
                    if(cine132Seen!=null)cine132Seen[2*rowIdx]=0;
                    Cine132Queue(rowIdx,false,at);
                    yield return null;
                    if(!Cine132Active){Cine132Stop();continue;}
                    wideCut=-1;
                    for(int k=0;k<cine132Count;k++)if(cine132Shots[k].angle==Cine132Angle.Wide){wideCut=k;break;}
                    if(wideCut<0){Cine132Stop();continue;}
                    wideFraction=wideCut==0?.16f:wideCut==cine132Count-1?1-1/cine132Length:.38f;
                    for(int n=0;n<150&&Cine132Active&&(cine132Cut!=wideCut||blendTime278<easeTalk32||
                        Vector3.Distance(lastTalk32.eye,cine132Shots[wideCut].view.eye)>.01f);n++){
                        cine132Time=wideFraction*cine132Length;
                        yield return null;
                    }
                    yield return null;
                    if(!Cine132Active||cine132Cut!=wideCut||cine351Count==0){Cine132Stop();continue;}
                    Vector2 eyeMap=Move10Map(cine132Shots[wideCut].view.eye),faceMap=Move10Map(cine132Face);
                    var seg=faceMap-eyeMap;
                    if(seg.sqrMagnitude<1){Cine132Stop();continue;}
                    var segDir=seg.normalized;
                    var perp=new Vector2(-segDir.y,segDir.x);
                    float perpYaw=WorldData.Heading(perp);
                    bool foundCross=false;
                    foreach(float u in new[]{.5f,.35f,.65f,.25f,.75f}){
                        var mid=Vector2.Lerp(eyeMap,faceMap,u);
                        foreach(float ang in new[]{0f,.32f,-.32f}){
                            var dir=WorldData.Direction(perpYaw+ang);
                            foreach(float span in new[]{3f,3.6f,2.6f,4.2f,4.8f}){
                                var pA=mid-dir*span;var pB=mid+dir*span;
                                if(Away(pA)<1.9f||Away(pB)<1.9f||!ClearWalkLine(pA,pB))continue;
                                leftAt=pA;rightAt=pB;foundCross=true;break;
                            }
                            if(foundCross)break;
                        }
                        if(foundCross)break;
                    }
                    bool foundFar=false;
                    if(foundCross){
                        var origin=(eyeMap+faceMap)*.5f;
                        foreach(float radius in new[]{31f,34f,38f,42f}){
                            for(int k=0;k<32&&!foundFar;k++){
                                var p=origin+WorldData.Direction(k*Mathf.PI/16)*radius;
                                if((p-eyeMap).sqrMagnitude<30*30||(p-faceMap).sqrMagnitude<30*30||(p-player).sqrMagnitude<30*30)continue;
                                if(folkWalks.Kind(p)==FolkWalks.None)continue;
                                for(int b=0;b<16;b++){
                                    float bear=b*Mathf.PI/8;
                                    var end=p+WorldData.Direction(bear)*10f;
                                    if((end-origin).sqrMagnitude<30*30||!ClearWalkLine(p,end))continue;
                                    farAt=p;farHeading=bear;foundFar=true;break;
                                }
                            }
                            if(foundFar)break;
                        }
                    }
                    if(foundCross&&foundFar)readyWide=true;
                    else Cine132Stop();
                }
            }
            if(!readyWide){Cine132Check(false,"wide351 setup clear wide shot");Cine132Stop();yield break;}
            Debug.Log($"AMHERST wide351 start {Away(leftAt):F2} and {Away(rightAt):F2} m from the line");
            // Clear nearby ambient walkers so test walkers are blocked only by the conversation strip.
            var farEnd=farAt+WorldData.Direction(farHeading)*10f;
            int freed=0;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.pinned||Factions28Member(f))continue;
                bool nearTest=Cine351PointSeg2(f.map,leftAt,rightAt,out _)<16||
                    Cine351PointSeg2(f.map,farAt,farEnd,out _)<16;
                if(nearTest){FolkRemove(i);freed++;}
            }
            for(int i=0;i<folks.Length&&folkAlive>Mathf.Max(0,folkTarget-4)&&freed<4;i++){
                var f=folks[i];
                if(!f.alive||f.pinned||Factions28Member(f)||(f.map-player).sqrMagnitude<45*45)continue;
                FolkRemove(i);freed++;
            }
            int slotA=FolkSlot();
            var wA=slotA>=0?FolkMake(slotA,leftAt,WorldData.Heading(rightAt-leftAt)):null;
            int slotB=FolkSlot();
            var wB=slotB>=0?FolkMake(slotB,rightAt,WorldData.Heading(leftAt-rightAt)):null;
            int slotFar=FolkSlot();
            var wFar=slotFar>=0?FolkMake(slotFar,farAt,farHeading):null;
            if(wA==null||wB==null||wFar==null){
                if(slotA>=0&&folks[slotA].alive)FolkRemove(slotA);
                if(slotB>=0&&folks[slotB].alive)FolkRemove(slotB);
                if(slotFar>=0&&folks[slotFar].alive)FolkRemove(slotFar);
                Cine132Check(false,"wide351 spawn walkers");Cine132Stop();yield break;
            }
            wA.jogger=wB.jogger=wFar.jogger=false;
            wA.speed=wB.speed=1.4f;wFar.speed=1.35f;
            wA.state=wB.state=wFar.state=FolkState.Walking;
            wA.act=wB.act=wFar.act=Doing.None;
            wA.lead=wB.lead=wFar.lead=wA.partner=wB.partner=wFar.partner=-1;
            wA.pace=wB.pace=wFar.pace=1;
            // The crowd retires people nobody sees. These three have to stay for the test.
            cine351Kept[0]=wA.id;cine351Kept[1]=wB.id;cine351Kept[2]=wFar.id;
            int idA=wA.id,idB=wB.id,idFar=wFar.id;
            float headA=WorldData.Heading(rightAt-leftAt),headB=WorldData.Heading(leftAt-rightAt);
            bool stripClear=true,farNeverStopped=true;
            float elapsed=0,farMoved=0;
            Vector2 farPrev=wFar.map;
            while(elapsed<6f&&Cine132Active){
                cine132Time=wideFraction*cine132Length;
                if(!wA.alive||wA.id!=idA||!wB.alive||wB.id!=idB||!wFar.alive||wFar.id!=idFar){
                    Debug.Log($"AMHERST wide351 lost a walker after {elapsed:F2} s: left {wA.alive&&wA.id==idA} right {wB.alive&&wB.id==idB} far {wFar.alive&&wFar.id==idFar}");
                    stripClear=false;farNeverStopped=false;break;
                }
                wA.want=headA;wA.think=.5f;
                wB.want=headB;wB.think=.5f;
                wFar.want=farHeading;wFar.think=.5f;
                yield return null;
                elapsed+=Valley.Dt;
                if((Cine351Inside(wA.map)||Cine351Inside(wB.map))&&stripClear){
                    stripClear=false;
                    Debug.Log($"AMHERST wide351 inside after {elapsed:F2} s: left {Cine351Inside(wA.map)} wait {wA.cine132Wait} pace {wA.pace:F2}, right {Cine351Inside(wB.map)} wait {wB.cine132Wait} pace {wB.pace:F2}, zones {cine351Count}");
                }
                farMoved+=Vector2.Distance(wFar.map,farPrev);
                farPrev=wFar.map;
                if(elapsed>.3f&&(wFar.cine132Wait||wFar.pace<.3f)&&farNeverStopped){
                    farNeverStopped=false;
                    Debug.Log($"AMHERST wide351 far walker after {elapsed:F2} s: wait {wFar.cine132Wait} pace {wFar.pace:F2} state {wFar.state}");
                }
            }
            Vector2 stopA=wA.map,stopB=wB.map;
            // Fear, injuries and a half-crossed road come before the picture. The distant walker is done and plays these parts.
            var across=(rightAt-leftAt).normalized;
            bool fled=false,left351=false,crossed=false;
            float ran=0,walked=0,keptPace=0;
            if(Cine132Active&&wFar.alive&&wFar.id==idFar){
                wFar.map=leftAt;wFar.heading=headA;wFar.state=FolkState.Walking;
                wFar.fleeWay=across;wFar.fleeWait=0;wFar.flee=2;
                for(float t=0;t<1.7f&&Cine132Active;t+=Valley.Dt){cine132Time=wideFraction*cine132Length;yield return null;}
                ran=Vector2.Dot(wFar.map-leftAt,across);fled=ran>4;
                wFar.flee=0;wFar.gawk=0;
                var edge=leftAt;
                for(int k=0;k<600&&!Cine351Inside(edge+across*.01f);k++)edge+=across*.01f;
                wFar.map=edge;
                for(int k=0;k<10;k++)Rag10Walk(wFar,across,.05f,false);
                walked=(wFar.map-edge).magnitude;left351=walked>.45f;
                bool waited=wA.cine132Wait;int lead=wFar.lead,leadId=wFar.leadId;
                wA.cine132Wait=true;wFar.map=stopA-across*2;wFar.lead=slotA;wFar.leadId=wA.id;
                wFar.state=FolkState.Crossing;wFar.goal=stopA;
                float nudge=0;
                crossed=StreetFollow(wFar,ref keptPace,ref nudge,.05f)&&wFar.state==FolkState.Crossing&&keptPace>1;
                wA.cine132Wait=waited;wFar.lead=lead;wFar.leadId=leadId;wFar.state=FolkState.Walking;
                wFar.map=farAt;
            }
            Debug.Log($"AMHERST wide351 exceptions: fled {ran:F2} m, left the road {walked:F2} m, kept crossing at {keptPace:F2}");
            Cine132Check(fled,"wide351 a fleeing walker runs through");
            Cine132Check(left351,"wide351 an injured walker gets out of the road");
            Cine132Check(crossed,"wide351 a companion finishes crossing");
            Cine132Stop();
            bool movedA=false,movedB=false;
            float after=0;
            while(after<4f&&(!movedA||!movedB)){
                if(wA.alive&&wA.id==idA){wA.want=headA;wA.think=.5f;}
                if(wB.alive&&wB.id==idB){wB.want=headB;wB.think=.5f;}
                yield return null;
                after+=Valley.Dt;
                if(wA.alive&&wA.id==idA&&!wA.cine132Wait&&(wA.map-stopA).sqrMagnitude>.25f&&wA.pace>.3f)movedA=true;
                if(wB.alive&&wB.id==idB&&!wB.cine132Wait&&(wB.map-stopB).sqrMagnitude>.25f&&wB.pace>.3f)movedB=true;
            }
            // Standing still would keep the way clear as well: both have to come up to it first.
            Debug.Log($"AMHERST wide351 walked {(stopA-leftAt).magnitude:F2} and {(stopB-rightAt).magnitude:F2} m of {(rightAt-leftAt).magnitude:F2} m before they waited, far {farMoved:F2} m");
            Cine132Check((stopA-leftAt).magnitude>.4f&&(stopB-rightAt).magnitude>.4f,"wide351 both walkers come up to the line");
            Cine132Check(elapsed>=6f&&stripClear,"wide351 strip clear for 6s");
            Cine132Check(movedA&&movedB,"wide351 both walkers resume within 4s");
            Cine132Check(farNeverStopped&&farMoved>4f,"wide351 walker 30m away never stops");
            System.Array.Clear(cine351Kept,0,3);
            if(wA.alive&&wA.id==idA)FolkRemove(slotA);
            if(wB.alive&&wB.id==idB)FolkRemove(slotB);
            if(wFar.alive&&wFar.id==idFar)FolkRemove(slotFar);
        }
        IEnumerator Cine132SkipProbe(bool pad){
            InputDevice device=pad?InputSystem.AddDevice<Gamepad>():InputSystem.AddDevice<Keyboard>();
            try{
                void Press(bool down){
                    if(pad)InputSystem.QueueStateEvent(device,down?new GamepadState(GamepadButton.East):new GamepadState());
                    else InputSystem.QueueStateEvent(device,down?new KeyboardState(Actions.Legacy(Cmd.Phone)):new KeyboardState());
                }
                Press(true);yield return null;
                Press(false);yield return null;
                Cine132Check(Cine132Active&&cine132Held==0,device.layout+" tap resets the ring");
                Press(true);yield return new WaitForSecondsRealtime(.95f);
                Cine132Check(!Cine132Active&&page==0&&!up14,device.layout+" local hold ends the scene");
                // The view glides back to the game camera instead of cutting.
                for(float t=0;t<easeTalk32+.5f&&shotCamera;t+=Time.unscaledDeltaTime)yield return null;
                Cine132Check(!Cine132Active&&!shotCamera&&page==0&&!up14,device.layout+" local hold releases camera");
                Press(false);yield return null;
            }finally{InputSystem.RemoveDevice(device);}
        }
    }
}
#endif
