using System.Globalization;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Threading;
using Unity.Collections;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using Debug=UnityEngine.Debug;

// The record-built town: shells and kit pieces compiled from public records, packed by geo/engine/pack.py
// (the two file formats are documented there).
namespace Amherst {
    public sealed partial class Neighborhood {
        const int TallCells=28;
        // popin21: the near house mesh is asked for FabricAsk18 out, shown from FabricShow18 and dropped beyond FabricOut18 (Low: 200, 220, 265 as before).
        float FabricAsk18=>FabricNearIn*gfx15Near+gfx15NearLead;
        float FabricShow18=>(FabricNearIn+20)*gfx15Near;
        float FabricOut18=>FabricNearOut*gfx15Near+gfx15NearLead;
        const float FabricNearIn=200,FabricNearOut=265,FabricKitLod0=25,FabricKitRange=70,FabricKitDistant=200;
        FabricData fabric;
        Material[] fabricMats;
        Material[] fabricDayMats;       // the same, with the day glass in the glazed slots
        Material[] fabricShown;         // whichever of the two the hour calls for
        Material fabricGlow,fabricKitLight,fabricDark,fabricDarkShell;
        readonly Material[] fabricTelevisions=new Material[4];
        Texture2D fabricPanes,fabricMask;
        readonly Color32[] fabricRooms=new Color32[256];
        int fabricSchedule=-1;
        Texture2D fabricPalette;
        Transform fabricRoot;
        sealed class FabricLive {
            internal GameObject near,far;
            internal MeshRenderer fabric126FarRenderer;
            internal bool hitch130FarOn,hitch130Tower;
            internal Mesh nearMesh,farMesh;
            internal FabricGroup[] groups;
            internal HomeLight[] lights;
            internal List<FrontSite22> front22;
            internal Page68 houses68;
            internal Vector3[] floors;
            internal int[] nearSlots,farSlots;    // material slot of every sub-mesh
            internal int[] nearPaints,farPaints;  // and its colour, -1: from the palette
            internal Bounds bounds;
            internal bool nearAsked,farAsked,nearShown;
            internal readonly List<FabricPiece> pieces=new List<FabricPiece>();
            internal FabricCell18Kits small18;    // the small kit pieces as objects (null: it has none)
        }
        readonly Dictionary<Vector2Int,FabricLive> fabricLive=new Dictionary<Vector2Int,FabricLive>(384);
        readonly List<Vector2Int> fabricDrop=new List<Vector2Int>(64);
        readonly ConcurrentQueue<FabricBuilt> fabricDone=new ConcurrentQueue<FabricBuilt>();
        BlockingCollection<FabricAsk> fabricAsks;
        Thread fabricThread;
        int fabricPending;
        FabricBuilt fabricUpload36;
        FabricBuilt fabric126Next;
        Vector3 fabricEye=new Vector3(1e9f,0,1e9f);
        int fabricHurry=90;
        readonly Stopwatch fabricClock=new Stopwatch();
        double fabricSum,fabricWorst,fabricUploadWorst;
        int fabricFrames,fabricCollections;
        double fabricStreamWorst;
        bool fabricLog,fabricNight;
        static readonly ProfilerMarker fabric126Copy=new ProfilerMarker("Fabric.Copy");
        static readonly ProfilerMarker fabric126Paint=new ProfilerMarker("Fabric.Materials");
        static readonly ProfilerMarker fabric126Stand=new ProfilerMarker("Fabric.Children");
        static readonly ProfilerMarker fabric126Activate=new ProfilerMarker("Fabric.Activate");
        static readonly ProfilerMarker fabric126Small=new ProfilerMarker("Fabric.Small");
        struct Fabric126Sample {
            internal Vector2Int cell;
            internal bool near;
            internal int start,finish,children,added;
            internal float gap,lead;
            internal double age,copy,paint,stand,finishMs,activate;
        }
        struct Fabric126Window {
            internal int starts,finishes,slices,covered,uncovered,near,far,searches,visits,farVisits,rebuilds,idle,small,backlog;
            internal double idleMs,queue,wait,smallMs,activation;
            internal Fabric126Sample worst;
        }
        Fabric126Window fabric126Window;
        Fabric126Sample fabric126Slice;

