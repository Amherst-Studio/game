using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming{internal static readonly System.Collections.Generic.List<UnityEngine.Vector2> Pieces33Added=new System.Collections.Generic.List<UnityEngine.Vector2>();}
}
#if AMHERST_TESTS
namespace Amherst
{
    // Test branch only. -amherstTest -detail -pieces33Probe [-pieces33 lines,planes,bins,yards,pumpkins,feed] [-pieces33NoLines]
    public sealed partial class Homecoming
    {
        int p33Pass,p33Fail;
        void P33(bool ok,string what,string numbers){if(ok)p33Pass++;else p33Fail++;Debug.Log($"PIECES33 PROBE {(ok?"PASS":"FAIL")} {what}: {numbers}");}
        static void P33Say(string s)=>Debug.Log("PIECES33 PROBE "+s);

        IEnumerator P33Wait(float seconds){for(float end=Time.unscaledTime+seconds;Time.unscaledTime<end;)yield return null;}
        IEnumerator P33Go(Vector2 map,float bearing){
            ReleaseCamera();
            castHeld.Clear();castTaps.Clear();
            Teleport(map,bearing);
            walking=true;speed=0;player=lastPose=map;bodyAngle=heading=bearing;
            parked=map-Direction(bearing)*25;parkedHeading=bearing;
            yield return Settle(60);
            yield return P33Wait(3);
        }
        Vector3 P33At(Vector2 map,float lift)=>data.World(map,lift);
        IEnumerator P33Shot(string name){
            P33Quiet();
            for(int i=0;i<6;i++)yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(TestFolder,name+".png"));
            for(int i=0;i<3;i++)yield return null;
        }
        IEnumerator P33Look(string name,Vector2 eye,float eyeUp,Vector2 aim,float aimUp,float fov=55){
            HoldCamera(P33At(eye,eyeUp),P33At(aim,aimUp),fov);
            yield return P33Wait(1.2f);
            yield return P33Shot(name);
        }
        // The point of a named or any street nearest to a map point, and the way the street runs there.
        bool P33Road(Vector2 near,string name,out Vector2 on,out Vector2 along){
            on=along=default;float best=float.MaxValue;
            foreach(var road in data.roads){
                if(road.type>3||name!=null&&(road.name==null||!road.name.StartsWith(name)))continue;
                var line=road.points;
                for(int i=1;i<line.Length;i++){
                    Vector2 a=line[i-1],ab=line[i]-a;
                    var at=a+ab*Mathf.Clamp01(Vector2.Dot(near-a,ab)/Mathf.Max(ab.sqrMagnitude,.001f));
                    float d=(at-near).sqrMagnitude;
                    if(d<best&&ab.sqrMagnitude>1){best=d;on=at;along=ab.normalized;}
                }
            }
            return best<float.MaxValue;
        }
        // The homes spot with most new poles within 200 m; 'away' keeps a second one apart from the first.
        Vector2 P33Residential(Vector2? away=null){
            var town0=new Vector2(-380,1560);Vector2 best=default;int most=0;
            for(int i=0;i<Pieces33Added.Count;i+=5){
                var p=Pieces33Added[i];float d=(p-town0).magnitude;
                if(d<1200||d>3200||KerbsideProps.Urban(p)||away!=null&&(p-away.Value).magnitude<700)continue;
                var district=DistrictOf(p);
                if(district==Valley.District.Downtown||district==Valley.District.Campus||district==Valley.District.College||district==Valley.District.Commercial)continue;
                int n=0;
                foreach(var q in Pieces33Added)if((q-p).sqrMagnitude<200*200)n++;
                if(n>most){most=n;best=p;}
            }
            P33Say($"homes spot ({best.x:F0},{best.y:F0}) with {most} new poles within 200 m, {Pieces33Added.Count} new in all");
            return best;
        }
        void P33Quiet(){missions13Offer=missions13Later=-1;}

