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
        }
        const int FolkCapacity=96;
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
        readonly Matrix4x4[] folkBlobs=new Matrix4x4[FolkCapacity+1];
        readonly List<Vector2> folkSpotScratch=new List<Vector2>();
        readonly float[] folkNearDistance=new float[8];
        readonly int[] folkNearPick=new int[8];
        Material folkBlobMaterial;
        Texture2D folkBlobTexture;
        Mesh folkQuad;
        int folkSerial,folkAlive,folkTarget,folkSpawnSerial,folkPrefill;
        float folkCheck,folkScale=1;
        Vector2 folkCentre;
        bool folkReady,folkAnnounced,streetFill;
        // counters read by the probe
        int folkCrossings,folkNearCount,folkDrawnMid,folkDrawnFar;
        double folkCostSum,folkCostPeak;int folkCostFrames,folkHitches,folkGc;
        // Where the tick went: surveying, then spawning, then stepping.
        double folkCellsMs,folkSpawnMs;Vector4 folkPeakParts;
        readonly System.Diagnostics.Stopwatch folkWatch=new System.Diagnostics.Stopwatch();
        double folkTickCost;

        partial void FolkStart(){
            if(activePerson==null)return;
            float began=Time.realtimeSinceStartup;
            folkRoot=new GameObject("Townsfolk").transform;
            folkWalks=new FolkWalks(this);
            folks=new Folk[FolkCapacity];
            for(int i=0;i<folks.Length;i++)folks[i]=new Folk();
            Folk9Sizes();
            int pooled=FolkLooks.Rigs*folkRigsPerPerson;
            folkPool=new CastRig[pooled];folkSkins=new SkinnedMeshRenderer[pooled];folkPoolUser=new int[pooled];folkPoolLook=new int[pooled];
            if(folk9Crowd)Folk9Pool();else
            for(int i=0;i<folkPool.Length;i++){
                int rig=i/folkRigsPerPerson;
                var person=folkPool[i]=new CastRig(rig,folkRoot,travelers[rig]);
                folkSkins[i]=person.body.GetComponentInChildren<SkinnedMeshRenderer>(true);
                folkPoolUser[i]=-1;folkPoolLook[i]=-1;
            }
            folkLooks=new FolkLooks();
            if(folk9Crowd)Folk9Materials();
            else{
                var originals=new Material[3][];
                for(int rig=0;rig<3;rig++)originals[rig]=folkSkins[rig*folkRigsPerPerson].sharedMaterials;
                folkLooks.Build(originals,StreetLife?FolkLooks.PerRig:FolkLooks.Classic);
            }
            if(StreetLife){streetKit=new StreetKit();if(!streetKit.Build())streetKit=null;}
            FolkBake();
            FolkBlobAssets();
            folkReady=true;folkPrefill=3;
            Rag10Init();
            Debug.Log($"AMHERST folk ready: {folkLooks.materials.Length} looks, {FolkLooks.Frames} poses x 2 tiers x {FolkLooks.Rigs} bodies ({folkLooks.Triangles0}/{folkLooks.Triangles1} tris), "+
                $"{folkPool.Length} pooled rigs, setup {(Time.realtimeSinceStartup-began)*1000:F0} ms");
        }
        void FolkBake(){
            var baked=new Mesh();
            var vertices=new List<Vector3>(20000);var normals=new List<Vector3>(20000);var tangents=new List<Vector4>(20000);
            var uvs=new List<Vector2>(20000);
            for(int rig=0;rig<FolkLooks.Rigs;rig++){
                var person=folkPool[rig*folkRigsPerPerson];
                var skin=folkSkins[rig*folkRigsPerPerson];
                var shared=skin.sharedMesh;
                shared.GetUVs(0,uvs);
                var subs=new int[shared.subMeshCount][];
                var coarse=new float[subs.Length];var rough=new float[subs.Length];
                var set=skin.sharedMaterials;
                for(int s=0;s<subs.Length;s++){
                    subs[s]=shared.GetTriangles(s);
                    string name=s<set.Length?set[s].name:"";
                    coarse[s]=name.Contains("opacity")?0:name.Contains("head")?.016f:.026f;
                    rough[s]=name.Contains("opacity")?.025f:name.Contains("head")?.035f:.064f;
                }
                person.body.SetParent(folkRoot,false);
                person.body.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                person.body.gameObject.SetActive(true);
                FolkLooks.Reduction fine=null,far=null;
                // Frame -1 is the standing pose that defines the clusters.
                int frames=StreetLife?FolkLooks.Frames:FolkLooks.BaseFrames;
                for(int f=-1;f<frames;f++){
                    int frame=Mathf.Max(0,f);
                    if(folk9Crowd){
                        if(f>=0&&Folk9Share(f)!=f){
                            int same=Folk9Share(f);
                            folkLooks.meshes[rig,0,f]=folkLooks.meshes[rig,0,same];folkLooks.meshes[rig,1,f]=folkLooks.meshes[rig,1,same];
                            wearChest[rig,f]=wearChest[rig,same];wearHead[rig,f]=wearHead[rig,same];wearHand[rig,f]=wearHand[rig,same];
                            continue;
                        }
                        Folk9Frame(person,rig*folkRigsPerPerson,rig,f<0?FolkLooks.FirstIdle:f);
                    }else if(frame>=FolkLooks.BaseFrames){
                        StreetClip(person,frame,(frame-FolkLooks.FirstUmbrella)/(float)FolkLooks.WalkFrames);
                        StreetPose(person,person.body,frame,1);
                    }else if(frame>=FolkLooks.FirstIdle){
                        person.idle.Apply(person.joints,(frame-FolkLooks.FirstIdle)/(float)FolkLooks.IdleFrames);
                        person.left.RestArm(person.body.right,11,1);person.right.RestArm(person.body.right,11,1);
                    }else if(frame>=FolkLooks.FirstRun)person.run.Apply(person.joints,(frame-FolkLooks.FirstRun)/(float)FolkLooks.RunFrames);
                    else if(f>=0)person.walk.Apply(person.joints,frame/(float)FolkLooks.WalkFrames);
                    else person.idle.Apply(person.joints,0);
                    if(f>=0)WearAnchor(person,rig,f);
                    skin.BakeMesh(baked,true);
                    baked.GetVertices(vertices);baked.GetNormals(normals);baked.GetTangents(tangents);
                    var pose=skin.transform.localToWorldMatrix;
                    var v=vertices.ToArray();var n=normals.ToArray();var t=tangents.ToArray();
                    for(int i=0;i<v.Length;i++){
                        v[i]=pose.MultiplyPoint3x4(v[i]);
                        n[i]=pose.MultiplyVector(n[i]).normalized;
                        Vector3 along=pose.MultiplyVector(t[i]).normalized;
                        t[i]=new Vector4(along.x,along.y,along.z,t[i].w);
                    }
                    if(f<0){
                        var uv=uvs.ToArray();
                        fine=new FolkLooks.Reduction(v,uv,subs,coarse);
                        far=new FolkLooks.Reduction(v,uv,subs,rough);
                        continue;
                    }
                    folkLooks.meshes[rig,0,f]=fine.Apply(v,n,t);folkLooks.meshes[rig,1,f]=far.Apply(v,n,t);
                    folkLooks.Own(folkLooks.meshes[rig,0,f]);folkLooks.Own(folkLooks.meshes[rig,1,f]);
                }
                folkLooks.Triangles0=Mathf.Max(folkLooks.Triangles0,fine.TriangleCount);
                folkLooks.Triangles1=Mathf.Max(folkLooks.Triangles1,far.TriangleCount);
                person.body.gameObject.SetActive(false);
                if(!folk9Crowd)person.idle.Apply(person.joints,0);
            }
            Destroy(baked);
        }
        void FolkBlobAssets(){
            folkBlobTexture=new Texture2D(64,64,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[64*64];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                float r=new Vector2((x+.5f)/32-1,(y+.5f)/32-1).magnitude;
                float a=1-Mathf.SmoothStep(0,1,r);
                pixels[y*64+x]=new Color32(255,255,255,(byte)(255*a));
            }
            folkBlobTexture.SetPixels32(pixels);folkBlobTexture.Apply(true,true);
            folkBlobMaterial=Valley.NewMaterial("UnlitTransparent");
            if(folkBlobMaterial){
                folkBlobMaterial.SetColor("_BaseColor",new Color(0,0,0,.62f));
                folkBlobMaterial.SetTexture("_BaseMap",folkBlobTexture);
            }
            folkQuad=new Mesh{name="Folk contact"};
            folkQuad.vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f),new Vector3(.5f,0,-.5f)};
            folkQuad.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};
            folkQuad.triangles=new[]{0,1,2,0,2,3};
            folkQuad.RecalculateNormals();folkQuad.RecalculateBounds();
        }
        partial void Rag10Tick(float dt);
        partial void FolkDispose(){
            folkReady=false;
            Rag10Dispose();
            folkLooks?.Dispose();
            streetKit?.Dispose();
            if(folkBlobMaterial)Destroy(folkBlobMaterial);
            if(folkBlobTexture)Destroy(folkBlobTexture);
            if(folkQuad)Destroy(folkQuad);
            if(folkRoot)Destroy(folkRoot.gameObject);
        }
        partial void FolkCellAttached(in Valley.Cell cell){folkWalks?.Attached(cell.key);}
        partial void FolkCellRetired(in Valley.Cell cell){folkWalks?.Retire(cell.key);}
        partial void FolkReset(){
            if(!folkReady)return;
            FolkClear();
            folkPrefill=3;   // once the camera has settled, fill the streets at once
        }
        void FolkClear(){
            for(int i=0;i<folks.Length;i++)if(folks[i].alive)FolkRemove(i);
            folkSerial=0;folkSpawnSerial=0;
            Valley.WalkerCount=0;
        }
        void FolkRemove(int i){
            var f=folks[i];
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
            if(StreetLife)return StreetWanted(at);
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
            return Mathf.Min(FolkCapacity-16,Mathf.RoundToInt(peak*day*sky*Mathf.Lerp(.55f,1,Mathf.InverseLerp(.35f,1,Valley.Quality))*folkScale));
        }
        Vector2 FolkEye=>new Vector2(Valley.CamPos.x,-Valley.CamPos.z);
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
            for(float d=.35f;d<=reach;d+=.35f)if(folkWalks.Kind(p+dir*d)==FolkWalks.None)return d-.35f;
            return reach;
        }
        float FolkBestRun(Vector2 p,out float bearing){
            float best=-1;bearing=0;
            for(int i=0;i<16;i++){
                float a=i*Mathf.PI/8;
                float run=FolkRun(p,Direction(a),9);
                if(run>best+.01f){best=run;bearing=a;}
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
        bool FolkSpawn(Vector2 eye,bool anywhere){
            var mid=Cell(eye);
            float inner=anywhere?4:40,outer=anywhere?85:90;
            int total=0;
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var c=folkWalks.Get(mid+new Vector2Int(i,j));
                if(c!=null)total+=c.spots.Count;
            }
            if(total==0)return false;
            for(int attempt=0;attempt<(anywhere?90:24);attempt++){
                int serial=++folkSpawnSerial;
                int pick=Valley.HashInt(serial*7919+17,total);
                Vector2 p=default;
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                    var c=folkWalks.Get(mid+new Vector2Int(i,j));
                    if(c==null||pick<0)continue;
                    if(pick<c.spots.Count){p=c.spots[pick];pick=-1;}else pick-=c.spots.Count;
                }
                float d=(p-eye).magnitude;
                if(d<inner||d>outer)continue;
                // Favour the nearer streets: life should be where it can be seen.
                float keep=StreetLife?(d<40?1:d<55?.6f:d<70?.22f:.07f):d<45?1:d<62?.45f:.18f;
                // Open greens have few walks close by: fill from further off.
                if(StreetLife&&folkAlive<folkTarget*3/4)keep=Mathf.Max(keep,.45f);
                if(Valley.Hash01(serial,31)>keep)continue;
                if(!anywhere&&d<75&&Valley.Visible(data.World(p,1),1.5f))continue;
                if(StreetLife&&(ParkedAt(p,.3f)||folkWalks.Kind(p)==FolkWalks.None))continue;
                if(folk9Crowd&&!Folk9Roomy(p)||!FolkFree(p,folk9Crowd?2.3f:StreetLife?1.5f:2.2f)||FolkBestRun(p,out float bearing)<5||town.Blocked(p,.25f))continue;
                if(Valley.Hash01(serial,5)<.5f)bearing+=Mathf.PI;
                if(FolkRun(p,Direction(bearing),3)<1.5f)bearing+=Mathf.PI;
                int slot=FolkSlot();
                if(slot<0)return false;
                var f=FolkMake(slot,p,bearing);
                if(StreetLife){StreetCompany(slot,f,p,bearing);return true;}
                if(!f.jogger&&Valley.Hash01(f.id,11)<.16f&&folkAlive<folkTarget){
                    // Two acquaintances who have stopped to talk, along the walk.
                    var q=p+Direction(bearing)*.95f;
                    int other=FolkSlot();
                    if(other>=0&&folkWalks.Kind(q)!=FolkWalks.None&&!town.Blocked(q,.25f)){
                        var g=FolkMake(other,q,bearing+Mathf.PI);
                        g.jogger=false;g.state=f.state=FolkState.Standing;
                        f.partner=other;g.partner=slot;
                        f.clock=g.clock=25+90*Valley.Hash01(f.id,12);
                        f.speed=g.speed=1.3f;f.pace=g.pace=0;
                        if(g.rig==f.rig&&g.look==f.look)g.look=(g.look+1)%(folk9Crowd?FolkLooks.PerRig:FolkLooks.Classic);
                    }
                }
                return true;
            }
            return false;
        }
        Folk FolkMake(int slot,Vector2 p,float bearing){
            var f=folks[slot];
            f.alive=true;folkAlive++;f.Rag10Fresh();
            f.id=++folkSerial;
            f.rig=(f.id+Valley.HashInt(f.id,2))%FolkLooks.Rigs;
            f.look=Valley.HashInt(f.id*31+5,StreetLife||folk9Crowd?FolkLooks.PerRig:FolkLooks.Classic);
            f.scale=Mathf.Lerp(.94f,1.06f,Valley.Hash01(f.id,2));
            bool daylight=Valley.Hour>6&&Valley.Hour<20&&Valley.Weather!=2;
            f.jogger=daylight&&Valley.Hash01(f.id,3)<.08f;
            f.speed=f.jogger?Mathf.Lerp(2.6f,3.2f,Valley.Hash01(f.id,4)):Mathf.Lerp(1.1f,1.62f,Valley.Hash01(f.id,4));
            if(Valley.Weather==2&&!f.jogger)f.speed*=1.15f;
            f.phase=Valley.Hash01(f.id,6);
            f.side=Mathf.Lerp(.4f,.75f,Valley.Hash01(f.id,7));
            f.map=f.from=f.goal=p;f.heading=f.want=bearing;f.vel=default;
            if(folk9Crowd)Folk9Cast(f);
            f.state=FolkState.Walking;f.pace=1;f.partner=-1;f.near=-1;
            f.lift=folkWalks.Lift(p);
            f.clock=0;f.think=Valley.Hash01(f.id,8)*.2f;f.hidden=0;f.look2=Valley.Hash01(f.id,9)*9;
            f.act=Doing.None;f.lead=-1;f.leadId=0;f.group=0;f.beside=0;f.wear=0;f.wide=f.scale;
            if(StreetLife){
                if(!f.jogger){
                    // Strollers, the ordinary and people who are late.
                    float gait=Valley.Hash01(f.id,4);
                    f.speed=Mathf.Lerp(.85f,1.75f,gait*gait*(3-2*gait))*(Valley.Weather==2?1.15f:1);
                }
                StreetDress(f);
            }
            return f;
        }

        // ---------------------------------------------------------------
        // Simulation
        // ---------------------------------------------------------------
        partial void FolkTick(float dt){
            if(!folkReady||dt<=0)return;
            folkWatch.Restart();
            if(coop16Client&&Coop16MirrorFolk(dt))return;
            Vector2 eye=FolkEye;
            if((eye-folkCentre).sqrMagnitude>45*45){FolkClear();folkPrefill=Mathf.Max(folkPrefill,1);}
            folkCentre=eye;
            if(folkPrefill>0){
                if(--folkPrefill==0){
                    long h17=Load13.Begin();FolkCells(eye,true);Load13.End(Load13.FolkRaster,h17);
                    streetFill=true;
                    folkCellsMs=folkWatch.Elapsed.TotalMilliseconds;
                    h17=Load13.Begin();folkTarget=FolkWanted(eye);
                    for(int tries=0;tries<FolkCapacity*2&&folkAlive<folkTarget;tries++)if(!FolkSpawn(eye,true))break;
                    Load13.End(Load13.FolkCrowd,h17);
                }
            }else{
                long h17=Load13.Begin();FolkCells(eye,false);Load13.End(Load13.FolkRaster,h17);
                folkCellsMs=folkWatch.Elapsed.TotalMilliseconds;
                folkCheck-=dt;
                if(folkCheck<=0){
                    folkCheck=.25f;
                    h17=Load13.Begin();
                    folkTarget=FolkWanted(eye);
                    int extra=folkAlive-coop16FarFolk-folkTarget;
                    for(int i=0;i<folks.Length;i++){
                        var f=folks[i];
                        if(!f.alive||f.rag!=null)continue;
                        float d=coop16On&&!coop16Client?Mathf.Sqrt(Coop16Nearest2(f.map)):(f.map-eye).magnitude;
                        bool seen=d<95&&Valley.Visible(data.World(f.map,1),1.5f);
                        f.hidden=seen?0:f.hidden+.25f;
                        if(d>FolkRetire||(extra>0&&!seen&&d>20&&f.act!=Doing.Bus)||(!seen&&d>90&&f.hidden>15)){FolkRemove(i);extra--;}
                    }
                    for(int n=0;n<(StreetLife?4:3)&&folkAlive-coop16FarFolk<folkTarget;n++)if(!FolkSpawn(eye,false))break;
                    Load13.End(Load13.FolkCrowd,h17);
                }
            }
            if(StreetLife&&folkPrefill==0){
                StreetTick(eye,dt,streetFill);streetFill=false;
            }
            folkSpawnMs=folkWatch.Elapsed.TotalMilliseconds;
            if(coop16On&&!coop16Client&&folkPrefill==0)Coop16FolkAround();
            long r17=Load13.Begin();Rag10Tick(dt);Load13.End(Load13.FolkRag,r17);r17=Load13.Begin();
            for(int i=0;i<folks.Length;i++)if(folks[i].alive)FolkStep(i,folks[i],dt);
            Load13.End(Load13.FolkStep,r17);r17=Load13.Begin();
            FolkPublish();Load13.End(Load13.FolkPublish,r17);
            folkTickCost=folkWatch.Elapsed.TotalMilliseconds;
        }
        static float FolkTurn(float from,float to,float step){
            float a=Angle(from,to);
            return from+Mathf.Clamp(a,-step,step);
        }
        void FolkStep(int index,Folk f,float dt){
            Vector2 before=f.map;
            float wanted=1;
            f.clock-=dt;f.think-=dt;f.look2+=dt;
            if(Rag10On&&Rag10Step(f,dt))return;
            if(f.state==FolkState.Sitting){f.pace=0;f.vel=default;return;}
            float aside=0;
            bool follows=StreetLife&&StreetFollow(f,ref wanted,ref aside,dt);
            if(!follows)switch(f.state){
                case FolkState.Standing:{
                    wanted=0;
                    if(f.partner>=0)f.heading=FolkTurn(f.heading,Heading(folks[f.partner].map-f.map),3*dt);
                    else if(f.act!=Doing.None)f.heading=FolkTurn(f.heading,Heading(f.face-f.map),3*dt);
                    if(f.clock<=0||f.partner<0&&f.act==Doing.None){
                        f.state=FolkState.Walking;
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
                    if(f.think<=0){f.think=.16f;FolkSteer(f);}
                    f.heading=FolkTurn(f.heading,f.want,(f.jogger?3.2f:4.2f)*dt);
                    break;
            }
            if(f.state==FolkState.Crossing)FolkRound(f,ref wanted,dt);      // FolkCars.cs
            // Manners: the player and other people.
            Vector2 forward=Direction(f.heading),right=new Vector2(-forward.y,forward.x);
            float nudge=aside;
            if(f.state!=FolkState.Standing){
                for(int j=0;j<folks.Length;j++){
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
                Vector2 you=player-f.map;
                float near=walking?3f:5f;
                if(you.sqrMagnitude<near*near){
                    float ahead=Vector2.Dot(you,forward),across=Vector2.Dot(you,right);
                    if(ahead>-.2f&&Mathf.Abs(across)<(walking?1f:2.2f)){
                        nudge+=(across>0?-1:1)*1.3f;
                        wanted*=Mathf.Clamp01((you.magnitude-(walking?.7f:3f))/1.6f)*.85f+(walking?.15f:0);
                    }
                }
            }
            // The one in front eases off for a companion who has dropped back.
            if(StreetLife&&f.lead<0)for(int j=0;j<folks.Length;j++){
                var g=folks[j];
                if(g.alive&&g.lead==index&&g.leadId==f.id&&Vector2.Dot(f.map-g.map,forward)>1.3f){wanted*=.7f;break;}
            }
            f.pace=Mathf.MoveTowards(f.pace,wanted,dt*2.5f);
            float speed=f.speed*f.pace;
            if(speed>.02f){
                Vector2 move=forward*speed+right*Mathf.Clamp(nudge,-.8f,.8f)*Mathf.Min(1,speed);
                Vector2 next=f.map+move*dt;
                if(f.state==FolkState.Crossing){if(!FolkCarStep(f.map,next))f.map=next;}
                else if(folkWalks.Kind(next)!=FolkWalks.None&&!FolkBumps(f.map,next))f.map=next;
                else if(folkWalks.Kind(f.map+forward*speed*dt)!=FolkWalks.None&&!FolkBumps(f.map,f.map+forward*speed*dt))f.map+=forward*speed*dt;
                else{
                    f.think=0;f.pace*=.6f;
                    // Something thin that the walk raster missed: turn off it.
                    if(FolkBumps(f.map,next)){f.heading+=(Valley.Hash01(f.id,51)<.5f?-1:1)*2.6f*dt;f.want=f.heading;f.think=.4f;}
                    else f.heading=FolkTurn(f.heading,f.want,7*dt);
                }
            }
            // Never stand inside one another.
            for(int j=0;j<folks.Length;j++){
                var g=folks[j];
                if(j==index||!g.alive||g.state==FolkState.Sitting)continue;
                Vector2 d=f.map-g.map;float m=d.sqrMagnitude;
                float room=folk9Crowd?.68f:.55f;
                if(m>room*room)continue;
                Vector2 push=m>1e-5f?d/Mathf.Sqrt(m):right;
                Vector2 q=f.map+push*Mathf.Min(room-Mathf.Sqrt(m),1.2f*dt);
                if(f.state==FolkState.Crossing||folkWalks.Kind(q)!=FolkWalks.None)f.map=q;
            }
            f.vel=(f.map-before)/dt;
            float moved=(f.map-before).magnitude;
            // Gait follows the distance travelled, with the stride of this body.
            float stride=folk9Crowd?Folk9Stride(f):(f.jogger?(f.rig==1?2.632f:2.357f):(f.rig==1?1.597f:1.496f))*f.scale;
            if(f.pace>.05f)f.phase=Mathf.Repeat(f.phase+moved/stride,1);
            float lift=f.state==FolkState.Crossing&&folkWalks.Kind(f.map)==FolkWalks.None?0:folkWalks.Lift(f.map);
            f.lift=Mathf.MoveTowards(f.lift,lift,dt*.9f);
        }
        // A step that would take someone further into a post, bin or bench.
        bool FolkBumps(Vector2 from,Vector2 to){
            if(!StreetLife)return false;
            propScratch.Clear();KerbsideProps.Near(to,.14f,propScratch);
            foreach(var hit in propScratch)if((to-hit.position).sqrMagnitude<(from-hit.position).sqrMagnitude)return true;
            return false;
        }
        void FolkSteer(Folk f){
            Vector2 p=f.map;
            if(folkWalks.Kind(p)==FolkWalks.None){
                // Pushed or rebuilt off the walk: head for the nearest piece of it.
                for(float r=.5f;r<=5;r+=.5f)for(int i=0;i<12;i++){
                    var d=Direction(i*Mathf.PI/6);
                    if(folkWalks.Kind(p+d*r)==FolkWalks.None)continue;
                    f.want=f.heading=Heading(d);f.map=p+d*Mathf.Min(r,.25f);return;
                }
                return;
            }
            float best=float.NegativeInfinity,bearing=f.want,bestRun=0,ahead=FolkRun(p,Direction(f.heading),3);
            // Which way to turn at a junction changes every few seconds.
            float fancy=Valley.Hash01(f.id,(int)(Valley.Time/7))-.5f;
            for(int i=-7;i<=7;i++){
                float turn=i*.22f;
                float run=FolkRun(p,Direction(f.heading+turn),4.5f);
                float score=run-Mathf.Abs(turn)*1.15f+turn*fancy*.5f;
                if(score>best){best=score;bearing=f.heading+turn;bestRun=run;}
            }
            if(ahead<2.2f&&FolkSeekCrossing(f))return;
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
        bool FolkSeekCrossing(Folk f){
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
                    bool walkable=folkWalks.Kind(q)==FolkWalks.Walk;
                    if(!walkable){gap=true;if(!sawRoad&&FolkOnRoad(q))sawRoad=true;if(town.InBuilding(q))break;continue;}
                    if(!gap||!sawRoad||d<3)continue;
                    var landing=q+dir*.6f;
                    if(folkWalks.Kind(landing)==FolkWalks.None)landing=q;
                    if(town.Blocked(landing,.2f))break;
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
            if(!walking){
                Vector2 d=mid-player;
                if(d.sqrMagnitude<30*30&&(d.sqrMagnitude<6*6||Vector2.Dot(Direction(heading)*speed,d.normalized)>1))return false;
            }
            return !FolkCarAcross(from,to);
        }
        void FolkPublish(){
            int n=0;
            for(int i=0;i<folks.Length&&n<Valley.Walkers.Length;i++){
                var f=folks[i];
                if(!f.alive)continue;
                Valley.Walkers[n++]=new Valley.Walker{pos=data.World(f.map,f.lift),map=f.map,vel=f.vel,
                    crossing=f.rag!=null||f.state==FolkState.Crossing&&folkWalks.Kind(f.map)!=FolkWalks.Walk};
            }
            if(probeWalks&&n<Valley.Walkers.Length)Valley.Walkers[n++]=probeWalker;
            Valley.WalkerCount=n;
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
            if(StreetLife&&!(SolidWorldLive&&Crash8On)&&ParkedHitsCar(centre+forward*(way*.15f),forward,4.4f,1.9f)&&!ParkedHitsCar(centre-forward*(way*.3f),forward,4.4f,1.9f)){blocked=true;return;}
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
            var caster=new RenderParams{receiveShadows=true,shadowCastingMode=ShadowCastingMode.Off,
                renderingLayerMask=RenderingLayerMask.defaultRenderingLayerMask,motionVectorMode=MotionVectorGenerationMode.Object};
            int blobs=0;
            folkDrawnMid=folkDrawnFar=0;
            streetKit?.Begin();
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive)continue;
                Vector3 at=data.World(f.map,f.lift+.004f);
                float d2=Valley.CamDistance2(at);
                if(f.rag==null&&d2<60*60&&Valley.Visible(at,.6f))
                    folkBlobs[blobs++]=Matrix4x4.TRS(at+Vector3.up*.012f,Quaternion.Euler(0,f.heading*Mathf.Rad2Deg,0),new Vector3(.82f,1,.66f)*f.scale);
                var facing=Quaternion.Euler(0,f.heading*Mathf.Rad2Deg,0);
                if(f.near>=0){
                    FolkPose(f,at,dt);
                    if(streetKit!=null&&f.rag==null)StreetWear(f,at,StreetFrame(f),facing,folkPool[f.near]);
                    continue;
                }
                if(d2>FolkDrawRange*FolkDrawRange||!Valley.Visible(at+Vector3.up*.9f,1.3f))continue;
                int tier=d2<FolkMidRange*FolkMidRange?0:1;
                if(tier==0)folkDrawnMid++;else folkDrawnFar++;
                int frame=f.pace<.3f?FolkLooks.FirstIdle+(int)(Mathf.Repeat(f.look2*.22f,1)*FolkLooks.IdleFrames)
                    :f.jogger?FolkLooks.FirstRun+(int)(f.phase*FolkLooks.RunFrames)%FolkLooks.RunFrames
                    :(int)(f.phase*FolkLooks.WalkFrames)%FolkLooks.WalkFrames;
                if(StreetLife){
                    int posed=StreetFrame(f);
                    if(posed>=0)frame=posed;
                    if(streetKit!=null&&d2<55*55)StreetWear(f,at,frame,facing,null);
                }
                var mesh=folkLooks.meshes[f.rig,tier,frame];
                var set=folkLooks.materials[f.rig*FolkLooks.PerRig+f.look];
                folkOne[0]=Gfx15Step(f,Matrix4x4.TRS(at,facing,new Vector3(f.wide,f.scale,f.wide)));
                for(int s=0;s<set.Length&&s<mesh.subMeshCount;s++){
                    caster.material=set[s];
                    Graphics.RenderMeshInstanced(caster,mesh,s,folkOne,1);
                }
            }
            Rag10Late();
            streetKit?.Draw();
            if(walking&&walker){
                Vector3 feet=walker.position+Vector3.up*.006f;
                folkBlobs[blobs++]=Matrix4x4.TRS(feet,walker.rotation,new Vector3(.82f,1,.66f));
            }
            if(blobs>0&&folkBlobMaterial){
                var soft=new RenderParams(folkBlobMaterial){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false};
                Graphics.RenderMeshInstanced(soft,folkQuad,0,folkBlobs,blobs);
            }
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
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.rag!=null)continue;
                Vector3 at=data.World(f.map,f.lift);
                float d=Mathf.Sqrt(Valley.CamDistance2(at));
                if(d>FolkNearRange+3||(d>7&&!Valley.Visible(at+Vector3.up*.9f,1.6f)))continue;
                if(f.near>=0)d-=3;else if(d>FolkNearRange)continue;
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
            int look=f.rig*FolkLooks.PerRig+f.look;
            if(folkPoolLook[s]!=look){folkPoolLook[s]=look;folkSkins[s].sharedMaterials=folkLooks.materials[look];}
            person.left.planted=person.right.planted=false;
            person.body.localScale=new Vector3(f.wide,f.scale,f.wide);
            person.body.gameObject.SetActive(true);
            if(folk9Crowd)Folk9Assign(s,f);
        }
        void FolkPose(Folk f,Vector3 at,float dt){
            if(f.rag!=null){Rag10Down(f,dt);return;}
            if(folk9Crowd){
                Folk9Near(f,at,dt);
                if(Rag10On&&motoring&&Mathf.Abs(speed)>2&&(f.map-player).sqrMagnitude<22*22)Rag10Watch(folkPool[f.near]);
                return;
            }
            var rig=folkPool[f.near];
            var body=rig.body;
            var facing=Quaternion.Euler(0,f.heading*Mathf.Rad2Deg,0);
            body.SetPositionAndRotation(at,facing);
            int posed=StreetLife?StreetFrame(f):-1;
            if(f.state==FolkState.Sitting){
                rig.idle.Apply(rig.joints,(f.look2*.93f)/rig.idle.duration);
                StreetPose(rig,body,posed,f.scale);
                rig.head.rotation=Quaternion.AngleAxis(Mathf.Sin(f.look2*.33f+f.id)*24,Vector3.up)*rig.head.rotation;
                return;
            }
            float drive=Mathf.SmoothStep(0,1,Mathf.Clamp01(f.pace*1.4f));
            if(drive<1)rig.idle.Apply(rig.joints,(f.look2*.93f)/rig.idle.duration);
            if(drive>0)(f.jogger?rig.run:rig.walk).Apply(rig.joints,f.phase,drive);
            Vector3 right=body.right,forward=body.forward;
            if(drive<1){
                float rest=1-drive,sway=Mathf.Sin(f.look2*.7f+f.id);
                rig.pelvis.position+=right*(.025f*sway*rest);
                rig.left.RestArm(right,12-6*sway,rest);rig.right.RestArm(right,12+6*sway,rest);
            }
            if(posed>=0)StreetPose(rig,body,posed,f.scale);
            FolkFoot(rig.left,at.y,right,forward,f.scale,drive);
            FolkFoot(rig.right,at.y,right,forward,f.scale,drive);
            // Heads: chat, look both ways at the kerb, glance at the player.
            float yaw=f.state==FolkState.Waiting?Mathf.Sin(f.look2*2.6f)*52
                :f.state==FolkState.Standing?Mathf.Sin(f.look2*.9f+f.id*1.7f)*(f.act==Doing.Bus?34:9)
                :Mathf.Sin(f.look2*.43f+f.id)*7;
            // Side by side, one turns to the other now and then.
            if(f.lead>=0&&folks[f.lead].alive&&Mathf.Sin(f.look2*.6f+f.id)>.1f)yaw=Mathf.Clamp(Angle(f.heading,Heading(folks[f.lead].map-f.map))*Mathf.Rad2Deg,-60,60);
            Vector2 you=player-f.map;
            if(walking&&you.sqrMagnitude<5*5&&f.state!=FolkState.Waiting){
                float to=Angle(f.heading,Heading(you))*Mathf.Rad2Deg;
                if(Mathf.Abs(to)<75)yaw=to*.8f;
            }
            rig.head.rotation=Quaternion.AngleAxis(yaw,Vector3.up)*rig.head.rotation;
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
