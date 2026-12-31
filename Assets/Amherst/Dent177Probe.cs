#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool dent177Passed;
        sealed class Dent187Seams {
            readonly List<Vector3> vertices;
            readonly Vector3[] drawn;
            readonly int[] previous;
            internal Dent187Seams(Crash8Shape_ body){
                var points=body.dent177.points;
                drawn=new Vector3[points.Length];
                previous=new int[points.Length];
                // Short edges share motion too, but only coincident vertices must meet.
                var last=new Dictionary<Vector3,int>(points.Length);
                for(int i=0;i<points.Length;i++){
                    previous[i]=last.TryGetValue(points[i],out int other)?other:-1;
                    last[points[i]]=i;
                }
                int capacity=0;
                foreach(var p in body.parts)capacity=Mathf.Max(capacity,p.rest.Length);
                vertices=new List<Vector3>(capacity);
            }
            internal float Gap(Crash8Shape_ body,out float depth){
                float worst=0;
                depth=0;
                foreach(var p in body.parts){
                    var mesh=p.filter.sharedMesh;
                    bool stock=mesh==p.stock;
                    if(!stock)mesh.GetVertices(vertices);
                    for(int i=0;i<p.rest.Length;i++){
                        int k=p.dent177Start+i;
                        var v=stock?p.rest[i]:vertices[i];
                        drawn[k]=p.toBody.MultiplyPoint3x4(v);
                        depth=Mathf.Max(depth,p.toBody.MultiplyVector(v-p.rest[i]).sqrMagnitude);
                        for(int j=previous[k];j>=0;j=previous[j])
                            worst=Mathf.Max(worst,(drawn[k]-drawn[j]).sqrMagnitude);
                    }
                }
                depth=Mathf.Sqrt(depth);
                return Mathf.Sqrt(worst);
            }
        }
        static bool Dent201Check(Crash8Shape_ body,Vector3 point,bool repaired,bool rub=false){
            bool near=false,far=false,paint=false;
            var coords=new List<Vector4>();
            foreach(var p in body.parts){
                if(!p.paint)continue;
                var mesh=p.filter.sharedMesh;
                if(!Dent217Layout(mesh))return false;
                if(mesh==p.stock)continue;
                if(!mesh.isReadable)return false;
                mesh.GetUVs(0,coords);
                if(coords.Count!=p.rest.Length)return false;
                for(int i=0;i<coords.Count;i++){
                    var uv=coords[i];
                    if(!(uv.w>=0&&uv.w<=1))return false;
                    if((repaired||rub)&&uv.z!=0)return false;
                    if(repaired&&uv.w!=0)return false;
                    float d2=(body.dent177.points[p.dent177Start+i]-point).sqrMagnitude;
                    if(d2<.36f&&uv.w>0)near=true;
                    // A glass roof has no paint to scrape at the contact.
                    if(d2<.09f)paint=true;
                    if(d2>1){
                        if(uv.w!=0)return false;
                        far=true;
                    }
                }
            }
            return repaired||(near||!paint)&&far;
        }
        static bool Dent217Layout(Mesh mesh){
            if(mesh.vertexAttributeCount!=Dent217Paint.Length)return false;
            for(int i=0;i<Dent217Paint.Length;i++)
                if(!mesh.GetVertexAttribute(i).Equals(Dent217Paint[i]))return false;
            return true;
        }
        bool Dent217Peer(Crash8Shape_ body,string phase,bool repaired){
            var peer=new Coop16Guest();
            var model=new GameObject("Rear damage probe").transform;
            var before=new Dictionary<Crash8Part,List<Vector4>>();
            bool ok=true,marked=false,rear=false;
            long extra=0;
            try{
                foreach(var p in body.parts){
                    if(!p.paint)continue;
                    var child=new GameObject(p.stock.name).transform;
                    child.SetParent(model,false);
                    child.localPosition=p.filter.transform.localPosition;
                    child.localRotation=p.filter.transform.localRotation;
                    child.localScale=p.filter.transform.localScale;
                    child.gameObject.AddComponent<MeshFilter>().sharedMesh=p.filter.sharedMesh;
                    var snapshot=new List<Vector4>(p.rest.Length);
                    p.copy.GetUVs(0,snapshot);
                    before.Add(p,snapshot);
                    ok&=Dent217Layout(p.stock)&&Dent217Layout(p.copy)&&Dent217Layout(p.dent177Back);
                    extra+=8L*p.stock.vertexCount;
                    var panels=Doors18.Dent217Panels(p.stock.name);
                    if(panels!=null)foreach(var panel in panels)if(panel){
                        ok&=Dent217Layout(panel);
                        extra+=8L*panel.vertexCount;
                    }
                }
                Dent217Guest(peer,model,!body.gt,192u<<8);
                var local=new List<Vector4>();var remote=new List<Vector4>();
                int index=0;
                foreach(var p in body.parts){
                    if(!p.paint)continue;
                    var mesh=model.GetChild(index++).GetComponent<MeshFilter>().sharedMesh;
                    if(!peer.coop29Meshes.Contains(mesh)||mesh==p.copy||!Dent217Layout(mesh))return false;
                    mesh.GetUVs(0,remote);p.copy.GetUVs(0,local);
                    var saved=before[p];
                    if(remote.Count!=p.rest.Length||local.Count!=remote.Count||saved.Count!=local.Count)return false;
                    var points=mesh.vertices;
                    for(int i=0;i<remote.Count;i++){
                        var uv=saved[i];
                        if(!local[i].Equals(uv)||!remote[i].Equals(new Vector4(uv.x,uv.y,0,0)))return false;
                        var rest=p.toBody.MultiplyPoint3x4(p.rest[i]);
                        if(rest.z>1.35f&&uv.w>0&&(repaired||p.filter.sharedMesh==p.copy)){
                            marked=true;
                            ok&=p.filter.sharedMesh==(repaired?p.stock:p.copy);
                        }
                        float dz=p.toBody.MultiplyVector(points[i]-p.rest[i]).z;
                        if(rest.z< -1.35f&&dz>.001f)rear=true;
                        if(rest.z>1.35f&&Mathf.Abs(dz)>.0001f)ok=false;
                    }
                }
            }finally{
                Coop29ReleaseShell(peer);Destroy(model.gameObject);
            }
            ok&=rear&&marked&&crash16Warm>0;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} dents217 {phase} coupe={!body.gt} marked={marked} rear={rear} extraStockAndPanelBytes={extra}");
            return ok;
        }
        long Dent217Misses(){
            long total=0;
            foreach(var c in warmed)if(c.cacheMissCollection!=null)total+=c.cacheMissCollection.totalGraphicsStateCount;
            return total;
        }
        IEnumerator Dent217First(Crash8Shape_ body){
            var box=body.dent177.solver.bounds;
            var rear=new Vector3(box.center.x,.56f,box.min.z);
            long misses=Dent217Misses();
            yield return null;
            double start=Time.unscaledTimeAsDouble;
            float before=0,after=0;
            // No mesh reads, logging or screenshots in either timing window.
            do{
                yield return null;
                if(Time.unscaledTimeAsDouble-start>=2)before=Mathf.Max(before,Time.unscaledDeltaTime);
            }while(Time.unscaledTimeAsDouble-start<3);
            double hit=Time.unscaledTimeAsDouble;
            Crash8Dent(chassis.position+chassis.rotation*rear,chassis.rotation*Vector3.forward,12);
            do{
                yield return null;
                after=Mathf.Max(after,Time.unscaledDeltaTime);
            }while(Time.unscaledTimeAsDouble-hit<1);
            while(Time.unscaledTimeAsDouble-hit<3)yield return null;
            var screen=lens.WorldToViewportPoint(body.root.TransformPoint(rear));
            bool visible=body.root.gameObject.activeInHierarchy&&screen.z>0&&screen.x>0&&screen.x<1&&screen.y>0&&screen.y<1;
            bool ok=visible&&body.dent187Hits==1&&body.dent187Depth>0;
            dent177Passed&=ok;
            long missesAfter=Dent217Misses();
            string model=touring?"coupe":"GT";
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} dents217First {model} functional check 12 m/s visible={visible} hits={body.dent187Hits} depth={body.dent187Depth}");
            Debug.Log($"PROBE dents217First {model} first visible hit maxAfterMs={after*1000:F3} maxBeforeMs={before*1000:F3}");
            Debug.Log($"PROBE dents217First {model} warmupMissesDelta={missesAfter-misses} warmupCollections={warmed.Count} missesBefore={misses} missesAfter={missesAfter}");
        }
        IEnumerator Dent177Probe(){
            if(Valley.Headless){Debug.LogError("PROBE FAIL dents177 needs graphics");yield break;}
            while(!ready||!street13On||!folkReady)yield return null;
            testing=mute=trafficNone=crash8Scripted=true;page=0;
            Directory.CreateDirectory(TestFolder);
            Coop16OnRoad(coop16Town,0);
            yield return Settle(3);
            using var hold=P1ManualPhysics();
            bool passed=true;
            bool first=Valley.Has("-dents217First");
            dent177Passed=first;
            if(!first){
                // The disposal test below releases both warmed bodies.
                foreach(var warm in crash8Bodies)passed&=warm!=null&&Dent217Peer(warm,"warm",true);
            }
            var costs=new double[240];
            foreach(bool useCoupe in new[]{false,true}){
                SelectVehicle(useCoupe);
                speed=0;Engage();Pose(1);
                if(!crash8Built)Crash8Build();else Crash8Shape();
                Crash8Repair();
                yield return null;
                var body=Crash8Prepare(touring?1:0);
                while(!body.dent177Weld.IsCompleted)yield return null;
                if(first){yield return Dent217First(body);continue;}
                // Hit actual paint even if the center of the nose is a grille.
                var nose217=new Vector3(0,.56f,body.dent177.solver.bounds.max.z);
                var front217=Vector3.zero;
                foreach(var panel in body.parts)if(panel.paint)for(int i=0;i<panel.rest.Length;i++){
                    var point=body.dent177.points[panel.dent177Start+i];
                    if(point.z>1.35f&&(point-nose217).sqrMagnitude<(front217-nose217).sqrMagnitude)front217=point;
                }
                Crash8Scar(chassis.position+chassis.rotation*front217,chassis.rotation*Vector3.right);
                int wait217=0;
                do{
                    yield return null;
                    if(++wait217>=costs.Length){Debug.LogError("PROBE FAIL dents217 scrape timeout");dent177Passed=false;yield break;}
                }while(crash8ScrapeQueued||crash8Busy!=null);
                passed&=Dent217Peer(body,"scrape",false);
                Crash8Repair();
                passed&=Dent217Peer(body,"repair",true);
                yield return null;
                var seams=new Dent187Seams(body);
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
                    System.Array.Clear(dent184Peak,0,dent184Peak.Length);
                    int start=Time.frameCount;
                    Crash8Dent(chassis.position+chassis.rotation*point,chassis.rotation*n,12);
                    int frames=0;
                    float gap=0;
                    do{
                        yield return null;
                        gap=Mathf.Max(gap,seams.Gap(body,out _));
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
                    var frame=body.dent177;
                    var worst=body.parts[frame.dent184Part];
                    int i184=frame.dent184A,j184=frame.dent184B;
                    if(frame.dent184Ratio==1)Debug.Log($"{name} pass12 no residuals above 1.221");
                    else Debug.Log($"{name} pass12 misses={frame.dent184Misses} max={frame.dent184Ratio:F5} mesh={worst.stock.name} edge={i184}/{j184} length={(worst.rest[i184]-worst.rest[j184]).magnitude:F7} at={worst.rest[i184]:F5}");
                    bool scrape=Dent201Check(body,point,false);
                    string[] stages={"positions4096","normals4096","mask4096","sharedMesh","glass","schedule","workerStart","cracks"};
                    for(int k=0;k<stages.Length;k++)Debug.Log($"{name} {stages[k]} peak={dent184Peak[k]:F5} ms");
                    double last=dent177Cost;
                    Crash8Repair();
                    Compare();
                    bool whole=Crash8Deepest==0&&!body.screen.go.activeSelf&&!body.lamp.go.activeSelf&&Dent201Check(body,point,true);
                    foreach(var p in body.parts)whole&=p.filter.sharedMesh==p.stock;
                    double peak=System.Math.Max(last,dent177Cost);
                    for(int f=0;f<frames;f++){
                        peak=System.Math.Max(peak,costs[f]);
                        Debug.Log($"{name} frame={start+f} main={costs[f]:F4} ms");
                    }
                    Debug.Log($"{name} worst drawn weld gap={gap:R} m");
                    bool ok=gap==0&&scrape&&whole&&outside==0&&depth>.001f&&stretch<=1.25f&&boundsDiff==0&&massDiff==0&&comDiff==0&&peak<=1&&shells.Length>0;
                    passed&=ok;
                    Debug.Log($"PROBE {(ok?"PASS":"FAIL")} {name} 12 m/s depth={depth:F4} stretch={stretch:F5} outside={outside} peak={peak:F4} ms repair={dent177Cost:F4} ms scrape={scrape} whole={whole} bounds={boundsDiff:R} mass={massDiff:R} com={comDiff:R}");
                    yield return null;
                }
                var rub201=new Vector3(box.min.x,.56f,box.center.z);
                Crash8Scar(chassis.position+chassis.rotation*rub201,chassis.rotation*Vector3.forward);
                int wait201=0;
                do{
                    yield return null;
                    if(++wait201>=costs.Length){Debug.LogError("PROBE FAIL dents201 rub timeout");yield break;}
                }while(crash8ScrapeQueued||crash8Busy!=null);
                bool mark201=Crash8Deepest==0&&Dent201Check(body,rub201,false,true);
                Crash8Repair();
                mark201&=Dent201Check(body,rub201,true);
                passed&=mark201;
                Debug.Log($"PROBE {(mark201?"PASS":"FAIL")} dents201 coupe={useCoupe} rub and repair");
                yield return null;
                foreach(bool dispose in new[]{false,true}){
                    int which=touring?1:0;
                    var front=new Vector3(box.center.x,.56f,box.max.z);
                    Crash8Dent(chassis.position+chassis.rotation*front,chassis.rotation*Vector3.back,12);
                    yield return null;
                    bool running=crash8Busy==body&&(dent177Scheduled||crash8Task!=null);
                    Crash8Repair();
                    if(dispose){
                        Crash8DamageDispose();
                        body=Crash8Prepare(which);
                        while(!body.dent177Weld.IsCompleted)yield return null;
                        seams=new Dent187Seams(body);
                    }
                    var rear=new Vector3(box.center.x,.56f,box.min.z);
                    Crash8Dent(chassis.position+chassis.rotation*rear,chassis.rotation*Vector3.forward,12);
                    float gap=0,depth=0;
                    int frames=0;
                    do{
                        yield return null;
                        gap=Mathf.Max(gap,seams.Gap(body,out depth));
                        frames++;
                    }while(frames<costs.Length&&(dent177Scheduled||crash8Task!=null||crash8Blows.Count>0));
                    bool ok=running&&frames<costs.Length&&gap==0&&depth>.001f&&!Crash8LampBroken(1)&&!Crash8LampBroken(-1);
                    passed&=ok;
                    Debug.Log($"PROBE {(ok?"PASS":"FAIL")} dents177 car={which} repair dispose={dispose} running={running} second depth={depth:F4} worst drawn weld gap={gap:R} m frames={frames}");
                    if(frames==costs.Length)yield break;
                    Crash8Repair();
                    yield return null;
                }
            }
            if(!first)dent177Passed=passed;
        }
    }
}
#endif
