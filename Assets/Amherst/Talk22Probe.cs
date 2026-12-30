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
        IEnumerator TalkPhoto22(string name,Folk close=null)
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
            if(close!=null&&close.near>=0){
                var rig=folkPool[close.near];
                var face=rig.head.position+Vector3.up*.045f;
                var forward=Vector3.ProjectOnPlane(rig.head.rotation*rig.face61*Vector3.forward,Vector3.up).normalized;
                HoldCamera(face+forward*.72f,face,29);
            }
            yield return null;
            yield return Eyes125Capture(path,name);
            shotEye=eye; shotRotation=turn; shotFov=fov; shotCamera=held;
        }
        IEnumerator Eyes125Capture(string path,string name)
        {
            if(string.IsNullOrEmpty(path)||Valley.Headless)yield break;
            yield return new WaitForEndOfFrame();
            var picture=ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(path,"talk22-"+name+".png"),picture.EncodeToPNG());
            Destroy(picture);
        }

        IEnumerator Eyes125Probe(Talk22Probe test,Vector2 spot,float bearing)
        {
            int pairs=0,partialEyes=0;
            for(int i=0;i<folk9Bodies;i++){
                var body=folkPool[i*folkRigsPerPerson];
                if(body.left.eye&&body.right.eye)pairs++;
                else if(body.left.eye||body.right.eye)partialEyes++;
            }
            Debug.Log($"Eyes125 paired={pairs}/{folk9Bodies} single={partialEyes}");
            // Exercise both directions even when this crowd has no separate eye bones.
            float peak=0;
            bool leads=true;
            for(int sign=-1;sign<=1;sign+=2){
                float head=0;
                for(int i=1;i<=60;i++){
                    float aim=sign*Mathf.Min(32,i*175f/60);
                    float eyes=Eyes125Split(aim,head,1f/60);
                    head=aim-eyes;
                    if(i==1)leads&=sign*eyes>sign*head&&sign*head>=0;
                    peak=Mathf.Max(peak,Mathf.Abs(eyes));
                    if(i==60)leads&=Mathf.Abs(head-sign*25.6f)<.05f;
                }
            }
            test.Check(leads&&peak<=9,"Eyes125 supported turn leads and settles, peak="+peak);
            FolkClear();
            reactionAt22=ambientAt22=Valley.Time+100;
            var f=FolkMake(0,spot,bearing);
            f.state=FolkState.Standing;f.act=Doing.Talk;f.face=spot+Direction(bearing);
            f.wear=0;f.clock=100;f.pace=0;f.jogger=false;
            TalkKnow22(0).leaveAlone=Valley.Time+60;
            var at=data.World(spot,f.lift+.004f);
            var forward=Quaternion.Euler(0,bearing*Mathf.Rad2Deg,0)*Vector3.forward;
            var face=at+Vector3.up*(1.58f*f.scale);
            HoldCamera(face+forward*1.4f,face,42);
            yield return null;
            if(f.near<0){test.Check(false,"Eyes125 missing near rig");yield break;}
            int slot=f.near;
            var rig=folkPool[slot];
            var s=rig.steps48;
            bool paired=rig.left.eye&&rig.right.eye;
            var sample=new Folk9Pose();
            sample.Add(folk9Library.sets[folk9Female[f.rig]]["gestic_listen_neutral_01"],.31f,1);
            sample.Apply(rig.person);
            face=rig.head.position+Vector3.up*.045f;
            HoldCamera(face+Quaternion.AngleAxis(18,Vector3.up)*forward*.72f,face,28);
            string path=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            // The talk harness suppresses the street director. Step its actual sound turn here.
            for(int shot=0;shot<3;shot++){
                yield return null;
                if(f.near!=slot){test.Check(false,"Eyes125 lost close rig");yield break;}
                sample.Apply(rig.person);
                float clip=Eyes125Clip(rig);
                var left=paired?rig.left.eye.rotation:Quaternion.identity;
                var right=paired?rig.right.eye.rotation:Quaternion.identity;
                s.Eyes125Clear();
                f.life21Yaw=f.life21Pitch=0;
                Life21Look(f,Life21Focus.Sound,spot+Direction(bearing+32*Mathf.Deg2Rad)*4,2);
                int frames=shot==2?3:60;
                for(int i=0;i<frames;i++){
                    Life21TurnHead(f,rig,1f/60,out f.life21Yaw);
                    if(shot!=0)Eyes125Step(s,f.life21Yaw,true,paired,1f/60);
                }
                if(shot==0)rig.head.rotation=Quaternion.AngleAxis(f.life21Yaw,Vector3.up)*rig.head.rotation;
                else{
                    long start=GC.GetAllocatedBytesForCurrentThread();
                    Eyes125Pose(rig,f.life21Yaw,true,0);
                    long bytes=GC.GetAllocatedBytesForCurrentThread()-start;
                    if(shot==2)test.Check(bytes==0,"Eyes125 warm pose allocated bytes="+bytes);
                }
                float head=Eyes125Clip(rig),eyes=s.eyes125Aim-s.eyes125Head;
                Debug.Log($"Eyes125 shot={shot} clip={clip:F2} head={head:F2} eyes={eyes:F2} target={f.life21Yaw:F2}");
                if(shot!=0){
                    float turn=f.life21Yaw-Mathf.Clamp(clip,-20,20)*Mathf.SmoothStep(0,1,s.eyes125Focus);
                    var look=Quaternion.AngleAxis(turn,Vector3.up);
                    bool aligned=!paired||Quaternion.Angle(look*left,rig.left.eye.rotation)<.1f&&
                        Quaternion.Angle(look*right,rig.right.eye.rotation)<.1f;
                    test.Check(aligned&&Mathf.Abs(head+eyes-clip-turn)<.1f&&Mathf.Abs(eyes)<=9.01f&&
                        (paired||eyes==0),"Eyes125 sound turn counted once "+shot);
                }
                yield return Eyes125Capture(path,"eyes125-"+(shot==0?"before":shot==1?"after":"noise"));
            }
            Folk9Near(f,at,0);
            var first=rig.head.rotation;
            var firstLeft=paired?rig.left.eye.rotation:Quaternion.identity;
            var firstRight=paired?rig.right.eye.rotation:Quaternion.identity;
            Folk9Near(f,at,0);
            test.Check(Quaternion.Angle(first,rig.head.rotation)<.1f&&(!paired||
                Quaternion.Angle(firstLeft,rig.left.eye.rotation)<.1f&&Quaternion.Angle(firstRight,rig.right.eye.rotation)<.1f),
                "Eyes125 paused pose holds");
            f.life21LookFor=f.glanceUntil22=f.glanceYaw22=0;
            for(int i=0;i<30;i++)Eyes125Step(s,0,false,paired,1f/60);
            test.Check(s.eyes125Aim==0&&s.eyes125Head==0&&s.eyes125Focus==0,"Eyes125 releases");
            yield return null;
            sample.Apply(rig.person);
            yield return Eyes125Capture(path,"eyes125-released");
            Eyes125Pose(rig,-30,true,.04f);
            int bodyIndex=f.rig,oldId=f.id;
            FolkRemove(0);
            f=FolkMake(0,spot,bearing);
            f.rig=bodyIndex;
            FolkGiveRig(slot,0);
            test.Check(s.user==f.id&&f.id!=oldId&&s.eyes125Head==0&&s.eyes125Aim==0&&s.eyes125Focus==0,"Eyes125 immediate reuse");
            Folk9Near(f,at,0);
            HoldCamera(face+forward*3,face,42);
            yield return null;
            yield return Eyes125Capture(path,"eyes125-walk");
            HoldCamera(face+forward*(FolkMidRange+2),face,18);
            yield return null;
            test.Check(f.alive&&f.near<0,"Eyes125 far mesh releases rig");
            yield return Eyes125Capture(path,"eyes125-far");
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
            bool turned=false,clips=false,swapped=false,shown=false; int photo=-1;
            int eyes125Lines=0;
            float deadline=Time.realtimeSinceStartup+20;
            while (current22.scene?.kind==Kind.pair && Time.realtimeSinceStartup<deadline)
            {
                if (left.near>=0 && right.near>=0)
                {
                    var a=folk9States[folks[current22.a].near].idle;
                    var b=folk9States[folks[current22.b].near].idle;
                    turned|=left.glanceYaw22>3 && right.glanceYaw22< -3 &&
                        Vector3.Dot(folkPool[left.near].head.forward,folkPool[right.near].head.forward)<.8f;
                    clips|=a!=null && b!=null && a.name.Contains("gestic_talk") && b.name.Contains("gestic_listen");
                    swapped|=a!=null && b!=null && b.name.Contains("gestic_talk") && a.name.Contains("gestic_listen");
                    var l=folk9States[left.near];var r=folk9States[right.near];
                    if(l.eyes125Focus==1&&r.eyes125Focus==1&&current22.pause<=0&&
                        Mathf.Abs(l.eyes125Aim-left.glanceYaw22)<.1f&&Mathf.Abs(r.eyes125Aim-right.glanceYaw22)<.1f)
                        eyes125Lines|=1<<current22.line;
                }
                shown|=TalkBubble22(out _,out _,out float alpha) && alpha>.5f;
                if (current22.line!=photo && current22.elapsed>.7f && current22.pause<=0) {
                    photo=current22.line;
                    yield return TalkPhoto22("pair-line"+photo);
                    yield return TalkPhoto22("eyes125-line"+photo,left);
                }
                if (current22.line==1 && current22.elapsed>.85f) break;
                yield return null;
            }
            test.Check(turned && clips && swapped && shown,"pair turns heads, swaps talk/listen clips and shows a line");
            test.Check((eyes125Lines&3)==3,"Eyes125 both faces follow the selected turn across lines");
            if (current22.scene?.kind==Kind.pair)
            {
                int voice=current22.a;
                float at=Valley.Time;
                Vector2 before=player;
                player=left.map-ahead;
                TalkAdvance22(at,.01f);
                player=before;
                test.Check(current22.close && current22.lookUntil>at,"pair notices a close approach");
                yield return TalkPhoto22("eyes125-approach",left);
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
                looked|=p.step==1 && left.glanceUntil22>Valley.Time;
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
            yield return Eyes125Probe(test,mid,bearing);
            ReleaseCamera();
        }
    }
}
#endif
