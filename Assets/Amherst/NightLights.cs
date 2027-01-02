using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;
using Debug=UnityEngine.Debug;

namespace Amherst
{
    // The town after dark: native spot lights on the street lamps nearest the camera,
    // plus lit windows and porch lights.
    internal sealed partial class NightRig
    {
        public sealed class Lamp{
            public Vector3 lens,ground;
            public float height=7.6f;  // above the ground
            public float power=1,range=22,angle=144;
            internal float night148Kelvin;
            public float lit;          // share of full strength the real light gives now, without dusk; 0 while it is off
            public bool held;
            public Vector2 XZ=>new(lens.x,lens.z);
        }
        sealed class Slot{
            public Light light;
            public Lamp lamp;
            public float weight;
            public void Clear(){
                lamp.held=false;lamp.lit=weight=0;lamp=null;
                if(light)light.enabled=false;
            }
        }
        public const int MaxLights=24;
        public static int LightLimit=>Mathf.Clamp(Mathf.RoundToInt(8*Valley.Quality),4,MaxLights);
        public readonly Dictionary<Vector2Int,Lamp[]> lamps=new(64);
        readonly List<Lamp> live=new();
        public int Count=>live.Count;
        BoundingSphere[] spheres=Array.Empty<BoundingSphere>();
        int[] indices=Array.Empty<int>();
        CullingGroup group;
        Camera rendered;
        Vector3 origin;
        Quaternion rotation;
        float fov,aspect;
        bool indexed;
        int cells;
        readonly Slot[] slots=new Slot[MaxLights];
        readonly Lamp[] best=new Lamp[MaxLights];
        readonly float[] bestScore=new float[MaxLights];
        public int activeLights,reassigned;
        public bool snap=true,muted,announced;
        public readonly Stopwatch clock=new Stopwatch();
        public double stepMs,drawMs;
        GameObject root;

        // 0 by day .. 1 when the lamps are fully up. Continuous with the clock, so nothing switches.
        public static float Lamps=>Ramp(.015f,.42f,Valley.Night);
        internal static float Night150Dark=>Ramp(.7f,1,Valley.Night);
        public static float Ramp(float a,float b,float x){float t=Mathf.Clamp01((x-a)/(b-a));return t*t*(3-2*t);}

