#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// -fight30Probe (with -amherstTest -detail): punches to the end and the stomp, by script.
// Uses the stage helpers of Guns27Probe.cs. Pictures go to AMHERST_SHOTS_DIR, else AMHERST_OUTPUT.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed class Fight30Runner:MonoBehaviour{
            public void Begin(Homecoming game)=>StartCoroutine(game.Fight30Probe());
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Fight30ProbeBoot(){
            if(!Valley.Has("-fight30Probe"))return;
            var go=new GameObject("fight30 probe");
            DontDestroyOnLoad(go);
            go.AddComponent<Fight30Boot>();
        }
        sealed class Fight30Boot:MonoBehaviour{
            void Update(){
                if(Game==null||!Game.ready||!Game.street13On)return;
                Game.gameObject.AddComponent<Fight30Runner>().Begin(Game);
                Destroy(gameObject);
            }
        }

        int fight30Fails;
        void Fight30Check(bool ok,string what,string numbers){
            if(!ok)fight30Fails++;
            Debug.Log(ok?$"PROBE PASS fight30 {what} ({numbers})":$"PROBE FAIL fight30 {what} {numbers}");
        }
        IEnumerator Fight30Punch(){
            castTaps.Add(Key.Z);yield return null;castTaps.Remove(Key.Z);
        }
        void Fight30Face(Vector2 from,Vector2 at){
            player=lastPose=from;
            heading=bodyAngle=yaw=Heading(at-from);
        }
        // Beside whoever lies, 'far' metres from the hips, square to the body.
        void Fight30Beside(Rag10Body r,float far){
            var hips=r.doll.now[0];var chest=r.doll.now[2];
            var axis=new Vector2(chest.x-hips.x,hips.z-chest.z);
            axis=axis.sqrMagnitude>.001f?axis.normalized:Vector2.up;
            var at=new Vector2(hips.x,-hips.z);
            Fight30Face(at+new Vector2(-axis.y,axis.x)*far,at);
        }
        IEnumerator Fight30Settle(System.Func<Rag10Body> rag){
            for(float t=0;t<7;t+=Mathf.Min(.066f,Time.deltaTime)){
                var r=rag();
                if(r==null||r.frozen)yield break;
                street13Health=Street13MaxHealth;Guns27NoCars();
                yield return null;
            }
        }
        IEnumerator Fight30Picture(string name){
            yield return new WaitForEndOfFrame();
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR")??System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(folder!=null)ScreenCapture.CaptureScreenshot(Path.Combine(folder,"fight30-"+name+".png"));
            yield return null;
        }
        // One stomp from where the player stands, with a picture from the side at contact.
        IEnumerator Fight30Stomping(string name){
            yield return Fight30Punch();
            bool shot=false;
            for(float t=0;t<2&&fight30Stomp>=0;t+=Mathf.Min(.066f,Time.deltaTime)){
                if(!shot&&fight30Posed){
                    shot=true;
                    var right=Direction(bodyAngle+Mathf.PI*.5f);
                    HoldCamera(data.World(player+right*2.1f,.8f),fight30Point+Vector3.up*.35f,36);
                    yield return Fight30Picture(name);
                    ReleaseCamera();
                }
                street13Health=Street13MaxHealth;Guns27NoCars();
                yield return null;
            }
        }

        IEnumerator Fight30Hits32(){
            Guns27Empty();Guns27Stand();
            for(int run=0;run<2;run++)for(int side=0;side<4;side++){
                if(run!=0){castHeld.Add(Key.W);castHeld.Add(Key.LeftShift);}
                yield return Guns27Wait(run==0?.3f:.65f);
                castHeld.Clear();
                float speedBefore=m10Vel.magnitude,hp=street13Health;
                var start=player;
                var away=Direction(bodyAngle+side*Mathf.PI*.5f);
                var incoming=m10Vel;
                Street13Blow32(Street13FighterPunch,Heading(away));
                bool hit=Street13Hit36&&move277Recoil>0&&
                    Vector2.Dot((m10Vel-incoming).normalized,away)>.99f;
                yield return Guns27Wait(.32f);
                float push=Vector2.Dot(player-start,away);
                // A blow against a sprint takes speed away; it cannot throw the player back at once.
                bool against=Vector2.Dot(incoming,away)<-2;
                Fight30Check(hit&&(against||push>.03f)&&(run==0?speedBefore<.2f:speedBefore>2)&&
                    Mathf.Abs(hp-street13Health-Street13FighterPunch*Street13Tough)<.001f,
                    "one directional stagger",$"run={run} side={side} speed={speedBefore:F2} push={push:F3} cost={hp-street13Health:F2}");
            }
            for(int pass=0;pass<3;pass++){
                bool arrest=pass!=0,skip=pass==2;
                Teleport(guns27Spot,Heading(guns27Along));
                Guns27Empty();Guns27Stand();
                yield return Guns27Wait(.4f);
                int count=arrest?street13Arrests:street13KnockOuts;
                if(arrest){StreetSetStars(1);Street13Begin(2);}
                else{street13Health=1;Street13Blow32(Street13FighterPunch,bodyAngle);}
                yield return null;
                float deadline=Time.realtimeSinceStartup+16,firstBlack=-1,moved=-1;
                bool framed=false,still=true,pressed=false,down=Move10Limp;
                float narrowest=58;
                var eye=shotEye;var rotation=shotRotation;
                float elapsed=0;
                while(street13Outcome!=0&&Time.realtimeSinceStartup<deadline){
                    float t=street13OutcomeClock;
                    elapsed+=ride19Dt;
                    if(t<1.5f)narrowest=Mathf.Min(narrowest,lens.fieldOfView);
                    if(Street13Dark32>0&&firstBlack<0)firstBlack=t;
                    if(street13Moved&&moved<0)moved=t;
                    if(arrest&&t>.1f&&t<2){
                        var rig=activePerson;
                        still&=shotCamera&&arrestShot32&&(lens.transform.position-eye).sqrMagnitude<.0001f&&
                            Quaternion.Angle(lens.transform.rotation,rotation)<.1f;
                        framed|=t>.8f&&arrestOfficer32!=null&&
                            Vector3.Dot(arrestOfficer32.rig.body.position-walker.position,walker.forward)<-.4f&&
                            rig.left.wrist.position.y>rig.left.upper.position.y&&rig.right.wrist.position.y>rig.right.upper.position.y;
                    }
                    if(skip&&!pressed&&t>1.05f){pressed=true;yield return CastKey(Actions.Legacy(Cmd.JumpBrake));}
                    else yield return null;
                }
                Fight30Check(firstBlack>=(arrest?2:1.4f)&&firstBlack<(skip?4:arrest?2.15f:1.55f)&&
                    (arrest?framed&&still:down&&Mathf.Abs(narrowest-46)<.1f)&&moved>=2.8f&&(skip?pressed&&elapsed<3:elapsed>=4.8f&&moved<2.95f)&&
                    (arrest?street13Arrests:street13KnockOuts)==count+1,
                    "outcome scene",$"arrest={arrest} skip={skip} black={firstBlack:F2} moved={moved:F2} elapsed={elapsed:F2} framed={framed} still={still} down={down} lens={narrowest:F1}");
                var before=player;
                castHeld.Add(Key.W);yield return Guns27Wait(.45f);castHeld.Clear();
                Fight30Check(street13Outcome==0&&!shotCamera&&!Move10Limp&&walking&&street13Stars==0&&street13Health>0&&
                    (player-before).sqrMagnitude>.01f,"controls return",$"pass={pass} distance={(player-before).magnitude:F2}");
            }
        }

        IEnumerator Fight30Probe(){
            float t;
            yield return null;
            castHeld.Clear();castTaps.Clear();testThrottle=false;page=0;mute=true;
            if(Events16Host.Live!=null)Events16Host.Live.mugger20ProbeOff=true;
            // A long level stretch of through road.
            float longest=0;
            foreach(var road in data.roads){
                if(road.type<2)continue;
                for(int i=1;i<road.points.Length;i++){
                    Vector2 a=road.points[i-1],b=road.points[i];
                    float length=Vector2.Distance(a,b);
                    if(length<=longest||length>600||(a-new Vector2(0,500)).sqrMagnitude>2500*2500||data.spans.At((a+b)*.5f)!=null)continue;
                    longest=length;guns27From=a;guns27Along=(b-a)/length;
                }
            }
            guns27Spot=guns27From+guns27Along*20+new Vector2(-guns27Along.y,guns27Along.x)*1.6f;
            Teleport(guns27Spot,Heading(guns27Along));
            yield return Guns27Wait(4);
            Guns27Stand();
            for(t=0;t<10&&!(folkReady&&Rag10On&&Move10Active);t+=Mathf.Min(.066f,Time.deltaTime))yield return null;
            Fight30Check(folkReady&&Rag10On&&Move10Active,"ready",$"folk={folkReady} rag={Rag10On} move10={Move10Active}");

            // The same press must not get through while a phone, menu or text field owns it.
            castTaps.Add(Key.Z);castTaps.Add(Key.Semicolon);castTaps.Add(Key.E);
            bool liveKeys=Street13PunchPressed()&&Fight30StompKey()&&Events16Tap(Cmd.Interact);
            for(int ui=0;ui<3;ui++){
                up14=ui==0;window16=ui==1;typing=ui==2;street13Pressed=true;
                bool punch=Street13PunchPressed(),boot=Fight30StompKey(),use=Events16Tap(Cmd.Interact);
                Fight30Check(liveKeys&&!punch&&!boot&&!use&&!street13Pressed,"UI consumes combat and event input",$"ui={ui} punch={punch} stomp={boot} use={use}");
            }
            up14=window16=typing=false;castTaps.Clear();

            // ---- 1. a standing man, punches only
            {
                Guns27Empty();Guns27Stand();
                int slot=Guns27Person(player+guns27Along*1.1f,false);var f=folks[slot];
                int punches=0,floored=0;
                for(int k=0;k<16&&!Guns27Dead(f)&&f.alive;k++){
                    if(f.rag!=null){
                        yield return Fight30Settle(()=>f.rag);
                        if(f.rag!=null&&!f.rag.rising){Fight30Beside(f.rag,1.45f);floored++;}
                    }
                    if(f.rag==null){Guns27Hold(slot,f.map);Fight30Face(f.map-guns27Along*1.1f,f.map);}
                    else if(f.rag.rising)Fight30Face(f.map-guns27Along*1.45f,f.map);
                    street13Health=Street13MaxHealth;Guns27NoCars();
                    yield return null;
                    float had=f.guns27Hurt;
                    yield return Fight30Punch();
                    yield return Guns27Wait(.45f);
                    if(f.guns27Hurt>had||Guns27Dead(f))punches++;
                }
                Fight30Check(Guns27Dead(f)&&punches>=7&&punches<=11,"punches alone kill, about nine",$"punches={punches} on the floor={floored} dead={Guns27Dead(f)} hurt={f.guns27Hurt:F0}");
                yield return Guns27Wait(6);
                Fight30Check(f.alive&&f.rag!=null&&!f.rag.rising,"stays down",$"alive={f.alive} rag={f.rag!=null}");
            }
            // ---- 2. knocked down, then stomped
            {
                Guns27Empty();Guns27Stand();
                int slot=Guns27Person(player+guns27Along*1.1f,false);var f=folks[slot];
                yield return Guns27Wait(.3f);
                yield return Fight30Punch();
                yield return Guns27Wait(.45f);
                yield return Fight30Settle(()=>f.rag);
                Fight30Check(f.rag!=null,"one punch floors a passer-by",$"rag={f.rag!=null} hurt={f.guns27Hurt:F0}");
                int afterFall=street13Serial,stomps=0;float worst=0;bool hinted=false,added=true;
                for(int k=0;k<4&&f.rag!=null&&!Guns27Dead(f);k++){
                    yield return Fight30Settle(()=>f.rag);
                    if(f.rag==null||f.rag.rising)break;
                    Fight30Beside(f.rag,.8f);
                    yield return Guns27Wait(.4f);
                    hinted|=fight30Hint;
                    float had=f.guns27Hurt;
                    yield return Fight30Stomping("stomp"+k);
                    stomps++;worst=Mathf.Max(worst,fight30Gap<0?9:fight30Gap);
                    added&=Mathf.Abs(f.guns27Hurt-had-Fight30StompHarm)<.1f;
                }
                Fight30Check(Guns27Dead(f)&&stomps==3&&added,"three stomps finish them, 34 each",$"stomps={stomps} hurt={f.guns27Hurt:F0} dead={Guns27Dead(f)}");
                Fight30Check(f.street13LootId==f.id&&street13Serial==afterFall,"one payment for fall and death",$"serial={afterFall}>{street13Serial}");
                Fight30Check(stomps>0&&worst<.06f,"the sole is on the body",$"widest gap={worst:F3} m");
                Fight30Check(hinted&&!string.IsNullOrEmpty(fight30HintText),"the hint",$"'{fight30HintText}'");
            }
            // ---- 3. walking off breaks it off
            {
                Guns27Empty();Guns27Stand();
                int slot=Guns27Person(player+guns27Along*1.1f,false);var f=folks[slot];
                Rag10Hit(slot,Vector3.up,3);
                yield return Fight30Settle(()=>f.rag);
                if(f.rag!=null)Fight30Beside(f.rag,.8f);
                yield return Guns27Wait(.3f);
                yield return Fight30Punch();
                bool began=fight30Stomp>=0;
                castHeld.Add(Key.W);yield return null;yield return null;yield return null;
                bool off=fight30Stomp<0;
                castHeld.Remove(Key.W);
                yield return Guns27Wait(.5f);
                Fight30Check(began&&off&&f.guns27Hurt==0,"moving breaks the stomp off",$"began={began} off={off} hurt={f.guns27Hurt:F0}");
            }
            // The only witness is the officer, whose car is already empty.
            {
                Guns27Empty();Guns27Stand();StreetSetStars(1);
                var o=Guns27Cop(0,player+guns27Along*1.2f);
                Coop29StrikeOfficer(o,2,Fight30Bat,guns27Along);
                Fight30Check(o.rag!=null&&street13Stars==2,"lone officer sees the blow that floors them",$"stars={street13Stars} down={o.rag!=null}");
            }
            // ---- 4. an officer
            {
                Guns27Empty();Guns27Stand();
                var o=Guns27Cop(0,player+guns27Along*1.2f);
                int punches=0;
                for(int k=0;k<16&&!o.guns27Dead&&o.on;k++){
                    if(o.rag!=null){
                        yield return Fight30Settle(()=>o.rag);
                        if(o.rag!=null&&!o.rag.rising)Fight30Beside(o.rag,1.45f);
                    }else{Fight30Face(o.map-guns27Along*1.2f,o.map);}
                    street13Stars=1;street13Health=Street13MaxHealth;Guns27NoCars();o.arrest=0;
                    yield return null;
                    float had=o.guns27Hurt;
                    yield return Fight30Punch();
                    yield return Guns27Wait(.45f);
                    if(o.guns27Hurt>had||o.guns27Dead)punches++;
                }
                Fight30Check(o.guns27Dead&&punches<=11,"an officer dies of punches",$"punches={punches} hurt={o.guns27Hurt:F0} dead={o.guns27Dead}");
                StreetSetStars(0);
            }
            // A refused hit must leave the worker assigned, on their feet and unpaid.
            {
                Guns27Empty();Guns27Stand();
                int slot=Guns27Person(player+guns27Along*1.1f,false);var f=folks[slot];
                f.wear|=Worker22;f.act=Doing.Bus;
                int serial=street13Serial;
                Coop29Strike(slot,0,Fight30Jab,guns27Along);
                Fight30Check(Assigned22(f)&&f.rag==null&&f.guns27Hurt==0&&street13Serial==serial,
                    "worker keeps assignment and drops nothing",$"assigned={Assigned22(f)} down={f.rag!=null}");
            }
            // ---- 5. a child
            {
                Guns27Empty();Guns27Stand();
                int slot=Guns27Person(player+guns27Along*1.1f,false);var f=folks[slot];
                f.wear|=Child22;
                for(int k=0;k<3;k++){yield return Fight30Punch();yield return Guns27Wait(.45f);}
                Fight30Check(f.alive&&f.rag==null&&f.guns27Hurt==0&&!Guns27Dead(f),"a child is not hurt",$"rag={f.rag!=null} hurt={f.guns27Hurt:F0}");
            }
            // ---- 6. wounds stay, and heal after two minutes away
            {
                Guns27Empty();Guns27Stand();
                int slot=Guns27Person(player+guns27Along*8,false);var f=folks[slot];
                Fight30Harm(slot,40,false,default);
                yield return Guns27Wait(2);
                bool stayed=f.guns27Hurt==40;
                fight30Away[slot]=Fight30Heals-.5f;
                var home=player;player=lastPose=home-guns27Along*34;       // 42 m: out of healing reach, the crowd keeps them
                yield return Guns27Wait(2.5f);
                Fight30Check(stayed&&f.alive&&f.guns27Hurt==0,"a wound stays near, and is gone after two minutes away",$"stayed={stayed} alive={f.alive} hurt={f.guns27Hurt:F0}");
                player=lastPose=home;
            }
            yield return Fight30Hits32();
            Debug.Log($"AMHERST fight30 probe done, {fight30Fails} failed");
            Application.Quit(fight30Fails==0?0:3);
        }
    }
}
#endif
