#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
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
            var lips=Break61Mouth(actor,out _);
            upper=lower=-1;
            float rise=0,drop=0,spread=0,blink=0,high=.035f*.035f,low=high;
            if(baked){skin.BakeMesh(baked,false);baked.GetVertices(points);}
            for(int k=0;k<3;k++){
                mesh.GetBlendShapeFrameVertices(k,0,delta,null,null);
                for(int j=0;j<delta.Length;j++){
                    var step=world.MultiplyVector(delta[j]);
                    if(k==1){spread=Mathf.Max(spread,step.sqrMagnitude);continue;}
                    if(k==2){blink=Mathf.Max(blink,step.sqrMagnitude);continue;}
                    float mm=1000*Vector3.Dot(step,up);
                    rise=Mathf.Max(rise,mm);drop=Mathf.Max(drop,-mm);
                    if(!baked||mm>=-6&&mm<=.5f)continue;
                    float d=(world.MultiplyPoint3x4(points[j])-lips).sqrMagnitude;
                    if(mm>.5f&&d<high){high=d;upper=j;}
                    if(mm< -6&&d<low){low=d;lower=j;}
                }
            }
            Debug.Log($"face127 {actor.body.name} jaw mm down={drop:F2} up={rise:F2} wide={1000*Mathf.Sqrt(spread):F2} blink={1000*Mathf.Sqrt(blink):F2}");
            return drop>6&&rise>.5f&&spread>0&&blink>0;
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
            float[] pcm;
            var first=lines[0];
            using(var request=UnityWebRequestMultimedia.GetAudioClip(new Uri(first.path).AbsoluteUri,AudioType.OGGVORBIS)){
                ((DownloadHandlerAudioClip)request.downloadHandler).compressed=false;
                yield return request.SendWebRequest();
                if(!Check(request.result==UnityWebRequest.Result.Success,"local PCM "+first.file))yield break;
                var copy=DownloadHandlerAudioClip.GetContent(request);
                try{
                    if(copy.loadState==AudioDataLoadState.Unloaded)copy.LoadAudioData();
                    while(copy.loadState==AudioDataLoadState.Loading&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
                    pcm=new float[copy.samples*copy.channels];
                    if(!Check(copy.frequency==first.clip.frequency&&copy.channels==first.clip.channels&&
                        copy.GetData(pcm,0),"matching PCM sample format"))yield break;
                }finally{Destroy(copy);}
            }
            Talk16ProbeTakeControl();
            var near=new Vector2(-389.5f,1575);
            Talk16ProbeStand(near,0);
            for(int i=0;i<360&&(i<40||Talk16ProbeQueued);i++)yield return null;
            if(!Check(ProbePavement22(near,out var spot,out var bearing),"clear sidewalk"))yield break;
            Talk16ProbeStand(spot,bearing);
            FolkClear();
            Events20ProbeOfferDrop();
            mute=false;
            var stage=new GameObject("Face127 probe");
            var cast=new CastRig[9];
            var center=data.World(spot+WorldData.Direction(bearing)*4,0);
            var front=Vector3.ProjectOnPlane(data.World(spot,0)-center,Vector3.up).normalized;
            var right=Vector3.Cross(Vector3.up,front);
            var frame=new WaitForEndOfFrame();
            var old=auditTarget;
            var pictures=new Texture2D[16];
            var stamps=new int[12];
            var weights=new float[12];
            var gaps=new float[12];
            var captured=new bool[16];
            var baked=new Mesh();
            var points=new List<Vector3>();
            var photo=TestPicture(768,768);
            lens.targetTexture=auditTarget=photo;
            void Capture(int index){
                var restore=RenderTexture.active;
                RenderTexture.active=photo;
                try{pictures[index].ReadPixels(new Rect(0,0,photo.width,photo.height),0,0,false);captured[index]=true;}
                finally{RenderTexture.active=restore;}
            }
            try{
                for(int i=0;i<pictures.Length;i++)pictures[i]=new Texture2D(photo.width,photo.height,TextureFormat.RGB24,false);
                int shots=0,portraits=0;
                var stats=new Face127Correlation();
                var measured=new Face127Correlation();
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
                    Check(Face127Geometry(actor,i==0?baked:null,points,out int upper,out int lower),"shape motion "+actor.body.name);
                    if(i==0)Check(upper>=0&&lower>=0,"center lip vertices");
                    if(i<lines.Length){
                        var line=lines[i];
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
                                if(shots<12&&sample>=(shots+.5f)*line.clip.samples/12){
                                    stamps[shots]=sample;weights[shots]=open;
                                    if(upper>=0&&lower>=0){
                                        var skin=actor.person.skin;
                                        skin.BakeMesh(baked,false);
                                        baked.GetVertices(points);
                                        var span=skin.transform.TransformVector(points[upper]-points[lower]);
                                        gaps[shots]=1000*Vector3.Dot(span,actor.body.up);
                                        measured.Add(gaps[shots],pcm,sample,line.clip.frequency,line.clip.channels);
                                    }
                                    Capture(shots++);
                                }
                            }
                            if(!portrait&&open>.22f){
                                Capture(12+i);portrait=true;portraits++;
                                if(i==3){Voice76.Hush76(key);cut=true;}
                            }
                        }
                        Check(portrait&&last>0&&(i!=3||cut),$"speaking {line.file} last sample {last}");
                        double until=Time.realtimeSinceStartupAsDouble+.35;
                        do{yield return frame;}while(Time.realtimeSinceStartupAsDouble<until);
                        bool speaking=Face127Read(actor,out float jaw,out _);
                        Check(!speaking&&jaw<.01f&&!Voice76.Playing76(key,line),$"closed after {(cut?"cut":"end")} {jaw:F3}");
                    }
                    actor.body.gameObject.SetActive(false);
                }
                Check(stats.count>=30&&stats.Value>.7,$"jaw vs RMS r={stats.Value:F3} n={stats.count}");
                Check(measured.count==12&&measured.Value>.7,$"baked lip separation vs RMS r={measured.Value:F3} n={measured.count}");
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
                const string passage="Maybe we can come back before the morning. Please bring the big map. "+
                    "By the time we get to the bridge it might be too late to make out the path between the pines.";
                for(int i=0;i<cast.Length;i++){
                    var head=cast[i].head;
                    Face127Say(1270100+i,head,head.position,passage,"angry",duration:12);
                }
                for(int i=0;i<20;i++)yield return frame;
                long ticks=0,bytes=0;
                int full=0,over=0,ninth=0,moved=0;
                const int frames=96;
                for(int n=0;n<frames;n++){
                    yield return frame;
                    ticks+=face127Ticks;bytes+=face127Bytes;
                    if(face127Count==8)full++;
                    if(face127Count>8)over++;
                    for(int i=0;i<8;i++)if(Face127Read(cast[i],out float open,out _)&&open>.1f)moved|=1<<i;
                    if(Face127Read(cast[8],out _,out _))ninth++;
                }
                double ms=ticks*1000.0/Stopwatch.Frequency/frames;
                Check(full==frames&&over==0&&ninth==0&&moved==255,$"eight nearby silent lines {full}/{frames} over={over} ninth={ninth} moved={moved:X}");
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
                ReleaseCamera();
                lens.targetTexture=auditTarget=old;
                photo.Release();Destroy(photo);Destroy(baked);
                Destroy(stage);
                for(int i=0;i<pictures.Length;i++){
                    if(!captured[i]){if(pictures[i])Destroy(pictures[i]);continue;}
                    string name=i<12?$"line-{i+1:D2}":$"speaker-{i-11}-{lines[i-12].voice}";
                    try{File.WriteAllBytes(Path.Combine(TestFolder,"face127-"+name+".png"),pictures[i].EncodeToPNG());}
                    finally{Destroy(pictures[i]);}
                    if(i<12)Debug.Log($"face127 {name} sample={stamps[i]} open={weights[i]:F3} gap={gaps[i]:F2}mm");
                }
            }
        }
    }
}
#endif