        public bool Init(){
            var streetSpot=Resources.Load<GameObject>("TownLight/StreetSpot");
            if(!streetSpot||!streetSpot.TryGetComponent<Light>(out var template)||template.type!=LightType.Spot)return false;
            root=new GameObject("Street lights");
            for(int i=0;i<MaxLights;i++){
                var go=UnityEngine.Object.Instantiate(streetSpot,root.transform);
                go.name="Street spot "+i;
                var light=go.GetComponent<Light>().TownLight();
                light.enabled=false;
                slots[i]=new Slot{light=light};
            }
            group=new CullingGroup{enabled=false};
            group.SetBoundingDistances(new[]{52f,float.PositiveInfinity}); // 100 m to centre, then visuals only
            RenderPipelineManager.endCameraRendering+=Rendered;
            return true;
        }
        public void Sleep(){
            foreach(var s in slots)if(s?.lamp!=null)s.Clear();
            activeLights=0;snap=true;
        }
        public void Drop(Vector2Int key){
            if(!lamps.Remove(key,out var list))return;
            cells=-1; // Breakaway30 can put a shorter array back under the same key.
            live.Clear();Array.Clear(best,0,best.Length);
            foreach(var s in slots)if(s?.lamp!=null&&Array.IndexOf(list,s.lamp)>=0){
                if(s.light.enabled)activeLights--;
                s.Clear();
            }
        }
        void Rendered(ScriptableRenderContext context,Camera cam){
            if(!group.enabled||cam!=group.targetCamera)return;
            rendered=cam;origin=cam.transform.position;
            rotation=cam.transform.rotation;fov=cam.fieldOfView;aspect=cam.aspect;
        }
        // URP culls after NightDraw. Until that camera renders, submit the new set conservatively.
        public int Candidates(bool visible){
            if(cells!=lamps.Count){
                cells=lamps.Count;live.Clear();
                foreach(var list in lamps.Values)live.AddRange(list);
                if(live.Count>spheres.Length){
                    Array.Resize(ref spheres,live.Capacity);Array.Resize(ref indices,live.Capacity);
                    group.SetBoundingSpheres(spheres);
                }
                // Use a conservative bound for the fixture and its light while the camera moves.
                for(int i=0;i<live.Count;i++)spheres[i]=new BoundingSphere(live[i].ground,48);
                group.SetBoundingSphereCount(live.Count);
                rendered=null;
            }
            indexed=rendered&&live.Count>0&&(!visible||aspect==rendered.aspect&&
                Quaternion.Angle(rotation,rendered.transform.rotation)+Mathf.Abs(fov-rendered.fieldOfView)<=1);
            if(!indexed)return live.Count;
            // Query distance alone for real lights: offscreen lamps still light the road.
            return visible?group.QueryIndices(true,indices,0):group.QueryIndices(0,indices,0);
        }
        public Lamp Candidate(int i)=>live[indexed?indices[i]:i];
        public void Step(Camera cam,bool lit){
            if(group.enabled!=lit){group.enabled=lit;rendered=null;if(!lit)Sleep();}
            if(!lit)return;
            if(group.targetCamera!=cam){
                group.targetCamera=cam;group.SetDistanceReferencePoint(cam.transform);rendered=null;snap=true;
            }
            Step(cam.transform.position,cam.transform.forward);
        }
        // Keep the real lights on the lamps nearest to a point a little ahead of the camera.
        public void Step(Vector3 eye,Vector3 forward){
            clock.Restart();
            if(rendered&&(eye-origin).sqrMagnitude>8*8){rendered=null;snap=true;}
            float up=Lamps;
            int budget=MaxLights-Homecoming.ActiveLights73;
            int want=LightLimit-Homecoming.ActiveLights73;
            if(up<=0||muted||want<=0){Sleep();return;}
            var at=new Vector2(eye.x,eye.z);
            var flat=new Vector2(forward.x,forward.z);
            var focus=flat.sqrMagnitude>1e-4f?at+flat.normalized*15:at;
            int n=Candidates(false);
            Array.Clear(best,0,best.Length);
            Array.Fill(bestScore,float.MaxValue);
            for(int i=0;i<n;i++){
                var lamp=Candidate(i);
                // Bands measure to the sphere surface. Preserve the exact planar limit for ranking.
                if((lamp.XZ-at).sqrMagnitude>75*75)continue;
                float score=(lamp.XZ-focus).sqrMagnitude;
                if(lamp.held)score=score*.7f-12;
                if(score>=bestScore[want-1])continue;
                int k=want-1;
                while(k>0&&bestScore[k-1]>score){bestScore[k]=bestScore[k-1];best[k]=best[k-1];k--;}
                bestScore[k]=score;best[k]=lamp;
            }
            float change=snap?1:Mathf.Min(Valley.RealDt,.05f)*3;
            float intensity=Homecoming.LampLight(Mathf.Lerp(41000,46500,Night150Dark));
            activeLights=0;
            int next=0;
            for(int i=0;i<MaxLights;i++){
                var s=slots[i];
                if(s.lamp!=null){
                    bool keep=Array.IndexOf(best,s.lamp,0,want)>=0;
                    s.weight=Mathf.Min(1,s.weight+(keep?change:-change));
                    if(!keep&&s.weight<=0)s.Clear();
                }
                if(s.lamp==null&&i<want){
                    while(next<want&&best[next]?.held==true)next++;
                    if(next>=want||best[next]==null)continue;
                    var lamp=s.lamp=best[next++];
                    lamp.held=true;s.weight=change;
                    s.light.range=lamp.range;s.light.spotAngle=lamp.angle;
                    s.light.innerSpotAngle=lamp.height<6.5f?126:104;
                    s.light.colorTemperature=lamp.night148Kelvin;
                    s.light.transform.position=lamp.lens+Vector3.down*(lamp.height<6.5f?.45f:.3f);
                    if(!snap)reassigned++;
                }
                if(s.lamp==null)continue;
                float share=s.weight*(1-Ramp(52,73,Vector2.Distance(s.lamp.XZ,at)));
                float level=share*up;
                bool on=level>.002f&&activeLights<budget;
                s.lamp.lit=on?share:0;
                if(s.light.enabled!=on)s.light.enabled=on;
                if(on){activeLights++;s.light.intensity=intensity*level*s.lamp.power;}
            }
            snap=lamps.Count==0||snap&&best[0]==null;
            stepMs=clock.Elapsed.TotalMilliseconds;
        }
        public void Destroy(){
            RenderPipelineManager.endCameraRendering-=Rendered;
            group?.Dispose();group=null;rendered=null;
            Sleep();live.Clear();Array.Clear(best,0,best.Length);
            if(root!=null)UnityEngine.Object.Destroy(root);
            lamps.Clear();
        }
    }

