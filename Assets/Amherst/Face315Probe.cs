#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using Amherst.Net16;
using UnityEngine;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        // Use the real scene lookup without starting a quest or advancing its clock.
        internal void Face315Stage(int kind,int act,Action sample){
            var saved=(events16LiveOn,events16Kind,events16Phase,events16Joined,events16Folk[0],fights84[0]);
            try{
                events16LiveOn=true;events16Kind=kind;events16Phase=0;events16Joined=false;
                events16Folk[0]=new Events16Folk{on=true,act84=(byte)act};fights84[0]=false;
                sample();
            }finally{
                (events16LiveOn,events16Kind,events16Phase,events16Joined,events16Folk[0],fights84[0])=saved;
            }
        }
    }

    public sealed partial class Homecoming
    {
        bool Face315Passed;
        int Face315Errors;
        bool Face315Check(bool ok,string detail){
            if(!ok)Face315Errors++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} face315 {detail}");
            return ok;
        }

        static float Face315Error(CastRig rig,Vector3 target){
            var direction=target-rig.body.position;
            return Mathf.Abs(Mathf.DeltaAngle(Face315Yaw(rig.person.face127.Forward),Face315Yaw(direction)));
        }

        // Borrow a slot only for synchronous samples. No game tick sees the test cast.
        void Face315Sample(CastRig rig,Transform listener,string group,int kind,int act){
            if(kind>=0){
                var host=Events16Host.Live;
                if(!Face315Check(host!=null,group+" event host"))return;
                rig.Face315Event=1;
                try{host.Face315Stage(kind,act,()=>Face315Measure(rig,listener,group,1271000));}
                finally{rig.Face315Event=0;}
                return;
            }
            var saved=(folks[0],folkPool[0],folkPoolUser[0],folkNearCount,folkNearPick[0],street13Officers[0]);
            try{
                int key=200302;
                switch(group){
                    case "Life21":case "Talk22":case "Driver":
                        var f=folks[0]=new Folk{alive=true,near=0,id=315,state=FolkState.Standing};
                        rig.Face315Folk=f;folkPool[0]=rig;folkPoolUser[0]=0;folkNearCount=1;folkNearPick[0]=0;
                        key=~f.id;break;
                    case "Mission":
                        rig.Face315Mission=new Missions13Actor{here=true,at=Move10Map(rig.body.position)};key=Voice133Channel;break;
                    case "Officer":
                        street13Officers[0]=new Street13Officer{on=true,rig=rig,cop=-1};key=1000;break;
                    case "Dealer":key=200320;break;
                }
                Face315Measure(rig,listener,group,key);
            }finally{
                (folks[0],folkPool[0],folkPoolUser[0],folkNearCount,folkNearPick[0],street13Officers[0])=saved;
                rig.Face315Folk=null;rig.Face315Mission=null;
            }
        }

        // Measure the rendered bones, including the native rotation of each imported head.
        void Face315Measure(CastRig rig,Transform listener,string group,int key){
            const string words="Can you come here for a minute? I need your help with something.";
            int count=Face315Count;
            Face127Say(key,rig.head,rig.head.position,words,"calm",duration:3.75f,Face315Seat:Coop16Me);
            for(int i=face127LineCount-1;i>=0;i--)if(face127Lines[i].text==words){
                Face315Line(ref face127Lines[i]);
                Face127Remove(i);
                break;
            }
            if(!Face315Check(Face315Count==count+1,group+" speech bound"))return;
            var turn=Face315Turns[--Face315Count];
            Face315Turns[Face315Count]=default;
            if(!Face315Check(turn.rig==rig&&turn.seat==Coop16Me&&turn.speaker==key&&
                Face315Job(rig,key,turn.group)==Face315Reason.Address,group+" addresses listener"))return;
            turn.partner=listener;
            const float step=1f/60;
            var origin=rig.body.position;
            var initial=rig.person.face127.Forward;
            var facing=Vector3.ProjectOnPlane(initial,Vector3.up).normalized;
            var before=rig.head.rotation;
            var left=rig.left.ankle.position;var right=rig.right.ankle.position;
            var toeL=rig.left.toe.position;var toeR=rig.right.toe.position;
            float peak=0,slide=0,first=180,last=180,arc=0,held=180;
            int steps=0;
            bool active=true;
            long ticks=0,bytes=0;
            int samples=0;
            for(int n=1;n<=400&&active;n++){
                float angle=120+180*Mathf.Clamp01((n-60)/150f);
                listener.position=origin+Face315Spin(angle)*facing*3+Vector3.up*1.6f;
                if(n<=225)turn.hold=1.2f;
                int was=turn.motion.swing;
                long allocated=GC.GetAllocatedBytesForCurrentThread();
                long start=Stopwatch.GetTimestamp();
                turn.pose.Restore(rig);
                active=Face315Advance(ref turn,step);
                if(n>8){
                    ticks+=Stopwatch.GetTimestamp()-start;
                    bytes+=GC.GetAllocatedBytesForCurrentThread()-allocated;
                    samples++;
                }
                var rot=rig.head.rotation;
                peak=Mathf.Max(peak,Quaternion.Angle(before,rot));before=rot;
                int swing=turn.motion.swing;
                if(was!=0&&swing==0)steps++;
                if(was<0||swing<0){left=rig.left.ankle.position;toeL=rig.left.toe.position;}
                if(was>0||swing>0){right=rig.right.ankle.position;toeR=rig.right.toe.position;}
                if(turn.motion.settle==0){
                    slide=Mathf.Max(slide,Vector3.Distance(left,rig.left.ankle.position));
                    slide=Mathf.Max(slide,Vector3.Distance(right,rig.right.ankle.position));
                    slide=Mathf.Max(slide,Vector3.Distance(toeL,rig.left.toe.position));
                    slide=Mathf.Max(slide,Vector3.Distance(toeR,rig.right.toe.position));
                }
                float error=Face315Error(rig,listener.position);
                if(n==48)first=error;
                if(n>=60&&n<=210)arc=Mathf.Max(arc,error);
                if(n==225)last=error;
                if(n==293)held=error;
            }
            float home=Vector3.Angle(initial,rig.person.face127.Forward);
            turn.pose.Restore(rig);
            double ms=ticks*1000d/Stopwatch.Frequency/Math.Max(samples,1);
            Face315Check(!active&&home<1&&first<12&&arc<23&&last<12&&held<12&&peak<6&&slide<.02f&&steps>=4,
                $"{group} at800ms={first:F2} arcMax={arc:F2} end={last:F2} hold={held:F2} home={home:F2} steps={steps} slipMm={slide*1000:F2} peak={peak:F2}");
            Face315Check(bytes==0&&ms<=.05,$"{group} meanMs={ms:F4} allocated={bytes}");
        }

        void Face315Exceptions(CastRig rig,CastRig other){
            var origin=rig.body.position;
            var target=origin-rig.body.forward*3+Vector3.up*1.5f;
            Face315Motion motion=default;
            Face315Pose pose=default;
            foreach(Face315Reason reason in Enum.GetValues(typeof(Face315Reason))){
                if(reason is Face315Reason.Address or Face315Reason.Seated)continue;
                var head=rig.head.rotation;var spine=rig.spine.rotation;var hips=rig.pelvis.rotation;
                rig.Face315Activity=reason;
                bool changed=Face315Job(rig,0,null)!=reason;
                for(int n=0;n<48;n++)
                    changed|=Face315Move(rig,ref motion,ref pose,target,reason,true,0,1f/60);
                Face315Check(!changed&&head==rig.head.rotation&&spine==rig.spine.rotation&&hips==rig.pelvis.rotation,
                    "stays on task "+reason);
            }
            foreach(var row in new (int kind,int actor,int act,Face315Reason reason)[]{
                (5,0,0,Face315Reason.Music),(25,0,1,Face315Reason.Riding),(27,0,4,Face315Reason.Hands),
                (28,0,6,Face315Reason.Performing),(35,0,16,Face315Reason.Riding),(37,0,1,Face315Reason.Performing),
                (43,0,2,Face315Reason.Pointing),(46,0,10,Face315Reason.Seated),(52,0,3,Face315Reason.Aiming),
                (57,1,2,Face315Reason.Reading),(62,0,6,Face315Reason.Reading)})
                Face315Check(Events16Host.Face315Act(row.kind,row.actor,row.act,0,true)==row.reason,
                    $"scene {row.kind} act {row.act} {row.reason}");
            rig.Face315Activity=Face315Reason.Address;
            rig.seat.Apply(.2f);
            var a=rig.left.ankle.position;var b=rig.right.ankle.position;
            for(int n=0;n<60;n++){
                pose.Restore(rig);
                Face315Move(rig,ref motion,ref pose,target,Face315Reason.Seated,true,0,1f/60);
            }
            float shoulder=Vector3.Angle(rig.body.forward,Vector3.ProjectOnPlane(rig.person.face127.Forward,Vector3.up));
            Face315Check(a==rig.left.ankle.position&&b==rig.right.ankle.position&&shoulder>65&&shoulder<90,
                $"seated shoulder={shoulder:F1}");
            pose.Restore(rig);
            rig.idle.Apply(.2f);other.idle.Apply(.2f);
            other.body.SetPositionAndRotation(origin+rig.body.right*1.5f,rig.body.rotation);
            var one=new Face315Turn{rig=rig,partner=other.head,hold=2};
            var two=new Face315Turn{rig=other,partner=rig.head,hold=2};
            for(int n=0;n<60;n++){
                one.pose.Restore(rig);two.pose.Restore(other);
                Face315Advance(ref one,1f/60);Face315Advance(ref two,1f/60);
            }
            Face315Check(Face315Error(rig,other.head.position)<12&&Face315Error(other,rig.head.position)<12,
                "two speakers keep looking at each other");
            one.pose.Restore(rig);two.pose.Restore(other);
        }

        void Handoff428(CastRig first,CastRig next){
            var lines=(Face127Line[])face127Lines.Clone();
            var turns=(Face315Turn[])Face315Turns.Clone();
            var counts=(face127LineCount,face127LineFrame,Face315Count);
            var crowd=(folks[0],folkPool[0],folkPoolUser[0],folkNearCount,folkNearPick[0],events16Cast);
            var mission=(candidoMan,candidoLineLeft,missions13Speaker,missions13Said1,missions13SaidLeft,
                voice133Duration,face127MissionPending,Face315MissionSeat);
            const string words="Can you hear me over there?";
            void Reset(){
                Array.Clear(face127Lines,0,face127Lines.Length);
                Array.Clear(Face315Turns,0,Face315Turns.Length);
                face127LineCount=Face315Count=0;
            }
            void Say(int key,int seat=1){
                Face127Say(key,first.head,first.head.position,words,"calm",duration:3,Face315Seat:seat);
                Face315Line(ref face127Lines[0]);
            }
            bool Bound(CastRig rig,int seat)=>face127LineCount==1&&Face127Speaking(rig.head)&&
                Face315Count==1&&Face315Turns[0].rig==rig&&Face315Turns[0].seat==seat&&
                Face315Turns[0].owner.Matches(rig)&&Face315Turns[0].hold>1;
            void Reject(string label){
                Face315Turns[0].hold=.25f;
                Face315Line(ref face127Lines[0]);
                Face315Check(face127LineCount==1&&!Face127Speaking(first.head)&&Face315Count==1&&
                    Face315Turns[0].hold==.25f&&!Face315Advance(ref Face315Turns[0],1f/60),label+" rejects active line");
                Face315Count=0;
            }
            try{
                Reset();
                var a=new Missions13Actor{name="A",here=true,at=Move10Map(first.body.position)};
                var b=new Missions13Actor{name="B",here=true,at=a.at};
                first.Face315Mission=a;
                Face315Address(first,1,Voice133Channel);
                first.Face315Mission=b;
                Face315Check(Face315Count==1&&!Face315Advance(ref Face315Turns[0],1f/60),"mission drops hold alone");

                Reset();
                first.Face315Mission=a;
                a.body=new Missions13Body{rig=first};
                Say(Voice133Channel);
                Face315Check(Bound(first,1),"mission A addresses seat 1");
                first.Face315Mission=b;
                Reject("mission B");
                next.Face315Mission=a;
                a.body=new Missions13Body{rig=next};
                Face315Line(ref face127Lines[0]);
                Face315Check(Bound(next,1)&&!Face127Speaking(first.head),"mission A keeps listener in new body");
                Face315Count=0;
                Say(Voice133Channel,0);
                Face315Check(Bound(first,0),"mission B starts its own line");

                Reset();
                // The guest has the caption and listener before the actor picture.
                candidoMan=a;a.body=null;candidoLineLeft=3;
                missions13Speaker=a.name;missions13Said1=words;missions13SaidLeft=2;voice133Duration=3;
                Face315MissionSeat=1;face127MissionPending=true;
                Face127MissionLine();
                Face315Check(face127MissionPending&&face127LineCount==0,"guest waits for mission actor");
                a.body=new Missions13Body{rig=next};
                next.Face315Mission=b;
                Face127MissionLine();
                Face315Check(face127MissionPending&&face127LineCount==0,"guest ignores previous occupant");
                next.Face315Mission=a;
                Face127MissionLine();
                Face315Line(ref face127Lines[0]);
                Face315Check(!face127MissionPending&&Bound(next,1)&&Valley.Time-face127Lines[0].began>.9f,
                    "late guest snapshot keeps seat and elapsed speech");
                first.Face315Mission=next.Face315Mission=null;

                Reset();
                var f=folks[0]=new Folk{alive=true,near=0,id=428,state=FolkState.Standing};
                first.Face315Folk=f;folkPool[0]=first;folkPoolUser[0]=0;folkNearCount=1;folkNearPick[0]=0;
                Say(~f.id);
                Face315Check(Bound(first,1),"crowd A addresses seat 1");
                f.id++;
                Reject("crowd B");
                first.Face315Folk=null;
                f.id--;next.Face315Folk=f;folkPool[0]=next;
                Face315Line(ref face127Lines[0]);
                Face315Check(Bound(next,1),"crowd A keeps listener in new body");
                next.Face315Folk=null;

                Reset();
                var slot=new Events16Rig{folk=0,held=first,root=first.body.gameObject};
                events16Cast=new[]{slot};
                first.Face315Event=1;
                Say(1271000);
                Face315Check(Bound(first,1),"event A addresses seat 1");
                first.Face315Event=2;slot.folk=1;
                Reject("event B");
                next.Face315Event=1;slot.folk=0;slot.held=next;slot.root=next.body.gameObject;
                Face315Line(ref face127Lines[0]);
                Face315Check(Bound(next,1),"event A keeps listener in new body");
            }finally{
                first.Face315Mission=next.Face315Mission=null;
                first.Face315Folk=next.Face315Folk=null;first.Face315Event=next.Face315Event=0;
                (candidoMan,candidoLineLeft,missions13Speaker,missions13Said1,missions13SaidLeft,
                    voice133Duration,face127MissionPending,Face315MissionSeat)=mission;
                (folks[0],folkPool[0],folkPoolUser[0],folkNearCount,folkNearPick[0],events16Cast)=crowd;
                lines.CopyTo(face127Lines,0);turns.CopyTo(Face315Turns,0);
                (face127LineCount,face127LineFrame,Face315Count)=counts;
            }
        }

        IEnumerator Face315Probe(){
            Face315Errors=0;Face315Passed=false;
            if(!Face315Check(!Valley.Headless,"graphics available"))yield break;
            var writer=new Net16Writer(256);var reader=new Net16Reader();
            for(int i=0;i<=Net16Session.MaxPeers+1;i++){
                var say=new Coop29Say{speaker=1,index=65535,text="Hello",tenths=28,Face315Audience=i};
                say.Write(writer.Reset());
                var copy=new Coop29Say();
                Face315Check(copy.Read(reader.Set(writer.Data,0,writer.Length))&&copy.Face315Audience==i&&
                    copy.speaker==1&&copy.index==say.index&&copy.tenths==28&&copy.text==say.text,"crowd audience "+i);
            }
            var officer=new Coop29Say{speaker=2,index=0,text="Wait",tenths=2,Face315Audience=Net16Session.MaxPeers};
            officer.Write(writer.Reset());
            var received=new Coop29Say();
            Face315Check(received.Read(reader.Set(writer.Data,0,writer.Length))&&received.speaker==2&&
                received.Face315Audience==officer.Face315Audience,"officer audience");
            officer.Face315Audience++;
            officer.Write(writer.Reset());
            Face315Check(!received.Read(reader.Set(writer.Data,0,writer.Length)),"invalid officer audience");
            var until=Time.realtimeSinceStartupAsDouble+90;
            while(!folkReady&&Time.realtimeSinceStartupAsDouble<until)yield return null;
            if(!Face315Check(folkReady,"standard cast ready"))yield break;
            Talk16ProbeTakeControl();
            Valley.RequestHour(12,true);Valley.RequestWeather(0,true);
            var near=new Vector2(-389.5f,1575);
            Talk16ProbeStand(near,0);
            for(int n=0;n<360&&(n<45||Talk16ProbeQueued);n++)yield return null;
            Vector2 spot=default,axis=default;
            for(int radius=0;radius<=42&&axis==default;radius+=2)for(int k=0;k<24&&axis==default;k++){
                var p=near+WorldData.Direction(k*Mathf.PI/12)*radius;
                if(folkWalks.Kind(p)!=FolkWalks.Walk||!StreetClear(p)||town.InBuilding(p))continue;
                var point=data.World(p,town.WalkLift(p));
                for(int j=0;j<24;j++){
                    var d=WorldData.Direction(j*Mathf.PI/12);
                    var eye=point+new Vector3(d.x*3,1.32f,-d.y*3);
                    if(!Still163Street(p,d,1)||!ClearTalk32(point+Vector3.up*1.62f,eye)||
                        !ClearTalk32(point+Vector3.up*.15f,eye)||!StreetClear(p+d*5))continue;
                    spot=p;axis=d;break;
                }
            }
            if(!Face315Check(axis!=default,"clear fixed view"))yield break;
            Talk16ProbeStand(spot+axis*5,WorldData.Heading(-axis));
            var crowd=(folkPrefill,folkTarget,folkCheck,anchorClock);
            FolkClear();folkCentre=FolkEye;folkPrefill=folkTarget=0;folkCheck=anchorClock=1e6f;
            Events20ProbeOfferDrop();
            var stage=new GameObject("Face315 cast");
            var listener=new GameObject("Face315 listener").transform;listener.SetParent(stage.transform);
            var center=data.World(spot,town.WalkLift(spot));
            var front=new Vector3(axis.x,0,-axis.y);
            var eyePos=center+front*3+Vector3.up*1.32f;
            var aim=center+Vector3.up*.99f;
            var old=auditTarget;
            var capture=Time.captureDeltaTime;
            var photo=TestPicture(1024,1024);
            var pixels=new Texture2D(1024,1024,TextureFormat.RGB24,false);
            var frame=new WaitForEndOfFrame();
            var folder=Path.Combine(TestFolder,"face315");Directory.CreateDirectory(folder);
            void Save(string name){
                ReadPicture(photo,pixels);
                File.WriteAllBytes(Path.Combine(folder,name+".jpg"),pixels.EncodeToJPG(94));
            }
            var cases=new (string name,int kind,int act)[]{
                ("Mission",-1,0),("Lord124",52,2),("Campus124",46,7),("Routes124",43,0),("Dealer",-1,0),
                ("Talk22",-1,0),("Life21",-1,0),("ODD84",37,0),("POND84",21,0),("TOWN84",25,0),
                ("ROAD84",30,0),("Civic124",42,0),("Exhibits124",51,0),("Valley127",56,1),
                ("Verse127",62,1),("Events16",1,0),("Events20",11,0),("Officer",-1,0),("Driver",-1,0),
                ("Organizer",-1,0),("Live23",-1,0)
            };
            var actors=new CastRig[5];
            try{
                lens.targetTexture=auditTarget=photo;Time.captureDeltaTime=1f/60;
                HoldCamera(eyePos,aim,42);CutHistory();
                for(int i=0;i<cases.Length;i++){
                    int index=i%actors.Length;
                    var rig=actors[index]??=new CastRig(folk9Prefabs[index%folk9Bodies],stage.transform,index);
                    rig.body.SetPositionAndRotation(center,Face315Spin(-120)*Quaternion.LookRotation(front));
                    rig.body.gameObject.SetActive(true);
                    rig.idle.Apply(.2f);
                    Face315Sample(rig,listener,cases[i].name,cases[i].kind,cases[i].act);
                    rig.body.gameObject.SetActive(false);
                    yield return null;
                }
                actors[0].body.gameObject.SetActive(true);actors[1].body.gameObject.SetActive(true);
                Face315Exceptions(actors[0],actors[1]);
                Handoff428(actors[0],actors[1]);
                actors[0].body.gameObject.SetActive(false);actors[1].body.gameObject.SetActive(false);
                int[] keys={Voice133Channel,1271000,124046,124043,200320};
                for(int i=0;i<actors.Length;i++){
                    var rig=actors[i];rig.body.gameObject.SetActive(true);
                    rig.body.SetPositionAndRotation(center,Face315Spin(-120)*Quaternion.LookRotation(front));
                    rig.idle.Apply(.2f);
                    rig.body.rotation=Face315Spin(Mathf.DeltaAngle(Face315Yaw(rig.person.face127.Forward),Face315Yaw(front))-120)*rig.body.rotation;
                    CutHistory();
                    for(int n=0;n<12;n++)yield return frame;
                    Save(cases[i].name+"-before");
                    const string words="I was wondering when you would get here. Come take a look.";
                    Face127Say(keys[i],rig.head,rig.head.position,words,"calm",duration:3,Face315Seat:Coop16Me);
                    for(int n=1;n<=48;n++){
                        yield return frame;
                        if(i==0&&n<=40)Save($"frame-{n-1:D2}");
                    }
                    Save(cases[i].name+"-after");
                    Face315Check(Face315Error(rig,activePerson.head.position)<12&&
                        Vector3.Dot(rig.person.face127.Forward,front)>.8f,cases[i].name+" caption faces listener");
                    Face127Stop(words);rig.body.gameObject.SetActive(false);
                    yield return null;
                }
                Face315Passed=Face315Errors==0;
                Face315Check(Face315Passed,"done");
            }finally{
                Time.captureDeltaTime=capture;
                (folkPrefill,folkTarget,folkCheck,anchorClock)=crowd;
                ReleaseCamera();lens.targetTexture=auditTarget=old;
                photo.Release();Destroy(photo);Destroy(pixels);Destroy(stage);
            }
        }
    }
}
#endif
