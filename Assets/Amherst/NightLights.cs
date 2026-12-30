using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;
using Debug=UnityEngine.Debug;

namespace Amherst
{
    // The town after dark: a few real spot lights on the street lamps nearest the camera, additive glows
    // and ground pools for every lamp of the streamed cells, lit windows and porch lights.
    // By day nothing is updated or drawn.
    internal sealed class NightRig
    {
        public sealed class Lamp{
            public Vector3 lens,ground;
            public float slopeX,slopeZ;
            public float height=7.6f;  // above the ground
            public float power=1,reach=8.2f,halo=.62f,pull=.45f,range=22,angle=144;
            internal float night148Kelvin;
            internal Color night150Spectrum;
            public float lit;          // share of full strength the real light gives now, without dusk; 0 while it is off
            public bool held;
        }
        sealed class Slot{
            public Light light;
            public Lamp lamp;
            public float weight,shown=-1;
        }
        public const int MaxLights=24;
        public readonly Dictionary<Vector2Int,Lamp[]> lamps=new Dictionary<Vector2Int,Lamp[]>(64);
        public Material pane;
        public EffectCards halos,pools,shops,porches;
        readonly Slot[] slots=new Slot[MaxLights];
        readonly Lamp[] best=new Lamp[MaxLights];
        readonly float[] bestScore=new float[MaxLights];
        public int activeLights,drawnGlows,drawnPools,drawnWindows,drawnPorches,reassigned;
        public bool snap=true,muted,announced;
        public readonly Stopwatch clock=new Stopwatch();
        public double stepMs,drawMs;
        GameObject root;

        // 0 by day .. 1 when the lamps are fully up. Continuous with the clock, so nothing switches.
        public static float Lamps=>Ramp(.015f,.42f,Valley.Night);
        internal static float Night150Dark=>Ramp(.7f,1,Valley.Night);
        public static float Ramp(float a,float b,float x){float t=Mathf.Clamp01((x-a)/(b-a));return t*t*(3-2*t);}

