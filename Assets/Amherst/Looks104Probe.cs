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
        bool failed105;
        readonly System.Collections.Generic.Dictionary<Mesh,System.Collections.Generic.List<(int body,int cloth)>> sampleMap105=new();
        readonly int[] samples104=new int[2],outside104=new int[2];
        readonly float[] worst104=new float[2];
        void Result105(bool ok,string line){
            failed105|=!ok;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} looks104 {line}");
        }
        // Compare corresponding vertices after Unity skins both meshes in the same pose.
        void Check104(int rig,int frame,Vector3[] body,SkinnedMeshRenderer view,Mesh baked){
            if(frame<0||frame>=FolkLooks.FirstIdle||sampleMap105.Count==0)return;
            int pose=frame<FolkLooks.FirstRun?0:1;
            var source=view.sharedMesh;
            var normal=baked.normals;
            var world=view.transform.localToWorldMatrix;
            try{
                for(int k=(int)Cut104.Hoodie;k<=(int)Cut104.Skirt;k++){
                    var mesh=wardrobe105.close[rig,k];
                    view.sharedMesh=mesh;view.BakeMesh(baked,true);
                    var vertices=baked.vertices;
                    foreach(var pair in sampleMap105[mesh]){
                        samples104[pose]++;
                        if(pair.cloth<0){outside104[pose]++;continue;}
                        var diff=body[pair.body]-world.MultiplyPoint3x4(vertices[pair.cloth]);
                        float outside=Vector3.Dot(diff,world.MultiplyVector(normal[pair.body]).normalized);
                        if(outside>0)outside104[pose]++;
                        worst104[pose]=Mathf.Max(worst104[pose],outside);
                    }
                }
            }finally{view.sharedMesh=source;}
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
            Result105(ok,$"{scene} {people} adults, copies within 25 m {copies}, packs {packs}, umbrellas {umbrellas}"+report);
        }
        IEnumerator Looks104Probe(){
            double deadline=Time.realtimeSinceStartupAsDouble+165;
            var run=ShotGuard(Measure104());
            while(run.MoveNext()){
                if(Time.realtimeSinceStartupAsDouble>=deadline){Result105(false,"timeout");Require(false,"looks104 timeout");}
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
            for(int p=0;p<2;p++)
                Result105(samples104[p]>0&&outside104[p]==0,$"{(p==0?"walk":"run")} outside {outside104[p]}/{samples104[p]}, max {1000*worst104[p]:F2} mm");
            sampleMap105.Clear();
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
                if(wardrobe105==null){Result105(false,"missing wardrobe");Require(false,"looks104 needs the dressed crowd");}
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
                            long bytes=0;
                            foreach(var asset in wardrobe105.assets)bytes+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(asset);
                            Result105(full&&mean-before<.10,$"population {least}..{most}, draw samples {count}, added {mean-before:F4} ms, {calls-beforeDraw:F1} draws");
                            Result105(bytes<=54051788&&wardrobe105.seconds<.6,$"wardrobe {bytes} bytes, setup {wardrobe105.seconds*1000:F1} ms");
                            Result105(wardrobe105.nearMax<=6500&&wardrobe105.farMax<=1400,$"triangles {wardrobe105.nearMax} near, {wardrobe105.farMax} far");
                        }
                        Debug.Log($"looks104 {(baseline104?"before":"after")} alive {folkAlive}, frames {folkCostFrames}, crowd mean {mean:F3} ms peak {folkCostPeak:F3} ms, frame draws {calls:F1}, delta {mean-before:F3} ms {calls-beforeDraw:F1} draws");
                    }
                    yield return StreetShots105();
                    folkCheck=anchorClock=0;
                }
                ReleaseCamera();
                if(Time.realtimeSinceStartupAsDouble>=until){Result105(false,"time limit");Require(false,"looks104 time limit");}
            }
            var center=campus+Direction(campusYaw)*6;
            var forward=Direction(campusYaw);
            var side=new Vector2(-forward.y,forward.x);
            for(int group=0;group<2;group++){
                FolkClear();folkCentre=FolkEye;folkCheck=anchorClock=1e6f;folkTarget=6;
                for(int i=0;i<6;i++){
                    var f=Model105(i,center+side*((i-2.5f)*.68f),campusYaw,(Cut104)(6*group+i));
                    f.rig=(group*6+i)%FolkLooks.Rigs;
                    if(f.preview105==(int)Cut104.Skirt+1)f.rig=People20Body(1,true);
                    f.look=i%folk9Looks;
                    if(Style104(f)==Cut104.Flannel){f.rig=0;f.look=2;}
                }
                foreach(string angle in new[]{"front","back","side"}){
                    float yaw=campusYaw+(angle=="side"?Mathf.PI*.5f:0);
                    for(int i=0;i<6;i++){
                        var f=folks[i];f.heading=f.want=yaw;f.face=f.map+Direction(yaw);
                    }
                    var target=data.World(center,.94f);
                    float distance=angle=="back"?-2.5f:2.5f;
                    var eye=target+new Vector3(forward.x,0,-forward.y)*distance;
                    HoldCamera(eye,target,54);
                    yield return Settle(12);
                    int shown=0;
                    for(int i=0;i<6;i++){
                        var f=folks[i];
                        if(f.alive&&f.near>=0&&(!Dressed105(Style104(f))||folkPool[f.near].person.mid.enabled))shown++;
                    }
                    Result105(shown==6,$"{angle} group {group+1} near {shown}/6");
                    yield return Shot($"looks104-{angle}-{group+1}");
                }
                for(int i=0;i<6;i++){
                    var f=folks[i];f.heading=f.want=campusYaw;f.face=f.map+forward;
                }
                for(int pair=0;pair<3;pair++){
                    var target=data.World(center+side*((pair-1)*1.36f),1.61f);
                    HoldCamera(target+new Vector3(forward.x,0,-forward.y),target,42);
                    yield return Settle(6);
                    yield return Shot($"looks104-face-{group+1}-{pair+1}");
                }
            }
            ReleaseCamera();
            Result105(!failed105,"complete");
            Require(!failed105,"looks104 failed");
        }
        Folk Model105(int slot,Vector2 at,float yaw,Cut104 cut){
            var f=FolkMake(slot,at,yaw);
            f.state=FolkState.Standing;f.act=Doing.Bus;f.clock=1e6f;f.pace=0;
            f.jogger=false;f.face=at+Direction(yaw);f.wear=0;f.preview105=1+(int)cut;
            if(cut==Cut104.Skirt)f.rig=People20Body(1,true);
            f.wide=f.scale=1;
            return f;
        }
        IEnumerator StreetShots105(){
            // Use the Amity sidewalk and keep the player behind the lens.
            var at=new Vector2(-400.5f,1546);
            var forward=(new Vector2(-434,1537)-at).normalized;
            float yaw=Heading(forward);
            yield return FolkStand(at-forward*3,yaw,12,0);
            walking=false;Pose(1);
            var side=new Vector2(-forward.y,forward.x);
            foreach(int d in new[]{8,40}){
                FolkClear();folkCentre=at;folkCheck=anchorClock=1e6f;folkTarget=12;
                var center=at+forward*d;
                var eye=data.World(at,1.65f);
                int placed=0;
                // Separate the silhouettes in screen space and avoid poles and parked cars.
                for(int i=0;i<12;i++){
                    float across=(i-5.5f)*.62f;
                    for(int j=0;j<6;j++){
                        float depth=d+((j+i*3)%6)*.55f;
                        var p=at+forward*depth+side*(across*depth/d);
                        if(!FolkProbePaved(p))continue;
                        var ray=data.World(p,1.35f)-eye;
                        if(Physics.Raycast(eye,ray.normalized,ray.magnitude-.6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                        Model105(placed++,p,yaw+Mathf.PI,(Cut104)(2+i%10));
                        break;
                    }
                }
                folkTarget=placed;
                HoldCamera(eye,data.World(center,1),d==8?32:8);
                yield return Settle(12);
                int visible=0;
                for(int i=0;i<placed;i++){
                    var f=folks[i];var aim=data.World(f.map,1.35f);
                    var vp=lens.WorldToViewportPoint(aim);
                    if(f.alive&&vp.z>0&&vp.x>.02f&&vp.x<.98f&&vp.y>.02f&&vp.y<.98f&&
                        !Physics.Raycast(eye,(aim-eye).normalized,Vector3.Distance(eye,aim)-.6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))visible++;
                }
                Result105(visible>=8,$"street {d} m clear sight lines {visible}");
                yield return Shot(d==8?"looks104-3":"looks104-4");
                for(int i=0;i<placed;i++)folks[i].preview105=0;
            }
        }
    }
}
#endif