        internal static System.Threading.Tasks.Task<FabricData> ReadFabric31(string root){
            string path=Path.Combine(root,"fabric.bin");
            return Valley.Failed("fabric")||!File.Exists(path)?System.Threading.Tasks.Task.FromResult<FabricData>(null):
                System.Threading.Tasks.Task.Run(()=>new FabricData(path));
        }
        void FabricInit(System.Threading.Tasks.Task<FabricData> buildings){
            if(Valley.Failed("fabric"))return;
            try{
                var watch=Stopwatch.StartNew();
                fabric=buildings.GetAwaiter().GetResult(); // Start has already observed completion.
                if(fabric==null){Debug.LogError("AMHERST fabric absent: no fabric.bin");return;}
                FabricMaterials();
                FabricWearInit();
                fabricRoot=new GameObject("Fabric").transform;fabricRoot.SetParent(transform,false);
                fabricAsks=new BlockingCollection<FabricAsk>();
                fabricThread=new Thread(FabricWork){IsBackground=true,Name="fabric",Priority=System.Threading.ThreadPriority.BelowNormal};
                fabricThread.Start();
                fabricLog=Valley.Probe("-amherstTest");
                Debug.Log($"AMHERST fabric ready: {fabric.buildings.Length} buildings, {fabric.cells.Count} cells, {fabric.kits.Length} kit pieces, {watch.ElapsedMilliseconds} ms");
            }catch(Exception e){
                fabric=null;
                Debug.LogException(e);
                Valley.Disable("fabric",e.Message);
            }
        }
        // Unity's Lit, one material for each kind of wall in each paint, made when first seen and shared by the whole town:
        // the paint is the base colour, the wall texture the base map and normal map. Slots without a wall texture (paint,
        // metal), and far walls, take their colours from one palette texture as the base map.
        const float WallGain=1.25f;      // the wall textures are stored 1.25 times darker, to have room above the mean
        readonly Dictionary<int,Material> fabricPaints=new Dictionary<int,Material>(1024);
        Texture2D[] fabricShade,fabricRelief;
        static Material WallMaterial(Texture shade,Texture relief,float bump,Color32 paint,float smooth,float metal){
            var m=Valley.NewMaterial("FabricLit");
            m.SetTexture("_BaseMap",shade);m.SetTexture("_BumpMap",relief);m.SetFloat("_BumpScale",bump);
            var c=((Color)paint).linear*WallGain;c.a=1;
            m.SetColor("_BaseColor",c.gamma);
            m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",metal);
            return m;
        }
        static float FabricSmooth(string slot)=>slot switch{"paint"=>.32f,"wall_shingle"=>.14f,"board_batten"=>.28f,
            "stone"=>.2f,"stucco"=>.14f,"concrete"=>.18f,"block"=>.15f,"metal_panel"=>.46f,
            "roof_slate"=>.32f,"roof_seam"=>.5f,"roof_membrane"=>.24f,"metal"=>.55f,"wood"=>.22f,_=>.92f};
        // These slots already carry tiled UVs and a palette index in the packed map.
        static bool ScannedSlot(string slot)=>slot=="brick"||slot=="clapboard"||slot=="roof_asphalt";
        sealed class FabricFinish {
            readonly Texture2D gain,normal,mask;
            readonly float metres,gainScale;
            static Texture2D Map(string name){
                var map=Resources.Load<Texture2D>("Fabric/"+name);
                if(!map)throw new InvalidDataException("Missing Fabric/"+name);
                return map;
            }
            internal FabricFinish(string name,float metres,float gainScale=2.5f,string profile=null){
                this.metres=metres;
                this.gainScale=gainScale; // scans average .4, boards .8
                gain=Map(name+"_base");
                normal=Map((profile??name)+"_normal");
                mask=Map((profile??name)+"_mask");
            }
            internal Material Make(Color32 paint,float period,bool brick){
                var m=Valley.NewMaterial("FabricBrickLook");
                // The packed UV already divides metres by the slot period.
                var scale=Vector2.one*(period/metres);
                m.SetTexture("_BaseMap",gain);m.SetTextureScale("_BaseMap",scale);
                m.SetTexture("_BumpMap",normal);m.SetTextureScale("_BumpMap",scale);
                m.SetTexture("_Finish",mask);m.SetTextureScale("_Finish",scale);
                var c=((Color)paint).linear*gainScale;
                float y=.2126f*c.r+.7152f*c.g+.0722f*c.b;
                var face=new Vector4(c.r,c.g,c.b,1);
                m.SetVector("_Clay",face);
                m.SetVector("_Mortar",brick?new Vector4(1.08f*y,y,.78f*y,1):face);
                m.SetFloat("_Age",1);
                return m;
            }
        }
        FabricFinish fabricRedBrick,fabricBrownBrick,fabricBuffBrick,fabricBoards,fabricAsphalt;
        FabricFinish FinishFor(string slot,Color32 paint){
            if(slot=="clapboard")return fabricBoards;
            if(slot=="roof_asphalt")return fabricAsphalt;
            // Choose the scan in recorded sRGB. The palette still supplies the exact paint.
            var rgb=new Vector3(paint.r,paint.g,paint.b);
            float red=(rgb-new Vector3(165,98,68)).sqrMagnitude;
            float brown=(rgb-new Vector3(111,74,64)).sqrMagnitude;
            float buff=(rgb-new Vector3(149,124,102)).sqrMagnitude;
            return red<=brown&&red<=buff?fabricRedBrick:brown<=buff?fabricBrownBrick:fabricBuffBrick;
        }
        static float FabricMetal(string slot)=>slot=="metal"?.55f:slot=="roof_seam"?.35f:slot=="metal_panel"?.2f:0;
        void FabricMaterials(){
            var pixels=new Color32[256*128];
            for(int i=0;i<fabric.palette.Length&&i<pixels.Length;i++)pixels[i]=fabric.palette[i];
            fabricPalette=new Texture2D(256,128,TextureFormat.RGBA32,false,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            fabricPalette.SetPixels32(pixels);fabricPalette.Apply(false,true);
            fabricPanes=FabricPaneMap();
            fabricMask=new Texture2D(16,16,TextureFormat.RGBA32,false,true){filterMode=FilterMode.Point};
            fabricMask.SetPixels32(fabricRooms);fabricMask.Apply(false);
            Valley.Template("FabricLit");
            Valley.Template("FabricBrickLook");
            fabricKitLight=Valley.NewMaterial("HomeGlass");
            fabricKitLight.SetTexture("_BaseMap",fabricPanes);
            for(int i=0;i<fabricTelevisions.Length;i++){
                fabricTelevisions[i]=new Material(fabricKitLight){name="Fabric television "+i};
            }
            fabricDark=Valley.NewMaterial("FabricGlass");
            fabricDark.SetTexture("_BaseMap",fabricPanes);
            fabricDark.SetColor("_BaseColor",new Color(.55f,.56f,.6f));
            fabricDark.SetFloat("_Metallic",.32f);
            fabricRedBrick=new FabricFinish("trial_red",3f);
            fabricBrownBrick=new FabricFinish("trial_brown",1.07f);
            fabricBuffBrick=new FabricFinish("trial_buff",1.24f);
            fabricBoards=new FabricFinish("trial_lap",3f,WallGain,"clapboard");
            fabricAsphalt=new FabricFinish("trial_roof",2.24f);
            int n=fabric.slots.Length;
            fabricMats=new Material[n];fabricShade=new Texture2D[n];fabricRelief=new Texture2D[n];
            for(int i=0;i<n;i++){
                string slot=fabric.slots[i];
                bool glow=slot=="lit_glass",glass=glow||slot=="glass";
                bool scanned=ScannedSlot(slot);
                if(!scanned&&fabric.periods[i]>0&&!glass){
                    fabricShade[i]=Resources.Load<Texture2D>("Fabric/"+slot+"_base");
                    fabricRelief[i]=Resources.Load<Texture2D>("Fabric/"+slot+"_normal");
                }
                if(!scanned&&(!fabricShade[i]||!fabricRelief[i]))fabric.periods[i]=0;
                var m=Valley.NewMaterial(glass?"HomeGlass":"FabricPlain");
                m.name="Fabric "+slot;
                m.SetTexture("_BaseMap",glass?fabricPanes:fabricPalette);
                if(glass)m.SetTexture("_EmissionMap",fabricMask);
                m.SetColor("_BaseColor",glass?new Color(.55f,.56f,.6f):Color.white);
                m.SetFloat("_Smoothness",glass?fabricDark.GetFloat("_Smoothness"):FabricSmooth(scanned?"paint":slot));
                m.SetFloat("_Metallic",glass?.32f:FabricMetal(slot));
                fabricMats[i]=m;
                if(glow)fabricGlow=m;
                else if(glass)fabricDarkShell=m;
            }
            FabricGlassDay();
            Shops12Materials();
        }
        // Same residential window selection as the facade records, with shared phases for the screen flicker.
        int FabricTelevision(FabricKit kit,in Matrix4x4 pose){
            if(!kit.name.StartsWith("win_dh_",StringComparison.Ordinal)||kit.name=="win_dh_pair"||kit.height*pose.m11<.85f)return 0;
            var foot=new Vector2(pose.m03,-pose.m23);
            if(Valley.Hash01(pose.m03,pose.m23,220)>.32f||pose.m13-Data.Height(foot)>4.9f)return 0;
            float roll=Valley.Hash01(pose.m03,pose.m23,221);
            return roll>=.48f?0:1+Mathf.Min(fabricTelevisions.Length-1,(int)(roll*fabricTelevisions.Length/.48f));
        }

        // The material of one sub-mesh; paint -1: the colours are in the palette.
        Material FabricMaterial(int slot,int paint){
            if(paint<0)return fabricShown[slot];
            int key=slot<<16|paint;
            if(fabricPaints.TryGetValue(key,out var m))return m;
            string kind=fabric.slots[slot];
            var recorded=fabric.palette[Mathf.Min(paint,fabric.palette.Length-1)];
            m=ScannedSlot(kind)?FinishFor(kind,recorded).Make(recorded,fabric.periods[slot],kind=="brick"):
                WallMaterial(fabricShade[slot],fabricRelief[slot],.9f,recorded,FabricSmooth(kind),FabricMetal(kind));
            m.name="Fabric "+kind+" "+paint;
            return fabricPaints[key]=m;
        }
        // Paint once at load. A two-pixel gutter keeps trilinear sampling inside a room.
        static Texture2D FabricPaneMap(){
            var map=new Texture2D(1024,1024,TextureFormat.RGBA32,true);
            var pixels=new Color32[1024*1024];
            for(int rank=0;rank<256;rank++){
                int style=rank%5,cols=rank%3+1;
                for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                    bool curtain=style<2&&(x<14||x>49);
                    bool blind=style==2&&y>21;
                    bool bar=style!=4&&(y==31||y==32||Mathf.Abs((x-2)*cols%60)<2);
                    Color32 c=new Color32(42,56,63,255);
                    if(curtain||blind){
                        byte shade=(byte)(blind?139-y%4*9:145-x%6*7);
                        c=new Color32(shade,(byte)(shade-8),(byte)(shade-19),255);
                    }
                    if(bar)c=new Color32(183,181,168,255);
                    pixels[((rank>>4)*64+y)*1024+(rank&15)*64+x]=c;
                }
            }
            map.SetPixels32(pixels);map.Apply(true,true);return map;
        }
        const float FabricGlassDusk=.3f;
        void FabricGlassDay(){
            fabricShown=fabricMats;
            var day=Valley.NewMaterial("FabricGlass");
            day.SetTexture("_BaseMap",fabricPanes);
            day.SetFloat("_Metallic",.32f);
            fabricDayMats=(Material[])fabricMats.Clone();
            for(int i=0;i<fabricDayMats.Length;i++)if(fabric.slots[i].EndsWith("glass"))fabricDayMats[i]=day;
        }
        void FabricGlassHour(){
            if(homesOn!=fabricHomes18){fabricHomes18=homesOn;fabricStamp18++;}
            var want=Valley.Night<FabricGlassDusk?fabricDayMats:fabricMats;
            if(want==fabricShown)return;
            fabricShown=want;fabricStamp18++;
            foreach(var live in fabricLive.Values){
                if(live.near)FabricDress(live.near,live.nearSlots,live.nearPaints);
                foreach(var piece in live.pieces)FabricDress(piece);
                if(live.far)FabricDress(live.far,live.farSlots,live.farPaints);
            }
        }
        // The large kit pieces of a near cell, as normal renderers: children of the shell, so they hide and go with it.
        bool FabricStand(FabricLive live,FabricBuilt built,double until){
            if(built.groups==null)return true;
            for(;built.group36<built.groups.Length;built.group36++){
                var group=built.groups[built.group36];
                var kit=fabric.kits[group.kit];
                if(!(group.stands=kit.Large))continue;
                var batch=kit.Batch(group.scheme,group.lit,0)??FabricMake(kit,group.scheme,group.lit,0);
                if(fabricClock.Elapsed.TotalMilliseconds>=until)return false;
                while(built.pose36<group.poses.Length){
                    int i=built.pose36++;
                    var pose=group.poses[i];
                    var go=Make(built.root36.transform,kit.name,batch.mesh,fabricMats[0]);
                    go.transform.SetPositionAndRotation(pose.GetColumn(3),pose.rotation);
                    go.transform.localScale=pose.lossyScale;
                    var piece=new FabricPiece{view=go.GetComponent<MeshRenderer>(),batch=batch,rank=group.rank==null?-1:group.rank[i],
                        television=FabricTelevision(kit,pose)};
                    FabricDress(piece);live.pieces.Add(piece);
                    if(fabricClock.Elapsed.TotalMilliseconds>=until)return false;
                }
                built.pose36=0;
            }
            return true;
        }
        // ---- Issue 118: the small kit pieces of a near cell as ordinary renderers, taken from a pool a few each frame,
        // nearest cell first. Unity's LODGroup gives the two shapes their distances; there is no sinking into the wall
        // over the last metres, a renderer's shape cannot follow the distance.
        const int FabricSpare18=6000;                                      // pieces kept for the next cell
        readonly List<FabricCell18Kits> fabricSmall18=new List<FabricCell18Kits>();
        readonly List<FabricCell18Kits> fabricOld18=new List<FabricCell18Kits>();      // unloaded, still being handed back
        // By kit piece and whether it has a far shape: only those have the same LODGroup.
        readonly Dictionary<int,Stack<FabricSmall18>> fabricPool18=new Dictionary<int,Stack<FabricSmall18>>();
        Transform fabricKitRoot18;
        int fabricPooled18,fabricStanding18;
        float fabricPoolNear18;
        int fabricStamp18=1,fabricCell18At,fabricPiece18At;
        bool fabricHomes18;
        // Detach immediately. Only invisible objects can wait for destruction.
        readonly Queue<(GameObject root,Mesh mesh)> hitch130Retired=new(512);
        readonly Queue<GameObject> hitch130Scrap=new(FabricSpare18);
        void Hitch130Retire(GameObject root,Mesh mesh){
            if(root.activeSelf)root.SetActive(false);
            hitch130Retired.Enqueue((root,mesh));
        }
        void Hitch130Drain(bool closing){
            if(hitch130Retired.Count==0&&hitch130Scrap.Count==0)return;
            Load13.Hitch130Begin(Load13.Hitch130Destroy);
            for(int i=0;hitch130Retired.Count>0&&(closing||i<2);i++){
                var pair=hitch130Retired.Dequeue();
                Destroy(pair.root);Destroy(pair.mesh);
            }
            for(int i=0;hitch130Scrap.Count>0&&(closing||i<24);i++)Destroy(hitch130Scrap.Dequeue());
            Load13.Hitch130End(Load13.Hitch130Destroy);
            Load13.Hitch130Count(Load13.Hitch130Queue,hitch130Retired.Count+hitch130Scrap.Count);
        }
        void FabricStand18(FabricLive live){
            int count=0;
            foreach(var group in live.groups)if(!group.stands)count+=group.poses.Length;
            if(count==0)return;
            // Not under the shell: hiding the shell would switch thousands of objects at once, and whenever it is hidden
            // these are past their range anyway.
            if(!fabricKitRoot18){fabricKitRoot18=new GameObject("Fabric kit pieces").transform;fabricKitRoot18.SetParent(fabricRoot,false);}
            live.small18=new FabricCell18Kits{groups=live.groups,bounds=live.bounds,made=new FabricSmall18[count]};
            fabricSmall18.Add(live.small18);
        }
        void FabricMake18(FabricCell18Kits cell){
            while(cell.groups[cell.group].stands||cell.index>=cell.groups[cell.group].poses.Length){cell.group++;cell.index=0;}
            var group=cell.groups[cell.group];
            var kit=fabric.kits[group.kit];
            float range=FabricRange13(kit),full=FabricFull13(kit);
            var a=kit.Batch(group.scheme,group.lit,0)??FabricMake(kit,group.scheme,group.lit,0);
            FabricBatch b=null;
            if(full<range){
                b=kit.Batch(group.scheme,group.lit,1)??FabricMake(kit,group.scheme,group.lit,1);
                if(b.slots.Length==0)b=null;
            }
            var pose=group.poses[cell.index];
            int pool=group.kit*2+(b==null?0:1);
            FabricSmall18 piece;
            if(fabricPool18.TryGetValue(pool,out var spare)&&spare.Count>0){
                piece=spare.Pop();fabricPooled18--;
                var t=piece.near.transform;var size=pose.lossyScale;
                t.SetPositionAndRotation(pose.GetColumn(3),pose.rotation);t.localScale=size;
                piece.reach.size=1/Mathf.Max(Mathf.Abs(size.x),Mathf.Abs(size.y),Mathf.Abs(size.z));     // one metre in the world
                piece.near.GetComponent<MeshFilter>().sharedMesh=a.mesh;
                if(piece.far)piece.far.GetComponent<MeshFilter>().sharedMesh=b.mesh;
                piece.near.gameObject.SetActive(true);
            }else{
                Load13.Hitch130Count(Load13.Hitch130SmallNew);
                piece=new FabricSmall18{near=Solid18.Stand(fabricKitRoot18,kit.name,a.mesh,fabricMats[0],pose,ShadowCastingMode.On)};
                if(b!=null){
                    piece.far=Solid18.Stand(piece.near.transform,"Far",b.mesh,fabricMats[0],Matrix4x4.identity,ShadowCastingMode.Off);
                    var t=piece.far.transform;t.localPosition=Vector3.zero;t.localRotation=Quaternion.identity;
                }
                piece.reach=Solid18.Reach(piece.near.gameObject,Vector3.zero,full<range?full:range,piece.near,range,piece.far);
            }
            piece.group=group;piece.index=cell.index;piece.pool=pool;piece.close=a;piece.distant=b;
            piece.television=FabricTelevision(kit,pose);
            piece.glazed=FabricGlazed18(a)||b!=null&&FabricGlazed18(b);
            FabricWear18(ref piece,FabricLit18(piece));
            cell.made[cell.count++]=piece;cell.index++;fabricStanding18++;
        }
        // Once a frame. More time after a jump and at the start, when the screen is settling anyway.
        void FabricFill18(double until){
            // The distances of the pooled ones are those of the old setting.
            if(fabricPoolNear18!=gfx15Near){
                fabricPoolNear18=gfx15Near;
                foreach(var spare in fabricPool18.Values)while(spare.Count>0)hitch130Scrap.Enqueue(spare.Pop().near.gameObject);
                fabricPooled18=0;
            }
            while(fabricClock.Elapsed.TotalMilliseconds<until){
                FabricCell18Kits next=null;float best=float.PositiveInfinity;
                foreach(var cell in fabricSmall18){
                    if(cell.count>=cell.made.Length)continue;
                    float d=cell.bounds.SqrDistance(fabricEye);
                    if(d<best){best=d;next=cell;}
                }
                if(next==null)return;
                while(next.count<next.made.Length&&fabricClock.Elapsed.TotalMilliseconds<until){
                    FabricMake18(next);
                    if(fabricLog)fabric126Window.small++;
                }
            }
        }
        bool FabricGlazed18(FabricBatch batch){
            foreach(int slot in batch.slots)if(fabric.slots[slot].EndsWith("glass"))return true;
            return false;
        }
        bool FabricLit18(in FabricSmall18 p)=>fabricNight&&(!homesOn||p.group.rank!=null&&HomeHours.Lit(p.group.rank[p.index],homeShare));
        // Shared by all pieces of one kind, remade when the glass changes.
        Material[] FabricCoat18(FabricBatch batch,bool lit,int television){
            if(batch.stamp18!=fabricStamp18){
                batch.stamp18=fabricStamp18;batch.plain18=batch.lit18=null;batch.televisions18=null;
            }
            bool viewing=lit&&homesOn&&television>0;
            var mats=viewing?batch.televisions18?[television-1]:lit?batch.lit18:batch.plain18;
            if(mats!=null)return mats;
            mats=new Material[batch.slots.Length];
            for(int s=0;s<mats.Length;s++){
                int slot=batch.slots[s];
                bool pane=fabric.slots[slot].EndsWith("glass");
                mats[s]=pane&&lit&&(homesOn||batch.lit||fabric.slots[slot]=="lit_glass")?
                    (viewing?fabricTelevisions[television-1]:fabricKitLight):
                    pane&&fabricShown==fabricMats?fabricDark:FabricMaterial(slot,batch.paints[s]);
            }
            if(viewing)(batch.televisions18??=new Material[fabricTelevisions.Length][])[television-1]=mats;
            else if(lit)batch.lit18=mats;
            else batch.plain18=mats;
            return mats;
        }
        void FabricWear18(ref FabricSmall18 p,bool lit){
            p.worn=fabricStamp18<<1|(lit?1:0);
            p.near.sharedMaterials=FabricCoat18(p.close,lit,p.television);
            if(p.far)p.far.sharedMaterials=FabricCoat18(p.distant,lit,p.television);
        }
        // Once a frame: windows go on and off in a sweep, a few hundred pieces looked at each time, and the pieces of
        // unloaded cells go back to the pool a few at a time: some thousand at once would be a freeze.
        void FabricTend18(double until){
            for(int looked=0,cells=0;looked<400&&cells<=fabricSmall18.Count&&fabricSmall18.Count>0;){
                if(fabricCell18At>=fabricSmall18.Count)fabricCell18At=0;
                var cell=fabricSmall18[fabricCell18At];
                if(fabricPiece18At>=cell.count){fabricCell18At++;fabricPiece18At=0;cells++;continue;}
                ref var p=ref cell.made[fabricPiece18At++];looked++;
                if(!p.glazed)continue;                  // walls and trim look the same at every hour
                bool lit=FabricLit18(p);
                if(p.worn!=(fabricStamp18<<1|(lit?1:0)))FabricWear18(ref p,lit);
            }
            Load13.Hitch130Begin(Load13.Hitch130Pool);
            for(int left=fabricHurry>0?256:48;left>0&&fabricOld18.Count>0;left--){
                var old=fabricOld18[fabricOld18.Count-1];
                var piece=old.made[--old.count];fabricStanding18--;
                piece.near.gameObject.SetActive(false);
                if(fabricPooled18<FabricSpare18){
                    if(!fabricPool18.TryGetValue(piece.pool,out var spare))fabricPool18[piece.pool]=spare=new Stack<FabricSmall18>();
                    spare.Push(piece);fabricPooled18++;
                }else hitch130Scrap.Enqueue(piece.near.gameObject);
                if(old.count==0)fabricOld18.RemoveAt(fabricOld18.Count-1);
            }
            Load13.Hitch130End(Load13.Hitch130Pool);
            Load13.Hitch130Begin(Load13.Hitch130Fill);
            // Charge shell overruns to the kit budget.
            double before=fabricClock.Elapsed.TotalMilliseconds;
            using(fabric126Small.Auto())FabricFill18(Math.Min(until,before+(fabricHurry>0?4:.8)));
            Load13.Hitch130End(Load13.Hitch130Fill);
            if(fabricLog){
                fabric126Window.smallMs=Math.Max(fabric126Window.smallMs,fabricClock.Elapsed.TotalMilliseconds-before);
                int left=0;
                foreach(var cell in fabricSmall18)left+=cell.made.Length-cell.count;
                fabric126Window.backlog=Math.Max(fabric126Window.backlog,left);
                Load13.Hitch130Count(Load13.Hitch130Backlog,left);
            }
        }
        void FabricRetire18(FabricLive live){
            Retire68(live);live.front22=null;
            var cell=live.small18;
            if(cell==null)return;
            live.small18=null;
            fabricSmall18.Remove(cell);
            if(cell.count>0)fabricOld18.Add(cell);
        }
        void FabricDress(FabricPiece piece){
            // Without home schedules the batch and the shop slot choose which panes glow.
            bool lit=fabricShown==fabricMats&&(!homesOn||piece.rank>=0&&HomeHours.Lit((byte)piece.rank,homeShare));
            piece.view.sharedMaterials=FabricCoat18(piece.batch,lit,piece.television);
        }
        void FabricDress(GameObject go,int[] slots,int[] paints){
            var mats=new Material[slots.Length];
            for(int k=0;k<slots.Length;k++)mats[k]=FabricMaterial(slots[k],paints[k]);
            go.GetComponent<MeshRenderer>().sharedMaterials=mats;
        }
        void FabricWindowLights(float night){
            var warm=new Color(1,.55f,.22f)*(homesOn?.47f*HomeDark:.55f*Mathf.Clamp01((night-.04f)*5));
            LitGlow.Shown(fabricKitLight,warm);
            float hour=Valley.Hour<12?Valley.Hour+24:Valley.Hour;
            float mix=NightRig.Ramp(17,18,hour)*(1-NightRig.Ramp(23.4f,25,hour));
            for(int i=0;i<fabricTelevisions.Length;i++){
                float roll=.48f*(i+.5f)/fabricTelevisions.Length;
                float phase=RoadTime*(3.4f+4*roll)+roll*154;
                float level=.77f+.14f*Mathf.Sin(phase)+.085f*Mathf.Sin(phase*2.37f);
                LitGlow.Shown(fabricTelevisions[i],Color.Lerp(warm,new Color(.4f,.55f,1)*(.47f*HomeDark*level),mix));
            }
            if(!homesOn){
                if(fabricGlow){
                    if(fabricGlow.GetTexture("_EmissionMap"))fabricGlow.SetTexture("_EmissionMap",null);
                    LitGlow.Shown(fabricGlow,warm);
                }
                return;
            }
            if(fabricGlow)LitGlow.Shown(fabricGlow,warm);
            if(fabricDarkShell)LitGlow.Shown(fabricDarkShell,warm);
            int step=Mathf.CeilToInt(homeShare.x*16-.5f)*64+Mathf.CeilToInt(homeShare.y*16-.5f)*2+(HomeHours.ShopsOpen?1:0);
            if(step==fabricSchedule)return;
            fabricSchedule=step;
            // Rank 255 is reserved for shop kits, which select a lit material separately.
            for(int i=0;i<255;i++)fabricRooms[i]=HomeHours.Lit((byte)i,homeShare)?Color.white:Color.black;
            fabricMask.SetPixels32(fabricRooms);fabricMask.Apply(false);
            if(fabricShown==fabricMats)foreach(var live in fabricLive.Values)
                foreach(var piece in live.pieces)if(piece.rank>=0)FabricDress(piece);
        }
        void FabricRelease(){
            if(fabric==null)return;
            Hitch130Drain(true);
            fabricAsks.CompleteAdding();
            fabricThread.Join(500);
            fabricSmall18.Clear();fabricOld18.Clear();      // the objects go with fabricRoot
            Fabric126Discard(ref fabricUpload36);
            Fabric126Discard(ref fabric126Next);
            fabric126Candidates.Clear();fabric126Valid=false;fabricPending=0;
            while(fabricDone.TryDequeue(out var built))built.Dispose();
            foreach(var live in fabricLive.Values){live.houses68?.Return68();live.houses68=null;if(live.nearMesh)Destroy(live.nearMesh);if(live.farMesh)Destroy(live.farMesh);}
            fabricLive.Clear();
            foreach(var kit in fabric.kits)kit.Release();
            foreach(var m in fabricMats)Destroy(m);
            foreach(var m in fabricPaints.Values)Destroy(m);
            fabricPaints.Clear();
            for(int i=0;i<fabricDayMats.Length;i++)
                if(fabric.slots[i].EndsWith("glass")){Destroy(fabricDayMats[i]);break;}
            FabricWearRelease();
            Shops12Release();
            Destroy(fabricPanes);Destroy(fabricMask);Destroy(fabricKitLight);Destroy(fabricDark);
            foreach(var television in fabricTelevisions)Destroy(television);
            Destroy(fabricPalette);
            fabric=null;
        }