        IEnumerator P33Frames(string what){
            yield return P33Wait(4);
            var ms=new List<float>(900);
            for(int i=0;i<900;i++){yield return null;ms.Add(Time.unscaledDeltaTime*1000);}
            float sum=0;foreach(var v in ms)sum+=v;
            ms.Sort();
            P33Say($"frames {what}: mean {sum/ms.Count:F2} ms, median {ms[450]:F2}, 95th {ms[855]:F2}, 99th {ms[891]:F2}, worst {ms[899]:F2}");
        }

        IEnumerator Pieces33Probe(){
            page=0;mute=true;
            while(!ready)yield return null;
            Directory.CreateDirectory(TestFolder);
            var only=Crash8Argument("-pieces33");
            bool Want(string key)=>string.IsNullOrEmpty(only)||Array.IndexOf(only.Split(','),key)>=0;
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            Navigate(-1);
            yield return Settle(30);
            if(Want("lines"))yield return ShotGuard(P33Lines());
            if(Want("bins"))yield return ShotGuard(P33Bins());
            if(Want("yards"))yield return ShotGuard(P33Yards());
            if(Want("pumpkins"))yield return ShotGuard(P33Pumpkins());
            if(Want("feed"))yield return ShotGuard(P33Feed());
            if(Want("planes"))yield return ShotGuard(P33Planes());
            Debug.Log($"PIECES33 PROBE done: {p33Pass} pass, {p33Fail} fail");
        }

        IEnumerator P33Lines(){
            trafficNone=true;ResetTraffic();
            var spot=P33Residential();
            P33Road(spot,null,out var on,out var along);
            string tag=Valley.Has("-pieces33NoLines")?"without":"with";
            yield return P33Go(on,Heading(along));
            yield return P33Look("lines-home-street-"+tag,on-along*4,1.7f,on+along*40,4,60);
            yield return P33Frames("residential street "+tag+" lines");
            yield return P33Look("lines-home-above-"+tag,on-along*45,26,on+along*30,2,55);
            P33Road(P33Residential(spot),null,out var on2,out var along2);
            yield return P33Go(on2,Heading(along2));
            yield return P33Look("lines-second-street-"+tag,on2-along2*4,1.7f,on2+along2*40,4,60);
            yield return P33Frames("second street "+tag+" lines");
            if(tag=="without")yield break;
            foreach(var (name,near) in new[]{("Lincoln",new Vector2(-700,1400)),("Cherry",new Vector2(0,-900))}){
                if(!P33Road(near,name,out on,out along))continue;
                yield return P33Go(on,Heading(along));
                yield return P33Look("lines-"+name,on-along*6,1.7f,on+along*40,5,60);
                yield return P33Look("lines-"+name+"-side",on+new Vector2(-along.y,along.x)*14-along*10,7,on+along*20,5,55);
            }
            P33Road(new Vector2(-380,1560),null,out on,out along);
            yield return P33Go(on,Heading(along));
            yield return P33Look("lines-downtown-buried",on-along*30,18,on+along*30,2,60);
        }

