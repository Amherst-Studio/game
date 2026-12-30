using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Amherst.WorldData;

namespace Amherst
{
    // Ambient pedestrians. They live on the walk raster (FolkWalks), dress from
    // FolkLooks and are drawn in three tiers: the nearest few are full traveler
    // rigs with planted feet and shadows, the rest are pose-baked instanced
    // meshes. Every choice comes from Valley.Hash01 of a person's serial number.
    public sealed partial class Homecoming
    {
        enum FolkState { Walking, Standing, Waiting, Crossing, Sitting }
        sealed partial class Folk {
            public bool alive,jogger;
            public int id,rig,look,partner=-1,near=-1;
            public FolkState state;
            public Vector2 map,vel,goal,from;
            public float heading,want,speed,pace,scale,phase,lift,clock,think,look2,hidden,side;
            internal int poseTick71,poseFrame71;
            internal float visit71;
            internal Rooms19Visit shop71;
            internal Vector2 curb100,guard100,otherGuard100;
            internal int slot100;
            internal float seekAgain107;
        }
        // Four separated crowds, with room for encounters and all twelve faction members.
        internal const int FolkCapacity=352;
        const int CrowdLimit99=FolkCapacity-16-12;
        int CrowdRoom99=>CrowdLimit99-(folkAlive-Factions28Bodies);
        float CrowdScale99=>Mathf.Lerp(.45f,1,Mathf.InverseLerp(.5f,1,CrowdQuality71));
        static readonly float[] downtown99={12,7,2,2,8,30,58,78,100,110,100,110,110,75,60,60,60,25,12};
        int folkRigsPerPerson=3;
        const float FolkNearRange=30,FolkMidRange=55,FolkDrawRange=135,FolkRetire=120;
        Folk[] folks;
        FolkWalks folkWalks;
        FolkLooks folkLooks;
        Transform folkRoot;
        CastRig[] folkPool;
        SkinnedMeshRenderer[] folkSkins;
        int[] folkPoolUser,folkPoolLook;
        readonly Neighborhood.Car10Pose[] folkOne=new Neighborhood.Car10Pose[1];
        readonly List<Vector2> folkSpotScratch=new List<Vector2>();
        readonly float[] folkNearDistance=new float[8];
        readonly int[] folkNearPick=new int[8];
        int folkSerial,folkAlive,folkTarget,folkSpawnSerial,folkPrefill;
        float folkCheck,folkScale=1;
#if AMHERST_TESTS
        internal bool townBaseline71;
        bool Crowd71=>!townBaseline71;
        int folk127Peak,folk127Snapshots,folk127Stamp=-1;
        // Count distinct snapshots seen by the simulation. Several packets can arrive in one tick.
        void Folk127Sample(){
            if(!coop16On){folk127Stamp=-1;return;}
            folk127Peak=Mathf.Max(folk127Peak,folkAlive);
            int stamp=coop16Client&&coop16FolkHeard?coop16FolkStamp:-1;
            if(stamp>=0&&stamp!=folk127Stamp)folk127Snapshots++;
            folk127Stamp=stamp;
        }
#else
        bool Crowd71=>true;
#endif
        Vector2 folkCentre;
        bool folkReady,folkAnnounced,streetFill;
        // counters read by the probe
        int folkCrossings,folkNearCount,folkDrawnMid,folkDrawnFar;
        double folkCostSum,folkCostPeak;int folkCostFrames,folkHitches,folkGc;
        // Where the tick went: surveying, then spawning, then stepping.
        double folkCellsMs,folkSpawnMs;Vector4 folkPeakParts;
        readonly System.Diagnostics.Stopwatch folkWatch=new System.Diagnostics.Stopwatch();
        double folkTickCost;
#if AMHERST_TESTS
        // Where the crowd's time goes, for the tests: summed since the last reset.
        static readonly string[] folkPartNames105={"round","lawn","cells","check","spawn","street","rag","step","publish","rigs","people","disc","kit","routine"};
        readonly double[] folkPart105=new double[14];
        readonly long[] stepPart105=new long[7];
        long stepMark105;int stepCount105;
        double folkMark105;
        string FolkParts105(){
            var text=new System.Text.StringBuilder();
            int off=0,still=0;
            foreach(var f in folks){
                if(!f.alive||f.state!=FolkState.Walking||f.park100!=null||folkWalks.Kind(f.map)!=FolkWalks.None)continue;
                off++;if(f.vel.sqrMagnitude<.01f)still++;
            }
            text.Append("off=").Append(off).Append(" offstill=").Append(still).Append(' ');
            string[] steps={"early","steer","seek","near","move","apart","left"};
            text.Append("steers=").Append((stepCount105/(float)Mathf.Max(1,folkCostFrames)).ToString("F1",System.Globalization.CultureInfo.InvariantCulture)).Append(" [");
            for(int i=0;i<steps.Length;i++)
                text.Append(steps[i]).Append('=').Append((stepPart105[i]*1000.0/System.Diagnostics.Stopwatch.Frequency/Mathf.Max(1,folkCostFrames)).ToString("F3",System.Globalization.CultureInfo.InvariantCulture)).Append(i<steps.Length-1?" ":"] ");
            for(int i=0;i<folkPart105.Length;i++)
                text.Append(folkPartNames105[i]).Append('=').Append((folkPart105[i]/Mathf.Max(1,folkCostFrames)).ToString("F3",System.Globalization.CultureInfo.InvariantCulture)).Append(' ');
            // The slowest frame: cells, spawning and streets, walking, garbage collections; the rest is drawing.
            return text.Append("peak=").Append(folkPeakParts.ToString("F2")).ToString();
        }
#endif
        [System.Diagnostics.Conditional("AMHERST_TESTS")]
        void StepMark105(int part){
#if AMHERST_TESTS
            long now=System.Diagnostics.Stopwatch.GetTimestamp();
            if(part>=0)stepPart105[part]+=now-stepMark105;
            if(part==1)stepCount105++;
            stepMark105=now;
#endif
        }
        [System.Diagnostics.Conditional("AMHERST_TESTS")]
        void FolkMark105(int part){
#if AMHERST_TESTS
            double now=folkWatch.Elapsed.TotalMilliseconds;
            if(folkCostFrames==0&&(part==0||part==9)){
                System.Array.Clear(folkPart105,0,folkPart105.Length);System.Array.Clear(stepPart105,0,stepPart105.Length);stepCount105=0;
            }
            folkPart105[part]+=now-(part==0||part==9?0:folkMark105);folkMark105=now;
#endif
        }