        public bool Init(){
            var glow=Resources.Load<Material>("Fx/NightGlow");var windows=Resources.Load<Material>("Fx/NightPane");
            if(!glow||!windows||!glow.shader.isSupported||!windows.shader.isSupported||
                windows.shader.name!="Universal Render Pipeline/Lit")return false;
            pane=new Material(windows){enableInstancing=true};
            EffectCards Cards(EffectCards.Shape shape)=>new EffectCards(new Material(glow){enableInstancing=true},shape);
            halos=Cards(EffectCards.Shape.Halo);
            pools=Cards(EffectCards.Shape.Pool);
            shops=Cards(EffectCards.Shape.Halo);
            porches=Cards(EffectCards.Shape.Halo);
            root=new GameObject("Night lamp pool");
            for(int i=0;i<MaxLights;i++){
                var go=new GameObject("Night lamp "+i);
                go.transform.SetParent(root.transform,false);
                var light=go.AddComponent<Light>();light.type=LightType.Spot;
                light.color=Color.white;light.useColorTemperature=true;
                light.shadows=LightShadows.None;light.intensity=0;
                go.transform.rotation=Quaternion.LookRotation(Vector3.down,Vector3.forward);
                light.enabled=false;
                slots[i]=new Slot{light=light};
            }
            return true;
        }
        public void Sleep(){
            if(activeLights==0&&snap)return;
            for(int i=0;i<MaxLights;i++){
                var s=slots[i];
                if(s.lamp!=null){s.lamp.held=false;s.lamp.lit=0;s.lamp=null;}
                s.weight=0;s.shown=-1;
                if(s.light!=null)s.light.enabled=false;
            }
            activeLights=0;drawnGlows=drawnPools=drawnWindows=drawnPorches=0;snap=true;
        }
        // Forget lamps of a cell that is leaving.
        public void Drop(Vector2Int key){
            if(!lamps.TryGetValue(key,out var list))return;
            for(int i=0;i<MaxLights;i++){
                var s=slots[i];
                if(s==null||s.lamp==null||Array.IndexOf(list,s.lamp)<0)continue;
                s.lamp=null;s.weight=0;s.shown=-1;s.light.enabled=false;
            }
            lamps.Remove(key);
        }
        // Keep the real lights on the lamps nearest to a point a little ahead of the camera.
        public void Step(Vector3 eye,Vector3 forward){
            float up=Lamps;
            if(up<=0||muted){Sleep();return;}
            clock.Restart();
            int want=Mathf.Clamp(Mathf.RoundToInt(8*Valley.Quality),4,MaxLights);
            want=Mathf.Max(0,want-Homecoming.ActiveLights73);
            if(want==0){Sleep();return;}
            var flat=new Vector3(forward.x,0,forward.z);
            flat=flat.sqrMagnitude>1e-4f?flat.normalized:Vector3.zero;
            var focus=eye+flat*15;
            for(int i=0;i<want;i++){best[i]=null;bestScore[i]=float.MaxValue;}
            foreach(var pair in lamps){
                var list=pair.Value;
                for(int k=0;k<list.Length;k++){
                    var lamp=list[k];
                    float ex=lamp.lens.x-eye.x,ez=lamp.lens.z-eye.z;
                    if(ex*ex+ez*ez>75*75)continue;
                    float x=lamp.lens.x-focus.x,z=lamp.lens.z-focus.z,score=x*x+z*z;
                    if(lamp.held)score=score*.7f-12;
                    if(score>=bestScore[want-1])continue;
                    int at=want-1;
                    while(at>0&&bestScore[at-1]>score){bestScore[at]=bestScore[at-1];best[at]=best[at-1];at--;}
                    bestScore[at]=score;best[at]=lamp;
                }
            }
            float change=snap?1:Mathf.Min(Valley.RealDt,.05f)*3;
            activeLights=0;
            for(int i=0;i<MaxLights;i++){
                var s=slots[i];
                bool keep=false;
                if(s.lamp!=null)for(int k=0;k<want;k++)if(best[k]==s.lamp){keep=true;best[k]=null;break;}
                if(s.lamp!=null&&!keep){
                    s.weight=Mathf.Max(0,s.weight-change);
                    if(s.weight<=0||snap){s.lamp.held=false;s.lamp.lit=0;s.lamp=null;s.weight=0;}
                }else if(s.lamp!=null)s.weight=Mathf.Min(1,s.weight+change);
            }
            // Free slots take the best lamps that have no light yet.
            int next=0;
            for(int i=0;i<want;i++){
                var s=slots[i];
                if(s.lamp!=null)continue;
                while(next<want&&(best[next]==null||best[next].held))next++;
                if(next>=want)break;
                var lamp=best[next++];
                s.lamp=lamp;lamp.held=true;s.light.range=lamp.range;s.light.spotAngle=lamp.angle;s.weight=snap?1:change;s.shown=-1;
                // Let distance soften the first nine meters before the cone cuts off.
                s.light.innerSpotAngle=lamp.height<6.5f?126:104;
                s.light.colorTemperature=lamp.night148Kelvin;
                s.light.transform.position=lamp.lens+Vector3.down*(lamp.height<6.5f?.45f:.3f);
                if(!snap)reassigned++;
            }
            float intensity=Homecoming.LampLight(Mathf.Lerp(41000,46500,Night150Dark));
            int budget=MaxLights-Homecoming.ActiveLights73;
#if AMHERST_TESTS
            budget=Mathf.Min(budget,night156Budget);
#endif
            for(int i=0;i<MaxLights;i++){
                var s=slots[i];
                float share=0;
                if(s.lamp!=null){
                    float x=s.lamp.lens.x-eye.x,z=s.lamp.lens.z-eye.z;
                    share=s.weight*(1-Ramp(52,73,Mathf.Sqrt(x*x+z*z)));
                }
                float level=share*up;
                bool on=level>.002f&&activeLights<budget;
                if(on)activeLights++;
                // The painted pool gives way by what the real light really adds.
                if(s.lamp!=null)s.lamp.lit=on?share:0;
                if(s.light.enabled!=on)s.light.enabled=on;
                if(on){s.shown=level;s.light.intensity=intensity*level*s.lamp.power;}
            }
            if(activeLights>0||lamps.Count>0)snap=false;
            stepMs=clock.Elapsed.TotalMilliseconds;
        }
#if AMHERST_TESTS
        internal int night156Budget=MaxLights;
        // One lamp, from 80 to 50 m and back: real light and painted pool must add up to one whole all the way.
        internal static string Night156Handoff(int budget,bool settled){
            var rig=new NightRig();
            if(!rig.Init()){rig.Destroy();return "materials missing";}
            float dt=Valley.RealDt,least=float.MaxValue,most=0,real=0;
            int frames=0;
            try{
                Valley.RealDt=1/60f;rig.night156Budget=budget;rig.snap=false;
                var lamp=new Lamp{lens=new Vector3(0,7.6f,0)};
                rig.lamps[Vector2Int.zero]=new[]{lamp};
                float full=Homecoming.LampLight(Mathf.Lerp(41000,46500,Night150Dark))*Lamps;
                void Look(float d,Vector3 ahead){
                    for(int i=0;i<(settled?35:1);i++)rig.Step(new Vector3(0,1.6f,-d),ahead);
                    float light=0;
                    foreach(var s in rig.slots)if(s.light.enabled)light+=s.light.intensity/full;
                    float sum=light+1-lamp.lit;
                    least=Mathf.Min(least,sum);most=Mathf.Max(most,sum);real=Mathf.Max(real,light);frames++;
                }
                // 28 m/s when it is not settled
                float step=settled?1:28/60f;
                for(float d=80;d>=50;d-=step)Look(d,Vector3.forward);
                for(float d=50;d<=80;d+=step)Look(d,Vector3.back);
            }finally{Valley.RealDt=dt;rig.Destroy();}
            bool right=least>.995f&&most<1.005f&&(budget>0?real>.5f:real==0);
            return (right?"PASS":"FAIL")+FormattableString.Invariant($" budget={budget} settled={settled} looks={frames} sum={least:F4}..{most:F4} real light up to {real:F3}");
        }
#endif
        public void Destroy(){
            halos?.Release();pools?.Release();shops?.Release();porches?.Release();
            if(pane!=null)UnityEngine.Object.Destroy(pane);
            if(root!=null)UnityEngine.Object.Destroy(root);
            lamps.Clear();
        }
    }

