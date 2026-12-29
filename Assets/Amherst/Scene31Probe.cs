#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal IEnumerator CrowdProbe45(Events16Host host){
            yield return Life21Stand(life21Places[0],12,0);
            life21Due[1]=life21Due[2]=10000;
            // Cross-street offsets can land entirely inside shops.
            if(!ProbePavement22(player+WorldData.Direction(heading)*9,out var at,out float bearing)){
                host.Check45(false,"no clear downtown pavement");yield break;
            }
            var dir=WorldData.Direction(bearing);
            var pavement=at;
            // Look across the walk so approaching people still have to turn their heads.
            var side=Life21Right(dir);
            for(int sign=1;sign>=-1;sign-=2){
                var target=pavement+side*(sign*3);
                if(town.InBuilding(target)||ParkedAt(target,.5f))continue;
                bool clear=true;
                for(int j=3;j<=15&&clear;j+=2)
                    clear=Guns27Sight(Guns27Chest(pavement+dir*j,1),Guns27Chest(target,1));
                if(clear){at=target;break;}
            }
            Life21Camera((pavement+at)*.5f,dir,6);
            yield return null;
            FolkClear();
            int placed=0;
            for(int k=0;k<=28&&placed<7;k++){
                var p=pavement+dir*(2.5f+.5f*k);
                if(folkWalks.Kind(p)!=FolkWalks.Walk||!StreetRoom(p)||!FolkFree(p,1.8f))continue;
                int slot=FolkSlot();
                if(slot<0)break;
                var f=FolkMake(slot,p,WorldData.Heading(placed==0?dir:-dir));
                f.speed=1.25f;f.jogger=false;f.think=1.25f;
                if(!Sees49(slot,f,at)){FolkRemove(slot);continue;}
                placed++;
            }
            var held=new float[folks.Length];
            var ids=new int[folks.Length];
            int looks=0,fled=0,stars=street13Stars,stops=0;
            float longest=0,elapsed=0;
            double deadline=Time.realtimeSinceStartupAsDouble+35;
            var witnesses=new int[folks.Length];
            // Let the camera and rig pool catch up with the new walkers.
            yield return null;
            var seen=new bool[folks.Length];
            var selected=new bool[folks.Length];
            int eligible=0,started=0;bool staggered=true,faced=false;
            for(int i=0;i<folks.Length;i++)if(Sees49(i,folks[i],at)&&InView48(data.World(folks[i].map,folks[i].lift))){
                witnesses[i]=folks[i].id;eligible++;
            }
            host.pulses45=0;
            host.CrowdSignal45(at,0);
            while(elapsed<18&&Time.realtimeSinceStartupAsDouble<deadline){
                yield return null;
                float dt=Valley.Dt;
                elapsed+=dt;
                stars=Mathf.Max(stars,street13Stars);
                int running=0,stopped=0,reacting=0;
                for(int i=0;i<folks.Length;i++){
                    var f=folks[i];
                    if(!f.alive)continue;
                    if(ids[i]!=f.id){ids[i]=f.id;held[i]=0;}
                    if(f.flee>0&&(f.map-at).sqrMagnitude<35*35)running++;
                    if(f.gawk>0&&f.gawkWait<=0&&f.gawkAt==at){
                        stopped++;
                        held[i]+=dt;
                        longest=Mathf.Max(longest,held[i]);
                    }else held[i]=0;
                    if(f.life21Attention.event49&&f.life21LookAt==at)reacting++;
                    if(elapsed<=2&&witnesses[i]==f.id&&f.life21Attention.event49){
                        selected[i]=true;
                        if(f.gawk>0&&f.gawkAt==at&&f.near>=0&&f.vel.sqrMagnitude<.01f&&
                            Mathf.Abs(Angle(f.heading,WorldData.Heading(at-f.map)))<.05f)faced=true;
                    }
                    if(elapsed<=2&&witnesses[i]==f.id&&!seen[i]&&f.life21Attention.event49&&f.life21LookFor>0&&f.life21LookAt==at&&f.near>=0&&InView48(data.World(f.map,f.lift))&&
                        Vector2.Dot(WorldData.Direction(f.heading+f.life21Yaw*Mathf.Deg2Rad),(at-f.map).normalized)>.8f){seen[i]=true;looks++;}
                }
                if(elapsed<=2){
                    staggered&=reacting<=started+1;
                    started=Mathf.Max(started,reacting);
                    stops=Mathf.Max(stops,stopped);
                }
                if(elapsed>=2&&elapsed-dt<2){
                    for(int i=0;i<witnesses.Length;i++){
                        if(witnesses[i]==0)continue;
                        var f=folks[i];
                        var n=f.life21Attention;
                        float angle=Angle(f.heading,WorldData.Heading(at-f.map))*Mathf.Rad2Deg;
                        string why=seen[i]?"counted":!f.alive||f.id!=witnesses[i]?"gone":
                            !InView48(data.World(f.map,f.lift))?"off camera":f.near<0?"no rig":
                            !selected[i]?"not selected":!n.event49?"interrupted":f.life21LookAt!=at?"other target":
                            f.life21LookFor<=0?"expired":n.wait>0?"waiting":"outside cone";
                        Debug.Log($"scene31 witness={witnesses[i]} angle={angle:F1} near={f.near} head={f.life21Yaw:F1} state={f.state} stopped={n.watching} focus={n.focus} wait={n.wait:F2} result={why}");
                    }
                }
                fled=Mathf.Max(fled,running);
            }
            host.CrowdSignal45(at,2);
            host.Check45(host.pulses45==1,$"15 s crowd repeats={host.pulses45} in {elapsed:F2} s");
            host.Check45(Life21Local&&Valley.Hour>=6&&Valley.Hour<18&&staggered&&faced&&eligible>=4&&looks>=3&&stops>=1&&stops<=2,$"downtown hour={Valley.Hour:F1} looking in 2 s={looks} stopped={stops} eligible={eligible} staggered={staggered} faced={faced}");
            host.Check45(elapsed>=18&&longest<=12,$"longest hold={longest:F2} s over {elapsed:F2} s");
            host.Check45(stars==0&&fled==0,$"stars={stars} fleeing={fled}");
        }

        internal void SceneStep42(Vector2 at,float angle,bool foot){
            if(!crash8Scripted){ParkPhysics();crash8Scripted=true;trafficNone=true;ResetTraffic();}
            if(foot&&!walking){parked=player;parkedHeading=heading;}
            walking=foot;
            player=at;heading=bodyAngle=angle;speed=foot?0:20;
        }

        internal bool SceneBody42(int id,out Vector3 foot){
            foot=default;
            if(events16Cast!=null)foreach(var rig in events16Cast){
                if(rig==null||rig.folk!=id||!rig.root||!rig.root.activeInHierarchy)continue;
                foot=rig.root.transform.position;
                return true;
            }
            return false;
        }
    }

    public sealed partial class Events16Host
    {
        bool OldSpot42(Homecoming game,int seed){
            var here=game.Events16Player;
            var ahead=WorldData.Direction(game.Events16Heading);
            float dist=Mathf.Lerp(60f,140f,Valley.Hash01(seed,41));
            float side=(Valley.Hash01(seed,73)-.5f)*18f;
            var guess=here+ahead*dist+new Vector2(-ahead.y,ahead.x)*side;
            if(!Events16Plant(game,guess,out var at))return false;
            float d=Vector2.Distance(here,at);
            return d>=60&&d<=140&&!Valley.Visible(game.TownData.World(at,1.1f),3.2f);
        }

        bool probing42,forced42;
        readonly long[] worst50=new long[(int)Query50.CarPoint+1];
        int layouts50,rejected50,short50,passed50;
        bool measuring50;
        long[] slices49;
        int count49,over49;
        long peak42;
        void Sample49(long start){
            measuring50=false;
            if(slices49==null)return;
            long ticks=System.Diagnostics.Stopwatch.GetTimestamp()-start;
            peak42=System.Math.Max(peak42,ticks);
            if(ticks*10000>3*System.Diagnostics.Stopwatch.Frequency)over49++;
            if(count49<slices49.Length)slices49[count49++]=ticks;
        }
        double Percentile49(int p)=>count49==0?0:1000.0*slices49[(count49*p-1)/100]/System.Diagnostics.Stopwatch.Frequency;
        int expected42,starts42,ends42,seen42,fail42,driving42;
        float closest42;
        readonly int[] begins42=new int[Events20TotalKinds],finishes42=new int[Events20TotalKinds],joins42=new int[Events20TotalKinds];

        void Check42(bool ok,string label){
            Check45(ok,$"check={++checks45} {label}");
        }

        void Signal42(int kind,Vector2 at,int phase){
            if(forced42){
                if(phase==0)begins42[kind]++;
                if(phase==1)joins42[kind]++;
                if(phase==2)finishes42[kind]++;
                return;
            }
            if(phase==0){
                starts42++;seen42=0;expected42=0;
                for(int i=0;i<events16FolkN;i++)
                    if(events16Folk[i].role!=4)expected42|=1<<i;
                for(int i=0;i<events20Cars.Length;i++)
                    if(events20Cars[i].on)expected42|=1<<(12+i);
                for(int i=0;i<events16PropN;i++)
                    if(events16Prop[i].kind is 3 or 4)expected42|=1<<(16+i);
                if(kind==Events16Wallet)expected42=1<<28;
                closest42=events16Game.Events16Walking?0:160;
                if(closest42>0)driving42++;
                Check42(Vector2.Distance(at,events16Game.Events16Player)>=closest42,"short lead "+kind);
            }
            if(phase==2){
                ends42++;
                Check42(expected42!=0&&(seen42&expected42)==expected42,$"missing objects kind={kind} expected={expected42} seen={seen42}");
            }
        }

        // The cast builds one rig per frame. Check each at its first appearance.
        void Object42(int slot,Vector3 foot,bool car){
            if((seen42&(1<<slot))!=0)return;
            seen42|=1<<slot;
            var g=events16Game;
            var p=new Vector2(foot.x,-foot.z);
            float d=Vector2.Distance(g.Events16Player,p);
            Check42(d>=closest42,"short object lead "+events16Kind+" "+d);
            Check42(g.Events16Resident(p)&&!g.Events16Indoors(p)&&!g.TownView.Crash8Water(p,.2f)
                &&(car||!Events20OnRoad(g,p))&&Mathf.Abs(foot.y-g.TownData.Height(p))<2,"bad ground "+events16Kind);
            var top=foot+Vector3.up*1.8f;
            Check42(d>=150||!Valley.Visible(top,car?3:1)||g.Cover42(top),"visible arrival "+events16Kind+" "+d);
        }

        void World42(){
            if(!events16LiveOn||forced42||seen42==expected42)return;
            for(int i=0;i<events16FolkN;i++)
                if(events16Game.SceneBody42(i,out var foot))Object42(i,foot,false);
            if(events16Kind==Events16Wallet&&events16Shown){
                var t=events16Shown.transform;
                for(int i=0;i<t.childCount;i++){
                    var item=t.GetChild(i);
                    if(item.gameObject.activeInHierarchy&&item.TryGetComponent<MeshRenderer>(out var view)&&view.enabled
                            &&item.TryGetComponent<MeshFilter>(out var mesh)&&mesh.sharedMesh==events16Wallet)
                        Object42(28,item.position,false);
                }
            }
            if((expected42&0x0ffff000)==0)return;
            foreach(var car in events16Game.TownView.passing){
                Vector3 pos=car.pose.GetColumn(3);
                var p=new Vector2(pos.x,-pos.z);
                for(int i=0;i<events20Cars.Length;i++)
                    if(events20Cars[i].on&&(events20Cars[i].at-p).sqrMagnitude<.01f)Object42(12+i,pos,true);
                for(int i=0;i<events16PropN;i++)
                    if(events16Prop[i].kind is 3 or 4&&(events16Prop[i].at-p).sqrMagnitude<.01f)Object42(16+i,pos,true);
            }
        }

        long ticks45;
        int frames45,checks45;
        internal int pulses45;

        internal void VisualCost45(long start){
            if(sceneActive45)ticks45+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
        }

        internal void Check45(bool ok,string label){
            if(!ok)fail42++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} scene31 {label}");
        }

        // Measure the direct stereo buses before the master, with no other town sounds.
        sealed class Ear45 {
            readonly float[][] bus=new float[8][];
            readonly TownSound.Mixer mixer;
            internal Ear45(TownSound.Mixer mixer){
                this.mixer=mixer;
                for(int i=0;i<bus.Length;i++)bus[i]=new float[TownSound.Dsp.Block];
            }
            internal float Read(out double left,out double right,int blocks=120){
                left=right=0;
                const int n=TownSound.Dsp.Block;
                for(int b=0;b<blocks;b++){
                    foreach(var row in bus)System.Array.Clear(row,0,n);
                    mixer.Render(bus,n);
                    for(int i=0;i<n;i++){
                        float l=bus[0][i]+bus[2][i],r=bus[1][i]+bus[3][i];
                        left+=l*l;right+=r*r;
                    }
                }
                return 10*Mathf.Log10((float)((left+right)/(2*n*blocks)));
            }
        }

        IEnumerator SoundProbe45(Homecoming game){
            if(Valley.Headless||game.Events16Server)yield break;
            var audio=TownAudio.Begin();
            yield return audio.LoadCars75();
            float until=Time.realtimeSinceStartup+20;
            while(!audio.Live&&Time.realtimeSinceStartup<until)yield return null;
            Check45(audio.Live,"isolated town bank ready="+(audio.Live?1:0));
            if(!audio.Live){audio.Dispose();yield break;}
            var director=audio.Director23;
            var world=director.world;
            var ear=new Ear45(director.mix);
            var here=game.ScenePlayer45;
            game.SceneStep42(here,0,false);
            world.X=here.x;world.Y=here.y;world.Ear=TownSound.Ear.Car;world.Speed=20;
            var engine=director.mix.Engine;
            var gears=new TownSound.Gears();
            for(int i=0;i<100;i++)gears.Step(engine.Kind,world.Speed,0,.02f,out engine.Rpm,out engine.Load);
            engine.Inside=1;engine.On=true;engine.Jump();
            ear.Read(out _,out _);
            float own=ear.Read(out _,out _);
            engine.On=false;engine.Jump();
            int correct=0;
            float horn=0,bump=0;
            for(int i=0;i<9;i++){
                // Offset the octants so neither centerline is a tie.
                var dir=WorldData.Direction((i+.5f)*Mathf.PI/4);
                var source=here+dir*120;
                int kind=i==8?Events20Dent:Events16Stranded;
                Scene31?.Invoke(kind,source,0);
                SoundTick45(game,audio,.02f);
                director.StartSceneProbe45();
                float level=ear.Read(out double l,out double r);
                if(i==0)horn=level;
                if(i==8)bump=level;
                else if(dir.x>0?r>l:l>r)correct++;
                Scene31?.Invoke(kind,source,2);
                ear.Read(out _,out _,32);
            }
            Check45(correct==8,$"stereo side={correct}/8");
            Check45(own>-100&&horn>-100&&bump>-100,
                $"closed car 20 m/s 120 m direct RMS dBFS horn={horn:F1} bump={bump:F1} engine={own:F1} rpm={engine.Rpm:F0}");

            var at=here+Vector2.right*120;
            for(int phase=0;phase<=2;phase++){
                Scene31?.Invoke(Events16Taxi,at,0);
                int starts=0,late=0,last=-1;
                float shortest=50,longest=0;
                for(int frame=0;frame<2500;frame++){
                    if(frame==1&&phase!=0)Scene31?.Invoke(Events16Taxi,at,phase);
                    if(cue45!=null)SoundTick45(game,audio,.02f);
                    director.StartSceneProbe45();
                    foreach(var slot in director.mix.slots){
                        if(slot.scene&&slot.start!=slot.started){
                            if((starts&1)==0){
                                if(last>=0){
                                    float gap=(frame-last)*.02f;
                                    shortest=Mathf.Min(shortest,gap);longest=Mathf.Max(longest,gap);
                                }
                                last=frame;
                            }
                            starts++;
                            if(frame>0&&phase!=0)late++;
                        }
                    }
                    if(director.mix.Active>0||stage45!=Tap45.Idle||frame<=2){
                        float db=ear.Read(out _,out _,15);
                        if(frame>=2&&phase!=0&&db>-100)late++;
                    }
                }
                if(phase==0)Check45(shortest>=5.999f&&longest<=9.021f,$"repeat spacing={shortest:F2}..{longest:F2} s");
                Check45(phase==0?calls45==5&&starts==10:starts==1&&late==0,
                    $"phase={phase} calls={calls45} horn taps={starts} after stop={late}");
                Scene31?.Invoke(Events16Taxi,at,2);
                ear.Read(out _,out _,32);
            }
            audio.Dispose();
        }

        internal void CrowdSignal45(Vector2 at,int phase)=>Scene31?.Invoke(Events20Protest,at,phase);

        IEnumerator Probe42(){
            float until=Time.realtimeSinceStartup+60;
            while(!events16Ready||events16Game==null||!events16Game.Events16FolkReady){
                if(Time.realtimeSinceStartup>until){Debug.Log("PROBE FAIL scene31 boot");Application.Quit();yield break;}
                yield return null;
            }
            var g=events16Game;
            System.Array.Clear(worst50,0,worst50.Length);
            slices49=new long[131072];
            Scene31+=Signal42;
            double deadline=Time.realtimeSinceStartupAsDouble+435;
            events16Wait=20;
            float elapsed=0;
            int samples=0,old=0,current=0,next=0,attempt=0,seed=0;
            bool before=false,after=false;
            Search49 comparison=default;
            Vector2 at=g.Events16Player;
            var route=new System.Collections.Generic.List<Vector2>();
            while(elapsed<300&&Time.realtimeSinceStartupAsDouble<deadline){
                if(next>=route.Count){
                    int far=0;
                    var stops=g.TownData.stops;
                    for(int i=1;i<stops.Length;i++)
                        if((stops[i].position-at).sqrMagnitude>(stops[far].position-at).sqrMagnitude)far=i;
                    route=g.TownData.Route(at,far);next=0;
                    if(route.Count==0){Check42(false,"no route");break;}
                }
                bool foot=elapsed>=265;
                float dt=Valley.Dt;
                float left=dt*(foot?1.7f:20);
                float angle=g.Events16Heading;
                while(left>0&&next<route.Count){
                    Vector2 delta=route[next]-at;
                    float length=delta.magnitude;
                    if(length>.001f)angle=WorldData.Heading(delta);
                    if(length>left){at+=delta*(left/length);break;}
                    left-=length;at=route[next++];
                }
                g.SceneStep42(at,angle,foot);
                yield return null;
                // Start each pair at the same pose. Neither search starts an event.
                if(elapsed>=samples){
                    if(attempt==0&&comparison.stage==0){seed=Valley.Frame;before=after=false;}
                    if(!before&&comparison.stage==0)before=OldSpot42(g,seed+attempt);
                    if(!after){
                        var hit=TrySpot49(g,Events16Visitor,attempt,ref comparison);
                        if(!hit.HasValue){elapsed+=dt;continue;}
                        comparison=default;after=hit.Value;
                    }
                    if(++attempt==Attempts42||before&&after){
                        if(before)old++;
                        if(after)current++;
                        samples++;attempt=0;
                    }
                }
                elapsed+=dt;
            }
            Debug.Log($"scene31 seconds with a place old={old}/{samples} ({100f*old/samples:F1}%) new={current}/{samples} ({100f*current/samples:F1}%) starts={starts42} driving={driving42}");
            double peak=1000.0*peak42/System.Diagnostics.Stopwatch.Frequency;
            System.Array.Sort(slices49,0,count49);
            Debug.Log($"scene31 search slices={count49} p50={Percentile49(50):F4} p99={Percentile49(99):F4} worst={peak:F4} ms over .3={over49}");
            for(int i=0;i<worst50.Length;i++)
                Debug.Log($"scene31 query={(Query50)i} worst={1000.0*worst50[i]/System.Diagnostics.Stopwatch.Frequency:F4} ms");
            Debug.Log($"scene31 layouts={layouts50} rejected={rejected50} short lead={short50} passed={passed50}");
            // Single slices can be held up by whatever else runs on the computer, or by first use.
            Check42(count49>0&&Percentile49(99)<=.3&&over49*100<=count49,$"search p99={Percentile49(99):F4} ms, over .3={over49}/{count49}, peak={peak:F4} ms");
            Events16Clear("probe");
            // How many fit into 300 s depends on how long each lasts. None may be lost on the way.
            Check42(samples==300&&starts42>=5&&layouts50-rejected50==starts42&&driving42>0&&ends42==starts42,$"samples={samples} starts={starts42} driving={driving42} ends={ends42}");
            forced42=true;
            for(int k=0;k<Events20TotalKinds;k++){
                Events16ForceSpot(g,out var point,out var face);
                Check42(Events16Begin(g,k,point,face,true),"force "+k);
                if(k==Events16Bag)Events16Help(g);
                yield return null;
                Events16Clear("probe");
                if(k==Events16Bag||k==Events20Mugger)Check42(joins42[k]==1,"join "+k);
                Check42(begins42[k]==1&&finishes42[k]==1,"signals "+k);
            }
            Scene31-=Signal42;
            events16Wait=120;
            long timed=ticks45;
            yield return SoundProbe45(g);
            ticks45=timed;
            yield return g.CrowdProbe45(this);
            double ms=1000.0*ticks45/System.Diagnostics.Stopwatch.Frequency/Mathf.Max(1,frames45);
            Check45(frames45>0&&ms<.05,$"scene main thread mean={ms:F5} ms/frame active frames={frames45}");
            Debug.Log($"PROBE {(fail42==0?"PASS":"FAIL")} scene31 errors={fail42}");
            Application.Quit();
        }
    }
}
#endif