        IEnumerator<object> FolkStart(){
            if(activePerson==null)yield break;
            float began=Time.realtimeSinceStartup;
            double until=Time.realtimeSinceStartupAsDouble+.006;
            folkRoot=new GameObject("Townsfolk").transform;
            folkWalks=new FolkWalks(this);
            folks=new Folk[FolkCapacity];
            for(int i=0;i<folks.Length;i++)folks[i]=new Folk();
            Folk9Sizes();
            int pooled=FolkLooks.Rigs*folkRigsPerPerson;
            folkPool=new CastRig[pooled];folkSkins=new SkinnedMeshRenderer[pooled];folkPoolUser=new int[pooled];folkPoolLook=new int[pooled];
            foreach(var step in Folk9Pool()){
                if(Time.realtimeSinceStartupAsDouble<until)continue;
                yield return null;
                until=Time.realtimeSinceStartupAsDouble+.006;
            }
            folkLooks=new FolkLooks();
            Folk9Materials();
            bool tiers=!coop16ServerOn;
            if(tiers&&StreetLife&&!Valley.Headless)Load104();
            if(StreetLife){streetKit=new StreetKit();if(!streetKit.Build())streetKit=null;}
            yield return null;
            var baked=tiers?new Mesh():null;
            try{foreach(var step in FolkBake(baked))yield return null;}
            finally{if(tiers)Destroy(baked);}
            if(StreetLife&&!Valley.Headless)Park100ArtStart();
            folkReady=true;folkPrefill=3;
            if(RoutineOn22)try{RoutineStart22();}catch(System.Exception e){RoutineFault22(e);}
            Rag10Init();
            Debug.Log($"AMHERST folk ready: {folkLooks.materials.Length} looks, {(StreetLife?FolkLooks.Frames:FolkLooks.BaseFrames)} poses x {(tiers?2:0)} tiers x {FolkLooks.Rigs} bodies ({folkLooks.Triangles0}/{folkLooks.Triangles1} tris), "+
                $"{folkPool.Length} pooled rigs, setup {(Time.realtimeSinceStartup-began)*1000:F0} ms");
        }
        System.Collections.IEnumerable FolkBake(Mesh baked){
            double until=Time.realtimeSinceStartupAsDouble+.006;
            // The server needs the same pose samples and attachments, even for shared frames.
            bool tiers=baked!=null;
            int bakes=0,outputs=0,anchors=0;
            var vertices=tiers?new List<Vector3>(20000):null;
            var normals=tiers?new List<Vector3>(20000):null;
            var tangents=tiers?new List<Vector4>(20000):null;
            var uvs=tiers?new List<Vector2>(20000):null;
            for(int rig=0;rig<FolkLooks.Rigs;rig++){
                var person=folkPool[rig*folkRigsPerPerson];
                if(tiers)Collar175Fit(rig,person);
                var reduced=tiers&&wardrobe105!=null?new Pose105[Shapes105]:null;
                if(reduced!=null)foreach(var step in Sew105(person,rig,reduced)){
                    if(Time.realtimeSinceStartupAsDouble<until)continue;
                    yield return null;until=Time.realtimeSinceStartupAsDouble+.006;
                }
                SkinnedMeshRenderer skin=null;
                Vector3[] v=null,n=null;Vector4[] t=null;
                int[][] subs=null;float[] coarse=null,rough=null;
                if(tiers){
                    skin=person.person.mid;
                    var shared=skin.sharedMesh;
                    // Both reductions finish before the next pose reuses these arrays.
                    v=new Vector3[shared.vertexCount];n=new Vector3[v.Length];t=new Vector4[v.Length];
                    shared.GetUVs(0,uvs);
                    subs=new int[shared.subMeshCount][];
                    coarse=new float[subs.Length];rough=new float[subs.Length];
                    for(int s=0;s<subs.Length;s++){
                        subs[s]=shared.GetTriangles(s);
                        rough[s]=.10f;
                    }
                }
                person.body.SetParent(folkRoot,false);
                person.body.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                person.body.gameObject.SetActive(true);
                FolkLooks.Reduction fine=null,far=null;
                // Frame -1 is the standing pose that defines the clusters.
                int frames=StreetLife?FolkLooks.Frames:FolkLooks.BaseFrames;
                for(int f=-1;f<frames;f++){
                    if(Time.realtimeSinceStartupAsDouble>=until){
                        person.body.gameObject.SetActive(false);
                        yield return null;
                        until=Time.realtimeSinceStartupAsDouble+.006;
                        person.body.gameObject.SetActive(true);
                    }
                    if(f>=0&&Folk9Share(f)!=f){
                        int same=Folk9Share(f);
                        if(reduced!=null)for(int s=0;s<Shapes105;s++)wardrobe105.poses[rig,s,f]=wardrobe105.poses[rig,s,same];
                        if(tiers){
                            folkLooks.meshes[rig,0,f]=folkLooks.meshes[rig,0,same];folkLooks.meshes[rig,1,f]=folkLooks.meshes[rig,1,same];
                        }
                        wearChest[rig,f]=wearChest[rig,same];wearHead[rig,f]=wearHead[rig,same];wearHand[rig,f]=wearHand[rig,same];
                        anchors+=3;
                        continue;
                    }
                    Folk9Frame(person,rig*folkRigsPerPerson,rig,f<0||f>=FolkLooks.FirstPark?FolkLooks.FirstIdle:f);
                    if(f>=FolkLooks.FirstPark)Park100Bake(person,3+f-FolkLooks.FirstPark);
                    if(f>=0){WearAnchor(person,rig,f);anchors+=3;}
                    if(!tiers)continue;
                    skin.BakeMesh(baked,true);bakes++;
                    baked.GetVertices(vertices);baked.GetNormals(normals);baked.GetTangents(tangents);
                    var pose=skin.transform.localToWorldMatrix;
                    vertices.CopyTo(v);normals.CopyTo(n);tangents.CopyTo(t);
                    for(int i=0;i<v.Length;i++){
                        v[i]=pose.MultiplyPoint3x4(v[i]);
                        n[i]=pose.MultiplyVector(n[i]).normalized;
                        Vector3 along=pose.MultiplyVector(t[i]).normalized;
                        t[i]=new Vector4(along.x,along.y,along.z,t[i].w);
                    }
#if AMHERST_TESTS
                    if(reduced!=null)Check104(rig,f,v,skin,baked);
#endif
                    if(f<0){
                        var uv=uvs.ToArray();
                        fine=new FolkLooks.Reduction(v,uv,subs,coarse);
                        far=new FolkLooks.Reduction(v,uv,subs,rough,collar175:Collar175Pins(v,uv));
                        continue;
                    }
                    if(reduced!=null)Bake105(rig,f,skin,reduced,baked);
                    folkLooks.meshes[rig,0,f]=fine.Apply(v,n,t);folkLooks.meshes[rig,1,f]=far.Apply(v,n,t);
                    folkLooks.Own(folkLooks.meshes[rig,0,f]);folkLooks.Own(folkLooks.meshes[rig,1,f]);
                    outputs+=2;
                }
                if(reduced!=null)foreach(var pose in reduced)if(pose!=null)Destroy(pose.source);
                if(tiers){
                    folkLooks.Triangles0=Mathf.Max(folkLooks.Triangles0,fine.TriangleCount);
                    folkLooks.Triangles1=Mathf.Max(folkLooks.Triangles1,far.TriangleCount);
                }
                person.body.gameObject.SetActive(false);
            }
            if(Valley.Testing){
                // Include shared frames so guest and server logs can compare every attachment.
                int hash=17;
                for(int rig=0;rig<FolkLooks.Rigs;rig++)for(int f=0;f<(StreetLife?FolkLooks.Frames:FolkLooks.BaseFrames);f++){
                    hash=unchecked(hash*31+wearChest[rig,f].GetHashCode());
                    hash=unchecked(hash*31+wearHead[rig,f].GetHashCode());
                    hash=unchecked(hash*31+wearHand[rig,f].GetHashCode());
                }
                Debug.Log($"AMHERST folk127 tier bakes {bakes} meshes {outputs} anchors {anchors} hash {hash:X8}");
            }
        }
        partial void Rag10Tick(float dt);
        partial void FolkDispose(){
#if AMHERST_TESTS
            if(Valley.Testing)Debug.Log($"AMHERST folk127 co-op peak active {folk127Peak} guest snapshots seen {folk127Snapshots}");
            folk127Peak=folk127Snapshots=0;folk127Stamp=-1;
#endif
            folkReady=false;
            draw22?.Dispose();draw22=null;
            folkWalks?.Release21();
            Rag10Dispose();
            folkLooks?.Dispose();
            wardrobe105=null;
            Park100ArtDrop();
            streetKit?.Dispose();
            if(folkRoot)Destroy(folkRoot.gameObject);
        }
        partial void FolkCellAttached(in Valley.Cell cell){folkWalks?.Attached(cell.key);}
        partial void FolkCellRetired(in Valley.Cell cell){folkWalks?.Retire(cell.key);}
        partial void FolkReset(){
            if(!folkReady)return;
            Coop29ResetFolk();
            folkPrefill=3;   // once the camera has settled, fill the streets at once
        }
        void Coop29ResetFolk(){
            if(!coop16On){FolkClear();return;}
            // Kept slots still own their ids, rigs, conversations and routes.
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(f.alive&&!Coop29Keeps(f.map))FolkRemove(i);
            }
            Valley.WalkerCount=0;peopleNear22.frame=-1;
        }
        void FolkClear(){
            if(RoutineOn22)Unlink22();
            if(mannersLive22)MannersEmpty22();
            for(int i=0;i<folks.Length;i++)if(folks[i].alive)FolkRemove(i);
            folkSerial=0;folkSpawnSerial=0;
            Valley.WalkerCount=0;
            peopleNear22.frame=-1;
        }
        void FolkRemove(int i){
            var f=folks[i];
            if(f.shop71!=null)EndShopVisit71(f);
            Park100Release(f,false);
            Voice76.StopCivilian76(100000+f.id);
            f.poseTick71=-1;f.visit71=0;
            f.seasonWet22=f.seasonJump22=f.seasonLift22=0;
            f.dogOwner22=0;f.grow22=1;
            if(wildDogs22!=null)for(int j=0;j<wildDogs22.Length;j++)
                if(wildDogs22[j].owner==i)wildDogs22[j].id=-1;
            if(memory22!=null){TalkForget22(i);f.glanceUntil22=f.glanceYaw22=f.gestureUntil22=0;}
            if(f.rag!=null){Rag10End(f.rag);f.rag=null;}
            if(f.near>=0)FolkRelease(f.near);
            if(f.partner>=0&&folks[f.partner].partner==i)folks[f.partner].partner=-1;
            f.wearer105=-1;
            f.sit215Bench=null;f.sit215Revision=-1;
            f.alive=false;f.partner=-1;folkAlive--;
        }

