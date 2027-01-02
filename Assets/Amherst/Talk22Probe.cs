#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;
using Kind = Amherst.TalkKind22;
using Word = Amherst.TalkWord22;

namespace Amherst
{
    // -amherstTest -detail -talk22Probe. No sample is shipped in the live pack.
    public sealed class Talk22Probe : MonoBehaviour
    {
        int failed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Valley.Has("-talk22Probe")) return;
            if (!Valley.Testing)
            {
                Debug.Log("PROBE FAIL use -amherstTest -detail -talk22Probe for the isolated street test");
                return;
            }
            var go=new GameObject("Talk22 probe");
            DontDestroyOnLoad(go);
            go.AddComponent<Talk22Probe>();
        }

        internal void Check(bool ok,string name)
        {
            if (!ok) failed++;
            Debug.Log((ok ? "PROBE PASS " : "PROBE FAIL ")+name);
        }

        const string Sample = @"{'version':1,'scenes':[
            {'id':'pair','kind':'pair','when':[],'who':['any'],'lines':[
                {'by':'a','say':'You brought the forms?'},{'by':'b','say':'Both copies.'},{'by':'a','say':'There were three.'}]},
            {'id':'call','kind':'phone','when':[],'who':['any'],'lines':[
                {'by':'a','say':'Can you hear me?'},{'by':'a','say':'I said, the red door.'}]},
            {'id':'look','kind':'react','when':['staring'],'who':['any'],'lines':[{'by':'a','say':'Yes?'}]},
            {'id':'warn','kind':'react','when':['staring'],'who':['any'],'lines':[{'by':'a','say':'Give me some room.'}]},
            {'id':'hello','kind':'greet','when':[],'who':['any'],'lines':[{'by':'p','say':'Hi.'},{'by':'a','say':'Hello.'}]},
            {'id':'seen','kind':'greet','when':['honked','bumped'],'who':['worker'],'lines':[{'by':'p','say':'Sorry.'},{'by':'a','say':'Easy on that horn.'}]},
            {'id':'jab','kind':'insult','when':[],'who':['any'],'lines':[{'by':'p','say':'Get lost.'},{'by':'a','say':'You first.'}]},
            {'id':'light','kind':'bark','when':[],'who':['any'],'weight':1,'lines':[{'by':'a','say':'One.'}]},
            {'id':'heavy','kind':'bark','when':[],'who':['any'],'weight':4,'lines':[{'by':'a','say':'Four.'}]},
            {'id':'once','kind':'bark','when':['rain'],'who':['any'],'once':true,'lines':[{'by':'a','say':'Once.'}]}]}";

        internal static TalkBook22 Fixture() => TalkBook22.Parse(Sample.Replace('\'','"'),22);

        // Also callable against the compiled assembly before the player is built.
        internal static List<string> Rules(TalkBook22 file)
        {
            var log=new List<string>();
            void Test(bool ok,string name) => log.Add((ok ? "PROBE PASS " : "PROBE FAIL ")+name);
            if (file.missing) log.Add("talk22.json absent - using in-memory probe scenes");
            else
            {
                foreach (string err in file.errors) Test(false,err);
                Test(file.Valid && file.longest<=80,"talk22.json lines="+file.lineCount+" longest="+file.longest);
                Test(file.unknown==0,"unknown words="+file.unknown);
                Test(file.duplicateIds==0 && file.duplicateScenes==0,"duplicate IDs="+file.duplicateIds+" duplicate scripts="+file.duplicateScenes);
                Test(file.duplicateLines==0,"repeated lines="+file.duplicateLines);
                for (int k=0;k<TalkBook22.Kinds;k++)
                    Test(file.byKind[k].Count>0,"talk22.json "+(Kind)k+" count="+file.byKind[k].Count);
            }
            const string conditions="downtown campus dorms common farm suburb pond woods mall busstop morning day evening night rain fog cold clear weekend gameday onfoot incar fastcar wreckcar motorcycle barefoot wet muddy armed wanted1 wanted2 wanted3 wanted4 wanted5 rich broke candido bumped nearmiss crash punched shot stolecar ranover racewin stunt fell swam staring following blocking honked";
            const string people="any student professor farmer elder worker jogger tourist driver cop shopkeeper";
            string Row(string when,string who) =>
                ("{'version':1,'scenes':[{'id':'match','kind':'bark','when':["+when+"],'who':['"+who+"'],'lines':[{'by':'a','say':'Test.'}]}]}").Replace('\'','"');
            foreach (string word in conditions.Split(' '))
            {
                var b=TalkBook22.Parse(Row("'"+word+"'","any"),22);
                bool ok=Enum.TryParse(word,out Word flag) && b.Valid && b.Pick(Kind.bark,flag,Word.worker,0)!=null
                    && b.Pick(Kind.bark,~flag,Word.worker,0)==null;
                Test(ok,"when "+word);
            }
            foreach (string word in people.Split(' '))
            {
                var b=TalkBook22.Parse(Row("",word),22);
                bool ok=Enum.TryParse(word,out Word role) && b.Valid && b.Pick(Kind.bark,0,role==0 ? Word.cop : role,0)!=null
                    && (role==0 || b.Pick(Kind.bark,0,role==Word.cop ? Word.farmer : Word.cop,0)==null);
                Test(ok,"who "+word);
            }
            var bad=TalkBook22.Parse(Row("'windy'","dean"),22);
            Test(bad.unknown==2 && !bad.Playable && bad.errors[0].Contains("windy") && bad.errors[1].Contains("dean"),"unknown when and who named");
            string row=Row("","any");
            var longLine=TalkBook22.Parse(row.Replace("Test.",new string('a',81)),22);
            Test(!longLine.Valid && !longLine.Playable && longLine.longest==81,"reject 81-character line");
            string scene=row.Substring(row.IndexOf('[')+1);
            var duplicate=TalkBook22.Parse(row.Substring(0,row.Length-2)+","+scene,22);
            Test(!duplicate.Valid && duplicate.duplicateIds==1 && duplicate.duplicateScenes==1,"reject duplicate id and script");
            var book=Fixture();
            Test(book.Valid,"probe fixture "+string.Join(", ",book.errors));
            var both=Word.honked|Word.bumped;
            var reply=book.Pick(Kind.greet,both,Word.worker,10);
            Test(reply.id=="seen" && book.Pick(Kind.greet,Word.bumped,Word.worker,10).id=="hello"
                && book.Pick(Kind.greet,both,Word.elder,10).id=="hello","all conditions and most specific reply");
            reply.Start(10);
            Test(book.Pick(Kind.greet,both,Word.worker,1209.99f)!=reply &&
                book.Pick(Kind.greet,both,Word.worker,1210)==reply,"twenty minute repeat boundary");
            var once=book.Pick(Kind.bark,Word.rain,Word.student,0);
            once.Start(0);
            Test(once.once && book.Pick(Kind.bark,Word.rain,Word.student,9000)!=once,"once for the session");
            int heavy=0;
            for (int i=0;i<4000;i++) if (book.Pick(Kind.bark,0,0,0).id=="heavy") heavy++;
            Test(heavy>3030 && heavy<3370,"4 to 1 weights, heavy="+heavy+"/4000");
            return log;
        }

        IEnumerator Start()
        {
            float deadline=Time.realtimeSinceStartup+100;
            while (Time.realtimeSinceStartup<deadline && (Homecoming.Game==null || !Homecoming.Game.Talk16Alive ||
                Talk16Host.Instance==null || Talk16Host.Instance.Loaded22==null)) yield return null;
            var game=Homecoming.Game;
            var file=Talk16Host.Instance?.Loaded22;
            if (game==null || file==null) Check(false,"Talk22 startup timed out");
            else
            {
                var run=Run(game,file);
                while (true)
                {
                    bool more;
                    try { more=run.MoveNext(); }
                    catch (Exception e) { Check(false,e.ToString()); break; }
                    if (!more) break;
                    yield return run.Current;
                }
            }
            Debug.Log("AMHERST talk22 probe finished, "+failed+" failed");
            Application.Quit(failed==0 ? 0 : 3);
        }
        IEnumerator Run(Homecoming game,TalkBook22 file)
        {
            foreach (string line in Rules(file))
            {
                if (line.StartsWith("PROBE FAIL",StringComparison.Ordinal)) failed++;
                Debug.Log(line);
            }
            var play=game.TalkProbeRun22(this,Fixture());
            while (play.MoveNext()) yield return play.Current;
        }
    }

    public sealed partial class Homecoming
    {
        static bool TalkProbeConditions22()
        {
            Word values=0;
            foreach (Valley.District d in Enum.GetValues(typeof(Valley.District)))
                values|=TalkDistrict22(d,new Vector2(-1450,585),true);
            values|=TalkDistrict22(Valley.District.Downtown,new Vector2(-390,1575),false);
            for (int i=0;i<24;i++) values|=TalkSky22(i,i%4,0,i%7,i==12);
            for (int n=0;n<6;n++) values|=TalkPlayer22(n==0,n==1,true,true,true,true,true,true,n,n*1500,n);
            return values==(Word)((ulong)Word.bumped-1) && (TalkSky22(3,3,0,2,false)&(Word.night|Word.fog|Word.cold))==(Word.night|Word.fog|Word.cold)
                && TalkPlayer22(false,true,true,true,false,false,false,false,2,200,0)==(Word.motorcycle|Word.wanted2);
        }

        // From the open side of the pavement, both faces in view. The test itself needs its own camera, so give it back.
        IEnumerator TalkPhoto22(string name)
        {
            string path=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if (string.IsNullOrEmpty(path) || Valley.Headless) yield break;
            var eye=shotEye; var turn=shotRotation; float fov=shotFov; bool held=shotCamera;
            var middle=folks[0].alive ? (folks[0].map+(folks[1].alive && (folks[1].map-folks[0].map).sqrMagnitude<9 ? folks[1].map : player))*.5f : player;
            var side=Direction(heading);
            var from=middle-side*2.6f;
            for (int k=0;k<12;k++)
            {
                var p=middle+Direction(heading+(k%2==0 ? 1 : -1)*(.9f+k*.18f))*2.7f;
                if ((p-player).sqrMagnitude>1.6f && TalkClear22(p,middle) && !town.InBuilding(p) && !town.Blocked(p,.3f)) { from=p; break; }
            }
            HoldCamera(data.World(from,1.6f),data.World(middle,1.35f),58);
            yield return null;
            yield return new WaitForEndOfFrame();
            var picture=ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(path,"talk22-"+name+".png"),picture.EncodeToPNG());
            Destroy(picture);
            shotEye=eye; shotRotation=turn; shotFov=fov; shotCamera=held;
        }
        internal IEnumerator TalkProbeRun22(Talk22Probe test,TalkBook22 sample)
        {
            test.Check(TalkProbeConditions22(),"world and traveler classifiers cover all non-deed conditions");
            Talk16ProbeTakeControl();
            var spot=new Vector2(-389.5f,1575);
            Valley.RequestHour(12.5f,true);
            Valley.RequestWeather(0,true);
            Talk16ProbeStand(spot,0);
            for (int i=0;i<360 && (i<35 || Talk16ProbeQueued);i++) yield return null;
            if (!folkReady || !street13On) { test.Check(false,"crowd and Street13 required"); yield break; }
            // The widening of the streets put the old fixed place inside a wall: stand on the pavement next to it.
            if(!ProbePavement22(spot,out var pavement,out float bearing)) { test.Check(false,"pavement for the talk"); yield break; }
            Talk16ProbeStand(pavement,bearing);
            for (int i=0;i<180 && (i<35 || Talk16ProbeQueued);i++) yield return null;
            var ahead=Direction(bearing); var across=Life21Right(ahead);
            FolkClear();
            TalkInit22(sample);
            ambientAt22=Valley.Time+1000;
            var mid=player+ahead*2.4f;
            var left=FolkMake(0,mid-across*.62f,bearing);
            var right=FolkMake(1,mid+across*.62f,bearing);
            foreach (var f in new[]{left,right})
            {
                f.act=Doing.Talk; f.state=FolkState.Standing; f.group=++groupSerial;
                f.pace=0; f.jogger=false; f.wear=0; f.clock=500;
                f.face=f.map+ahead;
            }
            right.group=left.group;
            TalkKnow22(0).leaveAlone=TalkKnow22(1).leaveAlone=Valley.Time+30;
            var eye=data.World(player-ahead,1.44f);
            HoldCamera(eye,data.World(mid,1.4f),64);
            yield return null;
            float now=Valley.Time;
            ambientAt22=now;
            TalkScan22(now,.16f);
            test.Check(current22.scene?.kind==Kind.pair && current22.b>=0,"visible pair discovered");
            var posed315=new WaitForEndOfFrame();
            bool turned=false,clips=false,swapped=false,shown=false; int photo=-1;
            float deadline=Time.realtimeSinceStartup+20;
            while (current22.scene?.kind==Kind.pair && Time.realtimeSinceStartup<deadline)
            {
                if (left.near>=0 && right.near>=0)
                {
                    var a=folk9States[folks[current22.a].near].idle;
                    var b=folk9States[folks[current22.b].near].idle;
                    var l=folkPool[left.near].person.face127;
                    var r=folkPool[right.near].person.face127;
                    var across315=(r.head.position-l.head.position).normalized;
                    turned|=Vector3.Dot(l.Forward,across315)>.7f&&Vector3.Dot(r.Forward,-across315)>.7f;
                    clips|=a!=null && b!=null && a.name.Contains("gestic_talk") && b.name.Contains("gestic_listen");
                    swapped|=a!=null && b!=null && b.name.Contains("gestic_talk") && a.name.Contains("gestic_listen");
                }
                shown|=TalkBubble22(out _,out _,out float alpha) && alpha>.5f;
                if (current22.line!=photo && current22.elapsed>.7f && current22.pause<=0) { photo=current22.line; yield return TalkPhoto22("pair-line"+photo); }
                if (current22.line==1 && current22.elapsed>.85f) break;
                yield return posed315;
            }
            test.Check(turned && clips && swapped && shown,"pair turns heads, swaps talk/listen clips and shows a line");
            if (current22.scene?.kind==Kind.pair)
            {
                int voice=current22.a;
                float at=Valley.Time;
                Vector2 before=player;
                player=left.map-ahead;
                TalkAdvance22(at,.01f);
                player=before;
                test.Check(current22.close && current22.lookUntil>at,"pair notices a close approach");
                memory22.people[voice].afraid=at+2;
                TalkAdvance22(at,.05f);
                bool stopped=current22.scene==null && !TalkResume22(at+1);
                test.Check(stopped && TalkResume22(at+2.1f) && current22.line==1,"break on fright and resume mid-story");
                memory22.people[voice].afraid=0;
            }
            current22=interrupted22=default;
            now=Valley.Time;
            left.act=Doing.Phone;
            TalkBegin22(sample.Pick(Kind.phone,0,0,now),0,-1,now);
            TalkAdvance22(now,.15f);
            TalkAdvance22(now,3);
            test.Check(current22.line==1 && current22.pause>=1 && !TalkBubble22(out _,out _,out _),"phone listening gap hides bubble");
            left.act=Doing.Talk;
            current22=default;

            // A witness who was facing away from the theft cannot repeat it.
            right.map=player+ahead*8;
            right.heading=bearing;
            TalkDeed22(Word.stolecar);
            test.Check((TalkSeen22(0,now,out _)&Word.stolecar)!=0 && (TalkSeen22(1,now,out _)&Word.stolecar)==0,
                "deed belongs only to a witness");
            for (int j=0;j<TalkDeeds22;j++) TalkDeed22((Word)((ulong)Word.bumped<<j),0);
            test.Check(TalkSeen22(0,now+119,out _)==TalkBook22.Deeds && TalkSeen22(0,now+121,out _)==0
                && memory22.seen[TalkIndex22(Word.shot)].place==player,"all fifteen deeds retain place for two minutes");
            TalkAnswered22(0,Word.shot);
            TalkSeen22(0,now+119,out Word pending);
            test.Check(pending==(TalkBook22.Deeds & ~Word.shot),"one reaction leaves unrelated deeds eligible");
            memory22.people[0].afraid=0;
            memory22.people[0].role=Word.worker;
            memory22.people[0].step=2; memory22.people[0].opinion=-1;
            Talk16ProbeAim(Heading(left.map-player));
            castTaps.Add(Key.LeftBracket);
            yield return null;
            castTaps.Remove(Key.LeftBracket);
            float until=Time.realtimeSinceStartup+6;
            string greeted=current22.scene?.id; int asked=current22.a; var known=memory22.people[0];
            while (current22.scene!=null && current22.line==0 && Time.realtimeSinceStartup<until) yield return null;
            for (int i=0;i<25;i++) yield return null;
            yield return TalkPhoto22("greet-answer");
            test.Check(greeted=="seen" && asked==0 && known.opinion==1 && known.step==0,"greet key selects witnessed reply and calms");
            current22=default;
            TalkForget22(0);
            TalkKnow22(0).role=Word.worker;
            left.heading=Heading(player-left.map);
            left.face=player;
            HoldCamera(eye,data.World(left.map,left.lift+1.36f*left.scale),60);
            reactionAt22=ambientAt22=Valley.Time+1000;
            yield return null;
            bool looked=false,remark=false,warning=false;
            deadline=Time.realtimeSinceStartup+35;
            while (Time.realtimeSinceStartup<deadline)
            {
                var p=memory22.people[0];
                looked|=p.step==1 && left.life21LookFor>0 && left.life21Attention.focus==Life21Focus.Player;
                remark|=p.step==2 && current22.scene?.kind==Kind.react;
                warning|=p.step==3 && current22.scene?.kind==Kind.react;
                if (warning) { for (int i=0;i<25;i++) yield return null; yield return TalkPhoto22("stare-warning"); break; }
                yield return null;
            }
            test.Check(looked && remark && warning,"camera stare escalates through look, remark and warning");
            test.Check(TalkPressure22(Vector2.down,Vector2.up,Vector2.up,Vector2.up,true,default,true)==Word.following
                && TalkPressure22(Vector2.up,Vector2.up,Vector2.up,default,true,default,true)==Word.blocking,
                "following and blocking distinguished by direction and motion");
            test.Check(memory22.people[0].opinion<0,"warning worsens opinion");
            castTaps.Add(Key.RightBracket);
            yield return null;
            castTaps.Remove(Key.RightBracket);
            bool insult=current22.scene?.kind==Kind.insult && current22.scene.lines[0].by=='p';
            deadline=Time.realtimeSinceStartup+15;
            while (insult && !left.pinned && Time.realtimeSinceStartup<deadline) yield return null;
            bool fighter=false;
            foreach (var p in street13People) fighter|=p.mode==3 && p.slot==0 && p.id==left.id;
            for (int i=0;i<20;i++) yield return null;
            yield return TalkPhoto22("insult-fight");
            test.Check(insult && left.pinned && fighter,"insult key through final reply into Street13 fighter");
            Street13FightClear();
            FolkRemove(0);
            test.Check(memory22.people[0].generation==0 && TalkSeen22(0,Valley.Time,out _)==0,"retired pedestrian forgets opinion and sightings");
            ReleaseCamera();
        }
    }
}
#endif
