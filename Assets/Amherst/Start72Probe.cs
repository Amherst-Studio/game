#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Amherst {
    public sealed partial class Neighborhood {
        internal void Counts72(Vector2 at,int[] counts){
            foreach(var entry in active){
                if(Gap2(entry.Key,at)>22500)continue;
                var block=entry.Value;
                if(streetHomes.TryGetValue(entry.Key,out var group)){
                    foreach(var site in group.sites){
                        var p=new Vector2(site.center.x,-site.center.z);
                        if((p-at).sqrMagnitude<=22500&&houseShell[site.slot])counts[0]++;
                    }
                }
                foreach(var tree in block.grove){
                    var pose=tree.pose;
                    if(tree.brushRange<=0&&(new Vector2(pose.m03,-pose.m23)-at).sqrMagnitude<=22500)counts[1]++;
                }
            }
            if(fabric==null)return;
            foreach(var entry in fabricLive){
                var live=entry.Value;
                if(!(live.near&&live.near.activeSelf||live.far&&live.far.activeSelf))continue;
                if(!fabric.cells.TryGetValue(entry.Key,out var cell))continue;
                for(int i=cell.first;i<cell.first+cell.count;i++){
                    var b=fabric.buildings[i];
                    if(((b.lo+b.hi)*.5f-at).sqrMagnitude<=22500)counts[0]++;
                }
            }
        }
    }
    public sealed partial class Homecoming {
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
            void Count72(Vector2 at,int[] n){
                System.Array.Clear(n,0,n.Length);
                town.Counts72(at,n);
                foreach(var f in folks)if(f.alive&&(f.map-at).sqrMagnitude<=22500)n[2]++;
                foreach(var car in town.passing)if((new Vector2(car.pose.m03,-car.pose.m23)-at).sqrMagnitude<=22500)n[3]++;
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
                            Count72(center,initial);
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
                            changes[i]=Mathf.Max(changes[i],Mathf.Abs(now[i]-initial[i])/(float)Mathf.Max(1,initial[i]));
                            peakChange=Mathf.Max(peakChange,changes[i]);
                        }
                        if(clock-reveal>=5)break;
                    }
                    if(run==3){Result72(hold==4,$"hold steps={hold}");break;}
                    Result72(last&&full&&top&&middle&&low&&landed&&blackFrames>0&&leaks==0&&!timedOut72&&drift<.001f&&angle<.05f,
                        $"{run} black={blackFrames} leaks={leaks} drift={drift:F5} angle={angle:F3} gap={gap:F4} timeout={timedOut72}");
                    Result72(landed&&Time.realtimeSinceStartupAsDouble-reveal>=5&&peakChange<.03f,
                        $"{run} houses,trees,people,cars,mips 150m initial={string.Join(",",initial)} maxChange={string.Join(",",changes)}");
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