        // ---------------------------------------------------------------
        // How many, and where
        // ---------------------------------------------------------------
        static readonly float[] folkHours={0,1,3,5,6,7,8,9,11,14,17,19,20,21,22,23,24};
        static readonly float[] folkCrowd={.12f,.06f,.03f,.03f,.12f,.3f,.6f,.72f,1,.9f,1,.9f,.68f,.48f,.32f,.18f,.12f};
        int FolkWanted(Vector2 at){
            if(StreetLife){
                int normal=StreetWanted(at);
                if(RoutineOn22)try{return RoutineTarget22(at,normal);}catch(System.Exception e){RoutineFault22(e);}
                return normal;
            }
            float peak;
            switch(DistrictOf(at)){
                case Valley.District.Downtown:peak=38;break;
                case Valley.District.Campus:case Valley.District.College:peak=34;break;
                case Valley.District.Commercial:peak=16;break;
                case Valley.District.Waterside:peak=10;break;
                case Valley.District.Residential:case Valley.District.Home:peak=8;break;
                case Valley.District.Woods:peak=2;break;
                default:peak=4;break;
            }
            float hour=Valley.Hour,day=folkCrowd[0];
            for(int i=1;i<folkHours.Length;i++)if(hour<=folkHours[i]){
                day=Mathf.Lerp(folkCrowd[i-1],folkCrowd[i],Mathf.InverseLerp(folkHours[i-1],folkHours[i],hour));break;
            }
            float sky=Valley.Weather==2?.4f:Valley.Weather==3?.7f:Valley.Weather==1?.92f:1;
            return Mathf.Min(40,Mathf.RoundToInt(peak*day*sky*Mathf.Lerp(.55f,1,Mathf.InverseLerp(.35f,1,Valley.Quality))*folkScale));
        }
        // Peak heads within the walk raster, by part of town and hour.
        static readonly float[] streetHours={0,1,3,5,6,7,8,9,11,12,14,17,18,19,20,21,22,23,24};
        static readonly float[] streetCrowd={.1f,.05f,.02f,.02f,.08f,.3f,.62f,.75f,.95f,1,.88f,1,.95f,.82f,.6f,.45f,.3f,.18f,.1f};
        float CrowdQuality71=>coop16ServerOn?1:Valley.Has("-quality")?Valley.Quality:gfx15.crowd;
        int StreetWanted(Vector2 at){
            var district=DistrictOf(at);
            float peak,late=1;
            switch(district){
                case Valley.District.Downtown:peak=70;break;
                case Valley.District.Campus:peak=64;late=.7f;break;
                case Valley.District.College:peak=42;late=.7f;break;
                case Valley.District.Commercial:peak=36;late=.6f;break;
                case Valley.District.Waterside:peak=9;late=.3f;break;
                case Valley.District.Residential:case Valley.District.Home:peak=6;late=.35f;break;
                case Valley.District.Woods:peak=1;late=0;break;
                default:peak=3;late=.3f;break;
            }
            float hour=Valley.Hour,day=streetCrowd[0];
            for(int i=1;i<streetHours.Length;i++)if(hour<=streetHours[i]){
                day=Mathf.Lerp(streetCrowd[i-1],streetCrowd[i],Mathf.InverseLerp(streetHours[i-1],streetHours[i],hour));break;
            }
            // Classes change on the hour.
            if((district==Valley.District.Campus||district==Valley.District.College)&&hour>8&&hour<18&&Mathf.Repeat(hour,1)<.2f)day*=1.2f;
            if(hour>=20||hour<6)day*=late;
            float sky=Valley.Weather==2?.55f:Valley.Weather==3?.75f:Valley.Weather==1?.92f:1;
            float quality=Mathf.Lerp(.55f,1,Mathf.InverseLerp(.35f,1,Valley.Quality));
            if(Crowd71&&district==Valley.District.Downtown){
                peak=1;quality=CrowdScale99;
                for(int i=1;i<streetHours.Length;i++)if(hour<=streetHours[i]){
                    day=Mathf.Lerp(downtown99[i-1],downtown99[i],Mathf.InverseLerp(streetHours[i-1],streetHours[i],hour));break;
                }
            }else if(Crowd71&&district==Valley.District.Campus){
                peak=70;quality=CrowdScale99;
                if(hour>=8&&hour<18)day=1;
            }
            return Mathf.Min(FolkCapacity-16-Factions28Bodies,Mathf.RoundToInt(peak*day*sky*quality*folkScale));
        }
        Vector2 FolkEye=>active72&&!bus72?player:new Vector2(Valley.CamPos.x,-Valley.CamPos.z);
        // Build the walk raster around the camera, one cell a frame unless asked for all.
        void FolkCells(Vector2 eye,bool all){
            var mid=Cell(eye);
            if(!all&&folkWalks.Busy){folkWalks.Step();return;}
            for(int ring=0;ring<=1;ring++)for(int i=-ring;i<=ring;i++)for(int j=-ring;j<=ring;j++){
                if(Mathf.Max(Mathf.Abs(i),Mathf.Abs(j))!=ring)continue;
                var key=mid+new Vector2Int(i,j);
                if(folkWalks.Built(key)||!town.Resident(key))continue;
                if(all)folkWalks.BuildNow(key);
                else{folkWalks.Begin(key);return;}
            }
        }
        // How far a straight walk from p in a direction stays on the raster.
        float FolkRun(Vector2 p,Vector2 dir,float reach){
            for(float d=.35f;d<=reach;d+=.35f)if(data.boltwood?.Opening(p+dir*d,.65f)==true||folkWalks.Kind(p+dir*d)==FolkWalks.None)return d-.35f;
            return reach;
        }
        float FolkBestRun(Vector2 p,out float bearing){
            float best=-1;bearing=0;
            for(int i=0;i<16;i++){
                float a=i*Mathf.PI/8;
                float run=FolkRun(p,Direction(a),9);
                if(run>best+.01f){best=run;bearing=a;if(best>=9)break;}
            }
            return best;
        }
        // No knots: not where two people already stand close by.
        bool Folk9Roomy(Vector2 p){
            int near=0;
            for(int i=0;i<folks.Length;i++)if(folks[i].alive&&(folks[i].map-p).sqrMagnitude<4.5f*4.5f&&++near>=2)return false;
            return true;
        }
        bool FolkFree(Vector2 p,float gap){
            for(int i=0;i<folks.Length;i++)if(folks[i].alive&&(folks[i].map-p).sqrMagnitude<gap*gap)return false;
            return (p-player).sqrMagnitude>2.2f*2.2f;
        }
        int FolkSlot(){for(int i=0;i<folks.Length;i++)if(!folks[i].alive)return i;return -1;}
        int CrowdRadius99(Vector2 eye,int target,out int count){
            int near=0,mid=0;count=0;
            foreach(var f in folks){
                if(!f.alive||Factions28Member(f))continue;
                float d=(f.map-eye).sqrMagnitude;
                if(d<120*120)count++;
                if(d<52*52)mid++;
                if(d<27*27)near++;
            }
            if(near<Mathf.CeilToInt(target*.13f))return 27;
            return mid<Mathf.CeilToInt(target*.30f)?52:0;
        }
        bool CrowdSeen99(Vector2 p,float radius=2){
            return !coop16ServerOn&&(p-FolkEye).sqrMagnitude<94*94&&Valley.Visible(data.World(p,1),radius);
        }
        bool FolkSpawn(Vector2 eye,bool anywhere,int target99=0,int remaining99=0){
            if(CrowdRoom99<=0)return false;
            var mid=Cell(eye);
            bool downtown=Crowd71&&StreetLife&&DistrictOf(eye)==Valley.District.Downtown;
            int radius=downtown?CrowdRadius99(eye,target99>0?target99:folkTarget,out _):0;
            float inner=anywhere?4:downtown?7:40,outer=downtown?112:anywhere?85:90;
            int total=0;
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var c=folkWalks.Get(mid+new Vector2Int(i,j));
                if(c!=null)total+=c.spots.Count;
            }
            if(total==0)return false;
            // Sample the nearby sidewalk directly before looking in all nine cells.
            int local=radius==0?0:anywhere?180:48;
            for(int attempt=0;attempt<local+(anywhere?100:downtown?48:24);attempt++){
                int serial=++folkSpawnSerial;
                int pick=Valley.HashInt(serial*7919+17,total);
                Vector2 p=default;
                if(attempt<local){
                    p=eye+new Vector2(Valley.Hash01(serial,73)*2-1,Valley.Hash01(serial,74)*2-1)*radius;
                    if((p-eye).sqrMagnitude>radius*radius||folkWalks.Kind(p)!=FolkWalks.Walk)continue;
                }else for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                    var c=folkWalks.Get(mid+new Vector2Int(i,j));
                    if(c==null||pick<0)continue;
                    if(pick<c.spots.Count){p=c.spots[pick];pick=-1;}else pick-=c.spots.Count;
                }
                float d=(p-eye).magnitude;
                if(d<inner||d>outer)continue;
                // Favour the nearer streets: life should be where it can be seen.
                float keep=StreetLife?(d<40?1:d<55?.6f:d<70?.22f:.07f):d<45?1:d<62?.45f:.18f;
                // Open greens have few walks close by: fill from further off.
                if(downtown)keep=d<50?1:d<74?.7f:.45f;
                else if(StreetLife&&folkAlive-Factions28Bodies<folkTarget*3/4)keep=Mathf.Max(keep,.45f);
                if(Valley.Hash01(serial,31)>keep)continue;
                if(!anywhere&&CrowdSeen99(p,4))continue;
                // Seed the view during a covered load, before filling behind the camera.
                if(anywhere&&attempt<local/2&&!coop16ServerOn&&!Valley.Visible(data.World(p,1),.5f))continue;
                if(coop16On&&Coop16Nearest2(p)<4*4)continue;
                if(downtown&&(folkWalks.Kind(p)!=FolkWalks.Walk||town.Paving(p)==1||FolkOnRoad(p)))continue;
                if(StreetLife&&(ParkedAt(p,.3f)||folkWalks.Kind(p)==FolkWalks.None))continue;
                if(data.boltwood?.Opening(p,.65f)==true||!Folk9Roomy(p)||!FolkFree(p,downtown?1.85f:2.3f)||FolkBestRun(p,out float bearing)<(downtown?3.5f:5)||town.Blocked(p,.25f)||Rally21Closed(p,4))continue;
                if(Valley.Hash01(serial,5)<.5f)bearing+=Mathf.PI;
                if(FolkRun(p,Direction(bearing),3)<1.5f)bearing+=Mathf.PI;
                int slot=FolkSlot();
                if(slot<0)return false;
                var f=FolkMake(slot,p,bearing);
                if(RoutineOn22)try{if(RoutineCompany22(f))return true;}catch(System.Exception e){RoutineFault22(e);}
                if(StreetLife){
                    int room=target99>0?remaining99-1:folkTarget+coop16FarFolk+Factions28Bodies-folkAlive;
                    StreetCompany(slot,f,p,bearing,Mathf.Min(room,CrowdRoom99));
                    return true;
                }
                if(!f.jogger&&Valley.Hash01(f.id,11)<.16f&&folkAlive-Factions28Bodies<folkTarget){
                    // Two acquaintances who have stopped to talk, along the walk.
                    var q=p+Direction(bearing)*.95f;
                    int other=FolkSlot();
                    if(other>=0&&data.boltwood?.Opening(q,.65f)!=true&&folkWalks.Kind(q)!=FolkWalks.None&&!town.Blocked(q,.25f)){
                        var g=FolkMake(other,q,bearing+Mathf.PI);
                        g.jogger=false;g.state=f.state=FolkState.Standing;
                        f.partner=other;g.partner=slot;
                        f.clock=g.clock=25+90*Valley.Hash01(f.id,12);
                        f.speed=g.speed=1.3f;f.pace=g.pace=0;
                        if(g.rig==f.rig&&g.look==f.look)g.look=(g.look+1)%(FolkLooks.PerRig);
                    }
                }
                return true;
            }
            return false;
        }
        // A driver or encounter can change the assigned body after FolkMake. Keep its random variation.
        void FolkChangeBody(Folk f,int body){
            float factor=folk9Stature[body]/folk9Stature[f.rig];
            f.scale*=factor;f.wide*=factor;
            f.height22*=factor;f.width22*=factor;
            f.rig=body;
        }
        readonly float[] outfitRoom100=new float[36];
        void CrowdSpacing100(Folk f){
            // Give approaching pairs room to pass before either comes into view.
            int count=FolkLooks.Rigs*FolkLooks.PerRig;
            for(int i=0;i<count;i++)outfitRoom100[i]=42*42;
            foreach(var g in folks){
                if(g==f||!g.alive||g.faction28!=0)continue;
                int k=g.rig*FolkLooks.PerRig+g.look;
                outfitRoom100[k]=Mathf.Min(outfitRoom100[k],(g.map-f.map).sqrMagnitude);
            }
            int pick=f.rig*FolkLooks.PerRig+f.look;
            for(int i=0;i<count;i++)
                if(outfitRoom100[i]>outfitRoom100[pick]||
                   outfitRoom100[i]==outfitRoom100[pick]&&folkTaken[i]<folkTaken[pick])pick=i;
            f.rig=pick/FolkLooks.PerRig;f.look=pick%FolkLooks.PerRig;
        }
        Folk FolkMake(int slot,Vector2 p,float bearing){
            var f=folks[slot];
            f.alive=true;folkAlive++;f.Rag10Fresh();
            f.id=++folkSerial;
            f.curb100=f.guard100=f.otherGuard100=default;f.slot100=slot;f.seekAgain107=0;
#if AMHERST_TESTS
            f.preview105=0;
            Hitch36.Current?.Person(f.id);
#endif
            f.rig=(f.id+Valley.HashInt(f.id,2))%FolkLooks.Rigs;
            f.look=Valley.HashInt(f.id*31+5,FolkLooks.PerRig);
            f.scale=Mathf.Lerp(.94f,1.06f,Valley.Hash01(f.id,2));
            bool daylight=Valley.Hour>6&&Valley.Hour<20&&Valley.Weather!=2;
            f.jogger=daylight&&Valley.Hash01(f.id,3)<.08f;
            f.speed=f.jogger?Mathf.Lerp(2.6f,3.2f,Valley.Hash01(f.id,4)):Mathf.Lerp(1.1f,1.62f,Valley.Hash01(f.id,4));
            if(Valley.Weather==2&&!f.jogger)f.speed*=1.15f;
            f.phase=Valley.Hash01(f.id,6);
            f.side=Mathf.Lerp(.4f,.75f,Valley.Hash01(f.id,7));
            f.map=f.from=f.goal=p;f.heading=f.want=bearing;f.vel=default;
            if(!StreetLife)Folk9Cast(f);
            f.state=FolkState.Walking;f.pace=1;f.partner=-1;f.near=-1;
            f.lift=folkWalks.Lift(p);
            f.clock=0;f.think=Valley.Hash01(f.id,8)*.2f;f.hidden=0;f.look2=Valley.Hash01(f.id,9)*9;
            f.act=Doing.None;f.lead=-1;f.leadId=0;f.group=0;f.beside=0;f.wear=0;f.wide=f.scale;
            if(StreetLife){
                if(!f.jogger){
                    // Strollers, the ordinary and people who are late.
                    float gait=Valley.Hash01(f.id,4);
                    f.speed=Mathf.Lerp(1.1f,1.6f,gait);
                }
                StreetDress(f);
                if(Crowd71)CrowdSpacing100(f);
            }
            float stands=folk9Stature[f.rig];f.scale*=stands;f.wide*=stands;
            return f;
        }

        // ---------------------------------------------------------------
        // Simulation
        // ---------------------------------------------------------------
        partial void FolkTick(float dt){
            if(!folkReady||dt<=0)return;
#if AMHERST_TESTS
            if(smear180Walking)return;
            if(Valley.Testing)Folk127Sample();
#endif
            folkWatch.Restart();
            // A guest has no local rounds or door visits for mirrored actors.
            if(RoutineOn22)try{TownStep22(dt);}catch(System.Exception e){RoutineFault22(e);}
            FolkMark105(0);
            if(coop16Client&&Coop16MirrorFolk(dt)){folkTickCost=folkWatch.Elapsed.TotalMilliseconds;return;}
            Vector2 eye=FolkEye;
            // A camera cut across the same block can leave both views on the same walkers.
            if((eye-folkCentre).sqrMagnitude>240*240){Coop29ResetFolk();folkPrefill=Mathf.Max(folkPrefill,1);}
            folkCentre=eye;
            if(StreetLife&&folkPrefill<=1)Park100Tick(dt,folkPrefill==1);
            FolkMark105(1);
            if(folkPrefill>0){
                if(--folkPrefill==0){
                    long h17=Load13.Begin();FolkCells(eye,true);Load13.End(Load13.FolkRaster,h17);
                    streetFill=true;
                    folkCellsMs=folkWatch.Elapsed.TotalMilliseconds;
                    h17=Load13.Begin();folkTarget=CrowdShare99(eye);
                    // A missed sample in the nine raster cells need not end the whole fill.
                    int misses=0,limit=Crowd71&&StreetLife&&DistrictOf(eye)==Valley.District.Downtown?12:3;
                    CrowdRadius99(eye,folkTarget,out int present);
                    for(int tries=0;tries<FolkCapacity*2&&present<folkTarget;tries++){
                        int was=folkAlive;
                        if(FolkSpawn(eye,true)){misses=0;present+=folkAlive-was;}
                        else if(++misses>=limit)break;
                    }
                    Load13.End(Load13.FolkCrowd,h17);
                }
            }else{
                long h17=Load13.Begin();FolkCells(eye,false);Load13.End(Load13.FolkRaster,h17);
                folkCellsMs=folkWatch.Elapsed.TotalMilliseconds;
                FolkMark105(2);
                folkCheck-=dt;
                if(folkCheck<=0){
                    folkCheck=.25f;
                    h17=Load13.Begin();
                    folkTarget=CrowdShare99(eye);
                    int extra=folkAlive-Factions28Bodies-coop16FarFolk-folkTarget;
                    bool downtown=Crowd71&&StreetLife&&DistrictOf(eye)==Valley.District.Downtown;
                    int radius=downtown?CrowdRadius99(eye,folkTarget,out _):0;
                    int replace=radius>0&&extra>=0?1:0;
                    if(downtown&&!coop16On)extra-=folkTarget/24;
                    for(int i=0;i<folks.Length;i++){
                        var f=folks[i];
                        if(!f.alive||f.park100!=null||f.rag!=null||f.coop29Down>0||f.life21!=0)continue;
                        if(Protected22(i,f)||Rage27Driver(f.id)||Coop29Held(i)||Heat21OnPhone(f))continue;
                        float d=coop16On&&Coop29OwnCrowd?Mathf.Sqrt(Coop16Nearest2(f.map)):(f.map-eye).magnitude;
                        // The guest can see the crowd we send even when the host
                        // looks away. Let people who walk out of range retire.
                        bool seen=coop16On&&Coop29OwnCrowd&&Coop29Keeps(f.map,94)||
                            !coop16ServerOn&&d<(Crowd71?120:95)&&Valley.Visible(data.World(f.map,1),1.5f);
                        if(coop16On&&(f.map-eye).sqrMagnitude>120*120&&d<=120)continue;
                        f.hidden=seen?0:f.hidden+.25f;
                        // A pinned actor still has a job even when the crowd target drops.
                        bool exchange=replace>0&&!seen&&d>65&&!f.pinned&&f.act==Doing.None&&f.lead<0&&f.state==FolkState.Walking;
                        if(exchange)replace--;
                        if(exchange||(d>FolkRetire&&!CrowdSeen99(f.map))||(extra>0&&!seen&&!f.pinned&&d>20&&f.act!=Doing.Bus)||(!seen&&d>(Crowd71?104:90)&&f.hidden>15)){FolkRemove(i);extra--;}
                    }
                    if(!downtown)for(int n=0;n<(StreetLife?4:3)&&folkAlive-Factions28Bodies-coop16FarFolk<folkTarget;n++)if(!FolkSpawn(eye,false))break;
                    Load13.End(Load13.FolkCrowd,h17);
                }
            }
            FolkMark105(3);
            if(StreetLife&&folkPrefill==0&&Crowd71&&folkAlive-coop16FarFolk-Factions28Bodies<folkTarget&&
                DistrictOf(eye)==Valley.District.Downtown)FolkSpawn(eye,false);
            FolkMark105(4);
            if(StreetLife&&folkPrefill==0){
                if(Crowd71)CrowdOutfits99();
                StreetTick(eye,dt,streetFill);streetFill=false;
            }
            folkSpawnMs=folkWatch.Elapsed.TotalMilliseconds;
            FolkMark105(5);
            if(coop16On&&Coop29OwnCrowd&&folkPrefill==0)Coop16FolkAround();
            long r17=Load13.Begin();Rag10Tick(dt);Load13.End(Load13.FolkRag,r17);r17=Load13.Begin();
            FolkMark105(6);
            peopleNear22.frame=-1;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive)continue;
                var before=f.map;
                StepMark105(-1);
                FolkStep(i,f,dt);
                StepMark105(6);
                // Followers and separation pushes must also respect the gap.
                if(f.rag==null&&(Vector2.Dot(f.map-before,f.guard100)<-.00001f||Vector2.Dot(f.map-before,f.otherGuard100)<-.00001f)){
                    f.map=before;f.vel=default;f.pace=0;
                }
                f.guard100=f.otherGuard100=default;
            }
            Load13.End(Load13.FolkStep,r17);r17=Load13.Begin();
            FolkMark105(7);
            FolkPublish();Load13.End(Load13.FolkPublish,r17);
            FolkMark105(8);
            folkTickCost=folkWatch.Elapsed.TotalMilliseconds;
        }
        static float FolkTurn(float from,float to,float step){
            float a=Angle(from,to);
            return from+Mathf.Clamp(a,-step,step);
        }
        void FolkStep(int index,Folk f,float dt){
            if(f.door127Left>0&&Door127Hold(f,dt))return;
            if(f.coop29Down>0){
                if(Guns27Dead(f)){
                    if(Guns27BodyGone(f.guns27DiedAt,data.World(f.map,f.lift)))FolkRemove(index);
                    return;
                }
                f.coop29Down=Mathf.Max(0,f.coop29Down-dt);
                if(f.coop29Down==0){
                    f.spared=Valley.Time+1.5f;Hit132LimpStart(f);f.hurt=true;f.speed=.78f;f.jogger=false;
                    rag10Recovered++;
                }
                return;
            }
            Vector2 before=f.map;
            float wanted=1;
            f.clock-=dt;f.think-=dt;f.look2+=dt;
            if(f.seasonLift22!=0){f.lift-=f.seasonLift22;f.seasonLift22=0;}
            if(f.state==FolkState.Sitting&&f.faction28==0)Sit215Validate(f);
            if(f.curb100!=default&&f.rag==null){
                Vector2 way=f.curb100;f.curb100=default;
                f.heading=FolkTurn(f.heading,Heading(way),6*dt);
                var step=way*1.6f;
                if(!Life21ClearStep(f,f.map+step*dt)){
                    Vector2 around=new Vector2(-way.y,way.x);
                    step=way+around;
                    if(!Life21ClearStep(f,f.map+step*dt))step=way-around;
                    if(!Life21ClearStep(f,f.map+step*dt))step=default;
                }
                Rag10Walk(f,step,dt,false);return;
            }
            if(f.faction28!=0&&f.rag==null&&Factions28Step(f))return;
            if(Rag10On&&Rag10Step(f,dt,index)){f.seasonJump22=0;return;}
            if(f.park100!=null)return;
            if(season22!=null&&f.seasonJump22>0)try{if(SeasonJump22(f,dt))return;}catch(System.Exception e){SeasonFault22(e);}
            if(f.act==Doing.Bus)try{if(MannersPassenger22(index,f,dt))return;}catch(System.Exception e){MannersFault22(e);}
            if(coop16On&&Coop29HoldStep(index,f,dt))return;
            if(RoutineOn22)try{if(RoutineFoot22(f,dt))return;}catch(System.Exception e){RoutineFault22(e);}
            if(memory22!=null)try{if(TalkStand22(index,f,dt))return;}catch(System.Exception e){TalkFault22(e);}
            if(f.state==FolkState.Sitting){f.pace=0;f.vel=default;return;}
            if(f.visit71>0){
                if(Interrupted22(f)||f.state!=FolkState.Walking||f.act!=Doing.None||f.life21!=0)EndShopVisit71(f);
                else{
                    var to=f.face-f.map;
                    // ShopAim71 names a frontage. Only divert an existing visit
                    // when a nearby entrance can actually take this walker.
                    if(f.shop71==null&&to.sqrMagnitude<16&&!coop16On&&f.lead<0&&f.partner<0&&
                        !Protected22(index,f)&&Rooms19Host.Live)
                        f.shop71=Rooms19Host.Live.BeginVisit(f.face,f.map);
                    if(f.shop71!=null&&StepShopVisit71(index,f,dt))return;
                    f.visit71-=dt;
                    if(to.sqrMagnitude<1.3f*1.3f||f.visit71<=0||FolkRun(f.map,to.normalized,.7f)<.7f){
                        // Browse a window. A customer can disappear inside only out of view.
                        if(to.sqrMagnitude<1.3f*1.3f&&!coop16On&&!Protected22(index,f)&&Hidden22(f.map,2)){
                            FolkRemove(index);return;
                        }
                        f.visit71=-1;f.state=FolkState.Standing;
                        f.clock=4+Valley.Hash01(f.id,74)*12;
                        f.want=Heading(to);
                    }else{
                        f.think=.2f;f.want=Heading(to);
                        if(Vector2.Dot(Direction(f.heading),to.normalized)<.7f)wanted=0;
                    }
                }
            }
            StepMark105(0);
            float aside=0;
            bool follows=StreetLife&&StreetFollow(f,ref wanted,ref aside,dt);
            if(!follows)switch(f.state){
                case FolkState.Standing:{
                    wanted=0;
                    if(f.partner>=0)f.heading=FolkTurn(f.heading,Heading(folks[f.partner].map-f.map),3*dt);
                    else if(f.act!=Doing.None)f.heading=FolkTurn(f.heading,Heading(f.face-f.map),3*dt);
                    else if(f.visit71<0)f.heading=FolkTurn(f.heading,f.want,3*dt);
                    if(f.clock<=0||f.partner<0&&f.act==Doing.None&&f.visit71>=0){
                        f.state=FolkState.Walking;
                        f.visit71=0;
                        // The two leave together-ish, in opposite directions.
                        f.want=f.heading+Mathf.PI;f.think=0;f.partner=-1;f.act=Doing.None;
                    }
                    break;
                }
                case FolkState.Waiting:{
                    wanted=0;
                    f.heading=FolkTurn(f.heading,Heading(f.goal-f.map),4*dt);
                    if(f.think<=0){
                        f.think=.25f;
                        if(f.clock<=0&&FolkRoadClear(f.map,f.goal)){f.state=FolkState.Crossing;f.from=f.map;f.clock=0;folkCrossings++;}
                        else if(f.clock<-25){f.state=FolkState.Walking;f.want=f.heading+Mathf.PI;f.think=.5f;}
                    }
                    break;
                }
                case FolkState.Crossing:{
                    var to=f.goal-f.map;
                    f.heading=FolkTurn(f.heading,Heading(to),5*dt);
                    if(to.sqrMagnitude<.2f){f.state=FolkState.Walking;f.want=f.heading;f.think=0;}
                    wanted=1.12f;
                    break;
                }
                default:
                    if(f.think<=0){
                        bool far=Crowd71&&(f.map-folkCentre).sqrMagnitude>30*30&&(!coop16On||Coop16Nearest2(f.map)>30*30);
                        f.think=far?.26f+.06f*Valley.Hash01(f.id,71):.16f;
                        StepMark105(0);FolkSteer(f);StepMark105(1);
                    }
                    f.heading=FolkTurn(f.heading,f.want,(f.jogger?3.2f:4.2f)*dt);
                    break;
            }
            if(f.state==FolkState.Crossing)FolkRound(f,ref wanted,dt);      // FolkCars.cs
            // Manners: the player and other people.
            Vector2 forward=Direction(f.heading),right=new Vector2(-forward.y,forward.x);
            // One neighborhood query covers passing, companions and separation.
            var neighbors=NearPeople22(f.map,10);
            float nudge=aside;
            if(f.state!=FolkState.Standing){
                foreach(int j in neighbors){
                    var g=folks[j];
                    if(j==index||!g.alive||j==f.lead||g.lead==index)continue;
                    Vector2 d=g.map-f.map;
                    float ahead=Vector2.Dot(d,forward),across=Vector2.Dot(d,right);
                    if(ahead<0||ahead>2.6f||Mathf.Abs(across)>.75f)continue;
                    nudge+=(across>.12f?-1:1)*(1-ahead/2.6f)*1.1f;
                    if(ahead<.9f&&Mathf.Abs(across)<.42f){
                        // Follow a slower walker; give way to whoever has the lower number.
                        bool sameWay=Vector2.Dot(Direction(g.heading),forward)>.3f;
                        if(sameWay||index>j)wanted*=sameWay?Mathf.Clamp01((ahead-.45f)*2):.35f;
                    }
                }
                // The server's streaming center always looks like a walker.
                Vector2 you=Coop29Nearest(f.map,out var peer)-f.map;
                bool bike=peer==null?Bike29Riding:Bike29Peer(peer);
                bool foot=peer==null?walking:(peer.flags&(F16Walking|F16Riding))==F16Walking;
                float near=bike?4.5f:foot?3f:5f;
                if((coop16On||!BoltwoodBelow)&&you.sqrMagnitude<near*near){
                    float ahead=Vector2.Dot(you,forward),across=Vector2.Dot(you,right);
                    if(ahead>-.2f&&Mathf.Abs(across)<(bike?1.35f:foot?1f:2.2f)){
                        nudge+=(across>0?-1:1)*1.3f;
                        wanted*=Mathf.Clamp01((you.magnitude-(bike?1.5f:foot?.7f:3f))/1.6f)*.85f+(foot?.15f:0);
                    }
                }
            }
            // The one in front eases off for a companion who has dropped back.
            if(StreetLife&&f.lead<0)foreach(int j in neighbors){
                var g=folks[j];
                if(g.alive&&g.lead==index&&g.leadId==f.id&&Vector2.Dot(f.map-g.map,forward)>1.3f){wanted*=.7f;break;}
            }
            StepMark105(3);
            f.pace=Mathf.MoveTowards(f.pace,wanted,dt*2.5f);
            float speed=f.speed*f.pace;
            if(speed>.02f){
                Vector2 move=forward*speed+right*Mathf.Clamp(nudge,-.8f,.8f)*Mathf.Min(1,speed);
                Vector2 next=f.map+move*dt;
                if(f.state==FolkState.Crossing){if(!FolkCarStep(f.map,next))f.map=next;}
                else if(f.state==FolkState.Walking&&folkWalks.Kind(f.map)==FolkWalks.None){
                    // The normal step rejects every point until we reach the mask.
                    if(Vector2.Dot(forward,Direction(f.want))>.7f&&Life21ClearStep(f,next))f.map=next;
                    // Blocked: look again soon, not in every frame.
                    else f.think=Mathf.Min(f.think,.1f);
                }
                else if(folkWalks.Kind(next)!=FolkWalks.None&&!FolkBumps(f.map,next))f.map=next;
                else if(folkWalks.Kind(f.map+forward*speed*dt)!=FolkWalks.None&&!FolkBumps(f.map,f.map+forward*speed*dt))f.map+=forward*speed*dt;
                else{
                    f.think=0;f.pace*=.6f;
                    // Something thin that the walk raster missed: turn off it.
                    if(FolkBumps(f.map,next)){f.heading+=(Valley.Hash01(f.id,51)<.5f?-1:1)*2.6f*dt;f.want=f.heading;f.think=.4f;}
                    else f.heading=FolkTurn(f.heading,f.want,7*dt);
                }
            }
            Organizer30Space(ref f.map);
            StepMark105(4);
            // Never stand inside one another.
            foreach(int j in neighbors){
                var g=folks[j];
                if(j==index||!g.alive||g.state==FolkState.Sitting)continue;
                Vector2 d=f.map-g.map;float m=d.sqrMagnitude;
                float room=f.state==FolkState.Waiting?.9f:.68f;
                if(m>room*room)continue;
                Vector2 push=m>1e-5f?d/Mathf.Sqrt(m):right;
                Vector2 q=f.map+push*Mathf.Min(room-Mathf.Sqrt(m),1.2f*dt);
                if(f.state==FolkState.Crossing||folkWalks.Kind(q)!=FolkWalks.None&&!FolkBumps(f.map,q))f.map=q;
            }
            Lord127Space(f,dt);
            StepMark105(5);
            if(data.boltwood?.Opening(f.map,.65f)==true)f.map=before;
            f.vel=(f.map-before)/dt;
            float moved=(f.map-before).magnitude;
            // Gait follows the distance travelled, with the stride of this body.
            float stride=Folk9Stride(f);
            if(f.pace>.05f)f.phase=Mathf.Repeat(f.phase+moved/stride,1);
            float lift=f.state==FolkState.Crossing&&folkWalks.Kind(f.map)==FolkWalks.None?0:folkWalks.Lift(f.map);
            f.lift=Mathf.MoveTowards(f.lift,lift,dt*.9f);
        }
        static void EndShopVisit71(Folk f){
            if(f.shop71!=null&&Rooms19Host.Live)Rooms19Host.Live.EndVisit(f.shop71);
            f.shop71=null;
            f.visit71=0;
        }

        // Keep the street actor, id, gait and rig. Only the few steps across
        // the entrance leave the street walk raster.
        bool StepShopVisit71(int index,Folk f,float dt){
            var visit=f.shop71;
            var host=Rooms19Host.Live;
            if(!host||!host.VisitReady(visit)){
                EndShopVisit71(f);
                return false;
            }
            var r=visit.room;
            var here=r.Local(f.map);
            if((!visit.leaving&&!visit.yielding&&!r.Open(Valley.Hour))||visit.blocked>1.5f){
                if(here.y<-.4f){
                    EndShopVisit71(f);
                    f.want=WorldData.Heading(f.map-r.Map(0,0));
                    f.think=.4f;
                    f.vel=default;
                    f.pace=0;
                    return true;
                }
                // Give way by walking back, never by spawning at the exit.
                if(!visit.leaving){
                    visit.leaving=true;
                    visit.yielding=false;
                    visit.stop=Mathf.Abs(here.x)>.08f?1:0;
                    visit.wait=0;
                }else if(visit.blocked>10&&Hidden22(f.map,2)&&!Protected22(index,f)){
                    FolkRemove(index);
                    return true;
                }else if(visit.stop==0&&visit.blocked>1.5f&&walking&&
                    (player-f.map).sqrMagnitude<1&&r.Local(player).y<here.y){
                    // An incoming player has only one lane. Back off to the
                    // side of the aisle and let them through before retrying.
                    visit.stop=1;
                    visit.leaving=false;
                    visit.yielding=true;
                    visit.blocked=0;
                    visit.wait=1;
                }
            }
            var target=visit.stop==0?r.Map(0,-1.45f):r.Map(visit.stop==1?0:visit.side,1.75f);
            var delta=target-f.map;
            f.vel=default;
            f.pace=0;
            if(delta.sqrMagnitude<.01f*.01f){
                if(visit.stop==2){
                    f.heading=FolkTurn(f.heading,(r.heading+90*Mathf.Sign(visit.side))*Mathf.Deg2Rad,dt*4);
                    visit.wait-=dt;
                    if(visit.wait>0)return true;
                    visit.leaving=true;
                    visit.yielding=false;
                }
                if(visit.leaving&&visit.stop==0){
                    EndShopVisit71(f);
                    f.want=f.heading;
                    f.think=.2f;
                    return true;
                }
                visit.stop+=visit.leaving?-1:1;
                return true;
            }
            f.want=WorldData.Heading(delta);
            f.heading=FolkTurn(f.heading,f.want,5*dt);
            if(Vector2.Dot(Direction(f.heading),delta.normalized)<.65f)return true;
            var next=Vector2.MoveTowards(f.map,target,Mathf.Min(.12f,f.speed*dt));
            bool Closer(Vector2 pos)=>(pos-next).sqrMagnitude<.5f*.5f&&(pos-next).sqrMagnitude<(pos-f.map).sqrMagnitude;
            bool busy=walking&&Closer(player);
            foreach(int j in NearPeople22(f.map,2)){
                if(index!=j&&folks[j].alive&&Closer(folks[j].map)){busy=true;break;}
            }
            if(busy||here.y<0&&(FolkCarStep(f.map,next)||FolkBumps(f.map,next))||
                !host.VisitStep(visit,f.map,next,dt,out float y)){
                visit.blocked+=dt;
                return true;
            }
            visit.blocked=0;
            f.vel=(next-f.map)/dt;
            f.pace=f.vel.magnitude/Mathf.Max(.1f,f.speed);
            f.phase=Mathf.Repeat(f.phase+(next-f.map).magnitude/Folk9Stride(f),1);
            f.map=next;
            f.lift=y-data.Height(next);
            return true;
        }
        // A step that would take someone further into a post, bin or bench.
        bool FolkBumps(Vector2 from,Vector2 to,bool shove129Crossing=false){
            if(data.boltwood?.Opening(to,.65f)==true||Rally21Bars(from,to))return true;
            if(!StreetLife)return false;
            // The walk field also contains asphalt. Check the curb only when the half-meter cell changes.
            if(!shove129Crossing&&(Mathf.FloorToInt(from.x*2)!=Mathf.FloorToInt(to.x*2)||Mathf.FloorToInt(from.y*2)!=Mathf.FloorToInt(to.y*2))&&
                town.Paving(to)==1&&town.Paving(from)!=1&&FolkOnRoad(to))return true;
            propScratch.Clear();KerbsideProps.Near(to,.14f,propScratch);
            foreach(var hit in propScratch)if((to-hit.position).sqrMagnitude<(from-hit.position).sqrMagnitude)return true;
            return false;
        }
        void FolkSteer(Folk f){
            Vector2 p=f.map;
            if(folkWalks.Kind(p)==FolkWalks.None){
                // Pushed or rebuilt off the walk: head for the nearest piece of it.
                // The first step is the same at every distance: look at each direction once.
                int looked=0,open=0;
                for(float r=.5f;r<=12;r+=.5f)for(int i=0;i<12;i++){
                    var d=Direction(i*Mathf.PI/6);
                    var goal=p+d*r;
                    if(folkWalks.Kind(goal)!=FolkWalks.Walk)continue;
                    if((looked&1<<i)==0){looked|=1<<i;if(Life21ClearStep(f,p+d*.1f))open|=1<<i;}
                    if((open&1<<i)==0)continue;
                    if(!FolkOnRoad(p)&&FolkOnRoad(p+d*(r*.5f)))continue;
                    // Stay in the walking state while returning across unmapped ground.
                    f.want=Heading(d);return;
                }
                f.want=f.heading+Mathf.PI;return;
            }
            float best=float.NegativeInfinity,bearing=f.want,bestRun=0,ahead=FolkRun(p,Direction(f.heading),4.5f);
            // Which way to turn at a junction changes every few seconds.
            float fancy=Valley.Hash01(f.id,(int)(Valley.Time/7))-.5f;
            // A clear straight path already wins the turn score.
            if(ahead>=4.5f){bestRun=4.5f;bearing=f.heading;}
            else for(int i=-7;i<=7;i++){
                float turn=i*.22f;
                float run=i==0?ahead:FolkRun(p,Direction(f.heading+turn),4.5f);
                float score=run-Mathf.Abs(turn)*1.15f+turn*fancy*.5f;
                if(score>best){best=score;bearing=f.heading+turn;bestRun=run;}
            }
            // One long search per frame for the whole town; the others ask again at their next thought.
            if(ahead<2.2f&&Valley.Time>=f.seekAgain107&&seekFrame107!=Time.frameCount){
                seekFrame107=Time.frameCount;
                StepMark105(1);bool crosses=FolkSeekCrossing(f);StepMark105(2);
                // Two hundred points along five ways: not again in the next few steps.
                if(!crosses)f.seekAgain107=Valley.Time+.45f+.2f*Valley.Hash01(f.id,107);
                if(crosses)return;
            }
            if(bestRun<.9f){f.want=f.heading+Mathf.PI;f.think=.6f;return;}
            // Keep to the right-hand side of the walk, a little in from the edge.
            Vector2 forward=Direction(bearing),right=new Vector2(-forward.y,forward.x),probe=p+forward*.9f;
            if(folkWalks.Kind(probe)!=FolkWalks.None){
                float toRight=FolkRun(probe,right,2.8f),toLeft=FolkRun(probe,-right,2.8f);
                float width=toRight+toLeft;
                float inset=Mathf.Min(f.side,width*.5f);
                if(width<5.4f)bearing+=Mathf.Clamp((toRight-inset)*.22f,-.28f,.28f);
            }
            f.want=bearing;
        }
        bool FolkOnRoad(Vector2 p){
            var tile=town.Tile(p);
            if(tile==null)return false;
            var road=data.Nearest(tile,p);
            return road.distance<=road.width;
        }
        // The walk ends here. Look for its continuation across the carriageway.
        int seekFrame107=-1;
        bool FolkSeekCrossing(Folk f){
            if(RoutineOn22&&(f.wear&Dog22)!=0)return false;
            if((f.map-f.from).sqrMagnitude<5*5&&f.from!=f.map&&f.clock>-6)return false;
            var tile=town.Tile(f.map);
            if(tile==null)return false;
            var road=data.Nearest(tile,f.map);
            if(road.distance>road.width+9)return false;
            for(int option=0;option<5;option++){
                float a=f.heading;
                if(option>0){
                    // Square to the nearest kerb, then a little to each side of straight on.
                    if(option==1){
                        var across=road.point-f.map;
                        if(across.sqrMagnitude<.01f||Vector2.Dot(across.normalized,Direction(f.heading))<.35f)continue;
                        a=Heading(across);
                    }else a=f.heading+(option==2?.3f:option==3?-.3f:0)+(option==4?.6f:0);
                }
                var dir=Direction(a);
                bool sawRoad=false,gap=false;
                for(float d=.5f;d<=20;d+=.5f){
                    var q=f.map+dir*d;
                    if(data.boltwood?.Opening(q,.65f)==true)break;
                    bool walkable=folkWalks.Kind(q)==FolkWalks.Walk;
                    if(!walkable){gap=true;if(!sawRoad&&FolkOnRoad(q))sawRoad=true;if(town.InBuilding(q))break;continue;}
                    if(!gap||!sawRoad||d<3)continue;
                    var landing=q+dir*.6f;
                    if(folkWalks.Kind(landing)==FolkWalks.None)landing=q;
                    if(town.Blocked(landing,.2f)||FolkOnRoad(landing))break;
                    if(StreetLife){
                        bool car=false;
                        for(float u=0;u<=1&&!car;u+=.05f)car=ParkedAt(Vector2.Lerp(f.map,landing,u),.3f);
                        if(car)break;
                        // Nor through a post, a bin or a bench on the way over.
                        bool thing=false;
                        for(float u=0;u<=1.001f&&!thing;u+=.04f){
                            propScratch.Clear();KerbsideProps.Near(Vector2.Lerp(f.map,landing,u),.12f,propScratch);
                            thing=propScratch.Count>0;
                        }
                        if(thing)break;
                    }
                    // Leave a busy crossing to the people already waiting there.
                    int waiting=0;
                    foreach(int j in NearPeople22(f.map,4)){
                        var other=folks[j];
                        if(other.state==FolkState.Waiting&&(other.map-f.map).sqrMagnitude<9&&++waiting>=2)return false;
                    }
                    f.goal=landing;f.state=FolkState.Waiting;f.from=f.map;
                    f.clock=.5f+Valley.Hash01(f.id,(int)(Valley.Time*3))*1.1f;f.think=.2f;
                    return true;
                }
            }
            return false;
        }
        // Looking first: nothing on its way towards the crossing within 30 m.
        bool FolkRoadClear(Vector2 from,Vector2 to){
            Vector2 mid=(from+to)*.5f;
            for(int i=0;i<Valley.CarCount&&i<Valley.Cars.Length;i++){
                var car=Valley.Cars[i];
                Vector2 d=mid-car.map;
                if(d.sqrMagnitude>30*30)continue;
                if(d.sqrMagnitude<5*5||(car.speed>.4f&&Vector2.Dot(Direction(car.heading),d.normalized)>.45f))return false;
            }
            if(!coop16ServerOn&&!walking&&Approaching(mid-player,heading,speed))return false;
            if(coop16On)for(int i=0;i<coop16Guests.Length;i++){
                if(i==Coop16Me||!Coop29Present(i))continue;
                var g=coop16Guests[i];
                if((g.flags&(F16Walking|F16Riding|F16Indoors))==0&&Approaching(mid-g.map,g.heading,g.speed))return false;
            }
            static bool Approaching(Vector2 d,float yaw,float pace)=>d.sqrMagnitude<30*30&&
                (d.sqrMagnitude<6*6||Vector2.Dot(Direction(yaw)*pace,d.normalized)>1);
            return !FolkCarAcross(from,to);
        }
        readonly Folk[] published100=new Folk[FolkCapacity+1];
        void FolkPublish(){
            int n=0;
            for(int i=0;i<folks.Length&&n<Valley.Walkers.Length;i++){
                var f=folks[i];
                if(!f.alive)continue;
                published100[n]=f;
                Valley.Walkers[n++]=new Valley.Walker{pos=data.World(f.map,f.lift),map=f.map,vel=f.vel,
                    crossing=f.rag!=null||f.life21Road||f.state==FolkState.Crossing&&folkWalks.Kind(f.map)!=FolkWalks.Walk};
            }
            if(probeWalks&&n<Valley.Walkers.Length){published100[n]=null;Valley.Walkers[n++]=probeWalker;}
            Valley.WalkerCount=n;
            peopleNear22.frame=-1;
        }
        // Nobody walks through anybody, and the car stops short of people.
        partial void FolkWalkBlocked(Vector2 from,Vector2 to,ref bool blocked){
            if(!folkReady)return;
            if(StreetLife&&ParkedAt(to,.24f)&&!ParkedAt(from,.24f)){blocked=true;return;}
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.rag!=null)continue;
                float d=(f.map-to).sqrMagnitude;
                if(d<.45f*.45f&&d<(f.map-from).sqrMagnitude){blocked=true;return;}
            }
        }
        partial void FolkDriveBlocked(Vector2 centre,Vector2 forward,float forwardSpeed,ref bool blocked){
            if(!folkReady)return;
            var right=new Vector2(-forward.y,forward.x);
            float way=forwardSpeed<0?-1:1;
            // A car left at the kerb, ahead in the direction of travel. With solid bodies the solver has that one (Crash8.cs).
            if(StreetLife&&!(SolidWorldLive&&Crash8On)&&ParkedHitsCar(centre+forward*(way*.15f),forward,4.4f,1.9f)&&!ParkedHitsCar(centre-forward*(way*.3f),forward,4.4f,1.9f)){
#if AMHERST_TESTS
                // Other stops and recoveries also park the chassis.
                parkedStops60++;
#endif
                blocked=true;return;
            }
            // With ragdolls the car does not stop short of anyone (Rag10Folk.cs).
            if(!Rag10On)for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive)continue;
                Vector2 d=f.map-centre;
                float along=Vector2.Dot(d,forward)*way;
                if(along>0&&along<2.45f&&Mathf.Abs(Vector2.Dot(d,right))<1.15f){blocked=true;return;}
            }
        }

        // ---------------------------------------------------------------
        // Drawing
        // ---------------------------------------------------------------
        partial void FolkLate(float dt){
            if(!folkReady)return;
            folkWatch.Restart();
            FolkAssignRigs();
            FolkMark105(9);
            var caster=new RenderParams{receiveShadows=true,shadowCastingMode=ShadowCastingMode.Off,
                renderingLayerMask=RenderingLayerMask.defaultRenderingLayerMask,motionVectorMode=MotionVectorGenerationMode.Object};
            folkDrawnMid=folkDrawnFar=0;
            float shadeReach=Mathf.Max(60,Neighborhood.gfx15CarShade);
            float shadeReach2=shadeReach*shadeReach;
            streetKit?.Begin();
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive)continue;
                Vector3 at=data.World(f.map,f.lift+.004f);
                float d2=Valley.CamDistance2(at);
                if(f.near<0&&((RoutineOn22?d2>=(Crowd71?120*120:95*95):d2>FolkDrawRange*FolkDrawRange)||!Valley.Visible(at+Vector3.up*.9f,f.park100?.role==2?7:1.3f))){
                    f.wearer105=-1;
                    continue;
                }
                var facing=Quaternion.Euler(0,f.heading*Mathf.Rad2Deg,0);
                var cut=Style104(f);
                if(streetKit!=null){streetKit.blur129Wearer=f.id;streetKit.smear180Hat=null;}
                if(f.near>=0){
                    Fit104(f,f.near,cut);
                    bool posed=FolkPose(f,at,dt);
                    if(f.park100!=null){
                        if(posed&&f.rag==null)Park100Pose(f,folkPool[f.near],f.park100);
                    }else if(streetKit!=null&&f.rag==null)StreetWear(f,at,StreetFrame(f),facing,folkPool[f.near],posed);
                    if(streetKit!=null&&streetKit.smear180Hat&&folkPool[f.near].body.TryGetComponent<Blur129>(out var history))
                        history.Smear180Hat(streetKit.smear180Hat,streetKit.smear180HatValid);
                    continue;
                }
                int tier=d2<FolkMidRange*FolkMidRange?0:1;
                // Unity's own sun shadow for everyone it can be seen of. Contact shade: URP's ambient occlusion.
                caster.shadowCastingMode=d2<shadeReach2?ShadowCastingMode.On:ShadowCastingMode.Off;
                if(tier==0)folkDrawnMid++;else folkDrawnFar++;
                // Stagger the distant baked poses. Keep movement continuous.
                int tick=Mathf.FloorToInt(Valley.Time*(tier==0?12:6)+(i%7)/7f);
                if(!Crowd71||d2<30*30||f.poseTick71!=tick){
                    f.poseTick71=tick;
                    int posed=StreetLife?StreetFrame(f):-1;
                    f.poseFrame71=posed>=0?posed:
                        f.pace<.3f?FolkLooks.FirstIdle+(int)(Mathf.Repeat(f.look2*.22f,1)*FolkLooks.IdleFrames)
                        :f.jogger?FolkLooks.FirstRun+(int)(f.phase*FolkLooks.RunFrames)%FolkLooks.RunFrames
                        :(int)(f.phase*FolkLooks.WalkFrames)%FolkLooks.WalkFrames;
                }
                int frame=f.poseFrame71;
                if(f.park100 is Park100Seat lawn){
                    if(lawn.role>=3&&lawn.blend>.5f)frame=FolkLooks.FirstPark+Mathf.Min(2,lawn.role-3);
                    Park100Pose(f,null,lawn);
                }else if(streetKit!=null&&d2<55*55)StreetWear(f,at,frame,facing,null);
                bool dressed=Dressed105(cut);
                var mesh=dressed?wardrobe105.poses[f.rig,Shape105(cut),frame]:folkLooks.meshes[f.rig,tier,frame];
                if(dressed&&!mesh)mesh=wardrobe105.poses[f.rig,0,frame];
                var set=f.faction28!=0?Factions28Set(f):dressed?wardrobe105.baked[Key104(f),Finish105(cut)]:folkLooks.materials[Key104(f)];
                float fade=RoutineOn22?Range22(d2):1;
                // Submesh 1 omits the head. Keep the complete pose until the split draw is ready.
                bool close=dressed&&d2<=25*25&&wardrobe105.face[f.rig]&&
                    wardrobe105.face[f.rig].vertexCount>0&&set!=null&&set.Length>=3&&set[1]&&set[2]&&
                    wardrobe105.cards[f.rig,cut==Cut104.Knit?1:cut==Cut104.Rain?2:0]&&
                    wardrobe105.headPose[f.rig,Folk9Share(frame)].m33==1;
                int detail129=tier+(close?4:dressed?2:0)+8*(int)cut;
                var pose=Gfx15Step(f,Matrix4x4.TRS(at,facing,new Vector3(f.wide,f.scale,f.wide)*fade),
                    detail129,streetKit==null||!streetKit.smear180Hat||streetKit.smear180HatValid,frame,out int previousPose);
                caster.motionVectorMode=pose.objectToWorld.Equals(pose.prevObjectToWorld)&&(!close||previousPose==frame)
                    ?MotionVectorGenerationMode.Camera:MotionVectorGenerationMode.Object;
                if(streetKit!=null&&streetKit.smear180Hat)streetKit.smear180Hat.motionVectorGenerationMode=caster.motionVectorMode;