        // ---------------------------------------------------------------- replacement
        // True for a game building (by its map anchor) that a record shell stands in for.
        bool FabricOwns(Vector2Int address)=>fabric!=null&&fabric.anchors.Contains(address);
        bool FabricOccupies(Vector2Int cell,Vector2 p,float margin){
            if(fabric==null||!fabric.touch.TryGetValue(cell,out var list))return false;
            foreach(int i in list)if(fabric.buildings[i].Holds(p,margin))return true;
            return false;
        }
        static readonly bool fabricTrace=Array.IndexOf(Environment.GetCommandLineArgs(),"-wallTrace")>=0;
        static float FabricTraceArg(int k,float other){
            var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,"-wallTrace")+k;
            return fabricTrace&&i<a.Length&&float.TryParse(a[i],NumberStyles.Float,CultureInfo.InvariantCulture,out float v)?v:other;
        }
        static readonly Vector2 fabricTraceAt=new Vector2(FabricTraceArg(1,0),FabricTraceArg(2,0));
        static readonly float fabricTraceReach=FabricTraceArg(3,8);
        static bool FabricOneFace(Vector3[] v,List<int> tris,int t){
            int same=0;
            for(int i=0;i<3;i++)for(int j=3;j<6;j++)if((v[tris[t+i]]-v[tris[t+j]]).sqrMagnitude<.0001f){same++;break;}
            if(same<2)return false;
            var a=Vector3.Cross(v[tris[t+1]]-v[tris[t]],v[tris[t+2]]-v[tris[t]]).normalized;
            var b=Vector3.Cross(v[tris[t+4]]-v[tris[t+3]],v[tris[t+5]]-v[tris[t+3]]).normalized;
            return Mathf.Abs(Vector3.Dot(a,b))>.99f;
        }
        // Runs inside the tile read (worker thread, or the main thread on a jump), before the landmark mesh is
        // collected: old footprints go, baked generic buildings lose their walls and roofs, new footprints arrive.
        void FabricReplace(WorldData.Tile tile,WorldData data){
            var set=fabric;
            if(set==null||!set.touch.TryGetValue(tile.cell,out var list))return;
            if(set.garages!=null)WashApron(tile);
            List<FabricBuilding> old=null;
            for(int i=tile.houses.Count-1;i>=0;i--){
                var f=tile.houses[i];
                if(!set.anchors.Contains(Address(f.center.x,f.center.y)))continue;
                var ring=f.poly;
                if(ring==null||ring.Length<3){
                    var u=new Vector2(f.cos,f.sin)*f.half.x;var v=new Vector2(-f.sin,f.cos)*f.half.y;
                    ring=new[]{f.center-u-v,f.center+u-v,f.center+u+v,f.center-u+v};
                }
                (old??=new List<FabricBuilding>()).Add(new FabricBuilding(ring));
                tile.houses.RemoveAt(i);
            }
            var surfaces=tile.surfaces;
            // The same neighbor can be tested against thousands of wall triangles.
            List<FabricBuilding> neighbors44=null;
            if(surfaces?.groups!=null)foreach(var other in tile.houses)
                if(other.poly!=null&&other.poly.Length>2)(neighbors44??=new List<FabricBuilding>()).Add(new FabricBuilding(other.poly));
            if(surfaces?.groups!=null)for(int g=0;g<surfaces.groupCount;g++){
                var tris=surfaces.groups[g];var v=surfaces.vertices;
                int n=tris.Count/3;var drop=new bool[n];
                for(int k=0;k<n;k++){
                    Vector3 q0=v[tris[k*3]],q1=v[tris[k*3+1]],q2=v[tris[k*3+2]],c=(q0+q1+q2)/3;
                    var p=new Vector2(c.x,-c.z);
                    bool inside=false;
                    foreach(int i in list)if(set.buildings[i].Holds(p,.8f)){inside=true;break;}
                    if(!inside&&old!=null)foreach(var b in old)if(b.Holds(p,.8f)){inside=true;break;}
                    // A whole wall of the old model may stand a little outside the surveyed ring; small things there
                    // (benches, meters, planters) are street furniture and stay, and so do the neighbours' walls.
                    // Awning edges and sign boards: long or thin, but overhead.
                    if(!inside&&(Vector3.Cross(q1-q0,q2-q0).sqrMagnitude>36||
                        c.y>data.Height(p)+2.1f&&Mathf.Max((q1-q0).sqrMagnitude,Mathf.Max((q2-q0).sqrMagnitude,(q2-q1).sqrMagnitude))>1.4f)){
                        foreach(int i in list)if(set.buildings[i].Holds(p,2.2f)){inside=true;break;}
                        if(inside&&neighbors44!=null)foreach(var other in neighbors44)
                            if(other.Holds(p,.5f)){inside=false;break;}
                    }
                    // Letters of an old sign are small, but nothing on the street hangs this high this close to a wall.
                    if(!inside&&c.y>data.Height(p)+4.4f){
                        foreach(int i in list)if(set.buildings[i].Holds(p,1.7f)){inside=true;break;}
                        if(inside&&neighbors44!=null)foreach(var other in neighbors44)
                            if(other.Holds(p,.5f)){inside=false;break;}
                    }
                    // An upright wall may reach far below ground: its top says whether it shows, not its middle.
                    float ground=data.Height(p);
                    drop[k]=inside&&(c.y>ground+.3f||Mathf.Max(q0.y,Mathf.Max(q1.y,q2.y))>ground+.5f&&
                        Mathf.Abs(Vector3.Cross(q1-q0,q2-q0).normalized.y)<.2f);
                    if(fabricTrace&&(p-fabricTraceAt).sqrMagnitude<fabricTraceReach*fabricTraceReach&&c.y>data.Height(p)+4)
                        Debug.Log($"AMHERST wall trace tile {tile.cell} group {g} at {p} y {c.y-data.Height(p):0.0} inside {inside} drop {drop[k]} corners {q0} {q1} {q2}");
                }
                // Both halves of a wall go together: half a wall is a wedge standing in the air.
                for(int k=0;k+1<n;k++)if(drop[k]!=drop[k+1]&&FabricOneFace(v,tris,k*3))drop[k]=drop[k+1]=true;
                // Flatten, do not remove: the street upload insists on one index per vertex.
                for(int k=0;k<n;k++)if(drop[k])tris[k*3+1]=tris[k*3+2]=tris[k*3];
            }
            foreach(int i in list){
                var b=set.buildings[i];
                if(b.cell!=tile.cell)continue;
                if(b==set.dealer78){DealerLot78.Walls78(tile);continue;}
                if(b.left)continue;
                // Keep the surveyed roof outline for replacement and seating above.
                if(b.solids!=null){tile.houses.AddRange(b.solids);continue;}
                tile.houses.Add(new WorldData.Footprint{center=(b.lo+b.hi)*.5f,half=(b.hi-b.lo)*.5f,cos=1,sin=0,poly=b.ring});
            }
        }