        List<Solid8Shape> P33BinsAround(float reach){
            var made=new List<Solid8Shape>();
            int n=Solid8Around(player,reach);
            for(int i=0;i<n;i++){var s=solid8Close[i];if(!s.dead&&s.source==Solid8Source.Prop&&s.strength>0&&Street20IsBin(s.element))made.Add(s);}
            return made;
        }
        int P33Loose(){int n=0;foreach(var d in solid8Loose)if(d.bin&&d.body)n++;return n;}
        Rigidbody P33LastBin(){for(int i=solid8Loose.Count-1;i>=0;i--)if(solid8Loose[i].bin&&solid8Loose[i].body)return solid8Loose[i].body;return null;}
        IEnumerator P33Approach(Vector2 bin,Vector2 from,bool run){
            var dir=(bin-from).normalized;
            move10Scripted=true;m10InDir=default;m10InRun=m10InJog=false;
            castHeld.Clear();
            player=lastPose=from;heading=bodyAngle=Heading(dir);
            yield return P33Wait(.5f);
            m10InDir=dir;m10InJog=run;
            var last=player;
            for(float end=Time.unscaledTime+4;Time.unscaledTime<end&&Vector2.Dot(bin-player,dir)>-.4f;){
                m10InDir=dir;m10InJog=run;
                yield return null;
                if((player-last).sqrMagnitude<1e-7f&&Vector2.Distance(player,bin)<1)break;
                last=player;
            }
            m10InDir=default;m10InJog=false;
        }
        IEnumerator P33Bins(){
            trafficNone=true;ResetTraffic();
            var spot=P33Residential();
            P33Road(spot,null,out var on,out var along);
            var found=new List<Solid8Shape>();
            for(int k=0;k<8&&found.Count<4;k++){
                P33Road(spot+along*(k*90),null,out on,out along);
                yield return P33Go(on,Heading(along));
                found=P33BinsAround(45);
            }
            P33Say($"walk is Move10: {Move10On}, active {Move10Active}; {found.Count} standing bins within 45 m");
            P33(found.Count>=3,"bins stand at houses",found.Count+" within 45 m");
            if(found.Count<3)yield break;
            // Three bins well apart, each approached from the street.
            var pick=new List<(Vector2 bin,Vector2 road)>();
            foreach(var s in found){
                P33Road(s.c,null,out var road,out _);
                bool apart=Vector2.Distance(s.c,road)>1.2f;
                foreach(var o in pick)if(Vector2.Distance(o.bin,s.c)<2.5f)apart=false;
                if(apart&&pick.Count<3)pick.Add((s.c,road));
            }
            if(pick.Count<3){P33(false,"three bins apart","only "+pick.Count);yield break;}
            var side=new Vector2(-along.y,along.x);
            Vector2 From(int i,float d)=>pick[i].bin+(pick[i].road-pick[i].bin).normalized*d;
            var across=(pick[0].road-pick[0].bin).normalized;
            yield return P33Look("bins-standing",From(0,4)+new Vector2(-across.y,across.x)*3,2.2f,pick[0].bin,.6f,55);
            // Walking into a bin does not knock it over.
            int loose=P33Loose();
            yield return P33Approach(pick[0].bin,From(0,2.2f),false);
            yield return P33Wait(1);
            P33(P33Loose()==loose,"walking into a bin leaves it standing",$"{P33Loose()-loose} came loose, walker {Vector2.Distance(player,pick[0].bin):F1} m off");
            // Jogging into it does.
            yield return P33Approach(pick[0].bin,From(0,3),true);
            yield return P33Wait(.25f);
            HoldCamera(P33At(From(0,4)+new Vector2(-across.y,across.x)*3,2.2f),P33At(pick[0].bin,.4f),55);
            yield return P33Shot("bins-kicked");
            var body=P33LastBin();
            P33(P33Loose()>loose&&body,"jogging into a bin knocks it over",$"{P33Loose()-loose} came loose");
            yield return P33Wait(10);
            yield return P33Shot("bins-at-rest");
            if(body){
                var p=body.position;float high=p.y-data.Height(new Vector2(p.x,-p.z));
                P33(body.IsSleeping()&&!body.isKinematic&&high>-.3f&&high<1.2f,"the kicked bin rests asleep on the ground",$"asleep {body.IsSleeping()}, kinematic {body.isKinematic}, {high:F2} m over the ground");
            }
            ReleaseCamera();
            if(body){
                var lying=body.position;var at=new Vector2(lying.x,-lying.z);
                yield return P33Car("lying",at,at+(pick[0].road-at).normalized*8,"bins-lying-hit");
                P33(body&&Vector3.Distance(body.position,lying)>.5f,"a lying bin can be hit again",body?$"moved {Vector3.Distance(body.position,lying):F1} m, car came to {p33Nearest:F1} m":"gone");
            }
            // By car, from the street.
            yield return P33Car("standing",pick[1].bin,From(1,9),"bins-car");
            move10Scripted=false;
        }
        float p33Nearest;
        IEnumerator P33Car(string what,Vector2 bin,Vector2 from,string shot){
            ReleaseCamera();
            var dir=(bin-from).normalized;
            Teleport(from,Heading(dir));
            walking=false;speed=0;Engage();
            yield return P33Wait(1);
            int loose=P33Loose();
            chassis.linearVelocity=chassis.rotation*Vector3.forward*9;speed=9;
            bool taken=false;p33Nearest=1e9f;
            for(int i=0;i<240;i++){
                Motor(Step,.5f,0,false);
                p33Nearest=Mathf.Min(p33Nearest,Vector2.Distance(new Vector2(chassis.position.x,-chassis.position.z),bin));
                if(i%2==1)yield return null;
                if(!taken&&shot!=null&&(what=="standing"?P33Loose()>loose:p33Nearest<2.2f)){
                    taken=true;
                    var side=new Vector2(-dir.y,dir.x);
                    HoldCamera(P33At(bin+side*6-dir*2,2.4f),P33At(bin+dir*2,.6f),55);
                    for(int k=0;k<4;k++){Motor(Step,0,0,false);yield return null;}
                    ScreenCapture.CaptureScreenshot(Path.Combine(TestFolder,shot+".png"));
                    yield return null;ReleaseCamera();
                }
            }
            if(what=="standing")P33(P33Loose()>loose,"a car knocks a bin over",$"{P33Loose()-loose} came loose");
            chassis.linearVelocity=Vector3.zero;speed=0;
        }