    public sealed partial class Neighborhood
    {
        static float NightShaderHash(float x,float y){
            float a=Mathf.Repeat(x*.1031f,1),b=Mathf.Repeat(y*.1031f,1),c=a;
            float d=a*(b+33.33f)+b*(c+33.33f)+c*(a+33.33f);
            a+=d;b+=d;c+=d;
            return Mathf.Repeat((a+b)*c,1);
        }

        internal NightRig nightRig;
        const int NightKits=64;
        sealed class NightKit{
            public Vector3[] position;
            public Vector2[] uv;
            public int[] window,kind;
            public float[] pick,alternate;
            public Vector3 porch;      // porch lamp in model space
            public bool hasPorch;
        }
        NightKit[] nightKits;
        readonly Vector3[] nightPorches=new Vector3[400];
        PaneBatch sashBatch;
        internal int NightKitCount{get;private set;}
        internal int NightWindowPanes{get;private set;}
        Vector3 nightLensCentre;

        // Window meshes cut from the house kit: the glass triangles of each model, one random number per window.
        internal void NightInit(NightRig rig){
            nightRig=rig;
            sashBatch=new PaneBatch(rig.pane);
            nightLensCentre=models[firstPole+7].bounds.center;
            NightReadLamps();
            NightReadPoles();
            nightKits=new NightKit[NightKits];
            for(int id=24;id<NightKits&&id<Data.models.Count;id++){
                if(!(id<40||SmallLanding(id)))continue;
                var buffers=DecodeSurface(Data.models[id],SmallLanding(id)?id-26:id);
                if(buffers.groups==null||buffers.groupCount<3)continue;
                var kit=NightCut(id,buffers.vertices,buffers.uv,buffers.groups[2]);
                if(kit!=null){nightKits[id]=kit;NightKitCount++;}
            }
        }
        NightKit NightCut(int id,Vector3[] from,Vector2[] uv,List<int> glass){
            if(glass.Count<3)return null;
            int triangles=glass.Count/3;
            var parent=new int[triangles];
            for(int i=0;i<triangles;i++)parent[i]=i;
            int Root(int i){while(parent[i]!=i)i=parent[i]=parent[parent[i]];return i;}
            // Triangles that share a corner belong to one window.
            var corner=new Dictionary<Vector3Int,int>();
            for(int i=0;i<glass.Count;i++){
                var v=from[glass[i]];
                var key=new Vector3Int(Mathf.RoundToInt(v.x*200),Mathf.RoundToInt(v.y*200),Mathf.RoundToInt(v.z*200));
                if(corner.TryGetValue(key,out int other))parent[Root(i/3)]=Root(other);else corner[key]=i/3;
            }
            var sum=new Vector4[triangles];
            for(int i=0;i<glass.Count;i++){var v=from[glass[i]];sum[Root(i/3)]+=new Vector4(v.x,v.y,v.z,1);}
            var position=new Vector3[glass.Count];var pane=new Vector2[glass.Count];var window=new int[glass.Count];
            var kit=new NightKit();
            var picks=new List<float>();var kinds=new List<int>();
            var number=new int[triangles];
            for(int i=0;i<triangles;i++)number[i]=-1;
            float front=float.MaxValue;
            for(int i=0;i<glass.Count;i++){
                int w=Root(i/3);
                float height=sum[w].y/sum[w].w;
                int kind=height<2.9f?0:1;
                if(number[w]<0){
                    number[w]=picks.Count;
                    picks.Add(Valley.Hash01(id*977+picks.Count,11));
                    kinds.Add(kind);
                    // The front of a house faces model -z.
                    if(kind==0)front=Mathf.Min(front,sum[w].z/sum[w].w);
                }
                position[i]=from[glass[i]];pane[i]=uv[glass[i]];window[i]=number[w];
            }
            kit.pick=picks.ToArray();kit.kind=kinds.ToArray();
            kit.position=position;kit.uv=pane;kit.window=window;
            kit.alternate=new float[picks.Count];
            for(int w=0;w<picks.Count;w++)kit.alternate[w]=Valley.Hash01(id*977+w,12)*.999f+2*kit.kind[w];
            if(front<0){kit.porch=new Vector3(.95f,2.45f,front-.12f);kit.hasPorch=true;}
            NightWindowPanes+=picks.Count;
            return kit;
        }
        internal void NightRelease(){
            sashBatch?.Release();sashBatch=null;
            nightKits=null;nightRig=null;
            if(nightArm!=null)Destroy(nightArm);
        }
        // Lamp heads that are part of the town geometry (post lanterns downtown, arm lamps on the wider roads).
        readonly Dictionary<Vector2Int,List<Vector4>> nightModelled=new Dictionary<Vector2Int,List<Vector4>>();
        internal int NightModelledCount{get;private set;}
        void NightReadLamps(){
            var file=Resources.Load<TextAsset>("NightLamps");
            if(file==null){Debug.LogError("AMHERST night: NightLamps missing");return;}
            var plain=System.Globalization.CultureInfo.InvariantCulture;
            foreach(var line in file.text.Split('\n')){
                var f=line.Split(',');
                if(line.StartsWith("#")||f.Length!=4)continue;
                if(!int.TryParse(f[0],out int kind)||!float.TryParse(f[1],System.Globalization.NumberStyles.Float,plain,out float x)||
                   !float.TryParse(f[2],System.Globalization.NumberStyles.Float,plain,out float y)||
                   !float.TryParse(f[3],System.Globalization.NumberStyles.Float,plain,out float z))continue;
                var cell=WorldData.Cell(new Vector2(x,z));
                if(!nightModelled.TryGetValue(cell,out var list))nightModelled[cell]=list=new List<Vector4>();
                list.Add(new Vector4(x,y,-z,kind));
                NightModelledCount++;
            }
            Resources.UnloadAsset(file);
        }
        // Lamps on the wooden poles that are baked into the town geometry: an arm toward the road and a cobra
        // head, only where houses stand near, 34 m or more apart. The arm is drawn while the lamps are on, so
        // the day picture does not change.
        readonly Dictionary<Vector2Int,List<(Matrix4x4 arm,Vector3 lens)>> nightPoles=new Dictionary<Vector2Int,List<(Matrix4x4,Vector3)>>();
        Mesh nightArm;
        void NightReadPoles(){
            var file=Resources.Load<TextAsset>("NightPoles");
            if(!homesOn||fabric==null)return;
            if(file==null){Debug.LogError("Missing NightPoles resource for lamp arms");return;}
            var plain=System.Globalization.CultureInfo.InvariantCulture;
            var existing=new List<Vector2>();
            foreach(var list in nightModelled.Values)foreach(var v in list)existing.Add(new Vector2(v.x,-v.z));
            foreach(var page in waysideIndex.Values)for(int k=0;k<page.posts;k++){
                int at=page.start+k*16;
                if((waysideData[at+12]&3)!=0)existing.Add(new Vector2(BitConverter.ToSingle(waysideData,at),BitConverter.ToSingle(waysideData,at+4)));
            }
            var chosen=new List<Vector2>();
            int poles=0;
            foreach(var line in file.text.Split('\n')){
                var f=line.Split(',');
                if(line.StartsWith("#")||f.Length!=3)continue;
                var p=new Vector2(float.Parse(f[0],plain),float.Parse(f[2],plain));
                poles++;
                bool near=false;
                foreach(var other in existing)if((other-p).sqrMagnitude<24*24){near=true;break;}
                if(!near)foreach(var other in chosen)if((other-p).sqrMagnitude<34*34){near=true;break;}
                if(near)continue;
                int homes=0;
                foreach(var b in fabric.buildings){
                    float x=(b.lo.x+b.hi.x)*.5f-p.x,z=(b.lo.y+b.hi.y)*.5f-p.y;
                    if(x*x+z*z<60*60&&++homes>=4)break;
                }
                if(homes<4||!RoadSide(p,out var road))continue;
                var foot=Data.World(p);
                var toward=new Vector3(road.x-p.x,0,p.y-road.y).normalized;
                if(toward==Vector3.zero)continue;
                var cell=WorldData.Cell(p);
                if(!nightPoles.TryGetValue(cell,out var here))nightPoles[cell]=here=new List<(Matrix4x4,Vector3)>();
                here.Add((Matrix4x4.TRS(foot,Quaternion.LookRotation(toward),Vector3.one),foot+toward*2.25f+Vector3.up*7.55f));
                chosen.Add(p);
            }
            Resources.UnloadAsset(file);
            // The arm and the head, out along +z from the pole.
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var box=cube.GetComponent<MeshFilter>().sharedMesh;
            cube.SetActive(false);Destroy(cube);
            nightArm=new Mesh{name="Night pole arm"};
            nightArm.CombineMeshes(new[]{
                new CombineInstance{mesh=box,transform=Matrix4x4.TRS(new Vector3(0,7.72f,1.05f),Quaternion.identity,new Vector3(.09f,.09f,2.1f))},
                new CombineInstance{mesh=box,transform=Matrix4x4.TRS(new Vector3(0,7.66f,2.25f),Quaternion.identity,new Vector3(.3f,.17f,.6f))}},true,true);
            Debug.Log($"AMHERST night homes: {chosen.Count} lamps on {poles} baked utility poles");
        }
        NightRig.Lamp NightLamp(Vector3 lens,float kind){
            var map=new Vector2(lens.x,-lens.z);
            var lamp=new NightRig.Lamp{lens=lens,ground=Data.World(map)};
            float height=lens.y-lamp.ground.y;
            // On a bridge or over a cutting the ground is far below: keep the pool near the lamp.
            if(height<2.5f||height>11){height=kind==0?4.7f:7.6f;lamp.ground.y=lens.y-height;}
            lamp.height=height;
            lamp.night148Kelvin=kind==0||height<6.5f?3200:3900;
            lamp.night150Spectrum=Mathf.CorrelatedColorTemperatureToRGB(lamp.night148Kelvin);
            float low=Mathf.Clamp(height/7.6f,.55f,1);
            // Match illuminance at the pavement, including the bulb offset.
            float drop=(height-(height<6.5f?.45f:.3f))/7.3f;
            lamp.power=Mathf.Min(drop*drop,1.7f);
            lamp.reach=8.2f*Mathf.Lerp(.6f,1,Mathf.InverseLerp(.55f,1,low));
            // Lanterns glow all round, from a globe wider than a road lamp's lens.
            if(kind==0){lamp.halo=.95f;lamp.pull=.55f;}
            else if(kind==1){lamp.halo=.8f;lamp.pull=.45f;}
            // Ground slope as a normal (x,1,z) in world axes.
            lamp.slopeX=-(Data.Height(map+new Vector2(3,0))-Data.Height(map-new Vector2(3,0)))/6;
            lamp.slopeZ=(Data.Height(map+new Vector2(0,3))-Data.Height(map-new Vector2(0,3)))/6;
            return lamp;
        }
        partial void NightBlockAttached(Block block){
            if(nightRig==null)return;
            var cell=block.tile.cell;
            nightRig.Drop(cell);
            var found=new List<NightRig.Lamp>();
            if(block.tile.roadside!=null)foreach(var part in block.tile.roadside)
                if(part.kind==7)found.Add(NightLamp(part.pose.MultiplyPoint3x4(nightLensCentre),2));
            // The lantern, bracket and road arm lamps stand where their posts are found in the drawn town: the list in
            // NightLamps is from before the streets were widened. Only the other kinds still come from it.
            if(nightModelled.TryGetValue(cell,out var modelled))foreach(var v in modelled)
                if(v.w>2.5f)found.Add(NightLamp(new Vector3(v.x,v.y,v.z),v.w));
            if(block.tile.posts30!=null)foreach(var post in block.tile.posts30)
                if(Broken30==null||!Broken30.broken.Contains(Homecoming.Key30(post.map,Solid8Source.Pole)))found.Add(NightLamp(post.head,post.kind));
            if(nightPoles.TryGetValue(cell,out var poles)){
                if(!Valley.Headless&&!u5Arms.ContainsKey(cell)){
                    var arms=new GameObject("Lamp arms");
                    arms.transform.SetParent(block.root.transform,false);
                    arms.SetActive(false);
                    u5Arms.Add(cell,arms);
                    foreach(var pole in poles)
                        Solid18.Stand(arms.transform,"Lamp arm",nightArm,metal,pole.arm,ShadowCastingMode.Off);
                }
                foreach(var pole in poles)found.Add(NightLamp(pole.lens,2));
            }
            // Residential lamps throw wide, so that the pools of neighbouring poles meet.
            foreach(var lamp in found)if(homesOn&&lamp.height>6.5f){lamp.reach=13;lamp.range=30;lamp.angle=160;}
            Lots10Lamps(cell,found);   // after that: shop lots have their own, stronger lamps
            if(found.Count>0)nightRig.lamps[cell]=found.ToArray();
        }
        partial void NightBlockRetired(Block block){nightRig?.Drop(block.tile.cell);u5Arms.Remove(block.tile.cell);}

