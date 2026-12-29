#if AMHERST_TESTS
using System.Collections;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool baseline104;
        readonly int[] samples104=new int[3],outside104=new int[3];
        readonly float[] worst104=new float[3];

        // Test the eight-sided panels against baked skin, away from the seams.
        void Check104(int rig,int frame,Vector3[] body,SkinnedMeshRenderer skin){
            int pose=frame switch{0=>0,6=>1,12=>2,_=>-1};
            if(pose<0||!Valley.Has("-looks104Probe"))return;
            var j=joints104[rig,frame];
            var weights=skin.sharedMesh.boneWeights;
            var bones=skin.bones;
            var side=new int[bones.Length];
            for(int i=0;i<side.Length;i++){
                if(!bones[i])continue;
                string bone=bones[i].name;
                if(bone.StartsWith("lowerarm",System.StringComparison.Ordinal))
                    side[i]=bone.EndsWith("_l",System.StringComparison.Ordinal)?-1:1;
                if(bone.StartsWith("calf",System.StringComparison.Ordinal))
                    side[i]=bone.EndsWith("_l",System.StringComparison.Ordinal)?-2:2;
            }
            Panel(j.el,Vector3.Lerp(j.wl,j.el,.05f),-1,.041f,.064f);
            Panel(j.er,Vector3.Lerp(j.wr,j.er,.05f),1,.041f,.064f);
            Panel(j.kl,j.al,-2,.071f,.088f);
            Panel(j.kr,j.ar,2,.071f,.088f);
            void Panel(Vector3 end,Vector3 start,int sign,float bottom,float top){
                var axis=end-start;
                float length=axis.magnitude;
                if(length<.1f)return;
                axis/=length;
                var x=Vector3.Cross(axis,Mathf.Abs(axis.z)<.9f?Vector3.forward:Vector3.right).normalized;
                var z=Vector3.Cross(x,axis);
                for(int i=0;i<body.Length;i++){
                    if(side[weights[i].boneIndex0]!=sign)continue;
                    var d=body[i]-start;
                    float t=Vector3.Dot(d,axis)/length;
                    if(t<.17f||t>.88f)continue;
                    float u=Vector3.Dot(d,x),v=Vector3.Dot(d,z);
                    float radius=Mathf.Lerp(bottom,top,t);
                    float over=Mathf.Max(Mathf.Abs(u),Mathf.Abs(v))+.41421356f*Mathf.Min(Mathf.Abs(u),Mathf.Abs(v))-radius;
                    samples104[pose]++;
                    if(over>.002f)outside104[pose]++;
                    worst104[pose]=Mathf.Max(worst104[pose],over);
                }
            }
        }
        void Census104(string scene){
            var kinds=new int[System.Enum.GetValues(typeof(Cut104)).Length];
            int people=0,copies=0,packs=0,umbrellas=0;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];if(!f.alive)continue;
                var cut=Style104(f);if(cut==Cut104.Original)continue;
                kinds[(int)cut]++;people++;
                if(Has(f,StreetKit.Item.Backpack))packs++;
                if(Has(f,StreetKit.Item.Umbrella))umbrellas++;
                for(int k=0;k<i;k++){
                    var g=folks[k];
                    if(g.alive&&Key104(g)==Key104(f)&&Style104(g)==cut&&(g.map-f.map).sqrMagnitude<625)copies++;
                }
            }
            string report="";
            for(int k=1;k<kinds.Length;k++)report+=$" {(Cut104)k} {kinds[k]} ({100f*kinds[k]/Mathf.Max(1,people):F1}%)";
            bool ok=people>0&&copies==0&&(summer104||kinds[(int)Cut104.Light]*8<=people);
            Debug.Log($"AMHERST looks104 {(ok?"PASS":"FAIL")} {scene} {people} adults, copies within 25 m {copies}, packs {packs}, umbrellas {umbrellas}"+report);
        }
        IEnumerator Looks104Probe(){
            double deadline=Time.realtimeSinceStartupAsDouble+165;
            var run=ShotGuard(Measure104());
            while(run.MoveNext()){
                Require(Time.realtimeSinceStartupAsDouble<deadline,"looks104 exceeded 165 seconds");
                yield return run.Current;
            }
        }
        IEnumerator Measure104(){
            double until=Time.realtimeSinceStartupAsDouble+160;
            mute=true;
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            Directory.CreateDirectory(TestFolder);
            var townAt=new Vector2(-389.5f,1575);
            var campus=new Vector2(-1021,113);
            float townYaw=Heading(new Vector2(-2.5f,-68)),campusYaw=Heading(new Vector2(88,-71));
            for(int p=0;p<3;p++)
                Debug.Log($"AMHERST looks104 {(samples104[p]>0&&outside104[p]==0?"PASS":"FAIL")} walk {6*p} forearm and calf vertices outside cloth by >2 mm {outside104[p]}/{samples104[p]}, max {1000*worst104[p]:F1} mm");
            using var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            foreach(string scene in new[]{"fall","rain","summer","campus"}){
                summer104=scene=="summer";
                bool college=scene=="campus";
                var at=college?campus:townAt;
                float yaw=college?campusYaw:townYaw;
                yield return FolkStand(at,yaw,12,scene=="rain"?2:0);
                walking=false;Pose(1);
                HoldCamera(data.World(at,1.6f),data.World(at+Direction(yaw)*18,1),54);
                yield return Settle(12);
                Require(cloth104!=null,"looks104 needs the dressed crowd");
                Census104(scene);
                if(scene=="fall"){
                    folkCheck=anchorClock=1e6f;folkTarget=110;
                    for(int n=0;n<100&&folkAlive<110;n++)if(!FolkSpawn(at,true,110,110-folkAlive))break;
                    for(int k=folks.Length-1;k>=0&&folkAlive>110;k--){
                        var f=folks[k];
                        if(f.alive&&f.faction28==0&&f.park100==null&&f.partner<0&&f.lead<0&&!Protected22(k,f)&&!Interrupted22(f))FolkRemove(k);
                    }
                    double before=0,beforeDraw=0;
                    bool full=true;
                    for(int pass=0;pass<2;pass++){
                        baseline104=pass==0;
                        for(int n=0;n<8;n++)yield return null;
                        folkCostSum=folkCostPeak=0;folkCostFrames=0;
                        long total=0;int count=0,least=folkAlive,most=folkAlive;
                        for(int n=0;n<90&&Time.realtimeSinceStartupAsDouble<until;n++){
                            yield return null;
                            least=Mathf.Min(least,folkAlive);most=Mathf.Max(most,folkAlive);
                            if(draws.Valid&&draws.Count>0){total+=draws.LastValue;count++;}
                        }
                        double mean=folkCostSum/Mathf.Max(1,folkCostFrames),calls=count==0?double.NaN:(double)total/count;
                        full&=least==110&&most==110&&folkCostFrames>=89&&count>0;
                        if(baseline104){before=mean;beforeDraw=calls;}
                        else{
                            long bytes=cloth104.Bytes104();
                            foreach(var set in sheets104)bytes+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(set[0].GetTexture("_BaseMap"));
                            bool budget=mean<=1&&folkCostPeak<=1.8&&bytes<=40*1024*1024;
                            Debug.Log($"AMHERST looks104 budget {(!full?"INCOMPLETE":budget?"PASS":"FAIL")} population {least}..{most}, draw samples {count}, sheets and mesh {bytes/1048576f:F2} MiB");
                        }
                        Debug.Log($"AMHERST looks104 {(baseline104?"before":"after")} alive {folkAlive}, frames {folkCostFrames}, crowd mean {mean:F3} ms peak {folkCostPeak:F3} ms, frame draws {calls:F1}, delta {mean-before:F3} ms {calls-beforeDraw:F1} draws");
                    }
                    var aim=at+Direction(yaw)*40;
                    float best=float.MaxValue;
                    foreach(var f in folks){
                        if(!f.alive||Style104(f)==Cut104.Original)continue;
                        float d=(f.map-(at+Direction(yaw)*40)).sqrMagnitude;
                        if(d<best){best=d;aim=f.map;}
                    }
                    foreach(int distance in new[]{8,40}){
                        var eye=aim-(aim-at).normalized*distance;
                        HoldCamera(data.World(eye,1.62f),data.World(aim,1),distance==8?52:27);
                        for(int n=0;n<6;n++)yield return null;
                        yield return Shot(distance==8?"looks104-3":"looks104-4");
                    }
                    folkCheck=anchorClock=0;
                }
                ReleaseCamera();
                Require(Time.realtimeSinceStartupAsDouble<until,"looks104 time limit");
            }
            FolkClear();folkCentre=FolkEye;folkCheck=anchorClock=1e6f;folkTarget=6;
            var center=campus+Direction(campusYaw)*6;
            var side=new Vector2(-Direction(campusYaw).y,Direction(campusYaw).x);
            for(int i=0;i<6;i++){
                var at=center+side*((i-2.5f)*.68f);
                var f=FolkMake(i,at,campusYaw);
                f.state=FolkState.Standing;f.act=Doing.Bus;f.clock=1e6f;f.pace=0;
                f.jogger=false;f.face=at+Direction(campusYaw);
                if(i%2==0)f.wear=0;
            }
            for(int i=0;i<2;i++){
                var target=data.World(center,.94f);
                var eye=target+Quaternion.Euler(0,campusYaw*Mathf.Rad2Deg,0)*Vector3.forward*(i==0?2.5f:-2.5f);
                HoldCamera(eye,target,54);
                for(int n=0;n<12;n++)yield return null;
                yield return Shot("looks104-"+(i+1));
            }
            ReleaseCamera();
            Debug.Log("AMHERST looks104 probe done");
        }
    }
}
#endif