        IEnumerator P33Planes(){
            var lawn=new Vector2(-365,1630);
            yield return P33Go(lawn,0);
            var eye=P33At(lawn+new Vector2(12,-12),9);
            P33Say($"scream clip {(wilhelm20Clip?wilhelm20Clip.length.ToString("F2")+" s":"MISSING")}");
            P33(wilhelm20Clip,"the scream clip is in the build",wilhelm20Clip?"loaded":"missing");
            foreach(var (name,kind,height,runway,pace,hour) in new[]{("jet",0,2800f,8400f,215f,13),("prop",1,420f,2950f,62f,13),("transports",2,1050f,5700f,155f,13),("prop-night",1,420f,2950f,62f,23)}){
                Valley.RequestHour(hour,true);
                yield return P33Wait(2);
                var centre=eye+new Vector3(height*.7f,height,height*.7f);
                Planes20.Told(kind,centre,315);
                float began=Valley.Time;
                Time.timeScale=5;
                while(Valley.Time<began+runway/pace-(kind==0?.5f:kind==1?2f:1f))yield return null;
                Time.timeScale=1;
                var aim=centre;
                if(kind==0)aim-=Quaternion.Euler(0,315,0)*Vector3.forward*700;
                HoldCamera(eye,aim,55);
                yield return P33Shot("plane-"+name);
                HoldCamera(eye,centre,kind==0?14:22);
                yield return P33Shot("plane-"+name+"-close");
            }
            Time.timeScale=1;
        }