        // Share of windows lit: ground floors, upper floors, shops.
        internal static Vector3 NightShares(float hour){
            float h=hour<12?hour+24:hour;                  // 12 .. 36
            float ground=NightCurve(h,.3f,.5f,.62f,.55f,.42f,.24f,.11f,.035f,.06f,.3f,.2f);
            float upper=NightCurve(h,.16f,.3f,.42f,.48f,.4f,.24f,.09f,.025f,.05f,.26f,.16f);
            float shop=NightCurve(h,.8f,.85f,.82f,.7f,.42f,.26f,.18f,.14f,.14f,.35f,.6f);
            return new Vector3(ground,upper,shop);
        }
        static float NightCurve(float h,float at17,float at18,float at20,float at21,float at22,float at23,float at25,float at27,float at29,float at31,float at32){
            if(h<=17)return at17;if(h<=18)return Mathf.Lerp(at17,at18,h-17);
            if(h<=20)return Mathf.Lerp(at18,at20,(h-18)/2);if(h<=21)return Mathf.Lerp(at20,at21,h-20);
            if(h<=22)return Mathf.Lerp(at21,at22,h-21);if(h<=23)return Mathf.Lerp(at22,at23,h-22);
            if(h<=25)return Mathf.Lerp(at23,at25,(h-23)/2);if(h<=27)return Mathf.Lerp(at25,at27,(h-25)/2);
            if(h<=29)return Mathf.Lerp(at27,at29,(h-27)/2);if(h<=31)return Mathf.Lerp(at29,at31,(h-29)/2);
            return Mathf.Lerp(at31,at32,Mathf.Clamp01(h-31));
        }