#if AMHERST_TESTS
                var still163Body=mesh;
                var still163Head=close?wardrobe105.face[f.rig]:mesh;
                bool still163Drawn=false;
                if(heads160Audit&&(!mesh||set==null||set.Length==0)){
                    if(fade>0)Still163Baked(f,frame,pose.objectToWorld.MultiplyPoint3x4(wearHead[f.rig,frame]),
                        dressed,close,still163Body,still163Head,false);
                    continue;
                }
#endif
                int parts=dressed?(close?3:1):Mathf.Min(set.Length,mesh.subMeshCount);
                for(int s=0;s<parts;s++){
                    int sub=dressed?(close&&s==0?1:0):s;
                    folkOne[0]=pose;
                    caster.material=set[s];
                    if(close&&s>0){
                        var w=wardrobe105;
                        mesh=s==1?w.face[f.rig]:w.cards[f.rig,cut==Cut104.Knit?1:cut==Cut104.Rain?2:0];
                        var bind=w.headPose[f.rig,Folk9Share(frame)]*w.toHead[f.rig,s-1];
                        folkOne[0].objectToWorld=pose.objectToWorld*bind;
                        // Face and hair follow the head even when the root stands still.
                        var lastBind=frame==previousPose?bind:w.headPose[f.rig,Folk9Share(previousPose)]*w.toHead[f.rig,s-1];
                        folkOne[0].prevObjectToWorld=pose.prevObjectToWorld*lastBind;
                    }
#if AMHERST_TESTS
                    if(heads160Audit&&(!mesh||!caster.material||!caster.material.enableInstancing||
                        sub>=mesh.subMeshCount||mesh.vertexCount==0||mesh.GetIndexCount(sub)==0))continue;
#endif
                    Graphics.RenderMeshInstanced(caster,mesh,sub,folkOne,1);
#if AMHERST_TESTS
                    smear203Scene?.Draw(f,s,mesh,sub,folkOne[0],caster.motionVectorMode);
                    if(heads160Audit&&(!close||s==1)){
                        var local=wearHead[f.rig,frame];
                        if(close)local=folkOne[0].objectToWorld.inverse.MultiplyPoint3x4(pose.objectToWorld.MultiplyPoint3x4(local));
                        still163Drawn|=mesh.bounds.SqrDistance(local)<.0625f;
                    }
#endif
                }