    public sealed partial class Neighborhood
    {
        internal NightRig nightRig;
        readonly Vector3?[] nightPorches=new Vector3?[64];
        Vector3 nightLensCentre;

        internal void NightInit(NightRig rig){
            nightRig=rig;
            nightLensCentre=models[firstPole+7].bounds.center;
            NightReadLamps();
            NightReadPoles();
            for(int id=24;id<nightPorches.Length&&id<Data.models.Count;id++){
                if(!(id<40||SmallLanding(id)))continue;
                var buffers=DecodeSurface(Data.models[id],SmallLanding(id)?id-26:id);
                if(buffers.groupCount<3)continue;
                var panes=SashPanes(buffers,out _);
                float front=float.MaxValue;
                foreach(var pane in panes)
                    if(pane.w>0&&pane.y/pane.w<2.9f)front=Mathf.Min(front,pane.z/pane.w);
                if(front<0)nightPorches[id]=new Vector3(.95f,2.45f,front-.12f);
            }
        }

        // Join duplicate corners once so all triangles of a pane share a room.
        static Vector4[] SashPanes(SurfaceBuffers buffers,out int[] windows){
            var positions=buffers.vertices;
            var glass=buffers.groups[2];
            int triangles=glass.Count/3;
            var parent=new int[triangles];
            for(int i=0;i<triangles;i++)parent[i]=i;
            int Root(int i){while(parent[i]!=i)i=parent[i]=parent[parent[i]];return i;}
            var corners=new Dictionary<Vector3Int,int>();
            for(int i=0;i<glass.Count;i++){
                var p=positions[glass[i]];
                var key=new Vector3Int(Mathf.RoundToInt(p.x*200),Mathf.RoundToInt(p.y*200),Mathf.RoundToInt(p.z*200));
                if(corners.TryGetValue(key,out int other))parent[Root(i/3)]=Root(other);
                else corners[key]=i/3;
            }
            var panes=new Vector4[triangles];
            windows=new int[triangles];
            for(int i=0;i<triangles;i++){
                int window=windows[i]=Root(i);
                for(int j=0;j<3;j++){
                    var p=positions[glass[i*3+j]];
                    panes[window]+=new Vector4(p.x,p.y,p.z,1);
                }
            }
            return panes;
        }

        // Store the sash choice in unused UV components, keeping the day texture and geometry.
        static Vector4[] SashUv(int id,SurfaceBuffers buffers){
            var uv=new Vector4[buffers.vertexCount];
            for(int i=0;i<uv.Length;i++)uv[i]=new Vector4(buffers.uv[i].x,buffers.uv[i].y,0,0);
            var glass=buffers.groups[2];
            var panes=SashPanes(buffers,out var windows);
            var number=new int[panes.Length];
            Array.Fill(number,-1);
            int next=0;
            for(int i=0;i<windows.Length;i++){
                int window=windows[i];
                if(number[window]<0)number[window]=next++;
                int seed=id*977+number[window];
                float pick=Valley.Hash01(seed,11);
                float alternate=Valley.Hash01(seed,12)*.999f+(panes[window].y/panes[window].w<2.9f?0:2);
                for(int j=0;j<3;j++){
                    int vertex=glass[i*3+j];
                    uv[vertex].z=pick;uv[vertex].w=alternate;
                }
            }
            return uv;
        }

