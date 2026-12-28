#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;
using Watch80=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        static float Longest80(Mesh m,Transform t){
            var v=m.vertices;var tri=m.triangles;float best=0;
            for(int j=0;j<tri.Length;j++){
                int next=j%3==2?j-2:j+1;
                best=Mathf.Max(best,t.TransformVector(v[tri[j]]-v[tri[next]]).magnitude);
            }
            return best;
        }
        // Compare welded edges to the source, which can already have open cuffs.
        static int Open80(Mesh mesh,Model80 source){
            var edges=new System.Collections.Generic.HashSet<ulong>();
            void Edge80(int a,int b){
                a=source.weld80[a];b=source.weld80[b];
                if(!edges.Remove(((ulong)(uint)b<<32)|(uint)a))edges.Add(((ulong)(uint)a<<32)|(uint)b);
            }
            var t=mesh.triangles;
            for(int j=0;j<t.Length;j+=3){
                Edge80(t[j],t[j+1]);Edge80(t[j+1],t[j+2]);Edge80(t[j+2],t[j]);
            }
            edges.ExceptWith(source.open80);return edges.Count;
        }
        int Picture80(string name){
            var image=CaptureView();
            File.WriteAllBytes(Path.Combine(TestFolder,"gore80-"+name+".png"),image.EncodeToPNG());
            int dark=0;
            var pixels=image.GetPixels32();
            for(int i=0;i<pixels.Length;i++){
                var c=pixels[i];
                int x=i%image.width,y=i/image.width;
                if(x<image.width/5||x>=image.width*4/5||y<image.height/6||y>=image.height*5/6)continue;
                if(c.r>12&&c.r<145&&c.r>c.g*2&&c.r>c.b*1.6f)dark++;
            }
            Destroy(image);return dark;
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
            var victim=Rag10Person(31,0,Heading(-crash8Along),0,false);
            victim.wear&=~Child22;
            yield return Move10Frames(4);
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
                var spot=data.World(Crash8At(25,0),.02f);
                for(int test=0;test<(gore80==0?12:1);test++){
                    if(timer.Elapsed.TotalSeconds>410){Check(false,$"timeout cases={checks}");kind=who.Length+2;break;}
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
                    rig.person.skin.BakeMesh(baked);
                    float standing=Longest80(baked,rig.person.skin.transform);
                    int before=Picture80(tag+"-before");
                    int stainBefore=markNext80;
                    var r=Rag10Start(rig,rig.person.female?1:0,along*(v*.32f),default,default);
                    if(r==null){Check(false,tag+" rag=0");continue;}
                    var child=new Folk{wear=Child22,rag=r};
                    tickPeak80=tickTotal80=tickCount80=0;
                    long at=Watch80.GetTimestamp();
                    if(kind==7)FolkHit80(child,v,along);
                    else Hit80(r,kind==8?Danny14:kind,Code80(v,along,rig.body.right),kind==0&&test==3);
                    double ms=(Watch80.GetTimestamp()-at)*1000.0/Watch80.Frequency;
                    int after=0,late=0;float screen=0;int visible=0;
                    for(int frame=1;frame<=60;frame++){
                        var p=r.doll.hips.position;
                        HoldCamera(p+side*4+Vector3.up*1.2f,p,48);
                        yield return end;
                        if(frame==3){
                            after=Picture80(tag);
                            var q=lens.WorldToViewportPoint(r.doll.hips.position);
                            screen=q.z>0?Mathf.Max(Mathf.Abs(q.x-.5f),Mathf.Abs(q.y-.5f)):1;
                            if(night)Picture80("night");
                        }
                        if(frame==60)late=Picture80(tag+"-3s");
                    }
                    if(kind==0&&test==3){
                        var eye=chassis.transform.TransformPoint(-.35f,1.13f,-.18f);
                        HoldCamera(eye,eye+chassis.transform.forward*8,68);yield return end;
                        int glass=Picture80("windshield");Check(glass>0,$"windshield pixels={glass}");
                    }
                    float longest=0,low=0;int caps=0,open=0;
                    foreach(var p in parts80)if(p.used80>0&&p.rb80.gameObject.activeSelf){
                        visible++;
                        low=Mathf.Min(low,Rag10Lowest(p.rb80,p.shape80)-Rag10Ground(p.rb80.position));
                        foreach(var layer in p.layers80)if(layer.gameObject.activeSelf){
                            var m=layer.sharedMesh;
                            if(m.subMeshCount>=2&&m.GetIndexCount(m.subMeshCount-2)>0)caps++;
                            if(p.sources80.TryGetValue(layer,out var source))
                                open+=Open80(m,source);
                            longest=Mathf.Max(longest,Longest80(m,layer.transform));
                        }
                    }
                    rig.person.skin.BakeMesh(baked);
                    longest=Mathf.Max(longest,Longest80(baked,rig.person.skin.transform));
                    if(rig.person.skin.sharedMesh!=baseMesh&&models80.TryGetValue(baseMesh,out var baseSource))
                        open+=Open80(rig.person.skin.sharedMesh,baseSource);
                    bool safe=kind==7||kind==8||gore80==2||v<11;
                    int want=safe||gore80!=0||v<=21?0:v==25?1:4;
                    double peak=tickPeak80*1000.0/Watch80.Frequency,avg=tickTotal80*1000.0/Watch80.Frequency/Mathf.Max(1,tickCount80);
                    Check(open==0&&visible==want&&screen<.32f&&low>-.12f&&longest<=standing*2+.18f&&caps>=want&&ms<=3&&peak<.3&&
                        (safe?rig.person.skin.sharedMesh==baseMesh&&markNext80==stainBefore:after>0&&markNext80!=stainBefore),
                        $"{tag} parts={visible}/{want} caps={caps} openEdges={open} screen={screen:F3} pixels={before}/{after}/{late} edge={longest:F3}/{standing:F3} low={low:F3} hitMs={ms:F3} peakMs={peak:F3} avgMs={avg:F3}");
                    Rag10End(r);
                    Check(rig.person.skin.sharedMesh==baseMesh,tag+" restored="+(rig.person.skin.sharedMesh==baseMesh?1:0));
                    if(night)Valley.RequestHour(13,true);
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
            yield return Move10Visit(road);Move10Put(road,Heading(-crash8Along));
            yield return Move10Frames(8);
            var own=activePerson.person.skin;var whole=own.sharedMesh;
            m10HitWait=0;walk12Striker=null;
            Move10Car(crash8Along*36,road-crash8Along*2,crash8Along,4,2,m10Y,.05f,out bool knocked);
            bool wasted=street13Outcome==1,broken=false,framed=false;
            for(int frame=1;frame<=140;frame++){
                yield return end;
                if(frame==3)Picture80("wasted-36");
                if(frame==60)Picture80("wasted-36-3s");
                if(m10Doll?.doll!=null&&own.sharedMesh!=whole){
                    broken=true;
                    var q=lens.WorldToViewportPoint(m10Doll.doll.hips.position);
                    framed|=q.z>0&&q.x>.1f&&q.x<.9f&&q.y>.1f&&q.y<.9f;
                }
            }
            Picture80("clinic");
            Check(knocked&&wasted&&broken&&framed&&own.sharedMesh==whole&&street13Outcome==0,
                $"player speed=36 limp={knocked} wasted={wasted} cut={broken} framed={framed} restored={own.sharedMesh==whole}");
            long memory=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()-start;
            Destroy(baked);gore80=old;Time.captureDeltaTime=step;rag10Probing=rag10Calm=false;
            Check(fails==0,$"checks={checks} failures={fails} memoryDelta={memory} seconds={timer.Elapsed.TotalSeconds:F1}");
        }
    }
}
#endif
