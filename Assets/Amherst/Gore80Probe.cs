#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;
using Watch80=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct WorstEdge80 {
            internal float length;
            internal int a,b,submesh,joint;
            internal Transform layer;
        }
        // Keep large mesh copies out of the heap between timed hits.
        readonly List<Vector3> probeVertices80=new List<Vector3>();
        readonly List<int> probeTriangles80=new List<int>();
        readonly Dictionary<ulong,int> probeEdges80=new Dictionary<ulong,int>();
        void Longest80(Mesh m,Transform t,int joint,ref WorstEdge80 worst){
            var v=probeVertices80;var tri=probeTriangles80;
            m.GetVertices(v);
            for(int s=0;s<m.subMeshCount;s++){
                m.GetTriangles(tri,s);
                for(int j=0;j<tri.Count;j++){
                    int next=j%3==2?j-2:j+1;
                    float length=t.TransformVector(v[tri[j]]-v[tri[next]]).magnitude;
                    if(length<=worst.length)continue;
                    worst=new WorstEdge80{length=length,a=tri[j],b=tri[next],layer=t,joint=joint,submesh=s};
                }
            }
        }
        // Compare the same clothing layers before and after the hit.
        void LongestRig80(SkinnedMeshRenderer[] skins,Mesh baked,ref WorstEdge80 worst){
            foreach(var skin in skins){
                if(!skin.enabled||!skin.gameObject.activeInHierarchy||!skin.sharedMesh)continue;
                skin.BakeMesh(baked,true);
                Longest80(baked,skin.transform,-1,ref worst);
            }
        }
        // Compare welded edges to the source, which can already have open cuffs.
        int Open80(Mesh mesh,Model80 source){
            var edges=probeEdges80;edges.Clear();
            void Edge80(int a,int b)=>Model80.Pair80(edges,source.weld80[a],source.weld80[b]);
            var t=probeTriangles80;
            for(int s=0;s<mesh.subMeshCount;s++){
                mesh.GetTriangles(t,s);
                for(int j=0;j<t.Count;j+=3){
                    Edge80(t[j],t[j+1]);Edge80(t[j+1],t[j+2]);Edge80(t[j+2],t[j]);
                }
            }
            int holes=0;
            foreach(var pair in edges){
                source.open80.TryGetValue(pair.Key,out int original);
                holes+=Mathf.Max(0,pair.Value-original);
            }
            return holes;
        }
        // A second face can be a few triangles on an otherwise cut shirt.
        bool Head80(Mesh mesh,Model80 source){
            for(int s=0;s<source.tris80.Length;s++){
                var original=source.tris80[s];var groups=source.group80[s];
                var kept=probeTriangles80;mesh.GetTriangles(kept,s);int k=0;
                for(int j=0;j<original.Length&&k<kept.Count;j+=3){
                    if(original[j]!=kept[k]||original[j+1]!=kept[k+1]||original[j+2]!=kept[k+2])continue;
                    if(groups[j/3]==3)return true;
                    k+=3;
                }
            }
            return false;
        }
        float poolRed80;
        int photos80;
        int Picture80(string name,bool save=true){
            poolRed80=0;
            Vector3 center=default;float radius=0;
            foreach(var mark in marks80)if(mark.life80>0&&mark.pool80){
                center=lens.WorldToViewportPoint(mark.node80.position);
                radius=Mathf.Abs(lens.WorldToViewportPoint(mark.node80.position+lens.transform.right*(mark.size80*mark.growth80*.5f)).x-center.x);
                break;
            }
            var image=CaptureView();
            if(save&&photos80++<60)File.WriteAllBytes(Path.Combine(TestFolder,"gore80-"+name+".png"),image.EncodeToPNG());
            int dark=0,area=0,red=0;
            int width=image.width,height=image.height;
            var pixels=image.GetRawTextureData<byte>();
            float cx=center.x*width,cy=center.y*height,rx=radius*width;
            for(int i=0;i<width*height;i++){
                int r=pixels[i*3],g=pixels[i*3+1],b=pixels[i*3+2];
                int x=i%width,y=i/width;
                bool blood=r>12&&r<145&&r>g*2&&r>b*1.6f;
                if(center.z>0&&Mathf.Abs(x-cx)<rx&&Mathf.Abs(y-cy)<rx*.38f){
                    area++;if(blood)red++;
                }
                if(x<width/5||x>=width*4/5||y<height/6||y>=height*5/6)continue;
                if(blood)dark++;
            }
            poolRed80=red/(float)Mathf.Max(area,1);Destroy(image);return dark;
        }
        Folk glassVictim98;
        bool touched98;
        struct Approach98 {
            internal int samples,bone,code,shape;
            internal bool fleet,motor,live,root,pane,body,loose,marked;
            internal float gap2,time,until,age,hips2;
            internal Vector3 local;
        }
        Approach98 closest98;
        static int Samples98(Pane80 pane){
            int n=0;
            if(pane!=null)foreach(var p in pane.points)if(p.z!=0)n++;
            return n;
        }
        // Measure even when a gate keeps the contact loop from running.
        void MeasureGlass98(){
            var rag=glassVictim98.rag;
            var doll=rag?.doll;
            if(doll==null||closest98.gap2==0||rag.age>1.2f)return;
            var pane=DrivenPane80(out var root);
            int samples=Samples98(pane);
            var origin=chassis.position;
            var rot=chassis.rotation;
            float best=closest98.gap2;
            for(int k=0;k<doll.count;k++){
                var shape=doll.shape[k];
                var bounds=shape.bounds;
                // An empty pane has no surface. Report distance to the cabin centerline instead.
                for(int j=0;j<(samples==0?1:pane.points.Length);j++){
                    var sample=samples==0?new Vector3(0,1.08f,.85f):pane.points[j];
                    if(sample.z==0)continue;
                    var world=origin+rot*sample;
                    if(bounds.SqrDistance(world)>=best)continue;
                    var near=shape.ClosestPoint(world);
                    float gap=(near-world).sqrMagnitude;
                    if(gap>=best)continue;
                    best=gap;
                    closest98=new Approach98{samples=samples,bone=k,gap2=gap,local=Quaternion.Inverse(rot)*(near-origin),
                        fleet=Taken18,shape=Taken18?DrivenShape56:touring?-1:-2,motor=motoring,live=live80,
                        time=Valley.Time,until=until80,root=root&&root.gameObject.activeInHierarchy,pane=pane!=null,
                        loose=rag.loose,hips2=(doll.now[0]-origin).sqrMagnitude};
                    foreach(var b in bodies80)if(b.rag80==rag){
                        closest98.body=true;closest98.age=b.age80;closest98.code=b.code80;closest98.marked=b.glass80;
                        break;
                    }
                }
            }
        }
        int GlassDrops80(){
            int drops=0;
            foreach(var mark in marks80)if(mark.glass80&&mark.life80>0)drops++;
            return drops;
        }
        // A free throw can clear the hood. Drop a second rig onto the actual pane.
        IEnumerator GlassDrop100(){
            var pane=DrivenPane80(out var root);
            if(pane==null||!root)yield break;
            int pick=-1;float best=float.PositiveInfinity;
            var target=new Vector3(root.InverseTransformPoint(activePerson.head.position).x,1.12f,.8f);
            for(int i=0;i<pane.points.Length;i++){
                var p=pane.points[i];if(p.z==0)continue;
                float distance=(target-p).sqrMagnitude;
                if(distance<best){pick=i;best=distance;}
            }
            if(pick<0)yield break;
            var holder=new GameObject("Glass contact");
            var rig=new CastRig(folk9Prefabs[0],holder.transform,0);
            rig.body.gameObject.SetActive(true);rig.idle.Apply(0);
            rig.body.rotation=chassis.rotation*Quaternion.LookRotation(Vector3.down,Vector3.back);
            var normal=chassis.rotation*pane.normals[pick];
            rig.body.position+=chassis.position+chassis.rotation*pane.points[pick]+normal*.25f-rig.head.position;
            var rag=Rag10Start(rig,rig.person.female?1:0,-normal*5,default,default);
            if(rag!=null){
                glassVictim98=new Folk{rag=rag};
                Hit80(rag,0,Code80(36,chassis.rotation*Vector3.forward),true);
                yield return Move10Frames(8);
                glassVictim98=null;
                Rag10End(rag);
            }
            if(rag10Dolls.TryGetValue(rig,out var doll)){
                rag10Dolls.Remove(rig);Destroy(doll.holder);
            }
            Destroy(holder);
        }
        IEnumerator GoreProbe80(){
            int fails=0,checks=0;
            void Check(bool ok,string msg){
                if(!ok)fails++;checks++;
                Debug.Log($"PROBE {(ok?"PASS":"FAIL")} gore80 {msg}");
            }
            testing=true;mute=true;page=0;Directory.CreateDirectory(TestFolder);
            if(auditTarget==null){auditTarget=TestPicture(960,540);lens.targetTexture=auditTarget;}
            yield return Settle(20);
            if(!Rag10On||!root80||!ProbeRoad()){Check(false,"ready=0");yield break;}
            photos80=0;
            bool round=drop80.GetPixel(16,16).a>.9f&&spray80.GetComponent<ParticleSystemRenderer>().sharedMaterial.GetTexture("_BaseMap")==drop80;
            for(int i=0;i<4;i++)round&=drop80.GetPixel((i&1)*31,(i>>1)*31).a==0;
            Check(round,"round drops="+round);
            SolidWorldLive=true;Valley.TrafficCap=0;crash8NoParked=true;
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            Crash8Straight();rag10Probing=true;rag10Calm=true;
            int old=gore80;float step=Time.captureDeltaTime;Time.captureFramerate=20;
            var timer=Watch80.StartNew();var end=new WaitForEndOfFrame();
            var who=new[]{"town","officer","gang","racer","attacker","player","friend","child","danny"};
            var side=new Vector3(crash8Side.x,0,-crash8Side.y);
            var along=new Vector3(crash8Along.x,0,-crash8Along.y);
            var baked=new Mesh();
            long start=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            // Exercise the real sweep as well as the repeatable model matrix below.
            gore80=0;
            Crash8Start(20,0,0,0);yield return Rag10Quiet();
            yield return Move10Frames(10);
            var roadPoint90=Crash8At(25,0);
            var page90=town.Tile(roadPoint90);
            Debug.Log($"PROBE gore80 road={town.Street(roadPoint90).id} at={roadPoint90} repairedSamplesInTile={page90?.mended90}");
            var victim=Rag10Person(31,0,Heading(-crash8Along),0,false);
            victim.wear&=~Child22;
            // In a jacket: the cut has to go through the fall clothes too.
            victim.preview105=1+(int)Cut104.Denim;
            yield return Move10Frames(4);
            glassVictim98=victim;touched98=false;
            closest98=new Approach98{gap2=float.PositiveInfinity,bone=-1};
            Rag10Launch(36);
            for(int i=0;i<80&&victim.rag==null;i++)yield return end;
            int observed=0;
            if(victim.rag!=null){
                for(int frame=1;frame<=60;frame++){
                    Rag10Drive(frame*.05f);
                    var aim=victim.rag?.doll?.hips.position??data.World(victim.map,1);
                    HoldCamera(aim+side*5+Vector3.up*1.2f,aim,48);yield return end;
                    if(frame==3||frame==60)Picture80(frame==3?"sweep-36":"sweep-36-3s");
                }
                foreach(var p in parts80)if(p.used80>0)observed++;
            }
            Check(observed>0&&Guns27Dead(victim),$"sweep speed=36 parts={observed} dead={Guns27Dead(victim)}");
            int cut107=0,worn107=0;
            foreach(var b in bodies80)if(b.rag80!=null&&b.rag80==victim.rag)
                for(int k=0;k<b.skins80.Count&&k<b.cut80.Count;k++){
                    if(!b.skins80[k]||!b.skins80[k].enabled)continue;
                    worn107++;if(b.cut80[k]&&b.skins80[k].sharedMesh==b.cut80[k])cut107++;
                }
            Check(victim.worn105==Cut104.Denim&&worn107>1&&cut107==worn107,$"dressed body cut={cut107}/{worn107} cloth={victim.worn105}");
            glassVictim98=null;
            int sweepDrops=GlassDrops80();
            Check(closest98.samples>0&&closest98.body&&(closest98.gap2>.0009f||touched98)&&touched98==(sweepDrops>0),
                $"sweep gap={Mathf.Sqrt(closest98.gap2):F4} contactOrSweep={touched98} drops={sweepDrops}");
            castHeld.Clear();FolkClear();Crash8Start(20,0,0,0);yield return Rag10Quiet();
            touched98=false;closest98=new Approach98{gap2=float.PositiveInfinity,bone=-1};
            Clean80();
            bool fleetBefore98=Taken18&&fleetPane80[DrivenShape56]!=null;
            int beforePane=Samples98(DrivenPane80(out _));
            yield return GlassDrop100();
            // The old camera looked through the back of the driver's seat.
            bool oldCockpit=cockpit;
            cockpit=true;seatFresh=true;
            Vector3 eye=default,look=default;float fov=0;
            SeatCamera(0,0,0,ref eye,ref look,ref fov);
            HoldCamera(eye,look,fov);yield return end;
            int drops=GlassDrops80();
            int glass=Picture80("windshield");
            cockpit=oldCockpit;ShowHead();seatFresh=true;
            var g=closest98;
            Debug.Log($"PROBE INFO gore80 closest car={(g.fleet?Cars18.Body(g.shape).name:g.shape==-1?"touring":"base")} fleet={g.fleet} shape={g.shape} motoring={g.motor} live80={g.live} time={g.time:F3} until80={g.until:F3} inTime={g.time<g.until} fleetPaneBeforeHit={fleetBefore98} samplesBeforeHit={beforePane} pane={g.pane} samples={g.samples} activeRoot={g.root} body={g.body} loose={g.loose} age={g.age:F3} young={g.age<=.8f} code={g.code} eligible={g.code>=32&&g.code<96} marked={g.marked} doll={g.bone>=0} within4m={g.hips2<=16} bone={g.bone} local={g.local} gap={Mathf.Sqrt(g.gap2):F4} contactOrSweep={touched98} drops={drops} pixels={glass}");
            Check(touched98&&drops>0&&glass>0,$"windshield pixels={glass} drops={drops}");
            if(drops>0){
                yield return new WaitForSeconds(20);
                int remaining=GlassDrops80();
                Check(remaining==0,$"windshield after 20 seconds={remaining}");
            }
            castHeld.Clear();FolkClear();ReleaseCamera();
            for(int kind=0;kind<who.Length+2;kind++){
                gore80=kind<who.Length?0:kind-who.Length+1;
                Crash8Start(20,0,0,0);yield return Rag10Quiet();ParkPhysics();
                var holder=new GameObject("Contact probe");
                var prefab=kind switch{
                    1=>Police28Prefab(0),2=>folk9Prefabs[Factions28Rig(0)],5=>People20Traveler(0),
                    6=>People20Traveler(1),8=>Danny27Prefab()?danny27Model:null,
                    _=>folk9Prefabs[kind%folk9Bodies]
                };
                if(!prefab){Check(false,$"kind={kind} prefab=0");Destroy(holder);continue;}
                var rig=new CastRig(prefab,holder.transform,0);rig.body.gameObject.SetActive(true);
                var baseMesh=rig.person.skin.sharedMesh;
                var skins=rig.body.GetComponentsInChildren<SkinnedMeshRenderer>();
                var spot=data.World(Crash8At(25,0),.02f);
                for(int test=0;test<(gore80==0?12:1);test++){
                    if(timer.Elapsed.TotalSeconds>315){Check(false,$"timeout cases={checks}");kind=who.Length+2;break;}
                    int face=test/4,v=gore80!=0?36:new[]{8,15,25,36}[test%4];
                    string tag=(gore80==0?who[kind]:"mode"+gore80)+(face==0?"":face==1?"-side":"-rear")+"-"+v;
                    bool night=kind==0&&test==11;
                    if(night)Valley.RequestHour(23,true);
                    foreach(var part in parts80)Park80(part);
                    foreach(var mark in marks80)Hide80(mark);
                    var facing=face==0?-along:face==1?side:along;
                    rig.body.SetPositionAndRotation(spot,Quaternion.LookRotation(facing));rig.idle.Apply(0);
                    HoldCamera(spot+side*4+Vector3.up*1.4f,spot+Vector3.up,48);
                    yield return end;
                    WorstEdge80 rest=default;
                    LongestRig80(skins,baked,ref rest);
                    float standing=rest.length;
                    bool save=v==36&&(kind<7||face==0)||kind==0&&v==25&&face==0;
                    int before=save&&face==0?Picture80(tag+"-before",kind==0||kind==5):0;
                    int stainBefore=markNext80;
                    var r=Rag10Start(rig,rig.person.female?1:0,along*(v*.32f),default,default);
                    if(r==null){Check(false,tag+" rag=0");continue;}
                    var child=new Folk{wear=Child22,rag=r};
                    tickPeak80=tickTotal80=tickCount80=0;
                    int collections=System.GC.CollectionCount(0);
                    long at=Watch80.GetTimestamp();
                    if(kind==7)FolkHit80(child,v,along);
                    else Hit80(r,kind==8?Danny14:kind,Code80(v,along,rig.body.right),false);
                    double ms=(Watch80.GetTimestamp()-at)*1000.0/Watch80.Frequency;
                    if(ms>1)Debug.Log($"PROBE INFO gore80 {tag} hitMs={ms:F3} limit=1 collections={System.GC.CollectionCount(0)-collections}");
                    int after=0,late=0;float share=0;float screen=0;int visible=0;
                    for(int frame=1;frame<=60;frame++){
                        var p=r.doll.hips.position;
                        HoldCamera(p+side*4+Vector3.up*1.2f,p,48);
                        yield return end;
                        if(frame==3){
                            after=Picture80(tag,save);
                            var q=lens.WorldToViewportPoint(r.doll.hips.position);
                            screen=q.z>0?Mathf.Max(Mathf.Abs(q.x-.5f),Mathf.Abs(q.y-.5f)):1;
                        }
                        if(frame==60&&v>=25){late=Picture80(tag+"-3s",save);share=poolRed80;}
                    }
                    WorstEdge80 worst=default;
                    float low=0;int caps=0,open=0,heads=0;
                    foreach(var p in parts80)if(p.used80>0&&p.rb80.gameObject.activeSelf){
                        visible++;
                        bool hasHead=false;
                        low=Mathf.Min(low,Rag10Lowest(p.rb80,p.shape80)-Rag10Ground(p.rb80.position));
                        foreach(var layer in p.layers80)if(layer.gameObject.activeSelf){
                            var m=layer.sharedMesh;
                            if(m.subMeshCount>=2&&m.GetIndexCount(m.subMeshCount-2)>0)caps++;
                            if(p.sources80.TryGetValue(layer,out var source)){
                                open+=Open80(m,source);
                                if(v==36)hasHead|=Head80(m,source);
                            }
                            Longest80(m,layer.transform,p.joint80,ref worst);
                        }
                        if(hasHead)heads++;
                    }
                    LongestRig80(skins,baked,ref worst);
                    float longest=worst.length;
                    if(longest>standing*2+.18f)
                        Debug.Log($"PROBE INFO gore80 {tag} layer={worst.layer.name} joint={worst.joint} submesh={worst.submesh} vertices={worst.a},{worst.b} limit={standing*2+.18f:F4}");
                    foreach(var body in bodies80)if(body.rag80==r){
                        bool attached=false;
                        for(int k=0;k<body.skins80.Count;k++){
                            var skin=body.skins80[k];if(!skin||!skin.enabled)continue;
                            var original=k<body.original80.Count?body.original80[k]:skin.sharedMesh;
                            if(!original||!models80.TryGetValue(original,out var source))continue;
                            if(skin.sharedMesh!=original)open+=Open80(skin.sharedMesh,source);
                            if(v==36&&source.ready80.IsCompletedSuccessfully)attached|=Head80(skin.sharedMesh,source);
                        }
                        if(attached)heads++;
                    }
                    bool safe=kind==7||kind==8||gore80==2||v<11;
                    int want=safe||gore80!=0||v<=21?0:v==25?1:4;
                    double peak=tickPeak80*1000.0/Watch80.Frequency,avg=tickTotal80*1000.0/Watch80.Frequency/Mathf.Max(1,tickCount80);
                    Check(open==0&&visible==want&&screen<.32f&&low>-.12f&&longest<=standing*2+.18f&&caps>=want&&ms<=1&&peak<=1&&
                        (want!=4||heads==1&&(night||share>.015f))&&
                        (safe?rig.person.skin.sharedMesh==baseMesh&&markNext80==stainBefore:after>0&&markNext80!=stainBefore),
                        $"{tag} parts={visible}/{want} caps={caps} heads={heads} poolRed={share:F4} openEdges={open} screen={screen:F3} pixels={before}/{after}/{late} edge={longest:F3}/{standing:F3} low={low:F3} hitMs={ms:F3} peakMs={peak:F3} avgMs={avg:F3}");
                    Rag10End(r);
                    Check(rig.person.skin.sharedMesh==baseMesh,tag+" restored="+(rig.person.skin.sharedMesh==baseMesh?1:0));
                    if(night)Valley.RequestHour(13,true);
                }
                if(rag10Dolls.TryGetValue(rig,out var tested)){
                    rag10Dolls.Remove(rig);Destroy(tested.holder);
                }
                Destroy(holder);
            }
            gore80=0;Road80(data.World(Crash8At(25,0)),1,true);
            var wet=marks80[(markNext80+95)%96];
            float rain=Valley.Rain;Valley.RequestWeather(2,true);
            for(int i=0;i<240&&wet.life80>0;i++)yield return end;
            Check(wet.life80<=0,$"rain={rain:F2}/{Valley.Rain:F2} remaining={wet.life80:F2}");
            ReleaseCamera();Valley.RequestWeather(0,true);
            var road=Crash8At(25,0);
            // Move10After releases the player immediately if movement is disabled in tests.
            bool known=move10Known,enabledBefore=move10On;
            move10Known=move10On=true;
            yield return Move10Visit(road);Move10Put(road,Heading(-crash8Along));
            yield return Move10Frames(8);
            var own=activePerson.person.skin;var whole=own.sharedMesh;
            m10HitWait=0;walk12Striker=null;
            Move10Car(crash8Along*36,road-crash8Along*2,crash8Along,4,2,m10Y,.05f,out bool knocked);
            bool wasted=street13Outcome==1,broken=false,framed=false,outside=true;
            for(int frame=1;frame<=140;frame++){
                yield return end;
                if(frame==3)Picture80("wasted-36");
                if(frame==60)Picture80("wasted-36-3s");
                if(m10Doll?.doll!=null&&own.sharedMesh!=whole){
                    broken=true;
                    foreach(var bone in m10Doll.doll.bone)if(bone&&(lens.transform.position-bone.position).sqrMagnitude<.16f)outside=false;
                    var q=lens.WorldToViewportPoint(m10Doll.doll.hips.position);
                    framed|=q.z>0&&q.x>.1f&&q.x<.9f&&q.y>.1f&&q.y<.9f;
                }
            }
            Picture80("clinic");
            Check(knocked&&wasted&&broken&&framed&&outside&&own.sharedMesh==whole&&street13Outcome==0,
                $"player speed=36 limp={knocked} wasted={wasted} cut={broken} framed={framed} outside={outside} restored={own.sharedMesh==whole}");
            move10Known=known;move10On=enabledBefore;
            yield return end;
            long memory=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()-start;
            Destroy(baked);gore80=old;Time.captureDeltaTime=step;rag10Probing=rag10Calm=false;
            Check(fails==0&&photos80<=62&&timer.Elapsed.TotalSeconds<360,$"photos={photos80} checks={checks} failures={fails} memoryDelta={memory} seconds={timer.Elapsed.TotalSeconds:F1}");
        }
    }
}
#endif