        IEnumerator P33Yards(){
            trafficNone=true;ResetTraffic();
            yield return P33Wait(1);
            if(autumn21==null){P33(false,"autumn is running","no");yield break;}
            var stands=autumn21.P33Planned();
            int placed=0,shown=0;
            var views=new List<(Vector2 eye,Vector2 aim)>();
            foreach(var (road,cell) in stands){
                P33Road(road,null,out var on,out var along);
                yield return P33Go(road,Heading(along));
                var at=autumn21.P33Stand(cell);
                if(at==null)continue;
                placed++;
                if(shown>=3)continue;
                var stand=at.Value;
                var toRoad=(road-stand).normalized;var side=new Vector2(-toRoad.y,toRoad.x);
                yield return P33Look("farm-stand-"+shown,stand+toRoad*8+side*4,2.4f,stand,1,55);
                if(shown==0){
                    yield return P33Look("farm-stand-"+shown+"-road",stand+toRoad*6-side*28,1.7f,stand,1,55);
                    // Cider for $5.
                    ReleaseCamera();
                    player=lastPose=stand+toRoad*2.2f;parked=road+side*20;heading=bodyAngle=Heading(-toRoad);
                    if(StreetCash<20)StreetPay(20,"probe");street13Health=Street13MaxHealth*.5f;
                    yield return P33Wait(1);
                    int cash=StreetCash;float health=street13Health;
                    yield return Street13Tap(Key.E);
                    yield return P33Wait(.5f);
                    P33(StreetCash==cash-5&&street13Health>health+10,"cider at the stand",$"cash {cash} to {StreetCash}, health {health:F0} to {street13Health:F0}");
                    yield return P33Shot("farm-stand-cider");
                }
                shown++;
            }
            P33(placed>=5,"farm stands are placed",$"{placed} of {stands.Count} planned");
            // House yards on residential streets, seen from the street.
            var spot=P33Residential();
            int yards=0,looked=0;
            for(int k=0;k<6&&looked<6;k++){
                P33Road(spot+new Vector2(k%3*170,k/3*170),null,out var on,out var along);
                yield return P33Go(on,Heading(along));
                var near=autumn21.P33Yards(on,70);
                yards+=near.Count;
                P33Say($"yards within 70 m of ({on.x:F0},{on.y:F0}): {near.Count}");
                near.Sort((a,b)=>(a-on).sqrMagnitude.CompareTo((b-on).sqrMagnitude));
                Vector2 last=new Vector2(1e9f,0);
                foreach(var yard in near){
                    if(looked>=6||Vector2.Distance(yard,last)<30)continue;
                    last=yard;
                    P33Road(yard,null,out var road,out _);
                    var toRoad=(road-yard).normalized;
                    var eye=yard+toRoad*11+new Vector2(-toRoad.y,toRoad.x)*4;
                    yield return P33Look("yard-"+looked,eye,2.6f,yard,.8f,55);
                    views.Add((eye,yard));
                    if(looked==0){
                        Valley.RequestHour(20,true);
                        yield return P33Wait(3);
                        yield return P33Shot("yard-night");
                        Valley.RequestHour(13,true);
                        yield return P33Wait(1);
                    }
                    looked++;
                    break;
                }
            }
            P33(yards>10,"yards are dressed",yards+" groups seen near six street points");
        }

        IEnumerator P33Pumpkins(){
            trafficNone=true;ResetTraffic();
            if(autumn21==null){P33(false,"autumn is running","no");yield break;}
            var common=new Vector2(-365,1614);
            yield return P33Go(common,0);
            var all=autumn21.P33Pumpkins();
            var row=new List<Vector2>();foreach(var p in all)if((p-common).sqrMagnitude<60*60)row.Add(p);
            P33(row.Count>=6,"pumpkins on the Common",row.Count+" loose ones");
            if(row.Count<3)yield break;
            row.Sort((a,b)=>a.x.CompareTo(b.x));
            var mid=row[row.Count/2];
            yield return P33Look("common-pumpkins",mid+new Vector2(-4,-13),2.6f,mid,.3f,60);
            yield return P33Look("common-from-street",mid+new Vector2(-18,-22),3.5f,mid,.3f,60);
            foreach(var (kmh,target) in new[]{(12f,row[1]),(35f,row[row.Count-2])}){
                ReleaseCamera();
                var from=target+new Vector2(0,-9);
                Teleport(from,Heading(new Vector2(0,1)));
                walking=false;speed=0;Engage();
                yield return P33Wait(1.5f);
                int smashed=autumn21.P33Smashed;
                var v=chassis.rotation*Vector3.forward*(kmh/3.6f);
                bool taken=false;
                for(int i=0;i<300&&(new Vector2(chassis.position.x,-chassis.position.z)-from).magnitude<13;i++){
                    var now=chassis.linearVelocity;chassis.linearVelocity=new Vector3(v.x,now.y,v.z);speed=kmh/3.6f;
                    Motor(Step,0,0,false);
                    if(i%2==1)yield return null;
                    if(!taken&&autumn21.P33Smashed>smashed){
                        taken=true;
                        HoldCamera(P33At(target+new Vector2(2.5f,-2),4.5f),P33At(target+new Vector2(0,1),.2f),55);
                        for(int k=0;k<3;k++)yield return null;
                        ScreenCapture.CaptureScreenshot(Path.Combine(TestFolder,"pumpkin-smashed.png"));
                        yield return null;ReleaseCamera();
                    }
                }
                chassis.linearVelocity=Vector3.zero;speed=0;
                int broke=autumn21.P33Smashed-smashed;
                P33(kmh<20?broke==0:broke>0,$"a pumpkin at {kmh} km/h "+(kmh<20?"stays whole":"breaks"),broke+" broke");
            }
        }

