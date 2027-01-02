using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Amherst.WorldData;

namespace Amherst
{
    // Ambient pedestrians. They live on the public NavMesh (FolkWalks), dress from
    // FolkLooks and are drawn in three tiers: the nearest few are full traveler
    // rigs with planted feet and shadows, the rest share baked pose meshes.
    // Every choice comes from Valley.Hash01 of a person's serial number.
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
            internal MeshFilter poseFilter;
            internal MeshRenderer poseView;
            internal Material[] poseSet;
            internal void HidePose(){if(poseView&&poseView.enabled)poseView.enabled=false;}
            internal float visit71;
            internal Rooms19Visit shop71;
            internal Vector2 curb100,guard100,otherGuard100;
            internal int slot100;
            internal Vector2? walkCorner;
            internal bool cine132Wait;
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
        readonly List<Vector2> folkSpotScratch=new List<Vector2>();
        readonly float[] folkNearDistance=new float[8];
        readonly int[] folkNearPick=new int[8];
        int folkSerial,folkAlive,folkTarget,folkSpawnSerial,folkPrefill;
        float folkCheck,folkScale=1;
#if AMHERST_TESTS
        internal bool townBaseline71;
        bool Crowd71=>!townBaseline71;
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
            folkWalks=new FolkWalks(this,folkRoot);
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
            if(StreetLife){streetKit=new StreetKit();if(!streetKit.Build())streetKit=null;}
            yield return null;
            var baked=new Mesh();
            try{foreach(var step in FolkBake(baked))yield return null;}
            finally{Destroy(baked);}
            if(StreetLife&&!Valley.Headless)Park100ArtStart();
            Application.onBeforeRender+=HideStaleFolk;
            folkReady=true;folkPrefill=3;
            if(RoutineOn22)try{RoutineStart22();}catch(System.Exception e){RoutineFault22(e);}
            Rag10Init();
            Debug.Log($"AMHERST folk ready: {folkLooks.materials.Length} looks, {FolkLooks.Frames} poses x 2 tiers x {FolkLooks.Rigs} bodies ({folkLooks.Triangles0}/{folkLooks.Triangles1} tris), "+
                $"{folkPool.Length} pooled rigs, setup {(Time.realtimeSinceStartup-began)*1000:F0} ms");
        }
        System.Collections.IEnumerable FolkBake(Mesh baked){
            double until=Time.realtimeSinceStartupAsDouble+.006;
            var vertices=new List<Vector3>(20000);var normals=new List<Vector3>(20000);var tangents=new List<Vector4>(20000);
            var uvs=new List<Vector2>(20000);
            for(int rig=0;rig<FolkLooks.Rigs;rig++){
                var person=folkPool[rig*folkRigsPerPerson];
                var skin=person.person.mid;
                var shared=skin.sharedMesh;
                // BakeMesh supplies deformed vertices. Take topology, including Mesh LODs, from the import.
                shared.GetUVs(0,uvs);
                int parts=shared.subMeshCount,levels=shared.lodCount;
                var indices=new int[parts,levels][];
                int mid=0,far=0;
                for(int s=0;s<parts;s++){
                    for(int lod=0;lod<levels;lod++)indices[s,lod]=shared.GetIndices(s,lod);
                    mid+=indices[s,0].Length/3;
                    far+=indices[s,levels-1].Length/3;
                }
                folkLooks.Triangles0=Mathf.Max(folkLooks.Triangles0,mid);
                folkLooks.Triangles1=Mathf.Max(folkLooks.Triangles1,far);
                person.body.SetParent(folkRoot,false);
                person.body.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                person.body.gameObject.SetActive(true);
                int frames=StreetLife?FolkLooks.Frames:FolkLooks.BaseFrames;
                for(int f=0;f<frames;f++){
                    if(Time.realtimeSinceStartupAsDouble>=until){
                        person.body.gameObject.SetActive(false);
                        yield return null;
                        until=Time.realtimeSinceStartupAsDouble+.006;
                        person.body.gameObject.SetActive(true);
                    }
                    int same=Folk9Share(f);
                    if(same!=f){
                        folkLooks.meshes[rig,0,f]=folkLooks.meshes[rig,1,f]=folkLooks.meshes[rig,0,same];
                        wearChest[rig,f]=wearChest[rig,same];wearHead[rig,f]=wearHead[rig,same];wearHand[rig,f]=wearHand[rig,same];
                        continue;
                    }
                    Folk9Frame(person,rig*folkRigsPerPerson,rig,f>=FolkLooks.FirstPark?FolkLooks.FirstIdle:f);
                    if(f>=FolkLooks.FirstPark)Park100Bake(person,3+f-FolkLooks.FirstPark);
                    WearAnchor(person,rig,f);
                    // The server simulates people and their attachments, but never draws the pose meshes.
                    if(coop16ServerOn&&Valley.Headless)continue;
                    skin.BakeMesh(baked,true);
                    baked.GetVertices(vertices);baked.GetNormals(normals);baked.GetTangents(tangents);
                    var pose=skin.transform.localToWorldMatrix;
                    for(int i=0;i<vertices.Count;i++){
                        vertices[i]=pose.MultiplyPoint3x4(vertices[i]);
                        normals[i]=pose.MultiplyVector(normals[i]).normalized;
                        Vector3 along=pose.MultiplyVector(tangents[i]).normalized;
                        tangents[i]=new Vector4(along.x,along.y,along.z,tangents[i].w);
                    }
                    var mesh=new Mesh{name="Folk pose",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                    folkLooks.Own(mesh);
                    if(vertices.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
                    mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetTangents(tangents);mesh.SetUVs(0,uvs);
                    mesh.subMeshCount=parts;
                    mesh.lodCount=levels;
                    mesh.lodSelectionCurve=shared.lodSelectionCurve;
                    for(int s=0;s<parts;s++)for(int lod=0;lod<levels;lod++)
                        mesh.SetTriangles(indices[s,lod],s,lod,false);
                    mesh.RecalculateBounds();
                    mesh.SetMipMetrics(); // Mip streaming needs UV density before upload.
                    mesh.UploadMeshData(true);
                    folkLooks.meshes[rig,0,f]=folkLooks.meshes[rig,1,f]=mesh;
                }
                person.body.gameObject.SetActive(false);
            }
        }
        partial void Rag10Tick(float dt);
        partial void FolkDispose(){
            Application.onBeforeRender-=HideStaleFolk;
            folkReady=false;
            draw22?.Dispose();draw22=null;
            folkWalks?.Release21();
            Rag10Dispose();
            folkLooks?.Dispose();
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
            folkSerial=0;folkSpawnSerial=0;flight301Tries=flight301Misses=0;
            Valley.WalkerCount=0;
            peopleNear22.frame=-1;
        }
        void FolkRemove(int i){
            var f=folks[i];
            folkWalks.ReleaseSteering(i);
            f.HidePose();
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
        // Peak heads within the walking area, by part of town and hour.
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
        // Stream the public walk surface near the camera. Prefill after a jump.
        bool FolkCells(Vector2 eye,bool all,double deadline=double.PositiveInfinity){
            var mid=Cell(eye);
            if(!all&&folkWalks.Busy){folkWalks.Step(deadline);return true;}
            for(int ring=0;ring<=1;ring++)for(int i=-ring;i<=ring;i++)for(int j=-ring;j<=ring;j++){
                if(Mathf.Max(Mathf.Abs(i),Mathf.Abs(j))!=ring)continue;
                var key=mid+new Vector2Int(i,j);
                if(folkWalks.Built(key)||!town.Resident(key))continue;
                if(all)folkWalks.BuildNow(key);
                else return folkWalks.Begin(key);
            }
            return false;
        }
        float FolkRun(Vector2 p,Vector2 dir,float reach)=>folkWalks.Run(p,dir,reach);
        float FolkBestRun(Vector2 p,out float bearing){
            var along=folkWalks.Along(p);
            float forward=FolkRun(p,along,9),back=FolkRun(p,-along,9);
            bearing=Heading(forward>=back?along:-along);
            return Mathf.Max(forward,back);
        }
        // No knots: not where two people already stand close by.
        bool Folk9Roomy(Vector2 p){
            int near=0;
            for(int i=0;i<folks.Length;i++)if(folks[i].alive&&(folks[i].map-p).sqrMagnitude<4.5f*4.5f&&++near>=2)return false;
            return true;
        }
        bool FolkFree(Vector2 p,float gap,Folk claimant501=null){
            if(cine351Count>0&&Cine351Inside(p))return false;
            for(int i=0;i<folks.Length;i++)if(folks[i]!=claimant501&&folks[i].alive&&(folks[i].map-p).sqrMagnitude<gap*gap)return false;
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
            f.curb100=f.guard100=f.otherGuard100=default;f.slot100=slot;f.walkCorner=null;f.cine132Wait=false;
#if AMHERST_TESTS
            Hitch36.Current?.Person(f.id);
#endif
            f.rig=(f.id+Valley.HashInt(f.id,2))%FolkLooks.Rigs;
            f.look=Valley.HashInt(f.id*31+5,FolkLooks.PerRig);
            f.scale=Mathf.Lerp(.94f,1.06f,Valley.Hash01(f.id,2));
            bool daylight=Valley.Hour>6&&Valley.Hour<20&&Valley.Weather!=2;
            f.jogger=daylight&&Valley.Hash01(f.id,3)<.08f;
            f.speed=f.jogger?Mathf.Lerp(2.6f,3.2f,Valley.Hash01(f.id,4)):Mathf.Lerp(1.1f,1.62f,Valley.Hash01(f.id,4));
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
                RainArrive501(f,f.wear);
                f.rainSearch501=Valley.Time+Valley.Hash01(f.id,501)*3;
                if(Crowd71)CrowdSpacing100(f);
            }
            float stands=folk9Stature[f.rig];f.scale*=stands;f.wide*=stands;
            return f;
        }

        // ---------------------------------------------------------------
        // Simulation
        // ---------------------------------------------------------------
        int flight301Tries,flight301Misses;
        partial void FolkTick(float dt){
            Hit132Advance(dt);
            if(!folkReady||dt<=0)return;
            folkWatch.Restart();
#if AMHERST_TESTS
            long routine301=Load13.Begin();
#endif
            // A guest has no local rounds or door visits for mirrored actors.
            if(RoutineOn22)try{TownStep22(dt);}catch(System.Exception e){RoutineFault22(e);}
#if AMHERST_TESTS
            Load13.End(Load13.Flight301Routine,routine301);
#endif
            FolkMark105(0);
            if(coop16Client&&Coop16MirrorFolk(dt)){
                folkWalks.StopSteering();cine351Count=0;cine351HadWait=false;
                folkTickCost=folkWatch.Elapsed.TotalMilliseconds;return;
            }
            Vector2 eye=FolkEye;
            // A camera cut across the same block can leave both views on the same walkers.
            if((eye-folkCentre).sqrMagnitude>240*240){Coop29ResetFolk();folkPrefill=Mathf.Max(folkPrefill,1);}
            folkCentre=eye;
#if AMHERST_TESTS
            long park301=Load13.Begin();
#endif
            if(StreetLife&&folkPrefill<=1)Park100Tick(dt,folkPrefill==1&&flight301Tries==0);
#if AMHERST_TESTS
            Load13.End(Load13.Flight301Park,park301);
#endif
            FolkMark105(1);
            if(folkPrefill>0){
                // Use the two settling ticks for the same walk survey the fill will need.
                if(Flight275High&&folkPrefill>1){
                    long survey=Load13.Begin();
                    double until=Time.realtimeSinceStartupAsDouble+.00075;
                    while(Time.realtimeSinceStartupAsDouble<until&&FolkCells(eye,false,until)){}
                    Load13.End(Load13.FolkRaster,survey);
                }
                if(--folkPrefill==0){
                    long h17=Load13.Begin();
                    if(flight301Tries==0)FolkCells(eye,true);
                    Load13.End(Load13.FolkRaster,h17);
                    streetFill=true;
                    folkCellsMs=folkWatch.Elapsed.TotalMilliseconds;
                    h17=Load13.Begin();if(flight301Tries==0)folkTarget=CrowdShare99(eye);
                    // A missed sample in the nine walk cells need not end the whole fill.
                    int misses=flight301Misses,limit=Crowd71&&StreetLife&&DistrictOf(eye)==Valley.District.Downtown?12:3;
                    CrowdRadius99(eye,folkTarget,out int present);
                    int first=flight301Tries;
                    flight301Tries=flight301Misses=0;
                    for(int tries=first;tries<FolkCapacity*2&&present<folkTarget;tries++){
                        if(tries>first&&Flight275High&&folkWatch.Elapsed.TotalMilliseconds>=1.5){
                            flight301Tries=tries;flight301Misses=misses;
                            folkPrefill=1;
                            break;
                        }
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
#if AMHERST_TESTS
                        if(Cine351Kept(f.id))continue;
#endif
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
#if AMHERST_TESTS
                long outfits301=Load13.Begin();
#endif
                if(Crowd71)CrowdOutfits99();
#if AMHERST_TESTS
                Load13.End(Load13.Flight301Outfits,outfits301);
#endif
                StreetTick(eye,dt,streetFill);streetFill=false;
            }
            folkSpawnMs=folkWatch.Elapsed.TotalMilliseconds;
            FolkMark105(5);
            if(coop16On&&Coop29OwnCrowd&&folkPrefill==0)Coop16FolkAround();
            long r17=Load13.Begin();Rag10Tick(dt);Load13.End(Load13.FolkRag,r17);r17=Load13.Begin();
            FolkMark105(6);
            peopleNear22.frame=-1;
            Cine351Refresh();
            if(StreetLife)RainCrowd501(Valley.Time);
            bool steer=!Valley.Headless&&!coop16On&&!coop16Client&&!coop16ServerOn&&folkWalks.RoutesReady;
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive)continue;
                var before=f.map;
                StepMark105(-1);
                RainFold501(f,dt);
                FolkStep(i,f,dt,steer);
                StepMark105(6);
                // Followers and separation pushes must also respect the gap.
                if(f.rag==null&&(Vector2.Dot(f.map-before,f.guard100)<-.00001f||Vector2.Dot(f.map-before,f.otherGuard100)<-.00001f)){
                    f.map=before;f.vel=default;f.pace=0;
                }
                f.guard100=f.otherGuard100=default;
                folkWalks.FinishSteering(i,f.map,f.lift);
            }
            FolkSteeringObstacles(eye);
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
        bool FolkNativeSteering(int index,Folk f,float wanted,out Vector2 velocity){
            velocity=default;
            if(wanted<=0||f.state!=FolkState.Walking||f.walkCorner is not Vector2 corner||
                f.act!=Doing.None||f.lead>=0||f.group!=0||f.partner>=0||f.visit71!=0||f.faction28!=0||
                Interrupted22(f)||Protected22(index,f)||(f.wear&(Dog22|Worker22))!=0)return false;
            float distance=(f.map-folkCentre).sqrMagnitude;
            if(distance>FolkNearRange*FolkNearRange||
                distance>18*18&&!folkWalks.HasSteering(index)&&!Valley.Visible(data.World(f.map,f.lift+.85f),1.4f))return false;
            return folkWalks.TrySteering(index,f.map,corner,f.speed*wanted,out velocity);
        }
        void FolkSteeringObstacles(Vector2 eye){
            if(folkWalks.SteeringActive){
                if(!BoltwoodBelow&&rooms19Room==null&&floor==null){
                    bool bike=Bike29Riding;
                    var velocity=bike?Direction(heading)*Bike29Core.Speed:walking?m10Vel:Direction(heading)*speed;
                    folkWalks.SteeringObstacle(data.World(player,town.WalkLift(player)),velocity,bike?.65f:walking?.36f:1.2f);
                }
                for(int i=0;i<folks.Length;i++){
                    var f=folks[i];
                    if(!f.alive||f.state==FolkState.Sitting||f.rag!=null||f.shop71!=null||folkWalks.HasSteering(i)||
                        (f.map-eye).sqrMagnitude>(FolkNearRange+4)*(FolkNearRange+4))continue;
                    if(!folkWalks.SteeringObstacle(data.World(f.map,f.lift),f.vel,.32f))break;
                }
            }
            folkWalks.FinishSteeringObstacles();
        }
        void FolkStep(int index,Folk f,float dt,bool steer){
            if(f.coop29Down>0){
                if(Guns27Dead(f)){
                    if(Guns27BodyGone(f.guns27DiedAt,data.World(f.map,f.lift)))FolkRemove(index);
                    return;
                }
                f.coop29Down=Mathf.Max(0,f.coop29Down-dt);
                if(f.coop29Down==0){f.spared=Valley.Time+1.5f;f.hurt=true;rag10Recovered++;}
                return;
            }
            Vector2 before=f.map;
            float wanted=1;
            f.clock-=dt;f.think-=dt;f.look2+=dt;
            if(f.seasonLift22!=0){f.lift-=f.seasonLift22;f.seasonLift22=0;}
            if(f.curb100!=default&&f.rag==null){
                Vector2 way=f.curb100;f.curb100=default;
                f.heading=FolkTurn(f.heading,Heading(way),6*dt);
                var step=way*1.6f;
                if(!Life21ClearStep(f,f.map+step*dt))step=default;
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
                        f.shop71=Rooms19Host.Live.BeginVisit(f.face,f.map,data.Height(f.map)+f.lift);
                    if(f.shop71!=null){StepShopVisit71(index,f,dt);return;}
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
            bool cine351Wait=false;
            // Nobody stops in the road or while running away.
            if(cine351Count>0&&f.flee<=0&&f.state!=FolkState.Sitting&&f.state!=FolkState.Crossing){
                var dir=f.state==FolkState.Waiting&&(f.goal-f.map).sqrMagnitude>.001f
                    ?(f.goal-f.map).normalized:Direction(f.heading);
                if(Cine351Test(f.map,dir,f.speed,f.cine132Wait,out var guard)){
                    cine351Wait=true;
                    cine351HadWait=true;
                }
                if(guard!=default){
                    if(f.guard100==default)f.guard100=guard;
                    else f.otherGuard100=guard;
                }
            }
            f.cine132Wait=cine351Wait;
            bool decideHeading=false;
            if(cine351Wait){wanted=0;aside=0;}
            else if(!follows&&!RainWalk501(f,ref wanted,dt))switch(f.state){
                case FolkState.Standing:{
                    wanted=0;
                    if(f.partner>=0)f.heading=FolkTurn(f.heading,Heading(folks[f.partner].map-f.map),3*dt);
                    else if(f.act!=Doing.None)f.heading=FolkTurn(f.heading,Heading(f.face-f.map),3*dt);
                    else if(f.visit71<0)f.heading=FolkTurn(f.heading,f.want,3*dt);
                    if(f.clock<=0||f.partner<0&&f.act==Doing.None&&f.visit71>=0){
                        f.state=FolkState.Walking;
                        f.visit71=0;f.walkCorner=null;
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
                        if(f.clock<=0&&folkWalks.CanEnter(f.map,f.goal)){f.state=FolkState.Crossing;f.from=f.map;f.clock=0;folkCrossings++;}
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
                        if(f.state==FolkState.Waiting)wanted=0;
                    }
                    decideHeading=true;
                    break;
            }
            Vector2 velocity=default;
            bool native=steer&&decideHeading&&FolkNativeSteering(index,f,wanted,out velocity);
            if(decideHeading){
                float target=native&&velocity.sqrMagnitude>.0025f?Heading(velocity):f.want;
                f.heading=FolkTurn(f.heading,target,(f.jogger?3.2f:4.2f)*dt);
            }
            if(f.state==FolkState.Crossing)FolkRound(f,ref wanted,dt);      // FolkCars.cs
            if(native){
                StepMark105(3);
                f.pace=Mathf.MoveTowards(f.pace,velocity.magnitude/Mathf.Max(.1f,f.speed),dt*2.5f);
                var next=f.map+Vector2.ClampMagnitude(velocity,f.speed*f.pace)*dt;
                if(next!=f.map){
                    if(folkWalks.WalkLine(f.map,next,sidewalk:true)&&!FolkBumps(f.map,next))f.map=next;
                    else{
                        f.walkCorner=null;
                        f.pace*=.6f;
                        f.think=Mathf.Min(f.think,.1f);
                    }
                }
                Organizer30Space(ref f.map);
                StepMark105(4);
            }else FolkStepWithoutAgent(index,f,wanted,aside,cine351Wait,dt);
            Lord127Space(f,dt);
            StepMark105(5);
            if(data.boltwood?.Opening(f.map,.65f)==true)f.map=before;
            f.vel=(f.map-before)/dt;
            // Looking up the stride also settles the near body's physical step.
            float stride=Folk9Stride(f);
            float moved=(f.map-before).magnitude;
            if(f.pace>.05f)f.phase=Mathf.Repeat(f.phase+moved/stride,1);
            float lift=f.state==FolkState.Crossing&&folkWalks.Kind(f.map)==FolkWalks.None?0:folkWalks.Lift(f.map);
            f.lift=Mathf.MoveTowards(f.lift,lift,dt*.9f);
        }
        void FolkStepWithoutAgent(int index,Folk f,float wanted,float aside,bool cine351Wait,float dt){
            // Manners: the player and other people.
            Vector2 forward=Direction(f.heading),right=new Vector2(-forward.y,forward.x);
            // One neighborhood query covers passing, companions and separation.
            var neighbors=NearPeople22(f.map,10);
            float nudge=aside;
            if(f.state!=FolkState.Standing&&!cine351Wait){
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
                    // A shove can leave a walker just outside the mesh.
                    if(f.walkCorner.HasValue&&Vector2.Dot(forward,Direction(f.want))>.7f&&Life21ClearStep(f,next))f.map=next;
                    // Blocked: look again soon, not in every frame.
                    else f.think=Mathf.Min(f.think,.1f);
                }
                else if(folkWalks.WalkLine(f.map,next)&&!FolkBumps(f.map,next))f.map=next;
                else if(nudge!=0&&folkWalks.WalkLine(f.map,f.map+forward*speed*dt)&&
                    !FolkBumps(f.map,f.map+forward*speed*dt))f.map+=forward*speed*dt;
                else{
                    f.walkCorner=null;f.pace*=.6f;
                    f.think=Mathf.Min(f.think,.1f);
                    f.heading=FolkTurn(f.heading,f.want,7*dt);
                }
            }
            Organizer30Space(ref f.map);
            StepMark105(4);
            // Never stand inside one another. Keep a waiting walker planted rather than sliding into a shot.
            if(!cine351Wait||f.pace>.1f)foreach(int j in neighbors){
                var g=folks[j];
                if(j==index||!g.alive||g.state==FolkState.Sitting)continue;
                Vector2 d=f.map-g.map;float m=d.sqrMagnitude;
                float room=f.state==FolkState.Waiting||cine351Wait?.9f:.68f;
                if(m>room*room)continue;
                Vector2 push=m>1e-5f?d/Mathf.Sqrt(m):right;
                Vector2 q=f.map+push*Mathf.Min(room-Mathf.Sqrt(m),1.2f*dt);
                if(f.state==FolkState.Crossing||folkWalks.WalkLine(f.map,q)&&!FolkBumps(f.map,q))f.map=q;
            }
        }
        static void EndShopVisit71(Folk f){
            if(f.shop71!=null&&Rooms19Host.Live)Rooms19Host.Live.EndVisit(f.shop71);
            f.shop71=null;
            f.visit71=0;
        }

        // The same street actor publishes its pose on both sides of the door.
        void StepShopVisit71(int index,Folk f,float dt){
            var visit=f.shop71;
            var host=Rooms19Host.Live;
            if(!host||visit.nav==null){
                EndShopVisit71(f);
                f.vel=default;
                f.pace=0;
                return;
            }
            bool active=host.VisitStep(visit,index,f.map,f.speed,dt,out var next,out float y,ref f.want);
            var delta=next-f.map;
            if(delta.sqrMagnitude>1e-8f)f.want=WorldData.Heading(delta);
            f.heading=FolkTurn(f.heading,f.want,5*dt);
            f.vel=delta/dt;
            f.pace=f.vel.magnitude/Mathf.Max(.1f,f.speed);
            f.phase=Mathf.Repeat(f.phase+delta.magnitude/Folk9Stride(f),1);
            f.map=next;
            f.lift=y-data.Height(next);
            if(!active){
                EndShopVisit71(f);
                f.want=f.heading;
                f.think=.2f;
            }
        }
        // A step that would take someone further into a post, bin or bench.
        bool FolkBumps(Vector2 from,Vector2 to,bool shove129Crossing=false){
            if(data.boltwood?.Opening(to,.65f)==true||Rally21Bars(from,to))return true;
            if(!StreetLife)return false;
            if(!shove129Crossing&&town.Paving(to)==1&&town.Paving(from)!=1&&FolkOnRoad(to))return true;
            propScratch.Clear();KerbsideProps.Near(to,.14f,propScratch);
            foreach(var hit in propScratch)if((to-hit.position).sqrMagnitude<(from-hit.position).sqrMagnitude)return true;
            return false;
        }
        void FolkSteer(Folk f){
            var p=f.map;
            if(folkWalks.Kind(p)==FolkWalks.None){
                f.walkCorner=null;
                if(folkWalks.Near(p,12,out var back)&&folkWalks.Kind(back)==FolkWalks.Walk&&
                    (FolkOnRoad(p)||!FolkOnRoad((p+back)*.5f))){
                    f.walkCorner=back;
                    f.want=Heading(back-p);
                }
                return;
            }
            if(FolkSeekCrossing(f))return;
            if(f.walkCorner is Vector2 next&&(next-p).sqrMagnitude>.36f&&folkWalks.WalkLine(p,next)){
                f.want=Heading(next-p);
                return;
            }
            // Choose a destination ahead, with a small right-hand preference.
            // Unity chooses the route and the first turn around obstacles.
            var ahead=Direction(f.heading);
            var aim=p+ahead*10+new Vector2(-ahead.y,ahead.x)*f.side;
            if(folkWalks.Near(aim,5,out var goal)&&folkWalks.Corner(p,goal,out var corner)){
                f.walkCorner=corner;
                f.want=Heading(corner-p);
            }else{
                f.walkCorner=null;
                f.want=FolkBestRun(p,out float open)>.9f?open:f.heading+Mathf.PI;
            }
        }
        bool FolkOnRoad(Vector2 p){
            var tile=town.Tile(p);
            if(tile==null)return false;
            var road=data.Nearest(tile,p);
            return road.distance<=road.width;
        }
        bool FolkSeekCrossing(Folk f){
            if(RoutineOn22&&(f.wear&Dog22)!=0)return false;
            if((f.map-f.from).sqrMagnitude<25&&f.from!=f.map&&f.clock>-6)return false;
            var cycle=folkWalks.CrossingAt(f.map,Direction(f.heading),out var landing);
            if(cycle==null)return false;
            int waiting=0;
            foreach(int j in NearPeople22(f.map,4)){
                var other=folks[j];
                if(other.state==FolkState.Waiting&&(other.map-f.map).sqrMagnitude<9&&++waiting>=2)return false;
            }
            cycle.Call(town.RoadTime);
            f.walkCorner=null;f.goal=landing;f.state=FolkState.Waiting;f.from=f.map;
            f.clock=.5f+Valley.Hash01(f.id,(int)(Valley.Time*3))*1.1f;f.think=.2f;
            return true;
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
        // A skipped late hook must not leave last frame's pedestrians in the scene.
        void HideStaleFolk(){
            if(folkFrame72!=Time.frameCount)foreach(var f in folks)f.HidePose();
        }
        void FolkShowPose(Folk f,Mesh mesh,Material[] set,int tier,bool shadow,Vector3 at,Quaternion facing,Vector3 scale){
            if(!f.poseView){
                var go=new GameObject("Folk pose");
                go.transform.SetParent(folkRoot,false);
                f.poseFilter=go.AddComponent<MeshFilter>();
                f.poseView=go.AddComponent<MeshRenderer>().Unbounced();
                f.poseView.enabled=false;
                f.poseView.lightProbeUsage=LightProbeUsage.Off;
                f.poseView.reflectionProbeUsage=ReflectionProbeUsage.Off;
            }
            var view=f.poseView;
            var t=view.transform;
            bool shown=view.enabled;
            var previous=t.position;
            // A new appearance or a jump has only camera motion. Unity tracks continuous movement.
            var motion=shown&&folkFrame72==Time.frameCount-1&&(at-previous).sqrMagnitude<1
                ?MotionVectorGenerationMode.Object:MotionVectorGenerationMode.Camera;
            if(view.motionVectorGenerationMode!=motion)view.motionVectorGenerationMode=motion;
            if(!previous.Equals(at)||!t.rotation.Equals(facing))t.SetPositionAndRotation(at,facing);
            if(!t.localScale.Equals(scale))t.localScale=scale;
            if(f.poseFilter.sharedMesh!=mesh)f.poseFilter.sharedMesh=mesh;
            if(f.poseSet!=set){view.sharedMaterials=set;f.poseSet=set;}
            short lod=(short)(tier==0?0:mesh.lodCount-1);
            if(view.forceMeshLod!=lod)view.forceMeshLod=lod;
            var cast=shadow?ShadowCastingMode.On:ShadowCastingMode.Off;
            if(view.shadowCastingMode!=cast)view.shadowCastingMode=cast;
            if(!shown)view.enabled=true;
        }
        partial void FolkLate(float dt){
            if(!folkReady)return;
            folkWatch.Restart();
            FolkAssignRigs();
            FolkMark105(9);
            folkDrawnMid=folkDrawnFar=0;
            float shadeReach=Mathf.Max(60,Neighborhood.gfx15CarShade);
            float shadeReach2=shadeReach*shadeReach;
            streetKit?.Begin();
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive)continue;
                Vector3 at=data.World(f.map,f.lift+.004f);
                float d2=Valley.CamDistance2(at);
                // Selfie141People supplies the poses outside this view to the portrait camera.
                if(f.near<0&&((RoutineOn22?d2>=(Crowd71?120*120:95*95):d2>FolkDrawRange*FolkDrawRange)||!Valley.Visible(at+Vector3.up*.9f,f.park100?.role==2?7:1.3f))){
                    f.HidePose();
                    continue;
                }
                var facing=Quaternion.Euler(0,f.heading*Mathf.Rad2Deg,0);
                if(f.near>=0){
                    FolkPose(f,at,dt);
                    if(f.park100!=null&&f.rag==null)Park100Pose(f,folkPool[f.near],f.park100);
                    else if(streetKit!=null&&f.rag==null)StreetWear(f,at,StreetFrame(f),facing,folkPool[f.near]);
                    continue;
                }
                int tier=d2<FolkMidRange*FolkMidRange?0:1;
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
                var mesh=folkLooks.meshes[f.rig,tier,frame];
                var set=f.faction28!=0?Factions28Set(f):folkLooks.materials[f.rig*FolkLooks.PerRig+f.look];
                var scale=new Vector3(f.wide,f.scale,f.wide)*(RoutineOn22?Range22(d2):1);
                FolkShowPose(f,mesh,set,tier,d2<shadeReach2,at,facing,scale);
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
            // Fighting poses need a full rig, whatever the quality. A guest hears the pose, not the role.
            foreach(var m in factions28Members)
                if(m!=null&&m.slot>=0&&(m.role>=Faction28Role.Attack&&m.role<=Faction28Role.Cover||m.pose==Life21Pose.Guard)){wanted=Mathf.Max(wanted,5);break;}
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.rag!=null)continue;
                Vector3 at=data.World(f.map,f.lift);
                float distance=Mathf.Sqrt(Valley.CamDistance2(at));
                float d=Life21RigDistance(f,distance);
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
            f.HidePose();
            folkPoolUser[s]=index;f.near=s;
            var person=folkPool[s];
            int look=f.faction28!=0?Factions28LookKey(f):f.rig*FolkLooks.PerRig+f.look;
            if(folkPoolLook[s]!=look){
                if(look>=1000||folkPoolLook[s]>=1000)Factions28Fit(f,folkSkins[s]);
                else folkSkins[s].sharedMaterials=folkLooks.materials[look];
                folkPoolLook[s]=look;
            }
            person.left.planted=person.right.planted=false;
            person.body.localScale=new Vector3(f.wide,f.scale,f.wide);
            person.body.gameObject.SetActive(true);
            Folk9Assign(s,f);
        }
        void FolkPose(Folk f,Vector3 at,float dt){
            if(f.rag!=null){Rag10Down(f,dt);return;}
            Folk9Near(f,at,dt);
            if(f.hit132!=null&&folk9States[f.near].visible48)Hit132Pose(f.hit132,folkPool[f.near],f.phase);
            if(f.faction28!=0&&!folkPool[f.near].steps48.visible48){f.life21Motion=default;return;}
            if(Life21On)Life21Body(f,folkPool[f.near],dt);
            folk9States[f.near].move221Rise?.Move221Stand(dt);
            if(Rag10On&&motoring&&Mathf.Abs(speed)>2&&(f.map-player).sqrMagnitude<22*22)Rag10Watch(folkPool[f.near]);
        }
    }
}