        partial void NightDraw(Camera cam){
            Glass18.Tick();
            var rig=nightRig;
            if(rig==null)return;
            float up=NightRig.Lamps;
            // The heads come on at sunset, before the pools they throw can be seen.
            float head=Mathf.Max(up,.85f*NightRig.Ramp(.78f,.96f,Valley.Dusk));
            var eye=cam.transform.position;
            U5ShowArms(eye,head>0&&!rig.muted);
            if(head<=0||rig.muted){rig.drawnGlows=rig.drawnPools=rig.drawnWindows=rig.drawnPorches=0;return;}
            rig.clock.Restart();
            float dark=NightRig.Ramp(.02f,.55f,Valley.Night);
            var share=NightShares(Valley.Hour);
            float gain=sashBatch==null?0:dark;
            Glass18.TownWindows(share.y,.3f*gain);
            int porches=NightWindows(rig,eye,share,gain);
            sashBatch?.Draw(.62f*gain);
            NightGlows(rig,cam,up,head,porches);
            if(!rig.announced&&Queued==0){
                rig.announced=true;
                int lamps=0;
                foreach(var pair in rig.lamps)lamps+=pair.Value.Length;
                Debug.Log($"AMHERST night ready: lamps {lamps} in {rig.lamps.Count} cells ({NightModelledCount} modelled heads town-wide), window kits {NightKitCount} with {NightWindowPanes} windows, real lights up to {Mathf.Clamp(Mathf.RoundToInt(8*Valley.Quality),4,NightRig.MaxLights)}");
            }
            rig.drawMs=rig.clock.Elapsed.TotalMilliseconds;
        }
        readonly Dictionary<Vector2Int,GameObject> u5Arms=new Dictionary<Vector2Int,GameObject>();
        void U5ShowArms(Vector3 eye,bool lit){
            var centre=WorldData.Cell(new Vector2(eye.x,-eye.z));
            foreach(var pair in u5Arms){
                var delta=pair.Key-centre;
                bool show=lit&&Mathf.Abs(delta.x)<=1&&Mathf.Abs(delta.y)<=1;
                if(pair.Value.activeSelf!=show)pair.Value.SetActive(show);
            }
        }
        int NightWindows(NightRig rig,Vector3 eye,Vector3 share,float gain){
            rig.drawnWindows=0;
            int porches=0;
            var centre=WorldData.Cell(new Vector2(eye.x,-eye.z));
            int reach=Valley.Quality>.7f?3:2;
            for(int j=-reach;j<=reach;j++)for(int i=-reach;i<=reach;i++){
                var key=centre+new Vector2Int(i,j);
                if(streetHomes.TryGetValue(key,out var group)&&GeometryUtility.TestPlanesAABB(planes,group.bounds)){
                    var sites=group.sites;
                    for(int s=0;s<sites.Count;s++){
                        var site=sites[s];
                        if(site.custom&&cherry.activeSelf)continue;
                        var c=site.center;
                        if(!Valley.Visible(c,site.reach))continue;
                        NightHouse(rig,HomeModel(site.slot),site.matrix,share,eye,gain,ref porches);
                    }
                }
                if(!active.TryGetValue(key,out var block))continue;
                foreach(var batch in block.elements){
                    int id=batch.Key;
                    if(id>=38&&id<40){
                        foreach(var pose in batch.Value)if(InView(localBoxes[id],pose))NightHouse(rig,id,pose,share,eye,gain,ref porches);
                    }
                }
            }
            return porches;
        }
        void NightHouse(NightRig rig,int id,in Matrix4x4 m,Vector3 share,Vector3 eye,float gain,ref int porches){
            var kit=nightKits[id];
            if(kit==null)return;
            if(gain>0){
                rig.drawnWindows++;
                NightSashes(kit,m,share,eye);
            }
            float dx=m.m03-eye.x,dz=m.m23-eye.z;
            // Porch lights: two homes in five, fewer as the night goes on.
            if(kit.hasPorch&&porches<nightPorches.Length&&dx*dx+dz*dz<260*260){
                float chance=Valley.Hash01(m.m03,m.m23,71);
                if(homesOn){
                    if(chance<homeShare.z){
                        nightPorches[porches++]=m.MultiplyPoint3x4(kit.porch);
                        if(dx*dx+dz*dz<HomeSpillRange*HomeSpillRange){
                            var at=(Vector4)m.MultiplyPoint3x4(kit.porch);at.w=1;
                            homeOldPorches.Add(at);homeOldAhead.Add(m.MultiplyVector(Vector3.back).normalized);
                        }
                    }
                }else if(chance<.42f*Mathf.Clamp01(.3f+share.y*1.8f))nightPorches[porches++]=m.MultiplyPoint3x4(kit.porch);
            }
        }
        // Reuse the lighting choice for consecutive triangles of the same sash, including the television tick.
        void NightSashes(NightKit kit,in Matrix4x4 m,Vector3 share,Vector3 eye){
            float house=NightShaderHash(m.m00*613.7f+m.m11*71.3f,m.m20*419.9f);
            if(Mathf.Repeat(house*13.7f,1)<.11f)return;
            int last=-1,tint=0;
            bool on=false;
            float level=0;
            for(int i=0;i<kit.position.Length;i++){
                int w=kit.window[i];
                if(w!=last){
                    last=w;
                    bool ground=kit.kind[w]==0;
                    on=Mathf.Repeat(kit.pick[w]+house,1)<=(ground?share.x:share.y);
                    if(!on)continue;
                    float alt=Mathf.Repeat(kit.alternate[w]+house*7.31f,1);
                    tint=alt>=.93f?2:alt>.46f?1:0;
                    float brightness=.7f+.55f*Mathf.Repeat(alt*3.7f,1);
                    if(ground&&Mathf.Repeat(alt*5.3f+house*3.1f,1)>=.84f){
                        tint=3;
                        float tick=Mathf.Floor(Valley.Time*(4+5*alt)+house*40);
                        brightness*=.38f+.62f*NightShaderHash(tick,house*91+alt*17);
                    }
                    float distance=Vector3.Distance(m.MultiplyPoint3x4(kit.position[i]),eye);
                    level=(brightness*Mathf.Exp(-distance*Valley.FogDensity*.7f)-.35f)/.9f;
                }
                if(on)sashBatch.Add(m.MultiplyPoint3x4(kit.position[i]),kit.uv[i],tint,level,eye);
            }
        }
        void NightGlows(NightRig rig,Camera cam,float up,float head,int porches){
            rig.halos.Begin(cam);rig.pools.Begin(cam);
            rig.drawnGlows=rig.drawnPools=0;
            float wet=Valley.Rain;
            float glow=head*(1-.2f*wet),pool=up*1.4f*(1+.15f*wet);
            float night=NightRig.Night150Dark;
            foreach(var pair in rig.lamps){
                var list=pair.Value;
                for(int k=0;k<list.Length;k++){
                    var lamp=list[k];
                    if(Valley.Visible(lamp.lens,2.5f)){
                        // Keep the core below the white shoulder of the tone curve.
                        var halo=Color.Lerp(new Color(2.6f,1.75f,.92f),lamp.night150Spectrum*.82f,night)*glow;
                        rig.halos.Night(lamp.lens+Vector3.down*.04f,lamp.halo,lamp.pull,0,halo.r,halo.g,halo.b);
                        rig.drawnGlows++;
                    }
                    if(Valley.Visible(lamp.ground,Mathf.Max(9,lamp.reach))){
                        // Where a real light stands, the painted pool almost gives way to it.
                        float p=pool*(1-lamp.lit)*Mathf.Min(lamp.power,1);
                        var spill=Color.Lerp(new Color(.07f,.047f,.024f),lamp.night150Spectrum*.079f,night)*p;
                        rig.pools.Night(lamp.ground+Vector3.up*.17f,lamp.reach,lamp.slopeX,lamp.slopeZ,spill.r,spill.g,spill.b,true);
                        rig.drawnPools++;
                    }
                }
            }
            rig.drawnPorches=0;
            // With night homes on, HomesDraw lights the porches instead.
            for(int i=0;i<porches&&!homesOn;i++){
                var at=nightPorches[i];
                if(!Valley.Visible(at,3))continue;
                rig.halos.Night(at,.2f,.25f,0,1.9f*glow,1.2f*glow,.55f*glow);
                // The porch floor and the step below the lamp.
                rig.pools.Night(at+Vector3.down*1.95f,2.3f,0,0,.075f*pool,.047f*pool,.022f*pool,true);
                rig.drawnPorches++;
            }
            rig.halos.Draw(cam);rig.pools.Draw(cam);
        }
    }

    public sealed partial class Homecoming
    {
        NightRig nightRig;
        partial void NightStart(){
            if(town==null||lens==null||data==null)return;
            var rig=new NightRig();
            if(!rig.Init()){rig.Destroy();Debug.LogError("AMHERST night: NightGlow or NightPane material missing or unsupported");return;}
            town.NightInit(rig);
            nightRig=rig;
        }
        partial void NightLate(float dt){
            if(nightRig==null||lens==null)return;
            var at=lens.transform;
            nightRig.Step(at.position,at.forward);
        }
        partial void NightReset(){if(nightRig!=null)nightRig.snap=true;}
        partial void NightDispose(){
            if(nightRig==null)return;
            nightRig.Destroy();nightRig=null;
        }
    }
}
