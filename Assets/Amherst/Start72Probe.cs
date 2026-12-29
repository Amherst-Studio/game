#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Amherst {
    public sealed partial class Neighborhood {
        internal void Counts72(Vector2 at,int[] counts,HashSet<(int kind,Vector2 map)> fixedObjects){
            foreach(var entry in active){
                if(Gap2(entry.Key,at)>22500)continue;
                var block=entry.Value;
                if(streetHomes.TryGetValue(entry.Key,out var group)){
                    foreach(var site in group.sites){
                        var p=new Vector2(site.center.x,-site.center.z);
                        if((p-at).sqrMagnitude<=22500&&houseShell[site.slot]){counts[0]++;fixedObjects.Add((0,p));}
                    }
                }
                foreach(var tree in block.grove){
                    var pose=tree.pose;
                    if(tree.brushRange<=0&&(new Vector2(pose.m03,-pose.m23)-at).sqrMagnitude<=22500){
                        counts[1]++;fixedObjects.Add((1,new Vector2(pose.m03,-pose.m23)));
                    }
                }
            }
            if(fabric==null)return;
            foreach(var entry in fabricLive){
                var live=entry.Value;
                if(!(live.near&&live.near.activeSelf||live.far&&live.far.activeSelf))continue;
                if(!fabric.cells.TryGetValue(entry.Key,out var cell))continue;
                for(int i=cell.first;i<cell.first+cell.count;i++){
                    var b=fabric.buildings[i];
                    var p=(b.lo+b.hi)*.5f;
                    if((p-at).sqrMagnitude<=22500){counts[0]++;fixedObjects.Add((0,p));}
                }
            }
        }
    }
    public sealed partial class Homecoming {
        struct Actor72 {
            internal int kind,id,paint;
            internal Vector3 point;
            internal bool matched;
        }
        struct Sample72 {
            internal float time72,black72,height72;
            internal int wait72,light72,run72;
        }
        IEnumerator Probe72(){
            Directory.CreateDirectory(TestFolder);
            double start=Time.realtimeSinceStartupAsDouble,limit=start+420;
            var trace=new Sample72[120000];
            var end=new WaitForEndOfFrame();
            var small=new Texture2D(96,54,TextureFormat.RGBA32,false);
            var scaled=RenderTexture.GetTemporary(96,54,0);
            RenderTexture screen=null;
            int frames=0,failures=0;
            int Light72(){
                if(!screen||screen.width!=Screen.width||screen.height!=Screen.height){
                    if(screen)RenderTexture.ReleaseTemporary(screen);
                    screen=RenderTexture.GetTemporary(Screen.width,Screen.height,0);
                }
                var old=RenderTexture.active;
                ScreenCapture.CaptureScreenshotIntoRenderTexture(screen);
                Graphics.Blit(screen,scaled);
                RenderTexture.active=scaled;
                small.ReadPixels(new Rect(0,0,96,54),0,0,false);
                RenderTexture.active=old;
                var pixels=small.GetRawTextureData<Color32>();
                int peak=0;
                for(int i=0;i<pixels.Length;i++){
                    if(i%96>=82&&(i/96<12||i/96>=42))continue; // The waiting ring is allowed, whichever way up the copy is.
                    var c=pixels[i];
                    peak=Mathf.Max(peak,Mathf.Max(c.r,Mathf.Max(c.g,c.b)));
                }
                return peak;
            }
            void Result72(bool ok,string detail){
                if(!ok)failures++;
                Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+"start72 "+detail);
            }
            var textures=new HashSet<Texture2D>();
            var materials=new List<Material>();
            var ids=new List<int>();
            void Textures72(Vector2 at){
                textures.Clear();
                foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
                    var p=new Vector3(at.x,r.bounds.center.y,-at.y);
                    if(r.bounds.SqrDistance(p)>22500)continue;
                    r.GetSharedMaterials(materials);
                    foreach(var m in materials){
                        if(!m)continue;
                        m.GetTexturePropertyNameIDs(ids);
                        foreach(int id in ids)if(m.GetTexture(id) is Texture2D tex&&tex.streamingMipmaps)textures.Add(tex);
                    }
                }
            }
            var oldFixed=new HashSet<(int kind,Vector2 map)>(4096);
            var newFixed=new HashSet<(int kind,Vector2 map)>(4096);
            var prior=new List<Actor72>(512);
            var current=new List<Actor72>(512);
            Matrix4x4 previousView=default;
            Vector3 previousEye=default;
            int appeared=0,vanished=0;
            bool Exposed72(Vector3 p,Vector3 eye,Matrix4x4 vp,float radius){
                var q=vp*new Vector4(p.x,p.y,p.z,1);
                if(q.w<=0||Mathf.Abs(q.x)>=q.w||Mathf.Abs(q.y)>=q.w)return false;
                var ray=p-eye;
                return !Physics.Raycast(eye,ray.normalized,ray.magnitude-radius,1<<Solid8Layer,QueryTriggerInteraction.Ignore);
            }
            void Count72(Vector2 at,int[] n,bool firstFrame=false){
                System.Array.Clear(n,0,n.Length);
                newFixed.Clear();town.Counts72(at,n,newFixed);
                // Keep actors beyond the survey circle so crossing it preserves continuity.
                current.Clear();
                foreach(var f in folks)if(f.alive){
                    current.Add(new Actor72{kind=2,id=f.id,point=data.World(f.map,1)});
                    if((f.map-at).sqrMagnitude<=22500)n[2]++;
                }
                foreach(var car in town.passing){
                    var p=new Vector3(car.pose.m03,car.pose.m13+.8f,car.pose.m23);
                    current.Add(new Actor72{kind=3,id=car.type,paint=car.paint,point=p});
                    if((new Vector2(p.x,-p.z)-at).sqrMagnitude<=22500)n[3]++;
                }
                var view=lens.projectionMatrix*lens.worldToCameraMatrix;
                var eye=lens.transform.position;
                if(firstFrame)appeared=vanished=0;
                else{
                    foreach(var item in newFixed)if(!oldFixed.Contains(item))FixedPop72(item,true);
                    foreach(var item in oldFixed)if(!newFixed.Contains(item))FixedPop72(item,false);
                    foreach(var actor in current){
                        int match=-1;
                        float reach=1+(actor.kind==2?12:75)*Time.unscaledDeltaTime;
                        float best=reach*reach;
                        for(int i=0;i<prior.Count;i++){
                            var old=prior[i];
                            if(old.matched||old.kind!=actor.kind||old.id!=actor.id||old.paint!=actor.paint)continue;
                            float distance=(old.point-actor.point).sqrMagnitude;
                            if(distance<best){match=i;best=distance;}
                        }
                        if(match<0)Pop72(actor,true);
                        else{var old=prior[match];old.matched=true;prior[match]=old;}
                    }
                    foreach(var old in prior)if(!old.matched)Pop72(old,false);
                }
                (oldFixed,newFixed)=(newFixed,oldFixed);
                (prior,current)=(current,prior);
                previousView=view;previousEye=eye;
                void FixedPop72((int kind,Vector2 map) item,bool arrival){
                    Pop72(new Actor72{kind=item.kind,point=data.World(item.map,4)},arrival);
                }
                void Pop72(Actor72 actor,bool arrival){
                    var p=actor.point;
                    float radius=actor.kind==0?8:actor.kind==2?.5f:2.5f;
                    if((new Vector2(p.x,-p.z)-at).sqrMagnitude>22500||
                        !Exposed72(p,eye,view,radius)||!Exposed72(p,previousEye,previousView,radius))return;
                    if(arrival)appeared++;else vanished++;
                    Debug.Log($"PROBE start72 kind={actor.kind} id={actor.id} appeared={arrival} at={p}");
                }
                foreach(var tex in textures)if(tex)n[4]+=Mathf.Max(0,tex.mipmapCount-tex.loadedMipmapLevel);
            }
            var pad=InputSystem.AddDevice<Gamepad>();
            var down=new GamepadState(GamepadButton.East);
            var up=new GamepadState();
            try{
                for(int run=0;run<4;run++){
                    string name="start72-"+new[]{"load","clinic","station","hold"}[run]+"-";
                    Vector2 destination=run==1?Street13Nearest(street13Clinics):run==2?Street13Nearest(street13Stations):default;
                    if(run==2)StreetSetStars(1);
                    if(run==1||run==2)Street13Begin(run);
                    if(run==3)Begin72(false,false);
                    bool seen=false,full=false,last=false,top=false,middle=false,low=false,landed=false;
                    int leaks=0,blackFrames=0,hold=0;
                    float drift=0,angle=0,gap=999,high=0,peakChange=0;
                    double reveal=0,first=0,press=0;
                    Vector3 frozen=default,previous=default;
                    Quaternion rotation=default;
                    Vector2 center=default;
                    var initial=new int[5];var now=new int[5];var changes=new float[5];
                    while(Time.realtimeSinceStartupAsDouble<limit&&frames<trace.Length){
                        yield return end;
                        double clock=Time.realtimeSinceStartupAsDouble;
                        int light=Light72();
                        var cam=lens?lens.transform:null;
                        trace[frames++]=new Sample72{run72=run,time72=(float)(clock-start),black72=black72,
                            height72=cam?cam.position.y:0,wait72=(int)missing72,light72=light};
                        if(!seen&&!active72){
                            if(run==0&&light>120)leaks++; // The loading screen is dim, the town is not.
                            if(run>0&&street13Outcome==0)break;
                            continue;
                        }
                        seen=true;
                        if(!passed72||black72>=1){
                            blackFrames++;
                            if(light>4||black72<1)leaks++;
                            if(passed72&&!last){
                                SaveView(name+"last-black.png");last=true;
                                frozen=cam.position;rotation=cam.rotation;
                                center=player;Textures72(center);
                            }
                            continue;
                        }
                        if(first==0)first=clock;
                        float height=cam.position.y-walker.position.y;
                        if(!full){
                            drift=Mathf.Max(drift,Vector3.Distance(cam.position,frozen));
                            angle=Mathf.Max(angle,Quaternion.Angle(rotation,cam.rotation));
                            if(black72>0)continue;
                            full=true;reveal=clock;high=height;
                            SaveView(name+"first-full.png");
                            Count72(center,initial,true);
                            if(run==1||run==2)Result72(Vector2.Distance(center,destination)<100,
                                $"{run} destination gap={Vector2.Distance(center,destination):F2}m");
                            Result72(light>4&&high>150&&cam.forward.y<-.95f&&clock-first<=.85,
                                $"{run} light={light} height={high:F1} forwardY={cam.forward.y:F3} fade={clock-first:F3}");
                        }
                        if(run==3){
                            if(hold==0){InputSystem.QueueStateEvent(pad,down);press=clock;hold=1;}
                            else if(hold==1&&clock-press>=.5){
                                Result72(active72&&!skipZoom72&&fill72>.35f,$"short B={clock-press:F2} fill={fill72:F2}");
                                InputSystem.QueueStateEvent(pad,up);hold=2;
                            }else if(hold==2){
                                Result72(fill72==0&&active72,$"released fill={fill72:F2}");
                                InputSystem.QueueStateEvent(pad,down);press=clock;hold=3;
                            }else if(hold==3&&clock-press>=.9){
                                Result72(skipZoom72&&!active72&&height<8,$"long B={clock-press:F2} height={height:F2}");
                                InputSystem.QueueStateEvent(pad,up);hold=4;break;
                            }
                            continue;
                        }
                        if(!top&&height>150&&height<high-.2f){SaveView(name+"high.png");top=true;}
                        if(top&&!middle&&Mathf.Abs(height-91)<5){SaveView(name+"90m.png");middle=true;}
                        if(middle&&!low&&Mathf.Abs(height-26)<4){SaveView(name+"25m.png");low=true;}
                        if(active72)previous=cam.position;
                        if(!active72&&!landed){
                            gap=Mathf.Max(Vector3.Distance(previous,shoulder72),Vector3.Distance(cam.position,shoulder72));
                            landed=true;SaveView(name+"control.png");
                            var viewport=lens.WorldToViewportPoint(walker.position+Vector3.up);
                            Result72(walking&&viewport.z>0&&viewport.x>0&&viewport.x<1&&viewport.y>0&&viewport.y<1&&
                                clock-reveal>=2.5&&clock-reveal<=3.5&&gap<.05f,
                                $"{run} zoom={clock-reveal:F2} gap={gap:F4} body={viewport}");
                        }
                        Count72(center,now);
                        for(int i=0;i<5;i++){
                            if(i==2||i==3)continue;
                            changes[i]=Mathf.Max(changes[i],Mathf.Abs(now[i]-initial[i])/(float)Mathf.Max(1,initial[i]));
                            if(i==4)peakChange=Mathf.Max(peakChange,changes[i]);
                        }
                        if(clock-reveal>=5)break;
                    }
                    if(run==3){Result72(hold==4,$"hold steps={hold}");break;}
                    Result72(last&&full&&top&&middle&&low&&landed&&blackFrames>0&&leaks==0&&!timedOut72&&drift<.001f&&angle<.05f,
                        $"{run} black={blackFrames} leaks={leaks} drift={drift:F5} angle={angle:F3} gap={gap:F4} timeout={timedOut72}");
                    Result72(landed&&Time.realtimeSinceStartupAsDouble-reveal>=5&&peakChange<.03f&&appeared+vanished==0,
                        $"{run} houses,trees,people,cars,mips 150m initial={string.Join(",",initial)} staticChange={changes[0]},{changes[1]},{changes[4]} appeared={appeared} vanished={vanished}");
                }
            }finally{
                InputSystem.RemoveDevice(pad);
                if(screen)RenderTexture.ReleaseTemporary(screen);
                RenderTexture.ReleaseTemporary(scaled);Destroy(small);
            }
            using(var output=new StreamWriter(Path.Combine(TestFolder,"start72.csv"))){
                output.WriteLine("run,seconds,black,waitMask,height,peak");
                for(int i=0;i<frames;i++){
                    var s=trace[i];
                    output.WriteLine(System.FormattableString.Invariant($"{s.run72},{s.time72:F4},{s.black72:F4},{s.wait72},{s.height72:F3},{s.light72}"));
                }
            }
            Result72(Time.realtimeSinceStartupAsDouble<limit&&frames<trace.Length&&failures==0,$"frames={frames} failures={failures}");
            Application.Quit(failures==0?0:3);
        }
    }
}
#endif
