#if AMHERST_TESTS
using System.Collections;
using System.IO;
using Unity.Jobs;
using UnityEngine;
using S=Amherst.Deform124Solver;
using Watch=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Keep formatting and log I/O outside the timed frames.
        const int Deform129Rows=2048;
        double[,] deform129Times;
        int deform129Start,deform129Row;
        long deform129Last;
        Deform129Step deform129Step;
        bool deform129Tracing;
        string deform129WorstStep;
        double deform129WorstQueue;

        void Deform129Trace(){
            deform129Times??=new double[Deform129Rows,(int)Deform129Step.Count+1];
            System.Array.Clear(deform129Times,0,deform129Times.Length);
            deform129Start=Time.frameCount;
            deform129Tracing=true;
        }
        void Deform129BeginFrame(){
            if(!deform129Tracing)return;
            // The pair can run for thousands of frames. Keep just the current frame's steps.
            if(dent234Reports!=null&&deform129Start!=Time.frameCount){
                deform129Start=Time.frameCount;
                System.Array.Clear(deform129Times,0,(int)Deform129Step.Count+1);
            }
            deform129Row=Mathf.Min(Deform129Rows-1,Time.frameCount-deform129Start);
            deform129Step=Deform129Step.Queue;
            deform129Last=Watch.GetTimestamp();
        }
        partial void Deform129Mark(Deform129Step step){
            if(deform129Last==0)return;
            long now=Watch.GetTimestamp();
            deform129Times[deform129Row,(int)deform129Step]+=(now-deform129Last)*1000.0/Watch.Frequency;
            deform129Last=now;deform129Step=step;
        }
        void Deform129EndFrame(double ms){
            if(!deform129Tracing)return;
            Deform129Mark(Deform129Step.Queue);
            deform129Last=0;
            deform129Times[deform129Row,(int)Deform129Step.Count]=ms;
        }
        internal void Deform129FleetTime(long start){
            if(!deform129Tracing)return;
            int row=Mathf.Min(Deform129Rows-1,Time.frameCount-deform129Start);
            deform129Times[row,(int)Deform129Step.Fleet]+=(Watch.GetTimestamp()-start)*1000.0/Watch.Frequency;
        }
        void Deform129Impact(Wreck31Car target,Deform124Patch patch,float dv){
            int row=Mathf.Min(Deform129Rows-1,Time.frameCount-deform129Start);
            if(wreck31.TryGetValue(target.key,out var old)&&old.deform124!=null)old.deform124.deform129First=-1;
            long start=Watch.GetTimestamp();
            Deform124Impact(target,patch,Wreck31Damage.Energy(dv),-1);
            deform129Times[row,(int)Deform129Step.Impact]+=(Watch.GetTimestamp()-start)*1000.0/Watch.Frequency;
        }
        double Deform129Report(string name,int delay,System.Action<bool,string> check){
            deform129Tracing=false;
            double peak=0;
            string culprit="none";
            int count=Time.frameCount-deform129Start+1;
            var line=new System.Text.StringBuilder(384);
            for(int i=0;i<Mathf.Min(count,Deform129Rows);i++){
                double queue=deform129Times[i,(int)Deform129Step.Count];
                double total=queue+deform129Times[i,(int)Deform129Step.Impact]+deform129Times[i,(int)Deform129Step.Fleet];
                if(total==0)continue;
                line.Clear();line.Append($"DEFORM129 {name} frame={deform129Start+i} total={total:F4} ms queue={queue:F4}");
                double worst=0;string step="queue";
                for(int j=0;j<(int)Deform129Step.Count;j++){
                    double ms=deform129Times[i,j];
                    if(ms==0)continue;
                    string label=((Deform129Step)j).ToString();
                    line.Append($" {label}={ms:F4}");
                    if(j<(int)Deform129Step.Fleet&&ms>worst){worst=ms;step=label;}
                }
                if(queue>deform129WorstQueue){
                    deform129WorstQueue=queue;
                    deform129WorstStep=$"{name} frame={deform129Start+i} step={step} {worst:F4} ms";
                }
                if(total>peak){
                    peak=total;
                    if(deform129Times[i,(int)Deform129Step.Fleet]>worst){
                        worst=deform129Times[i,(int)Deform129Step.Fleet];step="Fleet";
                    }
                    if(deform129Times[i,(int)Deform129Step.Impact]>worst)step="Impact";
                    culprit=$"frame={deform129Start+i} step={step}";
                }
                Debug.Log(line.ToString());
            }
            check(count<=Deform129Rows&&peak>0&&peak<=1.0,
                $"{name} impact and queue peak={peak:F3} ms frames={count-1} {culprit}");
            int limit=name=="three"||name.StartsWith("dent152-")?10:6;
            if(name!="garage")check(delay>=0&&delay<=limit,$"{name} latest first dent={delay} frames");
            return peak;
        }

        static void Deform129Verify(Deform124State state,string name,System.Action<bool,string> check){
            int count=0,rejected=0;
            foreach(var p in state.shape.parts){
                rejected+=p.skin.Dent156Rejected;
                check(p.skin.Dent208Verify(false,out _,out _),$"{name} {p.copy.name} paint UV range");
                int mismatch=p.skin.Deform129Mismatch(p.copy);
                if(mismatch>=0){check(false,$"{name} {p.copy.name} upload mismatch at {mismatch}");return;}
                count+=p.rest.Length;
            }
            check(rejected==0,$"{name} invalid upload vertices={rejected} limit=0");
            check(count>0,$"{name} uploaded positions, normals, UVs, tangents and indices match ({count} vertices)");
        }
        IEnumerator Deform129Three(Wreck31Car target,System.Action<bool,string> check){
            var cars=new[]{target,default,default};
            var feed=town.car10Feed;
            town.car10Feed=new System.Collections.Generic.List<Neighborhood.PassingCar>(2);
            try{
                for(int i=1;i<3;i++){
                    var pos=target.at+target.turn*new Vector3(i==1?-3.3f:3.3f,0,0);
                    int id=i==1?Cars18.Sedan:Cars18.Van;
                    var pose=Matrix4x4.TRS(pos,target.turn,Vector3.one);
                    cars[i]=Wreck31Standing(pose,id);
                    town.car10Feed.Add(new Neighborhood.PassingCar{type=id,paint=i,parked=true,pose=pose});
                }
                HoldCamera(target.at+target.turn*new Vector3(0,4,10),target.at+Vector3.up*.7f,50);
                yield return Settle(8);
                var hits=new Deform124Patch[3];
                for(int i=0;i<3;i++)hits[i]=S.Case(i,Deform124Bounds(cars[i]));
                Deform129Trace();
                for(int i=0;i<3;i++)Deform129Impact(cars[i],hits[i],i==2?25:50/3.6f);
                yield return Deform124Wait();
                int delay=0;
                for(int i=0;i<3;i++){
                    wreck31.TryGetValue(cars[i].key,out var record);
                    var state=record?.deform124;
                    int elapsed=(state?.deform129First??-1)-deform129Start;
                    check(!Deform124Busy&&state?.ready==true&&state.result.peak>0&&state.cars128Bend!=null&&
                        elapsed>=0&&elapsed<=10,$"three car {i} first dent={elapsed} frames");
                    if(!Deform124Busy&&state?.ready==true)Deform129Verify(state,"three "+i,check);
                    delay=Mathf.Max(delay,elapsed);
                }
                Deform129Report("three",delay,check);
            }finally{
                town.car10Feed=feed;
                for(int i=1;i<3;i++)Wreck31Forget(cars[i].key);
                Wreck31Repair();
                ReleaseCamera();
            }
        }

        IEnumerator Deform124Pictures(Wreck31Car target,string name){
            var aim=target.at+target.turn*new Vector3(0,.68f,.08f);
            for(int side=-1;side<=1;side+=2){
                var offset=side<0?new Vector3(-5.6f,1.95f,3.2f):new Vector3(4.3f,3.1f,5.7f);
                if(name=="rear")offset.z=-offset.z;
                if(name=="roll"&&side>0)offset=new Vector3(1.5f,6.6f,2.4f);
                var eye=aim+target.turn*offset;
                HoldCamera(eye,aim,36);CutHistory();
                yield return null;
                yield return Crash8Shot(TestFolder,"deform124-"+name+(side<0?"-left":"-right"),eye,aim);
            }
        }

        bool Dent243Consistent(Crash8Shape_ body){
            int revision=body.dent243Revision;
            foreach(var p in body.parts){
                if(p.dent243Revision!=revision)return false;
                if(p.filter&&p.filter.sharedMesh!=(p.moved?p.copy:p.stock))return false;
            }
            bool Layer(Crash8Layer layer)=>layer.dent243Revision==revision&&
                (!layer.go?!layer.dent243Visible:layer.go.activeSelf==layer.dent243Visible&&
                    (!layer.dent243Visible||layer.dent243Filter.sharedMesh==layer.mesh));
            if(!Layer(body.dent243Gap)||!Layer(body.dent243Flap)||!Layer(body.screen)||!Layer(body.lamp))return false;
            foreach(var piece in deform126Loose)
                if(piece?.dent243Waiting?.record?.deform124?.shape==body&&piece.rigid.gameObject.activeSelf)return false;
            if(!body.fleet||revision==0)return true;
            var parent=body.parent126;
            if(!parent||!parent.gameObject.activeInHierarchy||parent.GetComponent<MeshFilter>().sharedMesh!=body.parts[0].copy)return false;
            if(body.parts.Count==1)return true;
            for(int i=0;i<parent.childCount;i++)
                if(parent.GetChild(i).TryGetComponent<MeshFilter>(out var pane)&&pane.sharedMesh==body.parts[1].copy)return true;
            return false;
        }
        IEnumerator Dent243FleetFrames(long key,System.Action<bool,string> check){
            int frames=0,mixed=0;
            var end=new WaitForEndOfFrame();
            float timeout=Time.realtimeSinceStartup+30;
            do{
                yield return end;
                if(wreck31.TryGetValue(key,out var r)&&r.deform124?.shape is Crash8Shape_ body){
                    frames++;
                    if(!Dent243Consistent(body))mixed++;
                }
                if(!Deform124Busy)break;
                yield return null;
            }while(Time.realtimeSinceStartup<timeout);
            check(frames>0&&mixed==0,$"fleet dent frames={frames} mixed={mixed}");
        }
        IEnumerator Deform124Wait(){
            float end=Time.realtimeSinceStartup+30;
            do { yield return null; } while(Deform124Busy&&Time.realtimeSinceStartup<end);
        }

        // Door ranges include the mirror housing. Trace the sheet through its welded paint edges.
        static int Dent220DoorLoss(Deform124Skin skin,Cars18Body body,out int checkedFaces,Matrix4x4 frame=default){
            var ids=skin.Triangles;var shown=skin.Shown126;
            var roots=new int[skin.Rest.Length];
            var bounds=new Bounds[roots.Length];
            Vector3 Point(int i)=>body==null?frame.MultiplyPoint3x4(skin.Rest[i]):skin.Rest[i];
            int Root(int v){
                while(roots[v]!=v){roots[v]=roots[roots[v]];v=roots[v];}
                return v;
            }
            for(int i=0;i<roots.Length;i++){
                roots[i]=skin.Dent151Weld(i);
                bounds[i]=new Bounds(Point(i),Vector3.zero);
            }
            int first=body?.bodyIndices??0,end=first;
            if(body==null)end=ids.Length;
            else foreach(var piece in body.pieces)end+=piece.shell;
            for(int t=first;t<end;t+=3){
                int root=Root(ids[t]);
                roots[Root(ids[t+1])]=root;roots[Root(ids[t+2])]=root;
            }
            for(int t=first;t<end;t++)bounds[Root(ids[t])].Encapsulate(Point(ids[t]));
            int lost=0;checkedFaces=0;
            if(body==null){
                // The personal cars have separate paint meshes and no door index ranges.
                for(int t=0;t<end;t+=3){
                    var size=bounds[Root(ids[t])].size;
                    if(size.x<=.50f&&size.y<=.40f&&size.z<=.50f)continue;
                    var p=Point(ids[t]);
                    if(Mathf.Abs(p.x)<.68f||p.z<-.62f||p.z>.97f)continue;
                    checkedFaces++;
                    if(shown[t+1]!=ids[t+1]||shown[t+2]!=ids[t+2])lost++;
                }
                return lost;
            }
            int start=body.bodyIndices;
            foreach(var piece in body.pieces){
                if(piece.part.StartsWith("door",System.StringComparison.Ordinal))
                    for(int t=start;t<start+piece.shell;t+=3){
                        var size=bounds[Root(ids[t])].size;
                        if(size.y<=.40f&&size.z<=.32f)continue;
                        // A welded cap lies wholly outside the sheet.
                        if(Mathf.Abs(skin.Rest[ids[t]].x)>body.width&&Mathf.Abs(skin.Rest[ids[t+1]].x)>body.width&&
                            Mathf.Abs(skin.Rest[ids[t+2]].x)>body.width)continue;
                        checkedFaces++;
                        if(shown[t+1]!=ids[t+1]||shown[t+2]!=ids[t+2])lost++;
                    }
                start+=piece.shell;
            }
            return lost;
        }

        // Measure the stock protrusion independently of the island and material cuts.
        static void Dent223MirrorSource(Deform124Skin skin,Matrix4x4 frame,Deform126Steel form,ref Bounds left,ref Bounds right){
            // Stock extremes from the housing, arm and glass. The rally fender vent sits below them.
            if(form.dent214Sport&&!form.dent223Coupe||form.dent227Body==Cars18.Pickup||form.dent227Body==Cars18.Town){
                Vector3 min,max;
                if(form.dent214Sport){min=new Vector3(.9256f,.87336f,.25857f);max=new Vector3(1.16896f,1.01424f,.5971f);}
                else if(form.dent227Body==Cars18.Pickup){min=new Vector3(.77929f,1.20406f,.89872f);max=new Vector3(1.00169f,1.33448f,.96985f);}
                else{min=new Vector3(.74682f,.94201f,.3785f);max=new Vector3(.995f,1.141f,.49848f);}
                right.SetMinMax(min,max);
                left=right;
                left.center=new Vector3(-right.center.x+(form.dent227Body==Cars18.Pickup?.00132f:0),right.center.y,right.center.z);
                return;
            }
            var points=skin.Rest;
            for(int i=0;i<points.Length;i++){
                var p=frame.MultiplyPoint3x4(points[i]);
                if(Mathf.Abs(p.x)<=form.width+.012f)continue;
                int bit=form.Tear(p,false);
                if(bit!=S.LeftMirror&&bit!=S.RightMirror)continue;
                ref Bounds box=ref (bit==S.LeftMirror?ref left:ref right);
                if(box.size.x<0)box=new Bounds(p,Vector3.zero);
                else box.Encapsulate(p);
            }
        }
        static void Dent223MirrorCheck(string label,Deform126Cuts cuts,int bit,Bounds source,System.Action<bool,string> check){
            var loose=cuts.Deform129Bounds(bit);
            var cover=loose;
            cover.Expand(.024f);
            check(cuts.Loose(bit).Length>0&&source.size.x>=0&&cover.Contains(source.min)&&cover.Contains(source.max)
                &&loose.size.z>.035f&&loose.size.y>.035f,
                $"{label} mirror {bit} stock {source.size:F3} loose {loose.size:F3}");
        }

        // Measure the outer door, not the more deeply bent grid point behind it.
        IEnumerator Deform126FleetProbe(System.Action<bool,string> check){
            var w=new Deform124Worker();
            try{
                w.Init();
                for(int model=0;model<2;model++){
                    var car=new Wreck31Car(Wreck31Own(Coop16Me,model==1),default,Quaternion.identity);
                    var box=Deform124Bounds(car);
                    var form=Deform126Form(new Wreck31Record{car=car,deform124=new Deform124State{bounds=box}});
                    form.flags=S.LeftMirror|S.RightMirror;
                    var left=new Bounds(Vector3.zero,-Vector3.one);var right=left;
                    int lost=0,paintL=0,paintR=0;
                    w.cut126.Clear();
                    foreach(var part in Crash8Prepare(model).parts){
                        if(part.glass||part.lens)continue;
                        // Leave the live car's index buffers and pending jobs untouched.
                        using var skin=new Deform124Skin(part.copy,part.toBody,box,part.paint);
                        int l=w.cut126.left.Length,r=w.cut126.right.Length;
                        w.handle=skin.Cut126(form,w.cut126,false,false,false,default);
                        yield return null;
                        w.handle.Complete();
                        Dent223MirrorSource(skin,part.toBody,form,ref left,ref right);
                        if(!part.paint)continue;
                        paintL+=w.cut126.left.Length-l;paintR+=w.cut126.right.Length-r;
                        lost+=Dent220DoorLoss(skin,null,out _,part.toBody);
                    }
                    Dent223MirrorCheck($"personal {model}",w.cut126,S.LeftMirror,left,check);
                    Dent223MirrorCheck($"personal {model}",w.cut126,S.RightMirror,right,check);
                    if(model==0)check(paintL==540*3&&paintR==532*3&&w.cut126.left.Length==2168*3&&w.cut126.right.Length==2160*3,
                        $"GT complete mirrors {w.cut126.left.Length/3}/{w.cut126.right.Length/3}");
                    check(lost==0&&paintL>0&&paintR>0,$"personal {model} housing paint {paintL/3}/{paintR/3}, door loss {lost}");
                }
                for(int id=0;id<Cars18.Count;id++){
                    var car=new Wreck31Car(1,default,Quaternion.identity,id);
                    var b=Cars18.Body(id);
                    var box=Deform124Bounds(car);
                    var state=new Deform124State{bounds=box};
                    var record=new Wreck31Record{car=car,deform124=state};
                    var shell=town.Deform124Stock(id);var pane=town.Deform124Windows(id);
                    if(!shell||!pane||!shell.isReadable||!pane.isReadable||Cars18.Have21(id)!=id){
                        check(false,$"body {id} missing near mesh");continue;
                    }
                    using var skin=new Deform124Skin(shell,Matrix4x4.identity,box,true);
                    using var glass=new Deform124Skin(pane,Matrix4x4.identity,box);
                    for(int test=1;test<=3;test++){
                        w.cut126.Clear();w.job.bounds=box;
                        var patch=S.Case(test,box);
                        if(test==1){
                            patch.a.point.z=b.pieces[0].Pivot.z-.54f;
                            patch.a.point.y=Mathf.Min(1,b.height*.53f);
                        }
                        w.job.patch=patch;
                        w.handle=w.job.Schedule();
                        yield return null;
                        w.handle.Complete();
                        state.result=w.job.result[0];record.damage.deform124Parts=state.result.parts;
                        var form=Deform126Form(record);
                        form.Deform129Finish(state.result);
                        skin.Schedule(w.job,form);glass.Schedule(w.job,form);
                        w.handle=skin.Cut126(form,w.cut126,false,false,false,default);
                        w.handle=glass.Cut126(form,w.cut126,true,false,false,w.handle);
                        yield return null;
                        w.handle.Complete();
                        int rejected=skin.Dent156Rejected+glass.Dent156Rejected;
                        check(rejected==0,$"body {id} hit {test} invalid upload vertices={rejected} limit=0");
                        int removed=0;
                        for(int j=0;j<glass.Triangles.Length;j+=3)
                            if(glass.Shown126[j+1]!=glass.Triangles[j+1]||glass.Shown126[j+2]!=glass.Triangles[j+2])removed++;
                        if(test==1){
                            float depth=0;
                            for(int t=b.bodyIndices;t<b.bodyIndices+b.pieces[0].shell;t++){
                                int i=skin.Triangles[t];var v=skin.Rest[i];
                                if(v.y<b.height*.75f&&v.x< -b.width*.68f)depth=Mathf.Max(depth,skin.Work[i].x-v.x);
                            }
                            check(depth>=.15f&&depth<=.25f&&removed>0&&w.cut126.left.Length>0,
                                $"body {id} side {depth:F3} m, glass faces lost {removed}, mirror faces {w.cut126.left.Length/3}");
                            w.cut126.Clear();
                            form.flags=S.LeftMirror|S.RightMirror;
                            w.handle=skin.Cut126(form,w.cut126,false,false,false,default);
                            yield return null;
                            w.handle.Complete();
                            var left=new Bounds(Vector3.zero,-Vector3.one);var right=left;
                            Dent223MirrorSource(skin,Matrix4x4.identity,form,ref left,ref right);
                            Dent223MirrorCheck($"body {id}",w.cut126,S.LeftMirror,left,check);
                            Dent223MirrorCheck($"body {id}",w.cut126,S.RightMirror,right,check);
                            int expected=id==Cars18.Pickup?206:id==Cars18.Town?232:0;
                            if(expected!=0)check(w.cut126.left.Length==expected*3&&w.cut126.right.Length==expected*3,
                                $"body {id} complete mirrors {w.cut126.left.Length/3}/{w.cut126.right.Length/3} expected {expected}");
                            int lost=Dent220DoorLoss(skin,b,out int total);
                            check(total>0&&lost==0&&w.cut126.left.Length>0&&w.cut126.right.Length>0,
                                $"body {id} painted door faces on mirrors {lost}/{total}, caps {w.cut126.left.Length/3}/{w.cut126.right.Length/3}");
                        }else if(test==2){
                            check((form.flags&S.Grille126)!=0&&w.cut126.bulbL.Length+w.cut126.bulbR.Length>0,
                                $"body {id} grille damage and loose light");
                        }else check(removed>0&&state.result.top>.12f&&state.result.cage<=.02801f,
                            $"body {id} roof {state.result.top:F3} m, glass faces lost {removed}");
                    }
                }
            }finally{w.Dispose();}
        }

        static void Dent152Measure(string label,Crash8Part part,ref float stretch,ref int needles){
            var skin=part.skin;
            var rest=skin.Rest;var work=skin.Work;var index=skin.Triangles;
            var edges=new System.Collections.Generic.Dictionary<(int,int),int>();
            var before=new Vector3[index.Length/3];var after=new Vector3[before.Length];
            var bad=new bool[before.Length];
            float peak=stretch;
            void Edge(int i,int j,int face){
                float sq=(rest[i]-rest[j]).sqrMagnitude;
                if(sq==0)return;
                float gain=Mathf.Sqrt((work[i]-work[j]).sqrMagnitude/sq)-1;
                peak=Mathf.Max(peak,gain);
                if(gain>.151f)Debug.Log($"{label} {part.stock.name} triangle {face} edge {i}-{j} stretch={gain:P3} rest={rest[i]:F5}");
                int a=skin.Dent151Weld(i),b=skin.Dent151Weld(j);
                var key=a<b?(a,b):(b,a);
                if(!edges.TryGetValue(key,out int other)){edges.Add(key,face);return;}
                // Count new reversals across a seam, excluding authored back-to-back faces.
                if(Vector3.Angle(after[face],after[other])>100&&Vector3.Angle(before[face],before[other])<=100)
                    bad[face]=bad[other]=true;
            }
            for(int t=0;t<index.Length;t+=3){
                int a=index[t],b=index[t+1],c=index[t+2],face=t/3;
                var n=Vector3.Cross(rest[b]-rest[a],rest[c]-rest[a]);
                var m=Vector3.Cross(work[b]-work[a],work[c]-work[a]);
                if(n.sqrMagnitude==0)continue;
                before[face]=n/n.magnitude;
                after[face]=m.sqrMagnitude>0?m/m.magnitude:default;
                bad[face]=m.sqrMagnitude>16*n.sqrMagnitude||16*m.sqrMagnitude<n.sqrMagnitude||
                    Vector3.Angle(before[face],after[face])>100;
                Edge(a,b,face);Edge(b,c,face);Edge(c,a,face);
            }
            for(int i=0;i<bad.Length;i++)if(bad[i]){
                needles++;
                Debug.Log($"{label} {part.stock.name} needle triangle {i} rest={rest[index[3*i]]:F5}");
            }
            stretch=peak;
        }

        IEnumerator Dent152Probe(System.Action<bool,string> check){
            if(!ProbeRoad()){check(false,"dent152 test road");yield break;}
            Crash8Straight();
            var oldFeed=town.car10Feed;
            var oldTarget=auditTarget;var oldLens=lens.targetTexture;
            var picture=TestPicture(1280,720);
            Valley.RequestHour(12,true);
            var low=new[]{.35f,.15f,.15f,.20f,.01f};
            var high=new[]{.50f,.25f,.25f,.30f,.03f};
            var names=new[]{"head-on","corner","rear","side-pole","tap"};
            var speeds=new[]{60,40,40,50,15};
            try{
                lens.targetTexture=auditTarget=picture;
                town.car10Feed=new System.Collections.Generic.List<Neighborhood.PassingCar>(1);
                float yaw=WorldData.Heading(crash8Along);
                Place(Crash8At(63,0),yaw);ParkPhysics();town.Stream(Crash8At(78,0),true);
                yield return Settle(12);
                var at=Crash8At(78,0);
                bool open=false;
                for(int i=0;i<16&&!open;i++){
                    var candidate=Crash8At(78+i*3,0);
                    var origin=data.World(candidate,.65f);
                    var turn=data.Orientation(candidate,yaw);
                    open=true;
                    for(int end=-2;end<=2;end+=2)
                        if(town.Guns27Built(origin+turn*Vector3.forward*end,Valley.SunDir,0,40)<40)open=false;
                    if(open)at=candidate;
                }
                check(open,"dent152 noon sun reaches both ends and the cabin");
                var pose=Matrix4x4.TRS(data.World(at,.012f),data.Orientation(at,yaw),Vector3.one);
                foreach(int id in new[]{Cars18.Sedan,Cars18.Hatchback,Cars18.Van}){
                    town.car10Feed.Clear();
                    town.car10Feed.Add(new Neighborhood.PassingCar{type=id,paint=2,parked=true,
                        cars128Id=Cars128Traffic(95),pose=pose});
                    for(int test=0;test<5;test++){
                        var car=Wreck31Standing(pose,id);
                        var box=Deform124Bounds(car);
                        string label=$"dent152-{id}-{names[test]}-{speeds[test]}";
                        bool rear=test==2,side=test==3;
                        var focus=car.at+car.turn*box.center;
                        Vector3 Eye(float x,float z)=>car.at+car.turn*(new Vector3(x,0,z).normalized*5+Vector3.up*1.58f);
                        HoldCamera(Eye(-1,rear?-1.4f:side?.54f:1.4f),focus,38);CutHistory();
                        yield return Settle(18);
                        try{
                            float dv=speeds[test]/3.6f;
                            var point=new Vector3(test==1?box.min.x*.82f:side?box.min.x:0,
                                box.min.y+box.size.y*(side?.5f:.34f),rear?box.min.z:side?0:box.max.z);
                            var direction=side?Vector3.right:rear?Vector3.forward:
                                test==1?new Vector3(.48f,0,-.88f).normalized:Vector3.back;
                            var patch=Deform124Patch.Single(point,direction,dv);
                            Deform129Trace();
                            Deform129Impact(car,patch,dv);
                            if(id==Cars18.Sedan&&test==0)yield return Dent243FleetFrames(car.key,check);
                            else yield return Deform124Wait();
                            wreck31.TryGetValue(car.key,out var record);
                            var state=record?.deform124;
                            double ms=Deform129Report(label,(state?.deform129First??-1)-deform129Start,check);
                            if(Deform124Busy||state?.ready!=true||state.shape==null){
                                check(false,label+" missing mesh");continue;
                            }
                            Deform129Verify(state,label,check);
                            int mounts=record.damage.deform124Parts&(S.LeftMirror|S.RightMirror);
                            int expected=side?S.LeftMirror:0;
                            int loose=0;
                            foreach(var piece in deform126Loose)
                                if(piece?.dent154MirrorOwner==state&&piece.life>0)loose++;
                            check(mounts==expected&&loose==(expected==0?0:1),$"{label} mirror mounts={mounts} loose={loose}");
                            float stretch=0;int needles=0;
                            foreach(var part in state.shape.parts)Dent152Measure(label,part,ref stretch,ref needles);
                            var shell=state.shape.parts[0];
                            float depth=0,lampDepth=0;
                            var lamp=Cars18.V(Cars18.Body(id).head);
                            lamp.x=-Mathf.Abs(lamp.x);
                            for(int i=0;i<shell.rest.Length;i++){
                                var v=shell.rest[i];
                                if(test==1&&(v-lamp).sqrMagnitude<.12f*.12f)
                                    lampDepth=Mathf.Max(lampDepth,v.z-shell.work[i].z);
                                if(Mathf.Abs(v.y-point.y)>.23f)continue;
                                if(side?v.x>box.min.x+.14f||Mathf.Abs(v.z)>.3f:
                                    Mathf.Abs(v.x-point.x)>.32f||Mathf.Abs(v.z-point.z)>.32f)continue;
                                var travel=shell.work[i]-v;
                                depth=Mathf.Max(depth,side?travel.x:rear?travel.z:-travel.z);
                            }
                            if(test==1&&id==Cars18.Sedan)
                                check(Mathf.Abs(lampDepth-.17f)<=.03f&&(record.damage.deform124Parts&S.LeftLamp)!=0,
                                    $"{label} struck lamp travel={lampDepth*100:F2} cm and cracked");
                            check(depth>=low[test]&&depth<=high[test],$"{label} crush={depth*100:F2} cm");
                            check(needles==0&&stretch<=.151f&&ms<=.6,
                                $"{label} max stretch={stretch:P3} needles={needles} main peak={ms:F4} ms");
                            yield return Course18Draw(8);
                            Course18Save(TestFolder,label+"-three-quarter");
                            var aim=car.at+car.turn*(point+direction*.19f+Vector3.up*.13f);
                            HoldCamera(Eye(-1,rear?-3:side?-.46f:3),aim,26);
                            CutHistory();yield return Course18Draw(8);
                            Course18Save(TestFolder,label+"-close");
                            HoldCamera(Eye(-1,0),focus,39);
                            CutHistory();yield return Course18Draw(8);
                            Course18Save(TestFolder,label+"-side");
                        }finally{Wreck31Forget(car.key);}
                    }
                }
            }finally{
                ReleaseCamera();town.car10Feed=oldFeed;
                lens.targetTexture=oldLens;auditTarget=oldTarget;picture.Release();Destroy(picture);
            }
        }

        // Replay the offline contact patches through the live queue, renderer and garage.
        IEnumerator Deform124Probe(){
            if(!Lord127Exclusive("-deform124Probe"))yield break;
            while(!ready||!street13On||!folkReady)yield return null;
            testThrottle=false;page=0;mute=true;crash8Scripted=true;
            Directory.CreateDirectory(TestFolder);
            Coop16OnRoad(coop16Town,0);
            yield return Guns27Wait(2);
            frozenTraffic=true;Guns27Empty();
            // The garage only reloads purchased cars. This change lives in the test save.
            if(!Owned78(0))Grant124(0,0,0);
            SelectVehicle(true);Pose(1);
            if(!crash8Built)Crash8Build();else Crash8Shape();
            Wreck31Forget(Wreck31Active);Wreck31Mend();
            yield return Deform124Wait();
            var target=Wreck31Here();
            var box=Deform124Bounds(target);
            int failures=0;
            void Check(bool ok,string message){
                if(!ok)failures++;
                Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+"deform124 "+message);
            }
            var edge=Deform124Patch.Single(new Vector3(box.min.x,box.center.y,0),Vector3.right,35f/3.6f);
            Check(S.Dent154Mirror(edge,box)==0,"mirror stays at 35 km/h");
            edge.a.dv=36f/3.6f;
            Check(S.Dent154Mirror(edge,box)==S.LeftMirror,"only the left mirror releases above 35 km/h");
            edge.a.point=new Vector3(box.max.x,box.center.y,box.max.z);
            edge.a.inward=new Vector3(-.48f,0,-.88f).normalized;
            Check(S.Dent154Mirror(edge,box)==0,"right corner keeps both mirrors");
            edge.a.inward=Vector3.back;
            Check(S.Dent154Mirror(edge,box)==0,"straight frontal hit keeps both mirrors");
            edge.a.point.z=box.min.z;
            edge.a.inward=Vector3.forward;
            Check(S.Dent154Mirror(edge,box)==0,"straight rear hit keeps both mirrors");
            yield return Deform126FleetProbe(Check);
            yield return Deform124Pictures(target,"before");
            crash8DentWorst=0;
            string[] names={"pole","side","head","roll","small","rear"};
            for(int test=0;test<names.Length;test++){
                string name=names[test];
                Deform129Trace();
                int delay=0;
                var patch=Deform124Solver.Case(test,box);
                float dv=0;
                for(int k=0;k<patch.count;k++)dv+=patch[k].dv;
                int hits=test==4?30:1;
                float first=0,ratio=0,cage=0;
                bool dissipated=true;
                Deform124Solver.Result r=default;
                for(int h=0;h<hits;h++){
                    int frame=Time.frameCount;
                    Deform129Impact(target,patch,dv);
                    yield return Deform124Wait();
                    if(Deform124Busy||!wreck31.TryGetValue(target.key,out var record)||record.deform124==null){
                        Deform129Report(name,-1,Check);
                        Check(false,$"{name} could not finish hit {h+1}");
                        ReleaseCamera();Application.Quit(3);yield break;
                    }
                    int elapsed=record.deform124.deform129First-frame;
                    delay=elapsed<0?-1:delay<0?-1:Mathf.Max(delay,elapsed);
                    r=record.deform124.result;
                    if(h==0)first=r.peak;
                    ratio=Mathf.Max(ratio,r.ratio);cage=Mathf.Max(cage,r.cage);
                    dissipated&=r.remaining>=0&&r.remaining<r.initial&&r.peak>0;
                }
                float bend=test==1?r.left:test==3?r.top:test==5?r.rear:r.front;
                Deform129Report(name,delay,Check);
                Check(dissipated&&ratio<=1.00001f&&cage<=.02801f&&bend>0,
                    $"{name} hits={hits} last J={r.initial:F1} to {r.remaining:F1} limit={ratio:P1} cage={cage:F3} m bend={bend:F3} m");
                if(test==4)Check(first<.05f&&r.peak>first&&Wreck31Current.Power>0,
                    $"small hits first={first:F3} m final={r.peak:F3} m power={Wreck31Current.Power:F2}");
                var state=wreck31[target.key].deform124;
                Deform129Verify(state,name,Check);
                if(test==1)Check((r.parts&S.LeftDoor)!=0&&bend>=.15f&&bend<=.25f,"side load reaches door latch");
                if(test==1&&state.shape.personal){
                    int lost=0,total=0,loose=0;
                    foreach(var part in state.shape.parts)if(part.paint){
                        lost+=Dent220DoorLoss(part.skin,null,out int faces,part.toBody);
                        total+=faces;
                    }
                    foreach(var piece in deform126Loose)if(piece?.dent154MirrorOwner==state&&piece.life>0)loose++;
                    Check(total>0&&lost==0&&loose==1,$"personal painted door faces lost {lost}/{total}, loose mirrors {loose}");
                }
                if(test==3)Check((r.parts&S.Roof126)!=0&&bend>.12f,"roof yields and glazing breaks");
                if(test==5)Check((r.parts&S.Lid126)!=0,"rear latch releases");
                Check(state.meshBytes>0&&Crash8Deepest>0,$"{name} mesh bytes={state.meshBytes} dent={Crash8Deepest:F3} m parts={r.parts}");
                yield return Deform124Pictures(target,name);
                if(test==2){
                    Check(Wreck31Current.cooling>0&&(Crash8LampBroken(1)||Crash8LampBroken(-1)),
                        "head-on affects cooling and headlights");
                    var store=new Valley.Store();
                    Wreck31Save(store);
                    string saved=Wreck31Current.Save();
                    float dent=Crash8Deepest;
                    Deform129Trace();
                    Wreck31Load(store);
                    yield return Deform124Wait();
                    Deform129Report("garage",0,Check);
                    if(!Deform124Busy&&wreck31.TryGetValue(target.key,out var loaded)&&loaded.deform124?.shape!=null)
                        Deform129Verify(loaded.deform124,"garage",Check);
                    else Check(false,"garage missing restored mesh");
                    Check(!Deform124Busy&&Wreck31Current?.deform124?.Length==Deform124Bytes&&Wreck31Current.Save()==saved&&
                        Mathf.Abs(Crash8Deepest-dent)<.002f,"garage restores node offsets and visible depth");
                }
                bool steam=Wreck31Current.Stage>=Wreck31Damage.Step.Steam;
                bool repaired=Wreck31Repair();
                yield return Deform124Wait();
                Check(repaired&&!Deform124Busy&&Wreck31Current==null&&Crash8Deepest==0&&
                    !Crash8LampBroken(1)&&!Crash8LampBroken(-1),name+" shop repair");
                // Let this car's last steam particles expire before the next impact.
                if(steam)yield return new WaitForSeconds(1.7f);
            }
            yield return Deform129Three(target,Check);
            Check(crash8DentWorst>0&&crash8DentWorst<=.6,$"main thread peak={crash8DentWorst:F3} ms {deform129WorstStep}");
            ReleaseCamera();
            yield return Dent152Probe(Check);
            Debug.Log($"DEFORM124 done failures={failures}");
            Application.Quit(failures==0?0:3);
        }
    }
}
#endif