        IEnumerator P33Feed(){
            var spot=P33Residential();
            P33Road(spot,null,out var on,out var along);
            yield return P33Go(on,Heading(along));
            P33(feed21!=null&&feed21.feed21Ready,"the feed is running",feed21==null?"off":feed21.feed21Count+" posts");
            if(feed21==null)yield break;
            Raise14();
            P33(up14,"the phone comes up",up14.ToString());
            Go14(Screen14.Home,true);
            yield return P33Wait(1.5f);
            yield return P33Shot("phone-home");
            Go14(Screen14.Feed,true);
            yield return P33Wait(1.5f);
            yield return P33Shot("feed-list");
            focus14[(int)Screen14.Feed]=2;
            int hearts=feed21.feed21Items[0].hearts;
            FeedPress21(2);
            P33(feed21.feed21Items[0].hearts==hearts+1,"a post can be liked",$"{hearts} to {feed21.feed21Items[0].hearts}");
            focus14[(int)Screen14.Feed]=9;
            yield return P33Wait(1);
            yield return P33Shot("feed-scrolled");
            focus14[(int)Screen14.Feed]=3;
            FeedPress21(3);
            yield return P33Wait(1.5f);
            yield return P33Shot("feed-post");
            P33(feedPage21==1,"a post opens with its replies","page "+feedPage21);
            FeedBack21();
            FeedPress21(1);
            yield return P33Wait(1.5f);
            yield return P33Shot("feed-reminders");
            FeedBack21();
            int count=feed21.feed21Count;
            FeedTell21("jump","1");
            P33(feed21!=null&&feed21.feed21Count==Mathf.Min(count+1,Feed21Host.Feed21Cap),"a long jump makes a post",$"{count} to {feed21?.feed21Count}");
            yield return P33Wait(1);
            var saved=feed21.Feed21SaveText();
            var other=new Feed21Host(this);other.Load(saved);
            P33(other.feed21Count==feed21.feed21Count,"the saved feed loads again",$"{other.feed21Count} of {feed21.feed21Count} posts");
            other.Close();
            Lower14();
        }
    }

    internal sealed partial class Autumn21
    {
        internal List<(Vector2 road,Vector2Int cell)> P33Planned(){var l=new List<(Vector2,Vector2Int)>();foreach(var s in plannedStands)l.Add((s.roadPoint,s.cell));return l;}
        internal Vector2? P33Stand(Vector2Int cell)=>sites.TryGetValue(cell,out var s)&&s.stands.Count>0?s.stands[0]:(Vector2?)null;
        internal List<Vector2> P33Yards(Vector2 near,float reach){
            var l=new List<Vector2>();
            foreach(var site in sites.Values)if(site.root)foreach(Transform t in site.root.transform)if(t.name=="Yard"){
                var p=new Vector2(t.position.x,-t.position.z);if((p-near).sqrMagnitude<reach*reach)l.Add(p);
            }
            return l;
        }
        internal List<Vector2> P33Pumpkins(){
            var l=new List<Vector2>();
            foreach(var site in sites.Values)foreach(var item in site.loose)if(item.at&&item.radius<.45f)l.Add(new Vector2(item.at.position.x,-item.at.position.z));
            return l;
        }
        internal int P33Smashed=>smashed.Count;
    }
}
#endif
