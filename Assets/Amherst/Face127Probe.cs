#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Rendering;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // -amherstTest -detail -face127Probe. The shot clock follows playback, even on a slow machine.
        bool face127Passed;

        struct Face127Correlation
        {
            internal int count;
            double x,y,xx,yy,xy;
            internal void Add(float mouth,float[] pcm,int sample,int rate,int channels){
                // Measure a fresh 50 ms window of the recording independently of the animation data.
                int a=Math.Max(0,sample-rate/40)*channels,b=Math.Min(pcm.Length/channels,sample+rate/40)*channels;
                if(a>=b)return;
                double energy=0;
                for(int i=a;i<b;i++)energy+=pcm[i]*pcm[i];
                double rms=Math.Sqrt(energy/(b-a));
                count++;x+=mouth;y+=rms;xx+=mouth*mouth;yy+=rms*rms;xy+=mouth*rms;
            }
            internal double Value=>(count*xy-x*y)/Math.Sqrt(Math.Max(1e-20,(count*xx-x*x)*(count*yy-y*y)));
        }

        // A renderer can accept weights even when an import lost every matching UV.
        static bool Face127Geometry(CastRig actor,Mesh baked,List<Vector3> points,out int upper,out int lower){
            var skin=actor.person.skin;
            var mesh=skin.sharedMesh;
            var delta=new Vector3[mesh.vertexCount];
            var up=actor.body.up;
            var world=skin.transform.localToWorldMatrix;
            upper=lower=-1;
            float rise=0,drop=0,spread=0,blink=0;
            if(baked){skin.BakeMesh(baked,false);baked.GetVertices(points);}
            for(int k=0;k<3;k++){
                mesh.GetBlendShapeFrameVertices(k,0,delta,null,null);
                for(int j=0;j<delta.Length;j++){
                    var step=world.MultiplyVector(delta[j]);
                    if(k==1){spread=Mathf.Max(spread,step.sqrMagnitude);continue;}
                    if(k==2){blink=Mathf.Max(blink,step.sqrMagnitude);continue;}
                    float mm=1000*Vector3.Dot(step,up);
                    rise=Mathf.Max(rise,mm);drop=Mathf.Max(drop,-mm);
                }
                if(k!=0||!baked||rise<=.5f||drop<=6)continue;
                // The upper lip rises at the seam. The chin also drops, so pair the nearest opposing edges.
                float best=float.PositiveInfinity;
                for(int a=0;a<delta.Length;a++){
                    if(1000*Vector3.Dot(world.MultiplyVector(delta[a]),up)<rise*.95f)continue;
                    for(int b=0;b<delta.Length;b++){
                        if(1000*Vector3.Dot(world.MultiplyVector(delta[b]),up)>-drop*.95f)continue;
                        float distance=world.MultiplyVector(points[a]-points[b]).sqrMagnitude;
                        if(distance<best){best=distance;upper=a;lower=b;}
                    }
                }
            }
            Debug.Log($"face127 {actor.body.name} jaw mm down={drop:F2} up={rise:F2} wide={1000*Mathf.Sqrt(spread):F2} blink={1000*Mathf.Sqrt(blink):F2}");
            return drop>6&&rise>.5f&&spread>0&&blink>0;
        }

        // Read the same URP texture as the shutter, after the camera has settled.
        IEnumerator Heads160Motion(string label,Action<float> smear189Result=null){
            float scale=gfx15Asset?gfx15Asset.renderScale:1;
            int width=(int)(lens.pixelWidth*scale),height=(int)(lens.pixelHeight*scale);
            var vectors=new RenderTexture(width,height,0,RenderTextureFormat.RGHalf);
            RTHandle target=null;
            try{
                Require(vectors.Create(),"heads160 motion target");
                target=RTHandles.Alloc(vectors);
                blur130Pass=new Blur130VectorPass(this,target);
                blur130Missing=null;
                blur129Capture=true;
                RenderPipelineManager.beginCameraRendering+=Blur130Capture;
                var end=new WaitForEndOfFrame();
                yield return end;
                yield return end;
                Require(blur129Copied==Time.frameCount,blur130Missing??"heads160 missing motion pass");
                var read=AsyncGPUReadback.Request(vectors,0,width/2-4,9,height/2-4,9,0,1,TextureFormat.RGFloat);
                read.WaitForCompletion();
                Require(!read.hasError,"heads160 motion readback failed");
                float peak=0;
                var size=new Vector2(width,height);
                foreach(var velocity in read.GetData<Vector2>())
                    peak=Mathf.Max(peak,Vector2.Scale(size,velocity).magnitude);
                Debug.Log($"heads160 {label} peak motion in center 9x9 = {peak:F2} px");
                if(smear189Result!=null)smear189Result(peak);
                else Require(peak<4,"heads160 excessive standing face motion "+label);
            }finally{
                RenderPipelineManager.beginCameraRendering-=Blur130Capture;
                blur129Capture=false;blur130Pass=null;
                target?.Release();vectors.Release();Destroy(vectors);
            }
        }

        IEnumerator Face127Probe(){
            int errors=0;
            bool Check(bool ok,string what){
                if(!ok)errors++;
                Debug.Log($"PROBE {(ok?"PASS":"FAIL")} face127 {what}");
                return ok;
            }
            if(!Check(!Valley.Headless,"graphics and audio available"))yield break;
            double deadline=Time.realtimeSinceStartupAsDouble+120;
            while((!Voice76.Ready76||!folkReady)&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
            if(!Check(Voice76.Ready76&&folkReady&&Danny27Prefab(),"voices and cast ready"))yield break;
            var lines=new[]{
                Voice76.Find76("You checked the pockets? You checked the pockets. Unbelievable. There was a mint in there.",301),
                Voice76.Find76("Thanks for the draft. Bet, I got it from here.",302),
                Voice76.Find76("You're the reason people cross the street.",312),
                Voice76.Pick76("police.foot.hands.commanding",OfficerVoice76(0))
            };
            for(int i=0;i<lines.Length;i++)if(!Check(lines[i]?.clip,"recording "+i))yield break;
            // Keep the original twelve pictures of the first take, then check eleven more performances.
            var takes=new Voice76.Line76[12];
            takes[0]=lines[0];
            int found=1;
            var first=Voice76.Loop80(lines[0].group,0);
            for(int i=0;found<takes.Length;i++){
                var take=Voice76.Loop80(lines[0].group,i);
                if(take==null||i>0&&take==first)break;
                if(take.voice==lines[0].voice&&take!=lines[0]&&take.clip)takes[found++]=take;
            }
            if(!Check(found==takes.Length,"twelve recordings"))yield break;
            Talk16ProbeTakeControl();
            var near=new Vector2(-389.5f,1575);
            Talk16ProbeStand(near,0);
            for(int i=0;i<360&&(i<40||Talk16ProbeQueued);i++)yield return null;
            bool StreetPortrait(out Vector2 mark,out Vector2 facing){
                for(int r=0;r<=45;r+=2)for(int k=0;k<24;k++){
                    var p=near+WorldData.Direction(k*Mathf.PI/12)*r;
                    if(folkWalks.Kind(p)!=FolkWalks.Walk||!StreetClear(p)||town.InBuilding(p))continue;
                    var aim=data.World(p,1.65f+town.WalkLift(p));
                    for(int j=0;j<24;j++){
                        var d=WorldData.Direction(j*Mathf.PI/12);
                        if(!Still163Street(p,d,1)||!ClearTalk32(aim,aim+new Vector3(d.x,0,-d.y)*6))continue;
                        mark=p;facing=d;return true;
                    }
                }
                mark=facing=default;return false;
            }
            if(!Check(StreetPortrait(out var spot,out var bearing),"clear street portrait"))yield break;
            Talk16ProbeStand(spot+bearing*8,WorldData.Heading(-bearing));
            // The long recording pass gives walkers time to return to the portrait.
            var crowd=(folkPrefill,folkTarget,folkCheck,anchorClock);
            FolkClear();folkCentre=FolkEye;folkPrefill=folkTarget=0;folkCheck=anchorClock=1e6f;
            Events20ProbeOfferDrop();
            mute=false;
            var stage=new GameObject("Face127 probe");
            var cast=new CastRig[9];
            var center=data.World(spot,town.WalkLift(spot));
            var front=new Vector3(bearing.x,0,-bearing.y);
            var right=Vector3.Cross(Vector3.up,front);
            var frame=new WaitForEndOfFrame();
            var old=auditTarget;
            var pictures=new Texture2D[20];
            var stamps=new int[12];
            var weights=new float[12];
            var gaps=new float[12];
            var captured=new bool[pictures.Length];
            var face132Shots=new[]{"near","blink","caption","four-meters"};
            var baked=new Mesh();
            var points=new List<Vector3>();
            var photo=TestPicture(768,768);
            lens.targetTexture=auditTarget=photo;
            void Capture(int index){ReadPicture(photo,pictures[index]);captured[index]=true;}
            try{
                for(int i=0;i<pictures.Length;i++)pictures[i]=new Texture2D(photo.width,photo.height,TextureFormat.RGB24,false);
                int shots=0,portraits=0;
                for(int i=0;i<cast.Length;i++){
                    var actor=cast[i]=i switch{
                        0=>new CastRig(3,stage.transform),
                        1=>new CastRig(danny27Model,stage.transform,1),
                        2=>new CastRig(1,stage.transform),
                        3=>new CastRig(Police28Prefab(0),stage.transform,0),
                        4=>new CastRig(0,stage.transform),
                        _=>new CastRig(folk9Prefabs[(i-5)%folk9Bodies],stage.transform,i)
                    };
                    actor.body.SetPositionAndRotation(center,Quaternion.LookRotation(front));
                    actor.body.gameObject.SetActive(true);
                    actor.idle.Apply(.2f);
                    var lips=Break61Mouth(actor,out var forward);
                    var aim=lips+Vector3.up*.048f;
                    HoldCamera(aim+forward*.71f,aim,29);
                    CutHistory();
                    deadline=Time.realtimeSinceStartupAsDouble+8;
                    for(int n=0;(n<10||!Face127Ready(actor))&&Time.realtimeSinceStartupAsDouble<deadline;n++)yield return frame;
                    if(!Check(Face127Ready(actor),"ready "+actor.body.name))yield break;
                    var face=actor.person.face127;
                    Check(face.skin.sharedMesh.blendShapeCount==face.face132Count&&
                        (!face.teeth||face.teeth.sharedMesh&&face.teeth.sharedMesh.blendShapeCount>=1)&&
                        (!face.brows||face.brows.sharedMesh&&face.brows.sharedMesh.blendShapeCount>=3),"complete parts "+face.model);
                    if(i==1)Check(face.skin.sharedMesh.blendShapeCount==6,"Danny retains original shapes");
                    Check(Face127Geometry(actor,i==0?baked:null,points,out int upper,out int lower),"shape motion "+actor.body.name);
                    if(i==0&&!Check(upper>=0&&lower>=0,$"center lip vertices {upper} {lower}"))yield break;
                    for(int t=0;i<lines.Length&&t<(i==0?takes.Length:1);t++){
                        var line=i==0?takes[t]:lines[i];
                        var stats=new Face127Correlation();
                        var measured=new Face127Correlation();
                        float[] pcm=null;
                        if(i==0){
                            using(var request=UnityWebRequestMultimedia.GetAudioClip(new Uri(line.path).AbsoluteUri,AudioType.OGGVORBIS)){
                                ((DownloadHandlerAudioClip)request.downloadHandler).compressed=false;
                                yield return request.SendWebRequest();
                                if(!Check(request.result==UnityWebRequest.Result.Success,"local PCM "+line.file))yield break;
                                var copy=DownloadHandlerAudioClip.GetContent(request);
                                try{
                                    deadline=Time.realtimeSinceStartupAsDouble+8;
                                    if(copy.loadState==AudioDataLoadState.Unloaded)copy.LoadAudioData();
                                    while(copy.loadState==AudioDataLoadState.Loading&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
                                    pcm=new float[copy.samples*copy.channels];
                                    if(!Check(copy.frequency==line.clip.frequency&&copy.channels==line.clip.channels&&
                                        copy.GetData(pcm,0),"matching PCM sample format"))yield break;
                                }finally{Destroy(copy);}
                            }
                        }
                        int key=1270000+i;
                        if(!Check(Voice76.Play76(line,key,2,actor.head.position,35,actor.head),"playing "+line.file))yield break;
                        bool portrait=false,cut=false;
                        int last=-1;
                        deadline=Time.realtimeSinceStartupAsDouble+line.clip.length+2;
                        while(Voice76.Playing76(key,line)&&Time.realtimeSinceStartupAsDouble<deadline){
                            yield return frame;
                            if(!Face127Read(actor,out float open,out int sample)||sample<=last||!Voice76.Audible76(key,line))continue;
                            last=sample;
                            if(i==0){
                                stats.Add(open,pcm,sample,line.clip.frequency,line.clip.channels);
                                if(measured.count<12&&sample>=(measured.count+.5f)*line.clip.samples/12){
                                    var skin=actor.person.skin;
                                    skin.BakeMesh(baked,false);
                                    baked.GetVertices(points);
                                    var span=skin.transform.TransformVector(points[upper]-points[lower]);
                                    float gap=1000*Vector3.Dot(span,actor.body.up);
                                    measured.Add(gap,pcm,sample,line.clip.frequency,line.clip.channels);
                                    if(t==0){
                                        stamps[shots]=sample;weights[shots]=open;gaps[shots]=gap;
                                        Capture(shots++);
                                    }
                                }
                            }
                            if(!portrait&&open>.22f){
                                portrait=true;
                                if(t==0){Capture(12+i);portraits++;}
                                if(i==3){Voice76.Hush76(key);cut=true;}
                            }
                        }
                        if(i==0){
                            Check(stats.count>=30&&stats.Value>.7,$"jaw vs RMS r={stats.Value:F3} n={stats.count} {line.file}");
                            Check(measured.count==12&&measured.Value>.7,$"baked lip separation vs RMS r={measured.Value:F3} n={measured.count} {line.file}");
                        }
                        Check(portrait&&last>0&&(i!=3||cut),$"speaking {line.file} last sample {last}");
                        double until=Time.realtimeSinceStartupAsDouble+.35;
                        do{yield return frame;}while(Time.realtimeSinceStartupAsDouble<until);
                        bool speaking=Face127Read(actor,out float jaw,out _);
                        Check(!speaking&&jaw<.01f&&!Voice76.Playing76(key,line),$"closed after {(cut?"cut":"end")} {jaw:F3}");
                    }
                    if(i==0){
                        HoldCamera(aim+forward,aim,23);CutHistory();
                        for(int k=0;k<10;k++)yield return frame;
                        yield return Heads160Motion("face127 near");
                        var tile=Shader.GetGlobalTexture("_Face132Pores");
                        Check(tile&&tile.width==64&&tile.mipmapCount==7&&Shader.GetGlobalFloat("_Smear189PoresReady")==1&&
                            !face.skin.HasPropertyBlock(),
                            "close skin has repeating mipmapped pores");
                        if(!Check(face.skin.sharedMesh.blendShapeCount==10,"crowd close shapes"))yield break;
                        // Both eye islands must actually move on the imported mesh.
                        var mesh=face.skin.sharedMesh;
                        var uv=mesh.uv;
                        var delta=new Vector3[mesh.vertexCount];
                        mesh.GetBlendShapeFrameVertices(8,0,delta,null,null);
                        int eyeA=-1,eyeB=-1;
                        for(int j=0;j<uv.Length;j++){
                            if(uv[j].y<.125f||uv[j].y>.25f||uv[j].x<.5f||uv[j].x>.75f)continue;
                            if(uv[j].x<.625f){
                                if(eyeA<0||delta[j].sqrMagnitude>delta[eyeA].sqrMagnitude)eyeA=j;
                            }else if(eyeB<0||delta[j].sqrMagnitude>delta[eyeB].sqrMagnitude)eyeB=j;
                        }
                        if(!Check(eyeA>=0&&eyeB>=0&&delta[eyeA].sqrMagnitude>0&&delta[eyeB].sqrMagnitude>0,
                            "both eye islands have gaze deltas"))yield break;
                        float Weight(int index)=>face.skin.GetBlendShapeWeight(index);
                        void Eyes(out Vector3 a,out Vector3 b){
                            face.skin.BakeMesh(baked,false);baked.GetVertices(points);
                            a=points[eyeA];b=points[eyeB];
                        }
                        float low=100,high=0,left=100,rightmost=-100,brow=0;
                        Vector3 a0=default,b0=default;
                        float firstGaze=0,travel=0;
                        float start=Valley.Time;
                        deadline=Time.realtimeSinceStartupAsDouble+15;
                        while(Valley.Time-start<5.6f&&Time.realtimeSinceStartupAsDouble<deadline){
                            yield return frame;
                            low=Mathf.Min(low,Weight(7));high=Mathf.Max(high,Weight(7));
                            left=Mathf.Min(left,Weight(8));rightmost=Mathf.Max(rightmost,Weight(8));
                            if(Weight(2)==0&&!captured[16]){
                                Eyes(out a0,out b0);firstGaze=Weight(8);Capture(16);
                            }else if(travel<.06f&&Weight(2)==0&&Mathf.Abs(Weight(8)-firstGaze)>10){
                                Eyes(out var a1,out var b1);
                                travel=1000*Mathf.Min(face.skin.transform.TransformVector(a1-a0).magnitude,
                                    face.skin.transform.TransformVector(b1-b0).magnitude);
                            }
                            if(Weight(2)>65){
                                brow=Mathf.Max(brow,Weight(3));
                                if(!captured[17])Capture(17);
                            }
                        }
                        Check(high-low>55&&rightmost-left>5&&brow>5&&Mathf.Abs(Weight(6))>10,
                            $"idle breath span {high-low:F1} gaze span {rightmost-left:F1} blink brow {brow:F1}");
                        Check(travel>=.06f,$"baked movement on both eyes {travel:F3} mm");
                        const string silent="I said one name. They formed a committee.";
                        int folk=Events16Host.Face132Role(63,silent,out string tone);
                        Check(folk==1&&tone=="dry"&&
                            Events16Host.Face132Role(62,"I've had this foot up since breakfast.",out _)==1&&
                            Events16Host.Face132Role(56,"That bell used to get me out of chemistry.",out _)==1&&
                            Events16Host.Face132Role(53,"The pageant wanted a sleigh. I wanted a bag.",out _)==1&&
                            Events16Host.Face132Role(59,"His left knee needs oil.",out _)==1,
                            "unrecorded replies use the partner");
                        Face127Say(1271000+folk,actor.head,actor.head.position,silent,tone,duration:4);
                        int peaks=0;bool shut=true;
                        start=Valley.Time;deadline=Time.realtimeSinceStartupAsDouble+9;
                        while(Valley.Time-start<4.2f&&Time.realtimeSinceStartupAsDouble<deadline){
                            yield return frame;
                            if(!Face127Read(actor,out float jaw,out int time)||time!=0)continue;
                            if(jaw<.13f)shut=true;
                            if(jaw>.4f&&shut){
                                peaks++;shut=false;
                                if(!captured[18])Capture(18);
                            }
                        }
                        Check(peaks>=3&&Weight(0)<1,$"silent reply openings {peaks} final jaw {Weight(0):F2}");
                        HoldCamera(aim+forward*4,aim,23);CutHistory();
                        for(int k=0;k<10;k++)yield return frame;
                        yield return Heads160Motion("face127 four meters");
                        Capture(19);
                        HoldCamera(aim+forward*6,aim,23);CutHistory();
                        for(int k=0;k<8;k++)yield return frame;
                        Check(!face.skin.HasPropertyBlock()&&Weight(6)==0&&Weight(7)==0&&Weight(8)==0&&Weight(9)==0,
                            "close expressions released at six meters");
                    }
                    actor.body.gameObject.SetActive(false);
                }
                Check(shots==12&&portraits==4,$"sequence {shots}/12 portraits {portraits}/4");
                // No captures or PNG encoding during the timed pass.
                HoldCamera(center+front*3.3f+Vector3.up*1.6f,center+Vector3.up*1.6f,81);
                for(int i=0;i<cast.Length;i++){
                    var actor=cast[i];
                    actor.body.position=center+(i==8?-front*5:right*((i-3.5f)*.65f));
                    actor.body.gameObject.SetActive(true);
                    actor.idle.Apply(.2f);
                }
                yield return frame;
                var originalCast=events16Cast;
                try{
                    events16Cast=new[]{
                        new Events16Rig{folk=0,held=cast[0],root=cast[0].body.gameObject},
                        new Events16Rig{folk=1,held=cast[1],root=cast[1].body.gameObject}
                    };
                    foreach(int kind in new[]{56,57,58,62,63})
                        Check(Events16Host.Live&&Events16Host.Live.Shed133Speakers(kind),
                            $"leader and observer heads, moods and unknown caption in {kind}");
                }finally{events16Cast=originalCast;}
                const string passage="Maybe we can come back before the morning. Please bring the big map. "+
                    "By the time we get to the bridge it might be too late to make out the path between the pines.";
                for(int i=0;i<cast.Length;i++){
                    var head=cast[i].head;
                    Face127Say(1270100+i,head,head.position,passage,"angry",duration:12);
                }
                for(int i=0;i<20;i++)yield return frame;
                long ticks=0,bytes=0;
                int full=0,over=0,ninth=0,moved=0,selected=0;
                const int frames=96;
                for(int n=0;n<frames;n++){
                    yield return frame;
                    ticks+=face127Ticks;bytes+=face127Bytes;
                    if(face127Count==8)full++;
                    if(face127Count>8)over++;
                    for(int i=0;i<8;i++){
                        if(cast[i].person.face127.selected)selected|=1<<i;
                        if(Face127Read(cast[i],out float open,out _)&&open>.1f)moved|=1<<i;
                    }
                    if(Face127Read(cast[8],out _,out _))ninth++;
                }
                double ms=ticks*1000.0/Stopwatch.Frequency/frames;
                Check(full==frames&&over==0&&ninth==0&&moved==255,$"eight nearby silent lines {full}/{frames} over={over} ninth={ninth} moved={moved:X} selected={selected:X}");
                Check(ms>0&&ms<.15&&bytes==0,$"mean {ms:F4} ms allocations {bytes} bytes");
                // Swapping the first and last rules out simply keeping the first eight.
                var close=cast[0].body.position;
                cast[0].body.position=cast[8].body.position;
                cast[8].body.position=close;
                for(int i=0;i<8;i++)yield return frame;
                Check(Face127Read(cast[8],out _,out _)&&!Face127Read(cast[0],out _,out _),"nearest eight after swap");
                for(int i=0;i<8;i++)cast[i].body.gameObject.SetActive(false);
                cast[8].body.position=center-front*13;
                for(int i=0;i<8;i++)yield return frame;
                Check(!Face127Read(cast[8],out float far,out _)&&far<.01f,"outside 14 m");
                face127Passed=errors==0;
            }finally{
                (folkPrefill,folkTarget,folkCheck,anchorClock)=crowd;
                ReleaseCamera();
                lens.targetTexture=auditTarget=old;
                photo.Release();Destroy(photo);Destroy(baked);
                Destroy(stage);
                for(int i=0;i<pictures.Length;i++){
                    if(!captured[i]){if(pictures[i])Destroy(pictures[i]);continue;}
                    string name=i<12?$"line-{i+1:D2}":i<16?$"speaker-{i-11}-{lines[i-12].voice}":face132Shots[i-16];
                    try{File.WriteAllBytes(Path.Combine(TestFolder,"face127-"+name+".png"),pictures[i].EncodeToPNG());}
                    finally{Destroy(pictures[i]);}
                    if(i<12)Debug.Log($"face127 {name} sample={stamps[i]} open={weights[i]:F3} gap={gaps[i]:F2}mm");
                }
            }
        }
    }
    public sealed partial class Events16Host
    {
        // Exercise both caption paths with the same two visible rigs before the next frame.
        internal bool Shed133Speakers(int kind){
            if(events16Game==null)return false;
            var prior=(events16LiveOn,face127Text,face127Mood,face127Actor,face127Started);
            var state=(events16Kind,events16Folk[0],events16Folk[1],events16Who,events16Say,events16SayLeft,coop29Line);
            var hints=(events16Near,events16GoalLine,events16AskQ,events16Ask0,events16Ask1,events16Ask2);
            try{
                events16Kind=kind;events16LiveOn=true;
                face127Text=face127Started=null;
                events16Folk[0]=events16Folk[1]=new Events16Folk{on=true};
                bool Cue(string text,int actor,string mood){
                    if(Face132Role(kind,text,out var tone)!=actor||tone!=mood)return false;
                    var expected=actor<0?null:events16Game.Face127EventRig(actor);
                    if(actor>=0&&!expected)return false;
                    Events16Say("",text,4);
                    if(Face127EventHead()!=expected)return false;
                    Face127EventEnd();events16Say="";events16SayLeft=0;
                    Coop29Words("!||"+text+"||||||");
                    return Face127EventHead()==expected;
                }
                if(kind<=58){
                    foreach(var row in linesValley127[kind-56])
                        if(!Cue(row.text,row.who-2*(kind-56),row.mood))return false;
                }else{
                    int first=(kind-62)*8;
                    for(int i=first;i<first+8;i++){
                        var row=linesVerse127[i];
                        if(!Cue(row.text,row.folk,row.mood))return false;
                    }
                }
                return Cue("Unknown caption",-1,null)&&Cue("All four words. In one go.",kind==62?1:-1,kind==62?"solemn":null);
            }finally{
                (events16LiveOn,face127Text,face127Mood,face127Actor,face127Started)=prior;
                (events16Kind,events16Folk[0],events16Folk[1],events16Who,events16Say,events16SayLeft,coop29Line)=state;
                (events16Near,events16GoalLine,events16AskQ,events16Ask0,events16Ask1,events16Ask2)=hints;
            }
        }
    }
}
#endif
