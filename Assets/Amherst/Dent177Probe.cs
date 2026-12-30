#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool dent177Passed;
        IEnumerator Dent177Probe(){
            if(Valley.Headless){Debug.LogError("PROBE FAIL dents177 needs graphics");yield break;}
            while(!ready||!street13On||!folkReady)yield return null;
            testing=mute=trafficNone=crash8Scripted=true;page=0;
            Directory.CreateDirectory(TestFolder);
            Coop16OnRoad(coop16Town,0);
            yield return Settle(3);
            using var hold=P1ManualPhysics();
            bool passed=true;
            var costs=new double[240];
            foreach(bool useCoupe in new[]{false,true}){
                SelectVehicle(useCoupe);
                speed=0;Engage();Pose(1);
                if(!crash8Built)Crash8Build();else Crash8Shape();
                Crash8Repair();
                yield return null;
                var body=crash8Bodies[touring?1:0];
                var box=body.dent177.solver.bounds;
                var expanded=new Bounds(box.center,box.size*1.2f);
                var shells=chassis.GetComponentsInChildren<Collider>();
                var before=System.Array.ConvertAll(shells,c=>c.bounds);
                var mass=chassis.mass;var com=chassis.centerOfMass;
                foreach(var hit in new[]{"pole","side","rear","roof"}){
                    string name="dents177-"+(touring?"coupe-":"gt-")+hit;
                    var n=hit=="pole"?Vector3.back:hit=="side"?Vector3.right:hit=="rear"?Vector3.forward:Vector3.down;
                    var point=box.center-Vector3.Scale(n,box.extents);
                    if(hit!="roof")point.y=.56f;
                    // A pole loads one point. Keep the car still to isolate visual damage.
                    int start=Time.frameCount;
                    Crash8Dent(chassis.position+chassis.rotation*point,chassis.rotation*n,12);
                    int frames=0;
                    do{
                        yield return null;
                        costs[frames]=dent177Frame==start+frames?dent177Cost:0;
                        frames++;
                    }while(frames<costs.Length&&(dent177Scheduled||crash8Task!=null||crash8Blows.Count>0));
                    if(frames==costs.Length){Debug.LogError("PROBE FAIL "+name+" timeout");yield break;}
                    float stretch=0,depth=0,boundsDiff=0,massDiff=0,comDiff=0;
                    int outside=0;
                    void Compare(){
                        massDiff=Mathf.Max(massDiff,Mathf.Abs(chassis.mass-mass));
                        comDiff=Mathf.Max(comDiff,(chassis.centerOfMass-com).magnitude);
                        for(int i=0;i<shells.Length;i++){
                            var b=shells[i].bounds;
                            boundsDiff=Mathf.Max(boundsDiff,Mathf.Max((b.min-before[i].min).magnitude,(b.max-before[i].max).magnitude));
                        }
                    }
                    Compare();
                    foreach(var p in body.parts){
                        var v=p.filter.sharedMesh==p.stock?p.rest:p.filter.sharedMesh.vertices;
                        if(p.glass&&p.view.sharedMaterial!=p.materials[0])passed=false;
                        for(int i=0;i<v.Length;i++){
                            if(!expanded.Contains(p.toBody.MultiplyPoint3x4(v[i])))outside++;
                            depth=Mathf.Max(depth,p.toBody.MultiplyVector(v[i]-p.rest[i]).magnitude);
                        }
                        var tri=p.triangles;
                        for(int t=0;t<tri.Length;t++){
                            int a=tri[t],b=tri[t%3==2?t-2:t+1];
                            float len=(p.rest[b]-p.rest[a]).magnitude;
                            if(len>0)stretch=Mathf.Max(stretch,(v[b]-v[a]).magnitude/len);
                        }
                    }
                    var aim=body.root.TransformPoint(Vector3.Lerp(box.center,point,.55f));
                    foreach(int sign in new[]{-1,1}){
                        var offset=(-n+Vector3.up*.45f+(hit=="side"?Vector3.forward:Vector3.right)*sign).normalized;
                        yield return Crash8Shot(TestFolder,name+(sign<0?"-a":"-b"),aim+body.root.rotation*offset*4,aim);
                    }
                    Crash8Repair();
                    Compare();
                    bool whole=Crash8Deepest==0&&!body.screen.go.activeSelf&&!body.lamp.go.activeSelf&&!body.scratch.go.activeSelf;
                    foreach(var p in body.parts)whole&=p.filter.sharedMesh==p.stock;
                    double peak=dent177Cost;
                    for(int f=0;f<frames;f++){
                        peak=System.Math.Max(peak,costs[f]);
                        Debug.Log($"{name} frame={start+f} main={costs[f]:F4} ms");
                    }
                    bool ok=whole&&outside==0&&depth>.001f&&stretch<=1.25f&&boundsDiff==0&&massDiff==0&&comDiff==0&&peak<=1&&shells.Length>0;
                    passed&=ok;
                    Debug.Log($"PROBE {(ok?"PASS":"FAIL")} {name} 12 m/s depth={depth:F4} stretch={stretch:F5} outside={outside} peak={peak:F4} ms repair={dent177Cost:F4} ms whole={whole} bounds={boundsDiff:R} mass={massDiff:R} com={comDiff:R}");
                    yield return null;
                }
            }
            dent177Passed=passed;
        }
    }
}
#endif