#if AMHERST_TESTS
                if(heads160Audit&&fade>0)
                    Still163Baked(f,frame,pose.objectToWorld.MultiplyPoint3x4(wearHead[f.rig,frame]),
                        dressed,close,still163Body,still163Head,still163Drawn);
#endif
            }
            FolkMark105(10);
            if(StreetLife)Park100Draw();
            FolkMark105(11);
            folkFrame72=Time.frameCount;
            Rag10Late();
            streetKit?.Draw();
            FolkMark105(12);
            if(RoutineOn22)try{RoutineLate22(dt);}catch(System.Exception e){RoutineFault22(e);}
            FolkMark105(13);
            double cost=folkWatch.Elapsed.TotalMilliseconds+(dt>0?folkTickCost:0);
            folkCostSum+=cost;folkCostFrames++;if(cost>5)folkHitches++;
            if(cost>folkCostPeak){
                folkCostPeak=cost;
                folkPeakParts=new Vector4((float)folkCellsMs,(float)(folkSpawnMs-folkCellsMs),(float)(folkTickCost-folkSpawnMs),
                    System.GC.CollectionCount(0)-folkGc);
            }
            folkGc=System.GC.CollectionCount(0);
        }
        void FolkRelease(int slot){
            int user=folkPoolUser[slot];
            if(user>=0)folks[user].near=-1;
            folkPoolUser[slot]=-1;
            folkPool[slot].body.gameObject.SetActive(false);
        }
        // Give the nearest visible people a full rig.
        void FolkAssignRigs(){
            int wanted=Mathf.Clamp(Mathf.RoundToInt(6*Valley.Quality),3,7),count=0;
#if AMHERST_TESTS
            if(folks[0].preview105!=0)wanted=7;
#endif
            // Fighting poses need a full rig, whatever the quality. A guest hears the pose, not the role.
            foreach(var m in factions28Members)
                if(m!=null&&m.slot>=0&&(m.role>=Faction28Role.Attack&&m.role<=Faction28Role.Cover||m.pose==Life21Pose.Guard)){wanted=Mathf.Max(wanted,5);break;}
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.rag!=null)continue;
                Vector3 at=data.World(f.map,f.lift);
                float distance=Mathf.Sqrt(Valley.CamDistance2(at));
                float d=Life21RigDistance(f,distance);
                if(f.hit132!=null&&distance<18&&InView48(at)){wanted=Mathf.Max(wanted,6);d-=24;}
                if(f.park100 is Park100Seat seat){
                    if(distance>(seat.role<2?22:12)||!InView48(at))continue;
                    if(seat.role<2)d-=18;
                    else if(distance<9)d-=6;
                }
                // A baked walk frame cannot turn its head.
                if(f.life21Attention.event49&&distance<=40&&Valley.Visible(at+Vector3.up,1))d-=40;
                if(d>FolkNearRange+3||(d>7&&!Valley.Visible(at+Vector3.up*.9f,1.6f)))continue;
                if(f.near>=0)d-=3;else if(d>FolkNearRange)continue;
                if(f.faction28!=0&&distance<=15&&InView48(at)){wanted=7;d-=32;}
                d-=f.life21First;
                // insertion into the short list, at most FolkRigsPerPerson of one body
                int same=0,worst=-1;
                for(int k=0;k<count;k++)if(folks[folkNearPick[k]].rig==f.rig){same++;if(worst<0||folkNearDistance[k]>folkNearDistance[worst])worst=k;}
                int slot;
                if(same>=folkRigsPerPerson){if(folkNearDistance[worst]<=d)continue;slot=worst;}
                else if(count<wanted)slot=count++;
                else{
                    slot=0;for(int k=1;k<count;k++)if(folkNearDistance[k]>folkNearDistance[slot])slot=k;
                    if(folkNearDistance[slot]<=d)continue;
                }
                folkNearPick[slot]=i;folkNearDistance[slot]=d;
            }
            folkNearCount=count;
            for(int s=0;s<folkPool.Length;s++){
                int user=folkPoolUser[s];
                if(user<0)continue;
                bool keep=false;
                for(int k=0;k<count;k++)if(folkNearPick[k]==user){keep=true;break;}
                if(!keep&&folks[user].rag==null)FolkRelease(s);
            }
            for(int k=0;k<count;k++){
                var f=folks[folkNearPick[k]];
                if(f.near>=0)continue;
                for(int s=f.rig*folkRigsPerPerson;s<(f.rig+1)*folkRigsPerPerson;s++){
                    if(folkPoolUser[s]>=0)continue;
                    FolkGiveRig(s,folkNearPick[k]);
                    break;
                }
            }
        }
        void FolkGiveRig(int s,int index){
            var f=folks[index];
            folkPoolUser[s]=index;f.near=s;
            var person=folkPool[s];
            Fit104(f,s,Style104(f));
            person.left.planted=person.right.planted=false;
            person.body.localScale=new Vector3(f.wide,f.scale,f.wide);
            person.body.gameObject.SetActive(true);
            Folk9Assign(s,f);
        }
        partial void Fix132WristStep(CastRig rig,string step);
        partial void Fix132BeforeGrip(Folk f,CastRig rig);
        bool FolkPose(Folk f,Vector3 at,float dt){
            if(f.rag!=null){Rag10Down(f,dt);return false;}
            // An interrupted exit must not leave a pooled pedestrian at seated scale.
            var rig127=folkPool[f.near];
            if(rig127.door127Scaled){
                rig127.body.localScale=new Vector3(f.wide,f.scale,f.wide);
                rig127.door127Scaled=false;
            }
            if(f.hit132!=null)f.flinch=0;
            bool posed=Folk9Near(f,at,dt);
            Fix132WristStep(rig127,"Folk9Near");
            if(!posed)return false;
            if(f.faction28!=0&&!rig127.steps48.visible48){f.life21Motion=default;return true;}
            if(Life21On)Life21Body(f,rig127,dt);
            Fix132WristStep(rig127,"Life21PoseBody");
            if(f.hit132!=null&&rig127.steps48.visible48)Hit132Pose(f.hit132,rig127,f.phase);
            Fix132BeforeGrip(f,rig127);
            if(Rag10On&&motoring&&Mathf.Abs(speed)>2&&(f.map-player).sqrMagnitude<22*22)Rag10Watch(folkPool[f.near]);
            return true;
        }
        // Foot planting: each shoe keeps its spot on the walk surface while it
        // carries weight, and follows steps up and down the kerb.
        void FolkFoot(BodySide side,float baseHeight,Vector3 right,Vector3 forward,float scale,float drive){
            Vector3 ankle=side.ankle.position,toe=side.toe.position;
            float clear=Mathf.Min(ankle.y-side.heelHeight*scale,toe.y-side.toeHeight*scale)-baseHeight;
            var pin=drive>.5f?side.PinToe(toe,Mathf.Max(0,clear)):Vector3.zero;
            var goal=ankle+pin;
            var p=new Vector2(goal.x,-goal.z);
            float surface=folkWalks.Kind(p)==FolkWalks.None?baseHeight:data.Height(p)+folkWalks.Lift(p)+.004f;
            float stance=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.018f,.13f,clear));
            goal.y+=Mathf.Clamp(surface-baseHeight,-.17f,.17f)*stance;
            if(clear<0)goal.y-=clear;
            if((goal-ankle).sqrMagnitude<.000025f)return;
            var rotation=side.ankle.rotation;
            Reach(side.thigh,side.knee,side.ankle,goal,forward+right*(side.sign*.084f));
            side.ankle.rotation=rotation;
        }
    }
}