        internal void NightRelease(){
            Array.Clear(nightPorches,0,nightPorches.Length);
            nightRig=null;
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
            // Estimate the fixture height where a bridge or cutting puts the mapped ground far below the lens.
            if(height<2.5f||height>11){height=kind==0?4.7f:7.6f;lamp.ground.y=lens.y-height;}
            lamp.height=height;
            lamp.night148Kelvin=kind==0||height<6.5f?3200:3900;
            // Match illuminance at the pavement, including the bulb offset.
            float drop=(height-(height<6.5f?.45f:.3f))/7.3f;
            lamp.power=Mathf.Min(drop*drop,1.7f);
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
                    arms.SetActive(nightArmCell.HasValue&&Distance(cell,nightArmCell.Value)<=1);
                    u5Arms.Add(cell,arms);
                    var lensMesh=models[firstPole+7];
                    foreach(var pole in poles){
                        Solid18.Stand(arms.transform,"Lamp arm",nightArm,metal,pole.arm,ShadowCastingMode.Off);
                        var lensPose=Matrix4x4.TRS(pole.lens,pole.arm.rotation,Vector3.one)*Matrix4x4.Translate(-nightLensCentre);
                        Solid18.Stand(arms.transform,"Lamp lens",lensMesh,streetLens,lensPose,ShadowCastingMode.Off);
                    }
                }
                foreach(var pole in poles)found.Add(NightLamp(pole.lens,2));
            }
            // Residential poles need wide beams.
            foreach(var lamp in found)if(homesOn&&lamp.height>6.5f){lamp.range=30;lamp.angle=160;}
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
            // The supplemental arms and porch glows appear at sunset.
            float head=Mathf.Max(up,.85f*NightRig.Ramp(.78f,.96f,Valley.Dusk));
            var eye=cam.transform.position;
            bool lit=head>0&&!rig.muted;
            U5ShowArms(lit?WorldData.Cell(new Vector2(eye.x,-eye.z)):null);
            rig.Step(cam,lit);
            var share=NightShares(Valley.Hour);
            float gain=lit?HomeDark:0;
            Glass18.TownWindows(share.y,.3f*gain);
            Glass18.SashWindows(share,.62f*gain);
            if(!lit)return;
            rig.clock.Restart();
            if(!rig.announced&&Queued==0){
                rig.announced=true;
                Debug.Log($"AMHERST night ready: lamps {rig.Count} in {rig.lamps.Count} cells ({NightModelledCount} modelled heads town-wide), real lights up to {NightRig.LightLimit}");
            }
            rig.drawMs=rig.clock.Elapsed.TotalMilliseconds;
        }
        readonly Dictionary<Vector2Int,GameObject> u5Arms=new();
        Vector2Int? nightArmCell;
        void U5ShowArms(Vector2Int? centre){
            if(centre==nightArmCell)return;
            nightArmCell=centre;
            foreach(var pair in u5Arms){
                bool show=centre.HasValue&&Distance(pair.Key,centre.Value)<=1;
                if(pair.Value.activeSelf!=show)pair.Value.SetActive(show);
            }
        }
        void GatherOldPorches(Vector3 eye,Vector3 focus,float dark){
            if(nightRig==null||nightRig.muted)return;
            void House(int id,in Matrix4x4 pose){
                if(!nightPorches[id].HasValue||Valley.Hash01(pose.m03,pose.m23,71)>=homeShare.z)return;
                var at=pose.MultiplyPoint3x4(nightPorches[id].Value);
                float d2=(at-eye).sqrMagnitude;
                if(d2>=HomeFixtureReach*HomeFixtureReach)return;
                var ahead=pose.MultiplyVector(Vector3.back).normalized;
                float fade=dark*(1-NightRig.Ramp(62,HomeFixtureReach,Mathf.Sqrt(d2)));
                HomePorch(new HomeLight{at=at,ahead=ahead,kind=HomeLightKind.Porch},focus,fade);
            }
            var centre=WorldData.Cell(new Vector2(eye.x,-eye.z));
            for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){
                var key=centre+new Vector2Int(i,j);
                if(streetHomes.TryGetValue(key,out var group)&&group.bounds.SqrDistance(eye)<HomeFixtureReach*HomeFixtureReach)
                    foreach(var site in group.sites)
                        if(!(site.custom&&cherry.activeSelf))House(HomeModel(site.slot),site.matrix);
                if(!active.TryGetValue(key,out var block))continue;
                for(int id=38;id<40;id++)if(block.elements.TryGetValue(id,out var poses))
                    foreach(var pose in poses)House(id,pose);
            }
        }
    }

    public sealed partial class Homecoming
    {
        NightRig nightRig;
        partial void NightStart(){
            if(town==null||lens==null||data==null)return;
            var rig=new NightRig();
            if(!rig.Init()){rig.Destroy();Debug.LogError("AMHERST night: TownLight/StreetSpot missing or invalid");return;}
            try{town.NightInit(rig);}catch{rig.Destroy();throw;}
            nightRig=rig;
        }
        partial void NightReset(){if(nightRig!=null)nightRig.snap=true;}
        partial void NightDispose(){
            nightRig?.Destroy();nightRig=null;
        }
    }
}