        // ---------------------------------------------------------------- streaming
        struct FabricAsk{internal Vector2Int cell;internal bool near;internal long fabric126Asked;}
        void FabricWork(){
            var reader=new FabricReader(fabric,Data);
            foreach(var ask in fabricAsks.GetConsumingEnumerable()){
                FabricBuilt built;
                try{built=reader.Read(ask.cell,ask.near);}
                catch(Exception e){
                    Debug.LogException(e);
                    built=new FabricBuilt{cell=ask.cell,near=ask.near};
                }
                built.fabric126Asked=ask.fabric126Asked;
                fabricDone.Enqueue(built);
            }
        }
        static float FabricGap(Vector2Int cell,Vector3 eye)=>
            Mathf.Sqrt(cellFootprint.SqrDistance(new Vector2(eye.x-(cell.x*144+72),-eye.z-(cell.y*144+72))));
        // Have the first two real shells in the scene for the warm-up draws.
        internal System.Collections.IEnumerator FabricWarm36(Vector2 at){
            if(Valley.Headless)yield break;
            Hitch130Front();
            yield return null;
            if(host!=null&&!Valley.Failed(Valley.Sys.Nature))yield return Hitch130WarmNature();
            if(fabric==null)yield break;
            fabricClock.Start();
            FabricGlassHour();
            FabricStream(new Vector3(at.x,0,-at.y),fabricClock.Elapsed.TotalMilliseconds);
            fabricClock.Stop();
            // Build reusable kit meshes while the first two requests are in flight.
            double start=Time.realtimeSinceStartupAsDouble;
            foreach(var kit in fabric.kits){
                int levels=kit.Large||FabricFull13(kit)>=FabricRange13(kit)?1:2;
                for(int lod=0;lod<levels;lod++){
                    if(kit.lods[lod].position.Length==0)continue;
                    int colors=kit.lods[lod].roles?fabric.schemes.Length/4:1;
                    for(int color=0;color<colors;color++){
                        for(int light=0;light<2;light++){
                            var batch=kit.Batch(color,light!=0,lod)??FabricMake(kit,color,light!=0,lod);
                            FabricCoat18(batch,false,0);
                            if(FabricGlazed18(batch))FabricCoat18(batch,true,0);
                        }
                        if(Time.realtimeSinceStartupAsDouble-start<.002)continue;
                        yield return null;
                        start=Time.realtimeSinceStartupAsDouble;
                    }
                }
            }
            while(fabricPending!=0){
                yield return null;
                fabricClock.Start();
                FabricUploads36(fabricClock.Elapsed.TotalMilliseconds+2,true);
                fabricClock.Stop();
            }
            // Create the starting windows and their LOD groups before control passes to the driver.
            bool left;
            do{
                fabricClock.Start();
                FabricFill18(fabricClock.Elapsed.TotalMilliseconds+2);
                fabricClock.Stop();
                left=false;
                foreach(var cell in fabricSmall18)if(cell.count<cell.made.Length){left=true;break;}
                if(left)yield return null;
            }while(left);
        }
        static void Fabric126Discard(ref FabricBuilt built){
            if(built==null)return;
            if(built.root36)Destroy(built.root36);
            if(built.mesh36)Destroy(built.mesh36);
            built.Dispose();built=null;
        }
        float Fabric126Priority(FabricBuilt built,out bool due){
            float gap=FabricGap(built.cell,fabricEye);
            due=gap<=FabricShow18+4;
            if(built.near)return gap;
            if(InTakeoff49(built.cell))return gap-1000;
            // The far renderer stays off under a finished near roof.
            if(due&&fabricLive.TryGetValue(built.cell,out var live)&&live.nearShown)due=false;
            return due?gap:Math.Max(gap,FabricShow18+4)+150;
        }
        void FabricUploads36(double until,bool covered){
            bool flight=host!=null&&host.Flying44;
            while(fabricPending!=0){
                // The worker owns the file. This poll never waits for a read to finish.
                Load13.Hitch130Begin(Load13.Hitch130Wait);
                if(fabricUpload36==null)fabricDone.TryDequeue(out fabricUpload36);
                if(fabricUpload36!=null&&fabricPending==2&&fabric126Next==null)fabricDone.TryDequeue(out fabric126Next);
                Load13.Hitch130End(Load13.Hitch130Wait);
                if(fabricUpload36==null)break;
                float priority=Fabric126Priority(fabricUpload36,out bool due);
                if(fabric126Next!=null){
                    float other=Fabric126Priority(fabric126Next,out bool nextDue);
                    if(due!=nextDue&&!flight&&!covered?nextDue:other<priority){
                        (fabricUpload36,fabric126Next)=(fabric126Next,fabricUpload36);
                        due=nextDue;
                    }
                }
                var built=fabricUpload36;
                due=due&&!covered&&!flight;
                double before=fabricClock.Elapsed.TotalMilliseconds;
                if(!due&&before>=until)break;
                if(fabricLog){
                    float gap=FabricGap(built.cell,fabricEye);
                    double age=(Stopwatch.GetTimestamp()-built.fabric126Asked)*1000.0/Stopwatch.Frequency;
                    if(built.fabric126Start==0){
                        built.fabric126Start=Time.frameCount+1;fabric126Window.starts++;
                        fabric126Window.queue=Math.Max(fabric126Window.queue,age);
                    }
                    fabric126Slice=new Fabric126Sample{cell=built.cell,near=built.near,gap=gap,lead=gap-FabricShow18,
                        start=built.fabric126Start-1,finish=-1,age=age};
                }
                long p13=Load13.Begin();
                bool done=FabricPublish(built,due?double.PositiveInfinity:until);
                Load13.End(Load13.FabricPublish,p13);
                double elapsed=fabricClock.Elapsed.TotalMilliseconds-before;
                if(fabricLog){
                    fabric126Window.slices++;
                    if(done){
                        fabric126Window.finishes++;
                        fabric126Slice.finish=Time.frameCount;
                        fabric126Window.wait=Math.Max(fabric126Window.wait,fabric126Slice.age+elapsed);
                        ref var worst=ref fabric126Window.worst;
                        if(worst.finish<0&&worst.cell==built.cell&&worst.near==built.near&&worst.start==fabric126Slice.start)
                            worst.finish=Time.frameCount;
                    }
                    if(elapsed>=fabricUploadWorst)fabric126Window.worst=fabric126Slice;
                }
                fabricUploadWorst=Math.Max(fabricUploadWorst,elapsed);
                if(!done)break;
                built.Dispose();fabricUpload36=fabric126Next;fabric126Next=null;fabricPending--;
                if(fabricPending==0)break;
            }
        }
        double FabricStream(Vector3 eye,double from){
            if((eye-fabricEye).sqrMagnitude>100*100)fabricHurry=Mathf.Max(fabricHurry,30);
            fabricEye=eye;
            var home=new Vector2Int(Mathf.FloorToInt(eye.x/144),Mathf.FloorToInt(-eye.z/144));
            double until=from+(fabricHurry>0?2:1.2);
            if(fabricHurry>0)fabricHurry--;
            Load13.Hitch130Begin(Load13.Hitch130PublishWork);
            FabricUploads36(until,false);
            Load13.Hitch130End(Load13.Hitch130PublishWork);
            Load13.Hitch130Begin(Load13.Hitch130Scan);
            FabricLive pending68=null;float distance68=float.PositiveInfinity;
            // Retire and switch.
            fabricDrop.Clear();
            foreach(var entry in fabricLive){
                var live=entry.Value;var key=entry.Key;
                int ring=Math.Max(Math.Abs(key.x-home.x),Math.Abs(key.y-home.y));
                float gap=FabricGap(key,eye);
                // Keep the detailed roof until its shell can take over.
                bool hold49=live.nearShown&&live.farMesh is null&&InTakeoff49(key);
                if(!hold49&&live.nearMesh is not null&&gap>FabricOut18){
                    Load13.Hitch130Begin(Load13.Hitch130Retire);
                    fabric126Valid=false;
                    FabricRetire18(live);
                    Hitch130Retire(live.near,live.nearMesh);
                    live.near=null;live.nearMesh=null;live.pieces.Clear();live.groups=null;live.lights=null;live.floors=null;live.nearAsked=false;live.nearShown=false;
                    FabricFarDrawn(live);
                    Load13.Hitch130End(Load13.Hitch130Retire);
                }
                bool show=hold49||live.nearMesh is not null&&gap<(live.nearShown?FabricOut18:FabricShow18);
                if(show!=live.nearShown&&live.near){
                    Load13.Hitch130Begin(Load13.Hitch130Activate);
                    Fabric126Show(live,show);
                    Load13.Hitch130End(Load13.Hitch130Activate);
                }
                if(show&&gap<distance68&&live.houses68 is Page68 page68&&page68.next68<page68.parts68.Count){
                    pending68=live;distance68=gap;
                }
                bool drawn=false;
                // Only this loop switches the far root. Avoid a native read per cell.
                int reach=live.hitch130Tower?TallCells:FarCells;
                if(live.fabric126FarRenderer is not null){
                    bool far=ring<=reach;
                    if(live.hitch130FarOn!=far){
                        Load13.Hitch130Begin(Load13.Hitch130Activate);
                        live.far.SetActive(far);live.hitch130FarOn=far;
                        Load13.Hitch130End(Load13.Hitch130Activate);
                    }
                    drawn=far&&!live.nearShown;
                }
                if(fabricLog){
                    if(live.nearShown)fabric126Window.near++;
                    if(drawn)fabric126Window.far++;
                    if(!live.nearShown&&gap<FabricShow18&&(live.nearAsked||gap<FabricAsk18)){
                        if(drawn)fabric126Window.covered++;
                        else fabric126Window.uncovered++;
                    }
                }
                if(ring>reach+2&&!(live.nearAsked&&!live.nearMesh)&&!(live.farAsked&&!live.farMesh))fabricDrop.Add(key);
            }
            if(fabricDrop.Count>0){
                Load13.Hitch130Begin(Load13.Hitch130Retire);
                foreach(var key in fabricDrop){
                    var live=fabricLive[key];
                    FabricRetire18(live);
                    if(live.near)Hitch130Retire(live.near,live.nearMesh);
                    if(live.far)Hitch130Retire(live.far,live.farMesh);
                    fabricLive.Remove(key);fabric126Valid=false;
                }
                Load13.Hitch130End(Load13.Hitch130Retire);
            }
            Load13.Hitch130End(Load13.Hitch130Scan);
            frames68++;
            if(pending68?.houses68!=null){
                Load13.Hitch130Begin(Load13.Hitch130Fittings);
                Upload68(pending68);
                Load13.Hitch130End(Load13.Hitch130Fittings);
            }
            Load13.Hitch130Begin(Load13.Hitch130Ask);
            // A jump can expose a cell before either request slot is free.
            if(fabricLog&&(fabric126Unasked>0||!fabric126Valid||home!=fabric126Home||FabricAsk18!=fabric126AskRange)){
                float due=Math.Min(FabricAsk18,FabricShow18);
                int radius=Math.Min(FarCells,Mathf.CeilToInt(due/144));
                for(int y=-radius;y<=radius;y++)for(int x=-radius;x<=radius;x++){
                    var key=home+new Vector2Int(x,y);
                    if(FabricGap(key,eye)<due&&!fabricLive.ContainsKey(key)&&fabric.cells.ContainsKey(key))fabric126Window.uncovered++;
                }
            }
            Fabric126Ask(home,eye);
            Load13.Hitch130End(Load13.Hitch130Ask);
            return until+(fabricHurry>0?4:.8);
        }
        // A cell can enter the near range anywhere inside this home square.
        struct Fabric126Candidate {
            internal Vector2Int key;
            internal FabricLive live;
            internal bool near,tower;
            internal bool Needed=>live==null||!live.farAsked||near&&!live.nearAsked;
        }
        readonly List<Fabric126Candidate> fabric126Candidates=new List<Fabric126Candidate>(512);
        Vector2Int fabric126Home;
        int fabric126Unasked;
        bool fabric126Valid,fabric126Flight,fabric126Takeoff;
        float fabric126AskRange,fabric126ShowRange;
        void Fabric126Collect(Vector2Int home,bool flight,bool takeoff){
            fabric126Candidates.Clear();
            fabric126Unasked=0;
            int reach=Mathf.CeilToInt(FabricAsk18/144);
            for(int j=-FarCells;j<=FarCells;j++)for(int i=-FarCells;i<=FarCells;i++){
                var key=home+new Vector2Int(i,j);
                if(!fabric.cells.ContainsKey(key))continue;
                fabricLive.TryGetValue(key,out var live);
                var item=new Fabric126Candidate{key=key,live=live,near=Math.Max(Math.Abs(i),Math.Abs(j))<=reach};
                if(item.near&&live==null)fabric126Unasked++;
                if(item.Needed)fabric126Candidates.Add(item);
            }
            // Keep the original tie order. Towers outside the square are last.
            foreach(var key in fabric.tall){
                int ring=Math.Max(Math.Abs(key.x-home.x),Math.Abs(key.y-home.y));
                if(ring<=FarCells||ring>TallCells)continue;
                fabricLive.TryGetValue(key,out var live);
                if(live==null||!live.farAsked)fabric126Candidates.Add(new Fabric126Candidate{key=key,live=live,tower=true});
            }
            fabric126Home=home;fabric126Flight=flight;fabric126Takeoff=takeoff;
            fabric126AskRange=FabricAsk18;fabric126ShowRange=FabricShow18;fabric126Valid=true;
            if(fabricLog)fabric126Window.rebuilds++;
        }
        void Fabric126Ask(Vector2Int home,Vector3 eye){
            if(fabricPending==2)return;
            bool flight=host!=null&&host.Flying44,takeoff=host!=null&&(host.Rising49||host.Switch30Strip);
            if(!fabric126Valid||home!=fabric126Home||flight!=fabric126Flight||takeoff!=fabric126Takeoff||
               FabricAsk18!=fabric126AskRange||FabricShow18!=fabric126ShowRange)Fabric126Collect(home,flight,takeoff);
            while(fabricPending<2){
                float best=float.PositiveInfinity;int at=-1;bool near=false;
                if(fabricLog)fabric126Window.searches++;
                for(int i=0;i<fabric126Candidates.Count;i++){
                    var item=fabric126Candidates[i];var live=item.live;
                    if(item.tower&&at>=0&&!fabric126Candidates[at].tower)break;
                    if(fabricLog){
                        fabric126Window.visits++;
                        if(live==null||!live.farAsked)fabric126Window.farVisits++;
                    }
                    float gap=FabricGap(item.key,eye),score=gap;
                    bool detail=false;
                    if(!item.tower){
                        if(takeoff&&(live==null||!live.nearMesh&&!live.farAsked)&&InTakeoff49(item.key))score-=1000;
                        else if(gap<FabricAsk18&&(live==null||!live.nearAsked))detail=true;
                        else if(live==null||!live.farAsked)score+=150;
                        else continue;
                    }
                    if(score<best){best=score;at=i;near=detail;}
                }
                if(at<0)break;
                var pick=fabric126Candidates[at];
                if(pick.live==null){
                    if(pick.near)fabric126Unasked--;
                    fabricLive[pick.key]=pick.live=new FabricLive{hitch130Tower=fabric.tall.Contains(pick.key)};
                }
                if(near)pick.live.nearAsked=true;else pick.live.farAsked=true;
                // Pending requests already own their slots. Completion updates this same live reference.
                if(pick.Needed)fabric126Candidates[at]=pick;
                else fabric126Candidates.RemoveAt(at);
                fabricPending++;
                fabricAsks.Add(new FabricAsk{cell=pick.key,near=near,fabric126Asked=fabricLog?Stopwatch.GetTimestamp():0});
            }
        }
        static readonly VertexAttributeDescriptor[] fabricLayout={
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.Tangent,VertexAttributeFormat.SNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,2)};
        const MeshUpdateFlags FabricQuiet=MeshUpdateFlags.DontNotifyMeshUsers|MeshUpdateFlags.DontResetBoneBounds;
        bool FabricPublish(FabricBuilt built,double until){
            if(!fabricLive.TryGetValue(built.cell,out var live)||built.slots==null||built.slots.Length==0)return true;
            if(built.near?live.nearMesh!=null:live.farMesh!=null)return true;
            long start=Load13.Begin();
            double before=fabricClock.Elapsed.TotalMilliseconds;
            bool copied;
            using(fabric126Copy.Auto())copied=FabricCopy36(built,until);
            Load13.End(Load13.FabricCopy,start);
            if(fabricLog)fabric126Slice.copy=fabricClock.Elapsed.TotalMilliseconds-before;
            if(!copied||fabricClock.Elapsed.TotalMilliseconds>=until)return false;
            var mesh=built.mesh36;
            if(!built.root36){
                using var paint=fabric126Paint.Auto();
                before=fabricClock.Elapsed.TotalMilliseconds;
                start=Load13.Begin();
                while(built.paint36<built.slots.Length){
                    int k=built.paint36++;
                    if(built.paints[k]<0){
                        if(built.slots[k]!=Shops12Book.First+Shops12Book.Fronts128Glass)continue;
                        Fronts128Glazing(built.slots[k]);
                    }else built.materials36[k]=FabricMaterial(built.slots[k],built.paints[k]);
                    if(fabricClock.Elapsed.TotalMilliseconds>=until){
                        Load13.End(Load13.FabricPaint,start);
                        if(fabricLog)fabric126Slice.paint=fabricClock.Elapsed.TotalMilliseconds-before;
                        return false;
                    }
                }
                built.root36=Make(fabricRoot,mesh.name,mesh,fabricMats[0]);
                built.root36.transform.position=new Vector3(built.cell.x*144+72,0,-(built.cell.y*144+72));
                if(built.near)built.root36.SetActive(false);
                Load13.End(Load13.FabricPaint,start);
                if(fabricLog)fabric126Slice.paint=fabricClock.Elapsed.TotalMilliseconds-before;
            }
            if(built.near){
                if(fabricClock.Elapsed.TotalMilliseconds>=until)return false;
                before=fabricClock.Elapsed.TotalMilliseconds;
                start=Load13.Begin();
                int children=live.pieces.Count;
                bool stood;
                using(fabric126Stand.Auto())stood=FabricStand(live,built,until);
                Load13.End(Load13.FabricStand,start);
                if(fabricLog){
                    fabric126Slice.stand=fabricClock.Elapsed.TotalMilliseconds-before;
                    fabric126Slice.children=live.pieces.Count;
                    fabric126Slice.added=live.pieces.Count-children;
                }
                if(!stood||fabricClock.Elapsed.TotalMilliseconds>=until)return false;
            }
            before=fabricClock.Elapsed.TotalMilliseconds;
            start=Load13.Begin();
            var go=built.root36;
            var mats=built.materials36;
            // The glass may have changed while the shell was hidden.
            for(int k=0;k<mats.Length;k++)if(built.paints[k]<0)mats[k]=fabricShown[built.slots[k]];
            var renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterials=mats;
            renderer.shadowCastingMode=built.near?ShadowCastingMode.On:ShadowCastingMode.Off;
            renderer.receiveShadows=built.near;
            // Bounced light keeps the simple block for good, so it has nothing to take in when the detailed one comes.
            if(built.near)renderer.Unbounced();
            var box=new Bounds(built.bounds.center+go.transform.position,built.bounds.size);
            Shops12Publish(built);
            if(built.near){
                FabricWearAttach(go,mesh,built);
                if(host?.season22!=null)try{SeasonRoofRead22(built,mesh,go.transform.position);}catch(System.Exception e){host.SeasonFault22(e);}
                Accept68(live,built.houses68);
                if(live.houses68==built.houses68)built.houses68=null;
                live.front22=built.fronts22;
                live.near=go;live.nearMesh=mesh;live.nearSlots=built.slots;live.nearPaints=built.paints;live.groups=built.groups;live.lights=built.lights;live.floors=built.treads36;live.bounds=box;
                if(Solid18.New&&live.groups!=null)FabricStand18(live);
                if(FabricGap(built.cell,fabricEye)<FabricShow18)Fabric126Show(live,true);
            }else{
                live.far=go;live.farMesh=mesh;live.farSlots=built.slots;live.farPaints=built.paints;
                live.fabric126FarRenderer=renderer;
                live.hitch130FarOn=go.activeSelf;
                FabricFarDrawn(live);
            }
            Load13.End(Load13.FabricFinish,start);
            if(fabricLog)fabric126Slice.finishMs=fabricClock.Elapsed.TotalMilliseconds-before-fabric126Slice.activate;
            return true;
        }
        bool FabricCopy36(FabricBuilt built,double until){
            if(!built.mesh36){
                built.mesh36=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=(built.near?"Fabric near ":"Fabric far ")+built.cell};
                built.mesh36.SetVertexBufferParams(built.vertexCount,fabricLayout);
                built.mesh36.SetIndexBufferParams(built.indexCount,IndexFormat.UInt32);
                if(fabricClock.Elapsed.TotalMilliseconds>=until)return false;
            }
            var mesh=built.mesh36;
            while(built.vertex36<built.vertexCount){
                int n=Math.Min(32768,built.vertexCount-built.vertex36);
                mesh.SetVertexBufferData(built.vertices,built.vertex36,built.vertex36,n,0,FabricQuiet);
                built.vertex36+=n;
                if(fabricClock.Elapsed.TotalMilliseconds>=until)return false;
            }
            while(built.index36<built.indexCount){
                int n=Math.Min(262144,built.indexCount-built.index36);
                mesh.SetIndexBufferData(built.indices,built.index36,built.index36,n,FabricQuiet);
                built.index36+=n;
                if(fabricClock.Elapsed.TotalMilliseconds>=until)return false;
            }
            if(built.materials36==null){
                mesh.SetSubMeshes(built.ranges36,FabricQuiet);
                mesh.bounds=built.bounds;
                if(built.near)FabricMipMetrics(mesh,built.paints);
                mesh.UploadMeshData(true);
                built.materials36=new Material[built.slots.Length];
            }
            return true;
        }
        void Fabric126Show(FabricLive live,bool show){
            using var activation=fabric126Activate.Auto();
            double before=fabricLog?fabricClock.Elapsed.TotalMilliseconds:0;
            live.near.SetActive(show);live.nearShown=show;
            FabricFarDrawn(live);
            if(fabricLog){
                fabric126Slice.activate=fabricClock.Elapsed.TotalMilliseconds-before;
                fabric126Window.activation=Math.Max(fabric126Window.activation,fabric126Slice.activate);
            }
        }
        // Not drawn while the detailed block stands there, yet still in Unity's ray structure.
        static void FabricFarDrawn(FabricLive live){
            var r=live.fabric126FarRenderer;
            if(r&&r.forceRenderingOff!=live.nearShown)r.forceRenderingOff=live.nearShown;
        }

        // Only tiled finishes use imported maps. Far shells, palette colours
        // and generated pane atlases alone have nothing to stream.
        static void FabricMipMetrics(Mesh mesh,int[] paints){
            foreach(int paint in paints)if(paint>=0){mesh.SetMipMetrics();return;}
        }

        // ---------------------------------------------------------------- kit pieces
        // How far a kit piece is drawn and how long it keeps its full shape, by its size on screen.
        static float FabricRange13(FabricKit kit)=>kit.distant?FabricKitDistant:
            Mathf.Clamp(Mathf.Max(kit.width,kit.height)*60,FabricKitRange,120)*gfx15Near;
        static float FabricFull13(FabricKit kit)=>Mathf.Clamp(Mathf.Max(kit.width,kit.height)*14,FabricKitLod0,70)*gfx15Near;
        void FabricDraw(Camera cam){
            if(fabric==null)return;
            fabricClock.Start();
            double from=fabricClock.Elapsed.TotalMilliseconds;
            Load13.Hitch130Begin(Load13.Hitch130Stream);
            Vector3 eye=cam.transform.position;
            Load13.Hitch130Begin(Load13.Hitch130Glass);
            FabricGlassHour();
            Load13.Hitch130End(Load13.Hitch130Glass);
            int slices=fabric126Window.slices;
#if AMHERST_TESTS
            int covered130=fabric126Window.covered,uncovered130=fabric126Window.uncovered;
#endif
            long s13=Load13.Begin();double until=FabricStream(eye,from);Load13.End(Load13.FabricStream,s13);
            Load13.Hitch130Begin(Load13.Hitch130Shops);
            Shops12Frame(cam);
            Load13.Hitch130End(Load13.Hitch130Shops);
            Load13.Hitch130End(Load13.Hitch130Stream);
#if AMHERST_TESTS
            Load13.Hitch130Count(Load13.Hitch130Covered,fabric126Window.covered-covered130);
            Load13.Hitch130Count(Load13.Hitch130Uncovered,fabric126Window.uncovered-uncovered130);
            Load13.Hitch130Count(Load13.Hitch130Pending,fabricPending);
#endif
            double streamed=fabricClock.Elapsed.TotalMilliseconds-from;
            fabricStreamWorst=Math.Max(fabricStreamWorst,streamed);
            float night=Valley.Night;
            fabricNight=night>.04f;
            FabricWindowLights(night);
            Load13.Hitch130Begin(Load13.Hitch130Small);
            FabricTend18(until);
            Load13.Hitch130End(Load13.Hitch130Small);
            Hitch130Drain(false);
            double spent=fabricClock.Elapsed.TotalMilliseconds-from;
            fabricClock.Stop();
            fabricSum+=spent;fabricFrames++;fabricWorst=Math.Max(fabricWorst,spent);
            if(fabricLog&&slices==fabric126Window.slices){fabric126Window.idle++;fabric126Window.idleMs+=spent;}
            if(fabricLog&&fabricFrames==240){
                if(!Load13.Hitch130Active)Hitch130Window();
                fabric126Window=default;
                fabricSum=fabricWorst=fabricUploadWorst=fabricStreamWorst=0;fabricFrames=0;fabricCollections=GC.CollectionCount(0);
            }
        }
        void Hitch130Window(){
            int near=0,far=0;
            foreach(var live in fabricLive.Values){if(live.nearShown)near++;else if(live.far)far++;}
            Debug.Log($"AMHERST fabric cpu mean {fabricSum/fabricFrames:F3} ms worst {fabricWorst:F2} ms, worst stream {fabricStreamWorst:F2} ms, worst upload {fabricUploadWorst:F2} ms, collections {GC.CollectionCount(0)-fabricCollections}, cells near {near} far {far}, small pieces {fabricStanding18} standing {fabricPooled18} spare");
            var w=fabric126Window;var s=w.worst;
            Debug.Log($"AMHERST fabric126 worst slice {s.cell} near {s.near} gap {s.gap:F1} lead {s.lead:F1} m age {s.age:F2} ms frames {s.start}/{s.finish} children {s.children} added {s.added} copy {s.copy:F3} paint {s.paint:F3} stand {s.stand:F3} finish {s.finishMs:F3} activate {s.activate:F3} ms, "+
                $"starts {w.starts} finishes {w.finishes} slices {w.slices} pending {fabricPending} max queue {w.queue:F2} ms request to finish {w.wait:F2} ms switch {w.activation:F3} ms, small {w.small} peak {w.smallMs:F3} ms backlog peak {w.backlog}, "+
                $"cell-frames near {w.near} far {w.far} missed reveal {w.covered+w.uncovered} far covered {w.covered} uncovered {w.uncovered}, searches {w.searches} visits {w.visits} far visits {w.farVisits} rebuilds {w.rebuilds}, no upload {w.idle} mean {w.idleMs/Math.Max(1,w.idle):F3} ms");
        }
        FabricBatch FabricMake(FabricKit kit,int scheme,bool lit,int lod){
            var shape=kit.lods[lod];
            int colour=shape.roles?scheme:0;
            var mesh=kit.meshes[lod*12+colour];
            if(!mesh){
                int count=shape.position.Length;
                Load13.Hitch130Count(Load13.Hitch130ColdKit);
                var verts=new NativeArray<FabricVertex>(count,Allocator.Temp,NativeArrayOptions.UninitializedMemory);
                for(int i=0;i<count;i++){
                    int c=shape.colour[i];
                    if(c>=65532)c=fabric.schemes[colour*4+c-65532];
                    verts[i]=FabricVertex.Make(shape.position[i],shape.normal[i*3],shape.normal[i*3+1],shape.normal[i*3+2],c,shape.uv[i]);
                }
                mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=$"Fabric {kit.name} {lod} {colour}"};
                mesh.SetVertexBufferParams(count,fabricLayout);
                var order=new NativeArray<uint>(shape.index,Allocator.Temp);
                int[] slots=shape.slots,counts=shape.counts;
                int tile=kit.name.StartsWith("win")||kit.name.StartsWith("dorm")?colour*5+lod:4;
                for(int s=0,start=0;s<slots.Length;start+=counts[s],s++){
                    if(!fabric.slots[slots[s]].EndsWith("glass"))continue;
                    for(int j=start;j<start+counts[s];j++){
                        int index=(int)order[j];var v=verts[index];
                        v.at=FabricVertex.Pane(tile,.5f+v.position.x/Mathf.Max(.3f,kit.width),v.position.y/Mathf.Max(.3f,kit.height));
                        verts[index]=v;
                    }
                }
                kit.paints[lod*12+colour]=FabricVertex.Group(fabric.periods,verts,order,ref slots,ref counts);
                kit.slots[lod*12+colour]=slots;
                mesh.SetVertexBufferData(verts,0,0,count);
                mesh.SetIndexBufferParams(order.Length,IndexFormat.UInt32);
                mesh.SetIndexBufferData(order,0,0,order.Length);
                mesh.subMeshCount=slots.Length;
                for(int k=0,at=0;k<slots.Length;k++){
                    mesh.SetSubMesh(k,new SubMeshDescriptor(at,counts[k]));at+=counts[k];
                }
                mesh.RecalculateBounds();
                FabricMipMetrics(mesh,kit.paints[lod*12+colour]);
                verts.Dispose();order.Dispose();
                mesh.UploadMeshData(true);
                kit.meshes[lod*12+colour]=mesh;
            }
            var batch=new FabricBatch{mesh=mesh,slots=kit.slots[lod*12+colour],paints=kit.paints[lod*12+colour],lit=lit};
            kit.batches[FabricKit.Key(colour,lit,lod)]=batch;
            return batch;
        }
    }

    struct FabricVertex {
        internal Vector3 position;
        internal uint normal,tangent;
        internal Vector2 at;     // UV0: the wall texture's tiles, or the colour's place in the palette
        internal Vector2 uv;     // UV1: metres on the face
        internal static Vector2 Pane(int rank,float x,float y)=>new Vector2(
            ((rank&15)*64+2+60*Mathf.Clamp01(x))/1024,((rank>>4)*64+2+60*Mathf.Clamp01(y))/1024);
        static uint Pack(int x,int y,int z,int w)=>(uint)((byte)x|(byte)y<<8|(byte)z<<16|(byte)w<<24);
        // Tangent follows u on the face (see mesh.py): level, to the right of the normal.
        internal static FabricVertex Make(Vector3 p,sbyte nx,sbyte ny,sbyte nz,int colour,Vector2 uv){
            float x=-nz,z=nx,length=Mathf.Sqrt(x*x+z*z);
            if(length<2.5f){x=127;z=0;}else{x*=127/length;z*=127/length;}
            return new FabricVertex{position=p,normal=Pack(nx,ny,nz,0),tangent=Pack((int)x,0,(int)z,-127),at=new Vector2(((colour&255)+.5f)/256f,((colour>>8)+.5f)/128f),uv=uv};
        }
        internal static int Colour(Vector2 at)=>(int)(at.y*128)*256+(int)(at.x*256);
        sealed class GroupScratch {
            internal readonly List<int> slot=new List<int>(),paint=new List<int>(),count=new List<int>();
            internal readonly Dictionary<int,List<uint>> by=new Dictionary<int,List<uint>>();
            internal readonly List<List<uint>> pool=new List<List<uint>>();
        }
        [ThreadStatic] static GroupScratch groupScratch;
        // One sub-mesh for each paint of a textured wall, and its vertices take the wall texture's tiles in UV0.
        internal static int[] Group(float[] periods,NativeArray<FabricVertex> vertices,NativeArray<uint> indices,ref int[] slots,ref int[] counts){
            var scratch=groupScratch??=new GroupScratch();
            var slot=scratch.slot;var paint=scratch.paint;var count=scratch.count;
            var by=scratch.by;var pool=scratch.pool;
            int used=0;
            try{
                for(int s=0,from=0;s<slots.Length;from+=counts[s],s++){
                    if(counts[s]==0)continue;
                    float period=periods[slots[s]];
                    if(period<=0){slot.Add(slots[s]);paint.Add(-1);count.Add(counts[s]);continue;}
                    for(int k=0;k<used;k++){
                        var reuse=pool[k];
                        reuse.Clear();
                        if(reuse.Capacity>65536)reuse.Capacity=0;
                    }
                    used=0;by.Clear();
                    for(int t=from;t+2<from+counts[s];t+=3){
                        int c=Colour(vertices[(int)indices[t]].at);
                        if(!by.TryGetValue(c,out var list)){
                            if(used==pool.Count)pool.Add(new List<uint>());
                            by[c]=list=pool[used++];
                        }
                        list.Add(indices[t]);list.Add(indices[t+1]);list.Add(indices[t+2]);
                    }
                    int o=from;
                    foreach(var pair in by){
                        slot.Add(slots[s]);paint.Add(pair.Key);count.Add(pair.Value.Count);
                        foreach(uint i in pair.Value){
                            indices[o++]=i;
                            var v=vertices[(int)i];v.at=v.uv/period;vertices[(int)i]=v;
                        }
                    }
                }
                slots=slot.ToArray();counts=count.ToArray();return paint.ToArray();
            }finally{
                for(int k=0;k<used;k++){
                    var reuse=pool[k];
                    reuse.Clear();
                    if(reuse.Capacity>65536)reuse.Capacity=0;
                }
                by.Clear();slot.Clear();paint.Clear();count.Clear();
            }
        }
    }
    sealed class FabricBuilding {
        internal Vector2[] ring,anchors;
        internal WorldData.Footprint[] solids;
        internal Vector2 lo,hi;
        internal Vector2Int cell;
        internal float datum=float.NaN;
        internal bool garage;
        internal bool omitShell=>left||garage;
        internal bool left;                 // left out: the woods shelter stands here (Shelter28Kit.cs)
        internal FabricBuilding(){}
        internal FabricBuilding(Vector2[] points){ring=points;Box();}
        internal void Box(){
            lo=hi=ring[0];
            foreach(var p in ring){lo=Vector2.Min(lo,p);hi=Vector2.Max(hi,p);}
        }
        internal bool Holds(Vector2 p,float margin){
            if(p.x<lo.x-margin||p.x>hi.x+margin||p.y<lo.y-margin||p.y>hi.y+margin)return false;
            bool inside=false;float m2=margin*margin;
            for(int i=0,j=ring.Length-1;i<ring.Length;j=i++){
                Vector2 a=ring[i],b=ring[j];
                if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
                var ab=b-a;
                float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(ab.sqrMagnitude,.0001f));
                if((a+ab*t-p).sqrMagnitude<m2)return true;
            }
            return inside;
        }
        // The ground the shell stands on: high enough not to bury the uphill wall, low enough that the 1.5 m
        // of foundation below zero still reaches the downhill side.
        internal float Datum(WorldData data){
            if(!float.IsNaN(datum))return datum;
            float low=float.PositiveInfinity,high=float.NegativeInfinity,sum=0;int n=0;
            for(int i=0,j=ring.Length-1;i<ring.Length;j=i++){
                float a=data.Height(ring[i]),b=data.Height((ring[i]+ring[j])*.5f);
                low=Mathf.Min(low,Mathf.Min(a,b));high=Mathf.Max(high,Mathf.Max(a,b));sum+=a+b;n+=2;
            }
            return datum=Mathf.Min(Mathf.Lerp(sum/n,high,.6f),low+1.35f);
        }
    }
    sealed class FabricShape {
        internal Vector3[] position;
        internal sbyte[] normal;
        internal ushort[] colour;
        internal Vector2[] uv;
        internal uint[] index;
        internal int[] slots,counts;
        internal bool roles;
    }
    struct FabricPiece {internal int rank,television;internal MeshRenderer view;internal FabricBatch batch;}
    // A small kit piece as objects (issue 118): the near shape, and the far one under it.
    struct FabricSmall18 {internal FabricGroup group;internal int index,worn,pool,television;internal bool glazed;internal LODGroup reach;internal MeshRenderer near,far;internal FabricBatch close,distant;}
    // The small pieces of one near cell: the first "count" of "made" stand; "group" and "index" point at the next one.
    sealed class FabricCell18Kits {internal FabricGroup[] groups;internal Bounds bounds;internal FabricSmall18[] made;internal int count,group,index;}
    // One shape of a kit piece in one colour scheme, shared by every piece that shows it.
    sealed class FabricBatch {
        internal Mesh mesh;
        internal int[] slots,paints;
        internal bool lit;
        internal Material[] plain18,lit18;     // for the objects: by day or unlit, and lit
        internal Material[][] televisions18;
        internal int stamp18;
    }
    sealed class FabricKit {
        internal string name;
        internal float width,height;
        internal bool wall,distant;
        // Bays, dormers, porticos, chimneys, roof plant: big enough to stop light, unlike a window flat on its wall.
        internal bool Large{get{
            if(large==0){
                Vector3 lo=Vector3.positiveInfinity,hi=Vector3.negativeInfinity;
                foreach(var p in lods[0].position){lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);}
                var s=hi-lo;large=Mathf.Max(s.x,Mathf.Max(s.y,s.z))>=2&&Mathf.Min(s.x,Mathf.Min(s.y,s.z))>=.5f?1:2;
            }
            return large==1;
        }}
        int large;
        internal readonly FabricShape[] lods=new FabricShape[2];
        internal readonly Mesh[] meshes=new Mesh[24];
        internal readonly int[][] slots=new int[24][],paints=new int[24][];     // of every sub-mesh
        internal readonly FabricBatch[] batches=new FabricBatch[48];
        internal static int Key(int scheme,bool lit,int lod)=>scheme*4+(lit?2:0)+lod;
        internal FabricBatch Batch(int scheme,bool lit,int lod)=>batches[Key(lods[lod].roles?scheme:0,lit,lod)];
        internal void Release(){foreach(var m in meshes)if(m)UnityEngine.Object.Destroy(m);}
    }
    sealed class FabricGroup {
        internal int kit,scheme;
        internal bool lit;
        internal Matrix4x4[] poses;
        internal bool stands;    // large pieces: objects of their own (FabricStand)
        internal byte[] rank;    // glazed pieces: which of them are lit at what hour (HomeHours.Lit)
    }
    struct FabricCell {internal Lake27Pages lake27;internal int first,count;internal uint nearAt,nearPacked,nearRaw,farAt,farPacked,farRaw;}

    // Everything read at start. Immutable afterwards (the datum cache writes the same value from any thread).
    sealed partial class FabricData {
        internal readonly string path;
        internal Color32[] palette;
        internal string[] slots;
        internal float[] periods;
        internal ushort[] schemes;
        internal FabricBuilding[] buildings;
        internal FabricKit[] kits;
        internal readonly Dictionary<Vector2Int,FabricCell> cells=new Dictionary<Vector2Int,FabricCell>();
        internal readonly Dictionary<Vector2Int,List<int>> touch=new Dictionary<Vector2Int,List<int>>();
        internal readonly HashSet<Vector2Int> anchors=new HashSet<Vector2Int>();
        internal readonly HashSet<Vector2Int> tall=new HashSet<Vector2Int>();
        // True where a record building stands on this map point.
        internal bool Covers(Vector2 p){
            if(touch.TryGetValue(WorldData.Cell(p),out var list))foreach(int i in list)if(buildings[i].Holds(p,.8f))return true;
            return false;
        }
        internal static byte[] Inflate(byte[] packed,int packedLength,byte[] raw,int rawLength){
            using(var input=new DeflateStream(new MemoryStream(packed,0,packedLength),CompressionMode.Decompress))
                for(int at=0;at<rawLength;){
                    int n=input.Read(raw,at,rawLength-at);
                    if(n==0)throw new EndOfStreamException("Truncated fabric page");
                    at+=n;
                }
            return raw;
        }
        internal FabricData(string file,int garagePaint=-1){
            this.garagePaint=garagePaint;
            path=file;
            using(var r=new BinaryReader(File.OpenRead(file))){
                if(r.ReadUInt32()!=0x31424146||r.ReadUInt32()!=1)throw new InvalidDataException("Expected FAB1");
                palette=new Color32[r.ReadInt32()];
                for(int i=0;i<palette.Length;i++)palette[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255);
                int ns=r.ReadByte();slots=new string[ns];periods=new float[ns];
                for(int i=0;i<ns;i++){slots[i]=System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));periods[i]=r.ReadSingle();}
                schemes=new ushort[48];
                for(int i=0;i<48;i++)schemes[i]=r.ReadUInt16();
                int nb=r.ReadInt32(),nc=r.ReadInt32(),packed=r.ReadInt32(),raw=r.ReadInt32();
                var dir=Inflate(r.ReadBytes(packed),packed,new byte[raw],raw);
                buildings=new FabricBuilding[nb];
                using(var d=new BinaryReader(new MemoryStream(dir))){
                    int shelter=0;
                    for(int i=0;i<nb;i++){
                        var b=buildings[i]=new FabricBuilding();
                        var origin=new Vector2(d.ReadSingle(),d.ReadSingle());
                        b.cell=WorldData.Cell(origin);
                        b.ring=new Vector2[d.ReadUInt16()];
                        for(int k=0;k<b.ring.Length;k++)b.ring[k]=origin+new Vector2(d.ReadSingle(),d.ReadSingle());
                        b.anchors=new Vector2[d.ReadByte()];
                        for(int k=0;k<b.anchors.Length;k++){
                            var a=b.anchors[k]=new Vector2(d.ReadSingle(),d.ReadSingle());
                            var key=new Vector2Int(Mathf.RoundToInt(a.x*10),Mathf.RoundToInt(a.y*10));
                            for(int u=-1;u<=1;u++)for(int v=-1;v<=1;v++)anchors.Add(key+new Vector2Int(u,v));
                        }
                        b.Box();
                        b.left=Shelter28Site.Stands((b.lo+b.hi)*.5f);if(b.left)shelter++;
                        var lo=WorldData.Cell(b.lo-Vector2.one*24);var hi=WorldData.Cell(b.hi+Vector2.one*24);
                        for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++){
                            var key=new Vector2Int(x,y);
                            if(!touch.TryGetValue(key,out var list))touch[key]=list=new List<int>();
                            list.Add(i);
                        }
                    }
                    // The survey drew the woods shelter as a closed house; a later bake must still find exactly that one.
                    if(garagePaint<0&&shelter!=1)Debug.LogWarning("AMHERST shelter28: "+shelter+" surveyed buildings stand where the woods shelter is, expected 1");
                    for(int i=0;i<nc;i++){
                        var key=new Vector2Int(d.ReadInt16(),d.ReadInt16());
                        cells.Add(key,new FabricCell{first=d.ReadInt32(),count=d.ReadUInt16(),
                            nearAt=d.ReadUInt32(),nearPacked=d.ReadUInt32(),nearRaw=d.ReadUInt32(),
                            farAt=d.ReadUInt32(),farPacked=d.ReadUInt32(),farRaw=d.ReadUInt32()});
                    }
                    if(d.BaseStream.Position<d.BaseStream.Length)ReadSolids(d);
                    if(garagePaint>=0)return;
                    LocateDealer78();
                }
            }
            kits=ReadKit(Path.Combine(Path.GetDirectoryName(file),"fabrickit.bin"));
            Lake27Add(Path.Combine(Path.GetDirectoryName(file),"lake"));
            AddGarages(Path.Combine(Path.GetDirectoryName(file),"garages.bin"));
            var towers=Path.Combine(Path.GetDirectoryName(file),"fabrictall.txt");
            if(File.Exists(towers))foreach(var line in File.ReadAllLines(towers)){
                var part=line.Split(' ');
                if(part.Length==2)tall.Add(new Vector2Int(int.Parse(part[0]),int.Parse(part[1])));
            }
        }
        // Optional COL1 section after the cell table, with map-space polygons.
        void ReadSolids(BinaryReader d){
            if(d.ReadUInt32()!=0x314c4f43)throw new InvalidDataException("Expected COL1");
            int count=d.ReadInt32();
            if(count<0||count>buildings.Length)throw new InvalidDataException("Invalid solid count");
            for(int i=0;i<count;i++){
                int index=d.ReadInt32(),parts=d.ReadByte();
                if((uint)index>=(uint)buildings.Length||parts==0||buildings[index].solids!=null)
                    throw new InvalidDataException("Invalid building solids");
                var polygons=new WorldData.Footprint[parts];
                for(int j=0;j<parts;j++){
                    int low=d.ReadByte(),n=d.ReadUInt16();
                    if(low>1||n<3||n>1024)throw new InvalidDataException("Invalid solid polygon");
                    var points=new Vector2[n];
                    for(int k=0;k<n;k++){
                        var p=new Vector2(d.ReadSingle(),d.ReadSingle());
                        if(!float.IsFinite(p.x)||!float.IsFinite(p.y)||!buildings[index].Holds(p,3))
                            throw new InvalidDataException("Solid outside building vicinity");
                        points[k]=p;
                    }
                    var shape=new FabricBuilding(points);
                    polygons[j]=new WorldData.Footprint{center=(shape.lo+shape.hi)*.5f,half=(shape.hi-shape.lo)*.5f,
                        cos=1,sin=0,poly=points,radiusAware=true,low=low!=0};
                }
                buildings[index].solids=polygons;
            }
            if(d.BaseStream.Position!=d.BaseStream.Length)throw new InvalidDataException("Trailing solid data");
        }
        static FabricKit[] ReadKit(string file){
            var all=File.ReadAllBytes(file);
            if(BitConverter.ToUInt32(all,0)!=0x31544b46)throw new InvalidDataException("Expected FKT1");
            int raw=BitConverter.ToInt32(all,4);
            var packed=new byte[all.Length-8];Buffer.BlockCopy(all,8,packed,0,packed.Length);
            using(var r=new BinaryReader(new MemoryStream(Inflate(packed,packed.Length,new byte[raw],raw)))){
                var kits=new FabricKit[r.ReadUInt16()];
                for(int i=0;i<kits.Length;i++){
                    var kit=kits[i]=new FabricKit{name=System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte())),
                        width=r.ReadSingle(),height=r.ReadSingle()};
                    int flags=r.ReadByte();kit.wall=(flags&1)!=0;kit.distant=(flags&2)!=0;
                    for(int l=0;l<2;l++){
                        int ns=r.ReadByte();
                        var pos=new List<Vector3>();var nrm=new List<sbyte>();var col=new List<ushort>();var uv=new List<Vector2>();var idx=new List<uint>();
                        var shape=kit.lods[l]=new FabricShape{slots=new int[ns],counts=new int[ns]};
                        for(int s=0;s<ns;s++){
                            shape.slots[s]=r.ReadByte();
                            int nv=r.ReadUInt16(),ni=r.ReadInt32();uint from=(uint)pos.Count;
                            for(int v=0;v<nv;v++)pos.Add(new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
                            for(int v=0;v<nv*3;v++)nrm.Add(r.ReadSByte());
                            for(int v=0;v<nv;v++){ushort c=r.ReadUInt16();col.Add(c);if(c>=65532)shape.roles=true;}
                            for(int v=0;v<nv;v++)uv.Add(new Vector2(r.ReadSingle(),r.ReadSingle()));
                            for(int v=0;v<ni;v++)idx.Add(from+r.ReadUInt16());
                            shape.counts[s]=ni;
                        }
                        shape.position=pos.ToArray();shape.normal=nrm.ToArray();shape.colour=col.ToArray();shape.uv=uv.ToArray();shape.index=idx.ToArray();
                    }
                }
                return kits;
            }
        }
    }

    sealed partial class FabricBuilt : IDisposable {
        internal long fabric126Asked;
        internal int fabric126Start;
        internal Vector2Int cell;
        internal bool near;
        internal NativeArray<FabricVertex> vertices;
        internal NativeArray<uint> indices;
        internal int vertexCount,indexCount;
        internal SubMeshDescriptor[] ranges36;
        internal Vector3[] treads36;
        // The main thread owns these cursors until the complete shell can replace the far one.
        internal Mesh mesh36;
        internal Material[] materials36;
        internal GameObject root36;
        internal int vertex36,index36,paint36,group36,pose36;
        internal int[] slots,counts,paints;
        internal Bounds bounds;
        internal FabricGroup[] groups;
        public void Dispose(){
            if(vertices.IsCreated)vertices.Dispose();
            if(indices.IsCreated)indices.Dispose();
            houses68?.Return68();houses68=null;
        }
    }

    // Lives on the worker thread; reuses its two page buffers.
    sealed partial class FabricReader {
        readonly FabricData set;
        readonly WorldData data;
        byte[] packed=new byte[1<<18],raw=new byte[1<<20];
        // Scratch reused per reader instance; Fabric126ReadCell copies out final arrays before returning.
        int[] readRuns,readVerts;
        float[] readDatum;
        readonly Dictionary<int,List<Matrix4x4>> readGroups=new Dictionary<int,List<Matrix4x4>>();
        readonly List<List<Matrix4x4>> readGroupPool=new List<List<Matrix4x4>>();
        readonly Dictionary<int,List<byte>> readRanks=new Dictionary<int,List<byte>>();
        readonly List<List<byte>> readRankPool=new List<List<byte>>();
        internal FabricReader(FabricData set,WorldData data){this.set=set;this.data=data;}
        internal FabricBuilt Read(Vector2Int key,bool near){
            var cell=set.cells[key];
            int packedLength=(int)(near?cell.nearPacked:cell.farPacked),rawLength=(int)(near?cell.nearRaw:cell.farRaw);
            if(packed.Length<packedLength)packed=new byte[packedLength*2];
            if(raw.Length<rawLength)raw=new byte[rawLength*2];
            using(var file=new FileStream(cell.lake27?.path??set.path,FileMode.Open,FileAccess.Read,FileShare.Read)){
                file.Position=near?cell.nearAt:cell.farAt;
                for(int at=0;at<packedLength;){
                    int n=file.Read(packed,at,packedLength-at);
                    if(n==0)throw new EndOfStreamException("Truncated fabric file");
                    at+=n;
                }
            }
            FabricData.Inflate(packed,packedLength,raw,rawLength);
            var built=new FabricBuilt{cell=key,near=near};
            try{return Fabric126ReadCell(built,cell,key,near);}
            catch{built.Dispose();throw;}
        }
        FabricBuilt Fabric126ReadCell(FabricBuilt built,FabricCell cell,Vector2Int key,bool near){
            float step=BitConverter.ToSingle(raw,0);
            int ns=raw[4],o=5,nv=0,ni=0;
            built.slots=new int[ns];built.counts=new int[ns];
            if(readRuns==null||readRuns.Length<ns){readRuns=new int[ns];readVerts=new int[ns];}
            var runs=readRuns;var verts=readVerts;
            for(int s=0;s<ns;s++){
                built.slots[s]=raw[o];runs[s]=BitConverter.ToUInt16(raw,o+1);
                verts[s]=BitConverter.ToInt32(raw,o+3);built.counts[s]=BitConverter.ToInt32(raw,o+7);
                nv+=verts[s];ni+=built.counts[s];o+=11;
            }
            built.vertexCount=nv;built.indexCount=ni;
            built.vertices=new NativeArray<FabricVertex>(nv,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
            built.indices=new NativeArray<uint>(ni,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
            int paint=set.garagePaint>=0?set.garagePaint:cell.lake27?.paint??0;
            if(readDatum==null||readDatum.Length<cell.count)readDatum=new float[cell.count];
            var datum=readDatum;
            for(int b=0;b<cell.count;b++)datum[b]=set.buildings[cell.first+b].Datum(data);
            Vector3 lo=Vector3.positiveInfinity,hi=Vector3.negativeInfinity;
            var outVerts=built.vertices;var outIndex=built.indices;
            int vertex=0,index=0;
            homeFound.Clear();homeDoors.Clear();
            if(near&&set.garagePaint<0)Begin68(built,cell);
            for(int s=0;s<ns;s++){
                int table=o;o+=runs[s]*8;
                int count=verts[s],indexCount=built.counts[s];
                int pos=o,nrm=pos+count*6,col=nrm+count*3,uv=col+count*2,idx=uv+count*4;
                o=idx+indexCount*2;
                int v=0,k=0;
                for(int run=0;run<runs[s];run++){
                    int building=BitConverter.ToUInt16(raw,table+run*8),rv=BitConverter.ToUInt16(raw,table+run*8+2),ri=BitConverter.ToInt32(raw,table+run*8+4);
                    float ground=datum[building];
                    if(set.buildings[cell.first+building].omitShell){        // no shell: flat triangles, nothing to see or hit
                        for(int i=0;i<ri;i++,k++)outIndex[index++]=(uint)vertex;
                        for(int i=0;i<rv;i++,v++)outVerts[vertex++]=default;
                        continue;
                    }
                    int paneFrom=index;
                    bool walked=near&&(set.slots[built.slots[s]]=="wood"||set.slots[built.slots[s]]=="stone");
                    for(int i=0;i<ri;i++,k++)outIndex[index++]=(uint)(vertex+BitConverter.ToUInt16(raw,idx+k*2));
                    for(int i=0;i<rv;i++,v++){
                        var p=new Vector3(BitConverter.ToInt16(raw,pos+v*6)*step,BitConverter.ToInt16(raw,pos+v*6+2)*step+ground,BitConverter.ToInt16(raw,pos+v*6+4)*step);
                        lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);
                        outVerts[vertex++]=FabricVertex.Make(p,(sbyte)raw[nrm+v*3],(sbyte)raw[nrm+v*3+1],(sbyte)raw[nrm+v*3+2],
                            paint+BitConverter.ToUInt16(raw,col+v*2),new Vector2(BitConverter.ToInt16(raw,uv+v*4)*.01f,BitConverter.ToInt16(raw,uv+v*4+2)*.01f));
                    }
                    if(set.garagePaint>=0)continue;
                    if(near)Shell68(built,building,set.slots[built.slots[s]],ground,paneFrom,ri);
                    if(near&&FrontSite22.Reading)try{FrontShell22(built,built.slots[s],building,ground,paneFrom,ri);}catch(System.Exception e){FrontSite22.Fail(e);}
                    if(walked)for(int t=paneFrom;t+2<index;t+=3)
                        NoteFloor(built,key,ground,outVerts[(int)outIndex[t]],outVerts[(int)outIndex[t+1]],outVerts[(int)outIndex[t+2]]);
                    if(set.slots[built.slots[s]].EndsWith("glass"))HomePanes(built,key,building,ground,paneFrom,ri);
                    Shops12Note(s,building,paneFrom,ri);
                }
            }
            if(nv==0||lo.x>hi.x){lo=hi=Vector3.zero;}      // or every building here is left out
            if(set.garagePaint>=0)return built; // Freestanding geometry, no kit pieces.
            Shops12Apply(built,key,datum);
            AddGaragePage(built,key,near);
            // Include projecting signs and awnings in both page bounds.
            for(int i=nv;i<built.vertexCount;i++){
                var p=built.vertices[i].position;
                lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);
            }
            if(near)built.paints=FabricVertex.Group(set.periods,built.vertices,built.indices,ref built.slots,ref built.counts);
            else{
                // Far shells also have source slots whose triangles were reassigned.
                int used=0;
                for(int s=0;s<built.slots.Length;s++)if(built.counts[s]>0){
                    built.slots[used]=built.slots[s];built.counts[used++]=built.counts[s];
                }
                Array.Resize(ref built.slots,used);Array.Resize(ref built.counts,used);
                built.paints=new int[used];Array.Fill(built.paints,-1);
            }
            built.bounds=new Bounds((lo+hi)*.5f,hi-lo);
            int np=BitConverter.ToInt32(raw,o);o+=4;
            if(np>0){
                int bld=o,kit=bld+np*2,scheme=kit+np*2,lit=scheme+np,x=lit+np,y=x+np*2,z=y+np*2,yaw=z+np*2,sx=yaw+np*2,sz=sx+np*2;
                var groups=readGroups;
                var centre=new Vector2(key.x*144+72,key.y*144+72);
                var ranks=readRanks;
                int groupUsed=0,rankUsed=0;
                try{
                    for(int i=0;i<np;i++){
                        if(set.buildings[cell.first+BitConverter.ToUInt16(raw,bld+i*2)].omitShell)continue;
                        var at=new Vector3(centre.x+BitConverter.ToInt16(raw,x+i*2)*step,
                            datum[BitConverter.ToUInt16(raw,bld+i*2)]+BitConverter.ToInt16(raw,y+i*2)*step,
                            -centre.y+BitConverter.ToInt16(raw,z+i*2)*step);
                        var pose=Matrix4x4.TRS(at,Quaternion.Euler(0,BitConverter.ToUInt16(raw,yaw+i*2)*(360f/65536),0),
                            new Vector3(BitConverter.ToUInt16(raw,sx+i*2)*.001f,BitConverter.ToUInt16(raw,sz+i*2)*.001f,1));
                        int number=BitConverter.ToUInt16(raw,kit+i*2);
                        if(cell.lake27!=null)number=cell.lake27.kits[number];
                        int code=number*32+raw[scheme+i]*2+raw[lit+i];
                        if(!groups.TryGetValue(code,out var list)){
                            if(groupUsed==readGroupPool.Count)readGroupPool.Add(new List<Matrix4x4>());
                            groups[code]=list=readGroupPool[groupUsed++];
                        }
                        list.Add(pose);
                        if(!near)continue;
                        var piece=set.kits[code/32];
                        long kitStart68=System.Diagnostics.Stopwatch.GetTimestamp();
                        Kit68(BitConverter.ToUInt16(raw,bld+i*2),piece,pose,datum);
                        built.houses68.ticks68+=System.Diagnostics.Stopwatch.GetTimestamp()-kitStart68;
                        if(FrontSite22.Reading)try{FrontKit22(built,piece,BitConverter.ToUInt16(raw,bld+i*2),datum,pose);}catch(System.Exception e){FrontSite22.Fail(e);}
                        int home=BitConverter.ToUInt16(raw,bld+i*2);
                        if(piece.name=="sconce"){
                            // The front pane spans 3 to 21 cm above the mount, 142 mm out.
                            Porch158Lamp(built,home,pose.MultiplyPoint3x4(new Vector3(0,.12f,-.144f)),pose.MultiplyVector(Vector3.back).normalized);
                            if(lots68[home]!=null)lots68[home].porch158Sconce=true;
                        }
                        if(piece.name.StartsWith("door_")&&pose.m13-datum[home]<2.6f)homeDoors.Add(home);
                        if(!HomeGlazed(piece.name))continue;
                        byte rank=HomePiece(piece,key,home,datum[home],pose);
                        if(!ranks.TryGetValue(code,out var of)){
                            if(rankUsed==readRankPool.Count)readRankPool.Add(new List<byte>());
                            ranks[code]=of=readRankPool[rankUsed++];
                        }
                        of.Add(rank);
                    }
                    built.groups=new FabricGroup[groups.Count];
                    int n=0;
                    foreach(var g in groups)built.groups[n++]=new FabricGroup{kit=g.Key/32,scheme=(g.Key>>1)&15,lit=(g.Key&1)!=0,poses=g.Value.ToArray(),
                        rank=ranks.TryGetValue(g.Key,out var r)?r.ToArray():null};
                }finally{
                    for(int i=0;i<groupUsed;i++){
                        var list=readGroupPool[i];list.Clear();
                        if(list.Capacity>4096)list.Capacity=0;
                    }
                    for(int i=0;i<rankUsed;i++){
                        var list=readRankPool[i];list.Clear();
                        if(list.Capacity>4096)list.Capacity=0;
                    }
                    groups.Clear();ranks.Clear();
                }
            }
            if(near){FabricWearSills(built);built.lights=homeFound.ToArray();built.treads36=FabricFloors(built);}
            // Unity derives each paint's bounds and vertex span from its final indices in SetSubMeshes.
            built.ranges36=new SubMeshDescriptor[built.slots.Length];
            for(int s=0,at=0;s<built.slots.Length;at+=built.counts[s],s++)
                built.ranges36[s]=new SubMeshDescriptor(at,built.counts[s]);
            return built;
        }
    }
}
