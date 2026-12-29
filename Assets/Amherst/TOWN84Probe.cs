#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        int failuresTown84;
        internal void CheckTown84(bool ok,string name,string numbers){
            if(!ok)failuresTown84++;
            Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+"town84 "+name+" "+numbers);
        }
        internal static IEnumerator PictureTown84(string name){
            yield return new WaitForEndOfFrame();
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??Application.temporaryCachePath;
            Directory.CreateDirectory(folder);
            var pic=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,"town84-"+name+".png"),pic.EncodeToPNG());
            Destroy(pic);
        }
        IEnumerator LookTown84(string name,int folk=0){
            var game=events16Game;
            var f=events16Folk[folk];
            var eye=game.Events20ProbeAt(f.at+WorldData.Direction(f.face+.45f)*3.4f,1.63f);
            var aim=game.Events20ProbeAt(f.at,1.08f);
            game.HoldCamera(eye,aim,56);
            for(int i=0;i<5;i++)yield return null;
            var view=game.HeadTown84(folk);
            if(name=="chess-turn"){
                var ball=game.BallTown84();
                CheckTown84(ball.z>0&&ball.y<view.y&&ball.x>0&&ball.x<1,"ball visible below face",$"{ball} head {view}");
            }
            CheckTown84(view.z>0&&Mathf.Abs(view.x-.5f)<.25f&&Mathf.Abs(view.y-.5f)<.48f&&Events16BodiesShown>0,
                name,$"screen {view} bodies {Events16BodiesShown} phase {events16Phase}");
            yield return PictureTown84(name);
            game.ReleaseCamera();
        }
        IEnumerator WaitTown84(int phase,float timeout){
            float until=Time.realtimeSinceStartup+timeout;
            while(events16LiveOn&&events16Phase!=phase&&Time.realtimeSinceStartup<until)yield return null;
            CheckTown84(events16Phase==phase,"phase",$"{events16Phase}/{phase}");
        }
        IEnumerator RunTown84(){
            float deadline=Time.realtimeSinceStartup+65;
            while((!events16Ready||!Events16FolkReadyNow)&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!events16Ready||!Events16FolkReadyNow){CheckTown84(false,"boot","0/1");Application.Quit(3);yield break;}
            var g=events16Game;
            g.Teleport(new(-380,1600),0);
            Valley.RequestHour(13,true);
            yield return new WaitForSecondsRealtime(5);
            g.Events16OnFoot();g.StreetPay(200,"Probe");Forget84();
            foreach(int k in new[]{25,27,28,29}){
                var q=Quest84Of(k);
                q.Place(g,out var at,out float face);
                g.Store30TestStand(at+WorldData.Direction(face)*2,face+Mathf.PI);
                CheckTown84(Foot42(g,at),q.Id+" ground",at.ToString());
                Events16Begin(g,k,at,face,true);forced84=false;
                yield return LookTown84(q.Id+"-meeting");
                if(k==25){
                    yield return g.RiderView88(false);
                    yield return g.RiderView88(true);
                }
                Events16Clear("failed");
                Save84();Forget84();Load84();
                CheckTown84(Events20TooSoon(k)&&Wait84(k)>1190,q.Id+" wait",Wait84(k).ToString("F1"));
                events20LastAt[k]-=1201;
                CheckTown84(!Events20TooSoon(k),q.Id+" retry",Wait84(k).ToString("F1"));
                int paths=k==29?3:k==25?3:2;
                for(int path=0;path<paths;path++){
                    done84.Remove(q.Id);
                    g.Store30TestStand(at+WorldData.Direction(face)*2,face+Mathf.PI);
                    Events16Begin(g,k,at,face,true);forced84=false;
                    Events16Help(g);
                    int cash=g.StreetCash,clinic=0,payments=0,reward=0;
                    // A knockout can add a clinic fee while we wait for the cyclist.
                    void TrackPayment(int moved,string why){
                        if(why=="clinic")clinic+=moved;
                        if(why==RewardLabel88(k)){payments++;reward+=moved;}
                    }
                    g.StreetWallet.Changed+=TrackPayment;
                    if(k==25){
                        yield return WaitTown84(2,33);
                        yield return LookTown84("special-turn");
                        g.Store30TestStand(events16Folk[0].at+Vector2.up*2,0);
                        if(path==0)TownAir84(g);
                        else if(path==1){Harm84(g,1,34);Harm84(g,2,34);}
                        else Events16Help(g);
                        Events16Help(g);
                    }else if(k==27){
                        if(!g.BrokenTown84(events16Goal))g.BreakTown84(events16Goal);
                        yield return WaitTown84(2,3);
                        yield return LookTown84("meter-turn",1);
                        if(path==0)Events16Help(g);
                        else g.Store30TestStand(at+Vector2.right*85,0);
                    }else if(k==28){
                        yield return WaitTown84(2,26);
                        Events20Answer(g,path==0?2:0);
                        if(path==0){
                            yield return WaitTown84(2,21);Events20Answer(g,0);
                            float stop=Time.realtimeSinceStartup+15;
                            while(events16Folk[0].act84!=12&&Time.realtimeSinceStartup<stop)yield return null;
                            yield return LookTown84("chess-turn");
                            Events16Help(g);
                        }else{yield return LookTown84("chess-cousin",1);Harm84(g,1,50);}
                    }else{
                        yield return new WaitForSeconds(3);
                        g.Store30TestStand(events16Folk[0].at+Vector2.up,0);
                        Events16Help(g);yield return LookTown84("double-turn");Events20Answer(g,path);
                    }
                    yield return WaitTown84(30,12);
                    yield return LookTown84(q.Id+"-end"+path);
                    if(k==25){
                        yield return new WaitForSeconds(2);
                        float span=g.SlipWidthTown84();
                        CheckTown84(span>.16f&&span<1,"paper fills view",span.ToString("F3"));
                        yield return PictureTown84("special-slip"+path);
                        if(path==0)yield return g.SlipPhoto88();
                    }
                    float stopAt=Time.realtimeSinceStartup+9;
                    while(events16LiveOn&&Time.realtimeSinceStartup<stopAt)yield return null;
                    g.StreetWallet.Changed-=TrackPayment;
                    int award=g.StreetCash-cash-clinic;
                    int expected=k==25?path==2?-35:5:k==27?path==0?5:75:k==28?path==0?60:10:path==0?20:path==1?15:45;
                    Save84();Forget84();Load84();
                    CheckTown84(award==expected&&payments==1&&reward==(k==25?5:expected)&&Done84(k)&&Events20TooSoon(k),
                        q.Id+" paid once and closed",$"{award}/{expected} payments={payments} reward={reward} clinic={clinic}");
                    Events16Clear("probe");
                }
            }
            if(Rooms19Host.Live!=null)yield return Rooms19Host.Live.ProbeTown84();
            CheckTown84(g.HasTown84&&Done84(26)&&!SlipTown84,"redemption",$"{g.Store30Rounds(Arms29.SpecialTown84)}/30");
            yield return g.BannerPhoto88();
            Debug.Log("PROBE town84 failures "+failuresTown84);
            Application.Quit(failuresTown84==0?0:3);
        }
    }

    sealed partial class Rooms19Host
    {
        internal IEnumerator ProbeTown84(){
            int i=Index(Store30.Room);if(i<0)yield break;
            Valley.RequestHour(13,true);
            yield return ToDoor(i,0);yield return Calls();yield return Press(Key.E);yield return Settle();
            if(inside==null)yield break;
            var r=inside.room;
            var a=System.Array.Find(r.actions,x=>x.service=="guns");
            var path=Way(r,r.Local(game.Rooms19Player),new Vector2(a.x,a.y),.4f);
            if(path!=null)yield return WalkPath(inside,path);
            yield return Calls();yield return Press(Key.E);yield return Seconds(.6f);
            yield return Events16Host.PictureTown84("order-meeting");
            if(!Shops15Host.Store30Up)yield break;
            var original=new Vector2Int(Screen.width,Screen.height);
            var mode=Screen.fullScreenMode;
            var root=Shops15Host.Store30Root;
            var rows=root.Q("rows");
            var note=root.Q("note");
            foreach(int width in new[]{1920,1280}){
                Screen.SetResolution(width,width*9/16,false);
                for(int frame=0;frame<12;frame++)yield return null;
                bool fits=Screen.width==width&&Screen.height==width*9/16&&rows[0].Q("buy-"+Arms29.SpecialTown84)!=null;
                foreach(var row in rows.Children())
                    if(row.resolvedStyle.display!=DisplayStyle.None)
                        fits&=row.worldBound.yMax<note.worldBound.yMin&&row.layout.height>=38;
                Events16Host.Live.CheckTown84(fits,"counter "+width,$"rows {rows.worldBound} footer {note.worldBound}");
                yield return Events16Host.PictureTown84("counter-"+Screen.height+"p");
            }
            foreach(var label in root.Query<TextElement>().ToList())
                label.style.fontSize=label.resolvedStyle.fontSize*1.2f;
            yield return Seconds(.25f);
            var last=rows[rows.childCount-1];
            Events16Host.Live.CheckTown84(last.worldBound.yMax<note.worldBound.yMin&&
                note.worldBound.xMax<root.Q("keys").worldBound.xMin&&root.Q("keys").worldBound.xMax<root.Q("close").worldBound.xMin,
                "large counter",$"last {last.worldBound} footer {note.worldBound}");
            yield return Events16Host.PictureTown84("counter-large");
            Screen.SetResolution(original.x,original.y,mode);
            Shops15Host.Store30Submit("buy-"+Arms29.SpecialTown84);
            yield return Seconds(9);
            yield return Events16Host.PictureTown84("order-turn");
            yield return Seconds(7);
            yield return Events16Host.PictureTown84("order-end");
        }
    }

    public sealed partial class Homecoming
    {
        internal Vector3 HeadTown84(int folk){
            foreach(var slot in events16Cast)
                if(slot?.folk==folk&&slot.held is CastRig rig&&rig.head.gameObject.activeInHierarchy)
                    return Valley.Cam.WorldToViewportPoint(rig.head.position);
            return default;
        }
        internal Vector3 BallTown84()=>ballTown84&&ballTown84.gameObject.activeInHierarchy?
            Valley.Cam.WorldToViewportPoint(ballTown84.position):default;
        internal float SlipWidthTown84(){
            return receipt88.xMin>446&&receipt88.xMax<W-344&&receipt88.yMax<H-246?receipt88.width/W:0;
        }
        internal IEnumerator RiderView88(bool side){
            foreach(var slot in events16Cast){
                if(slot?.folk!=0||slot.held is not CastRig rig)continue;
                var root=rig.body.parent;
                Vector3 aim=rig.head.position-Vector3.up*.34f;
                HoldCamera(aim+(side?root.right:root.forward)*1.8f+Vector3.up*.12f,aim,39);
                for(int i=0;i<4;i++)yield return null;
                yield return Events16Host.PictureTown84(side?"rider-side":"rider-front");
                ReleaseCamera();yield break;
            }
        }
        internal IEnumerator SlipPhoto88(){
            yield return new WaitForEndOfFrame();
            var r=receipt88;
            if(r.width<=0)yield break;
            var crop=new Texture2D((int)(r.width*scale),(int)(r.height*scale),TextureFormat.RGB24,false);
            crop.ReadPixels(new Rect(r.x*scale,(H-r.yMax)*scale,crop.width,crop.height),0,0);
            crop.Apply();
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??Application.temporaryCachePath;
            File.WriteAllBytes(Path.Combine(folder,"town84-slip-close.png"),crop.EncodeToPNG());
            Destroy(crop);
        }
        internal IEnumerator BannerPhoto88(){
            int stars=StreetStars;
            var previous=banner14;float age=bannerTime14;
            StreetSetStars(3);
            banner14=new Message14{friend=0,text="I heard you picked up the order."};bannerTime14=.4f;
            yield return null;
            yield return Events16Host.PictureTown84("message-stars");
            banner14=previous;bannerTime14=age;StreetSetStars(stars);
        }
        internal void BreakTown84(Vector2 p){
            int n=solid8.Query(p,2,solid8Found);
            for(int i=0;i<n;i++){
                var s=solid8Found[i];
                if(s.give==Give30Meter&&(s.c-p).sqrMagnitude<.1f){Break30(s.c,s.source,s,new Vector2(0,8),true);return;}
            }
        }
        IEnumerator PairTown84(bool lead){
            var h=Events16Host.Live;
            var at=new Vector2(-355,1648);
            for(int i=0;i<2;i++){
                int cash=StreetCash;
                // A meeting may only appear where no other player stands.
                if(!coop16ServerOn){Coop16Place(at+(lead?Vector2.up*2:Vector2.right*190),0);h.Forget84();}
                yield return Coop16Wait(3);yield return Coop16Stage(2+i*4,20);
                if(lead)h.Events16Begin(this,29,at,Mathf.PI,true);
                else if(!coop16ServerOn){yield return Coop16Wait(2);Coop16Place(at+Vector2.up,0);}
                yield return Coop16Until(()=>coop16ServerOn?Coop29ProbeLease():h.Events16Active,12);
                Coop16Check(coop16Waited,"town84 shared meeting",i.ToString());
                yield return Coop16Stage(3+i*4,20);
                if(!lead&&!coop16ServerOn&&coop29Watching>=0){
                    Coop29Assist(coop29Watching,0,0);yield return Coop16Wait(.4f);
                    Coop29Assist(coop29Watching,0,0);
                    yield return Coop16Wait(1);
                    Coop29Assist(coop29Watching,2+i,0);
                }
                yield return Coop16Wait(2);
                if(!coop16ServerOn)yield return Events16Host.PictureTown84("double-pair"+i);
                yield return Coop16Until(()=>!Coop29ProbeLease()&&(h==null||!h.Events16Active),10);
                if(!coop16ServerOn)yield return Coop16Until(()=>StreetCash!=cash,3);
                if(!coop16ServerOn)Coop16Check(StreetCash-cash==(i==0?20:15),"town84 shared reward",(StreetCash-cash).ToString());
                yield return Coop16Stage(4+i*4,20);
            }
        }
    }
}
#endif
