#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        internal uint LightingPavement(Vector2 at){
            if(!active.TryGetValue(WorldData.Cell(at),out var block))return 0;
            var ground=block.root.transform.Find("Ground");
            return ground?ground.GetComponent<MeshRenderer>().renderingLayerMask:0;
        }
    }

    // scripts/lighting-playtest.py owns a fresh Live18 mailbox and output tree per process.
    // Use its idle player and HDR target without adding another branch to PlayCheck.
    public sealed partial class Homecoming
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void LightingProbeStart(){
            if(!Valley.Testing||!Valley.Has("-live18")||Environment.GetEnvironmentVariable("AMHERST_LIGHTING")!="1")return;
            var game=UnityEngine.Object.FindFirstObjectByType<Homecoming>();
            if(!game||Valley.Headless){Debug.LogError("Lighting probe needs the town and a GPU");Application.Quit(3);return;}
            // Live18 normally doesn't walk. Opt this test into the same motor as DoorwayProbe
            // before Start prepares the traveler's rig. Don't start two input drivers.
            game.move10Known=game.move10On=true;
            game.StartCoroutine(game.ShotGuard(game.LightingRun()));
        }

        [Serializable] sealed class LightingSample
        {
            public string name,build,gpu,preset,room,level,locals,trigger;
            public int frame,weather,volumeMask,giSteps,quality,traffic,trafficLamps,misses;
            public float hour,rain,wet,ev,fov,scale,mean,black,white,beam;
            public bool post,layers,gi,feature,oncoming,actorBound;
            public uint transport,sun,lamps,shell,skin,headlights,pavement;
            public Vector3 eye,forward,up,anchor;
            public Vector2 actor;
            public float[] rgb,tiles;
        }

        // Optionally keep the exact frames behind a brightness or camera-motion flag.
        readonly string[] lightingFrames=(Environment.GetEnvironmentVariable("AMHERST_LIGHTING_FRAMES")??"").Split(',');
        LightingSample lightingView;
        StreamWriter lightingLog;
        Light[] lightingLamps;
        MeshRenderer[] lightingShell;

        // URP light selection can differ from the shadow mask on Light itself.
        static uint LightingMask(Light light){
            if(light.TryGetComponent<UniversalAdditionalLightData>(out var extra))return extra.renderingLayers;
            return unchecked((uint)light.renderingLayerMask);
        }

        // Read the evaluated stack while this camera owns it. A reflection or phone
        // camera can leave an unrelated stack behind by the end of the frame.
        void LightingRendered(ScriptableRenderContext context,Camera camera){
            if(camera!=lens)return;
            var stack=VolumeManager.instance.stack;
            var gi=stack.GetComponent<SurfaceCacheGIVolumeOverride>();
            var trigger=lensData.volumeTrigger;
            var t=trigger?trigger:camera.transform;
            lightingView=new LightingSample{
                frame=Time.frameCount,eye=camera.transform.position,forward=camera.transform.forward,
                up=camera.transform.up,fov=camera.fieldOfView,post=lensData.renderPostProcessing,
                actorBound=trigger&&trigger==(walking?walker:car),
                trigger=t==camera.transform?"camera":t.name,anchor=t.position,volumeMask=lensData.volumeLayerMask.value,
                ev=stack.GetComponent<ColorAdjustments>().postExposure.value,
                gi=gi.active&&gi.enabled.value,giSteps=gi.volumeCascadeCount.value,
                transport=gi.lightTransportRenderingLayerMask.value
            };
        }

        // Report geometric membership independently of the blended EV. Let URP do all blending.
        string LightingLocals(Vector3 anchor){
            var names=new List<string>();
            foreach(var v in VolumeManager.instance.GetVolumes(lensData.volumeLayerMask)){
                if(!v||v.isGlobal||!v.isActiveAndEnabled||v.weight<=0)continue;
                var profile=v.HasInstantiatedProfile()?v.profile:v.sharedProfile;
                if(!profile||!profile.components.Exists(c=>c.active&&c.AnyPropertiesIsOverridden()))continue;
                float d=float.PositiveInfinity;
                foreach(var c in v.colliders)if(c&&c.enabled)
                    d=Mathf.Min(d,Vector3.Distance(c.ClosestPoint(anchor),anchor));
                if(d<=.001f||d<v.blendDistance)names.Add(v.name+(d<=.001f?"/inside":"/blend"));
            }
            names.Sort(StringComparer.Ordinal);
            return string.Join("|",names);
        }

        // Grid averages are in display code values, bottom row first. Use the same sRGB
        // readback as ShotTour. Keep the unclipped, linear data separately for inspection.
        static void LightingMeter(Texture2D image,LightingSample s){
            var bytes=image.GetRawTextureData<byte>();
            s.tiles=new float[16*9];s.rgb=new float[3];
            int n=0;
            for(int y=4;y<1080;y+=8)for(int x=4;x<1920;x+=8){
                int i=(y*1920+x)*3;
                int r=bytes[i],g=bytes[i+1],b=bytes[i+2];
                float l=(54*r+183*g+19*b)/256f;
                s.mean+=l;s.rgb[0]+=r;s.rgb[1]+=g;s.rgb[2]+=b;
                s.tiles[y/120*16+x/120]+=l/225;
                if(l<=3)s.black++;
                if(l>=252)s.white++;
                n++;
            }
            s.mean/=n;s.white/=n;s.black/=n;
            for(int i=0;i<3;i++)s.rgb[i]/=n;
        }

        void LightingLinear(string path){
            var old=RenderTexture.active;
            var resolved=RenderTexture.GetTemporary(1920,1080,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
            var image=new Texture2D(1920,1080,TextureFormat.RGBAHalf,false,true);
            try{
                Graphics.Blit(auditTarget,resolved);
                RenderTexture.active=resolved;
                image.ReadPixels(new Rect(0,0,1920,1080),0,0,false);
                File.WriteAllBytes(path,image.EncodeToEXR(Texture2D.EXRFlags.CompressZIP));
            }finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(resolved);Destroy(image);}
        }

        internal void LightingRead(string name,bool save){
            var s=lightingView;
            Require(s!=null&&s.frame==Time.frameCount&&lens.targetTexture==auditTarget,"missing lighting render "+name);
            if(shotCamera)Require(Vector3.Distance(shotEye,s.eye)<.01f&&
                Vector3.Distance(shotRotation*Vector3.forward,s.forward)<.001f&&Mathf.Abs(s.fov-shotFov)<.001f,
                "lens moved off prescribed pose "+name);
            s.name=name;s.build=Application.buildGUID;s.gpu=SystemInfo.graphicsDeviceType+" "+SystemInfo.graphicsDeviceName;
            s.preset=Gfx15Presets[gfx15.preset];s.quality=QualitySettings.GetQualityLevel();
            s.layers=gfx15Asset.useRenderingLayers;s.scale=gfx15Asset.renderScale;
            foreach(var part in gfx15Asset.rendererDataList)if(part)foreach(var f in part.rendererFeatures)
                if(f is SurfaceCacheGIRendererFeature&&f.isActive)s.feature=true;
            s.hour=Valley.Hour;s.weather=Valley.Weather;s.rain=Valley.Rain;s.wet=Valley.Wet;
            s.room=rooms19Room?.room.name??"";s.actor=player;s.level=boltwoodPose.Surface.ToString();
            s.locals=LightingLocals(s.anchor);s.sun=LightingMask(sun);
            s.pavement=town.LightingPavement(player);s.trafficLamps=lampTrafficDrawn;
            s.traffic=traffic.Count;s.oncoming=Night148Traffic();
            s.skin=activePerson.person.skin.renderingLayerMask;
            if(lampPlayerBeam&&lampPlayerBeam.isActiveAndEnabled){
                s.beam=lampPlayerBeam.intensity;s.headlights=LightingMask(lampPlayerBeam);
            }
            foreach(var r in lightingShell)if(r&&r.enabled&&r.gameObject.activeInHierarchy)s.shell|=r.renderingLayerMask;
            foreach(var l in lightingLamps)if(l&&l.isActiveAndEnabled&&l.intensity>0){
                uint mask=LightingMask(l);
                if((mask&s.shell)==0)s.misses++;
                s.lamps|=mask;
            }
            var image=CaptureView();
            try{
                LightingMeter(image,s);
                if(Array.IndexOf(lightingFrames,name)>=0)
                    File.WriteAllBytes(Path.Combine(TestFolder,$"{name}-{s.frame:D6}.jpg"),image.EncodeToJPG(85));
                if(save){
                    var path=Path.Combine(TestFolder,name);
                    File.WriteAllBytes(path+".png",image.EncodeToPNG());
                    if(!s.post)LightingLinear(path+".exr");
                }
            }finally{Destroy(image);}
            lightingLog.WriteLine(JsonUtility.ToJson(s));
        }

        internal IEnumerator LightingStill(string name,Vector3 from,Vector3 to,float fov=60,bool leak=false){
            HoldCamera(from,to,fov);CutHistory();
            yield return Settle(96);
            IEnumerator WaitForTraffic(){
                for(int f=0;f<1200&&(!Night148Traffic()||lampTrafficDrawn==0);f++)yield return null;
            }
            if(name=="traffic")yield return WaitForTraffic();
            var end=new WaitForEndOfFrame();
            for(int i=0;i<24;i++){
                yield return end;
                LightingRead(name,i==0);
            }
            // Actual preset above. Separate exposure-neutral evidence below. Do not
            // change a profile, the active local volumes, the sun or their weights.
            lensData.renderPostProcessing=false;
            var muted=new List<Light>();
            try{
                yield return Settle(12);
                if(name=="traffic")yield return WaitForTraffic();
                yield return end;
                LightingRead(name+"-raw",true);
                if(leak){
                    // Differential witness: same view without the aisle fixtures. The
                    // upper pavement should be insensitive, the lower aisle should respond.
                    foreach(var lamp in lightingLamps)if(lamp.isActiveAndEnabled){muted.Add(lamp);lamp.enabled=false;}
                    Require(muted.Count>0,"no live aisle lamps");
                    yield return Settle(96);
                    yield return end;
                    LightingRead(name+"-dark",true);
                }
            }finally{
                foreach(var lamp in muted)if(lamp)lamp.enabled=true;
                lensData.renderPostProcessing=true;
                ReleaseCamera();CutHistory();
            }
        }

        internal void LightingRoom(Rooms19Live room){
            lightingLamps=room.lamps.ToArray();
            lightingShell=room.shell.GetComponentsInChildren<MeshRenderer>();
        }

        IEnumerator LightingRow(ShotRow row){
            Valley.RequestHour(row.hour,true);Valley.RequestWeather(row.weather,true);
            var dir=(row.aim-row.eye).normalized;
            bool lower=row.name.StartsWith("under",StringComparison.Ordinal);
            bool ramp=row.name.StartsWith("ramp",StringComparison.Ordinal);
            bool garage=lower||ramp||row.name.StartsWith("above",StringComparison.Ordinal);
            Place(row.eye-dir*4,Heading(dir),lower||ramp?BoltwoodLayer:0);
            yield return Settle(48);
            lightingLamps=Array.Empty<Light>();lightingShell=Array.Empty<MeshRenderer>();
            Vector3 eye;
            if(garage){
                var plan=data.boltwood;
                Require(plan!=null&&town.Tile(row.eye)!=null,"Boltwood not resident");
                if(lower||ramp){
                    Require(plan.Sample(row.eye,true,out var p)&&!plan.Blocked(row.eye,.2f,true)&&
                        p.Surface==boltwoodPose.Surface&&BoltwoodBelow,"wrong garage support "+row.name);
                    eye=new Vector3(row.eye.x,p.Height+row.height,-row.eye.y);
                }else{
                    eye=data.World(row.eye,row.height);
                    Require(!BoltwoodBelow&&!plan.Opening(row.eye)&&eye.y-row.height>plan.ceiling,"not above deck");
                }
                var shell=GameObject.Find("Boltwood garage");
                Require(shell,"missing garage mesh");
                lightingShell=shell.GetComponentsInChildren<MeshRenderer>();
                lightingLamps=Array.FindAll(shell.transform.parent.GetComponentsInChildren<Light>(),l=>l.name=="Boltwood aisle light");
                Require(lightingLamps.Length==12,"incomplete Boltwood lights");
            }else eye=data.World(row.eye,row.height);
            if(row.name=="skin"){
                Factions28Foot(row.eye,dir);Pose(1);
                var face=data.World(row.eye,row.height*PlayerSize+town.WalkLift(row.eye));
                var front=new Vector3(dir.x,0,-dir.y);
                yield return LightingStill(row.name,face+front*1.55f,face,row.fov);
                var head=lens.WorldToViewportPoint(activePerson.head.position);
                Require(activePerson.person.skin.isVisible&&head.z>0&&Mathf.Abs(head.x-.5f)<.2f&&
                    Mathf.Abs(head.y-.5f)<.3f,"traveler missing from close-up");
            }else{
                var aim=eye+new Vector3(dir.x,-.105f,-dir.y);
                if(!garage){
                    // WalkGrid crossing 6302552831, group 34.
                    Require(data.controls.Button(new Vector2(-390.74f,1558.69f))?.cycle.group==34,"missing walk station");
                    aim=data.World(row.aim,.45f);
                }
                yield return LightingStill(row.name,eye,aim,row.fov,garage&&!ramp&&row.hour>20);
            }
        }

        IEnumerator LightingRun(){
            string box=Gfx15Word("-live18");
            while(!File.Exists(Path.Combine(box,"done.txt")))yield return null;
            Require(ready&&testing&&dayReady&&gfx15On&&auditTarget&&lensData.renderPostProcessing&&
                auditTarget.width==1920&&auditTarget.height==1080&&QualitySettings.activeColorSpace==ColorSpace.Linear&&
                Application.unityVersion=="6000.7.0f1","invalid lighting player");
            File.WriteAllText(Path.Combine(box,"go.txt"),"wait 7200\n");
            while(File.Exists(Path.Combine(box,"go.txt")))yield return null;
            Time.captureDeltaTime=1f/40;
            RenderPipelineManager.endCameraRendering+=LightingRendered;
            using(lightingLog=new StreamWriter(Path.Combine(TestFolder,"lighting.jsonl")){AutoFlush=true}){
                foreach(var row in ReadShots(Environment.GetEnvironmentVariable("AMHERST_SHOTS")))
                    yield return LightingRow(row);
                foreach(string id in new[]{"antonios","cvs","cinemark","walmart","homedepot","townhall","library"})
                    yield return Rooms19Host.Live.LightingVisit(id);
            }
            RenderPipelineManager.endCameraRendering-=LightingRendered;
            Require(!Valley.Failed("light")&&!Valley.Failed("night")&&!Valley.Failed("rooms19")&&Living,"lighting system failure");
            Debug.Log("AMHERST lighting capture complete");
            Application.Quit();
        }
    }

    sealed partial class Rooms19Host
    {
        // Follow the stock physical walk (including its continuity, aperture, membership,
        // and traversal checks). At its picture yields capture the HDR lens, not the HUD.
        internal IEnumerator LightingVisit(string id){
            int i=Index(id);
            if(i<0||!Continuous(Room(i))||!game.Rooms19RealWalk)throw new InvalidOperationException("missing passage "+id);
            var t=new DoorTrace();
            var visit=DoorwayVisit(i,t,settleView:true);
            var end=new WaitForEndOfFrame();
            bool approached=false;
            while(visit.MoveNext()){
                var site=live[i];
                if(t.stage=="load"&&!approached&&site!=null&&site.ready&&site.seats.Count==0&&
                    site.aperture!=null&&site.aperture.Ready&&site.leaf!=null&&!site.leaf.Locked&&game.Rooms19Free){
                    approached=true;
                    game.LightingRoom(site);
                    yield return game.LightingStill(id+"-street",site.World(.35f,-2,1.6f),site.World(0,2,1.35f));
                }
                if(visit.Current is IEnumerator){
                    if(!t.entered||inside!=site)throw new InvalidOperationException("unexpected doorway picture "+id);
                    if(t.stage=="cart release"){
                        // The stock Home Depot walk pauses for a second picture after pushing.
                        // Keep the real cart and current camera pose while this shot is taken.
                        var lens=game.Rooms19Lens;
                        var eye=lens.transform.position;
                        yield return game.LightingStill("cart",eye,eye+lens.transform.forward,lens.fieldOfView);
                    }else if(t.stage=="vestibule"){
                        yield return game.LightingStill("sales",site.World(6.4f,4,1.6f),site.World(11,6,1.4f));
                    }else{
                        // Look down the aisle beside Antonio's occupied stools.
                        float x=id=="antonios"?-.7f:0;
                        yield return game.LightingStill(id+"-inside",site.World(x,1.9f,1.55f),site.World(x,5,1.35f));
                        if(id=="cinemark"){
                            // Look from a real seated audience position in the packed room, not its lobby.
                            var seat=Array.Find(site.room.spots,s=>s.sit&&!s.staff&&site.room.Airy(s.x,s.y,1.4f));
                            if(seat==null)throw new InvalidOperationException("no Cinemark audience seat");
                            var eye=site.World(seat.x,seat.y,1.4f);
                            var view=Quaternion.Euler(0,site.room.heading+180-seat.yaw,0)*Vector3.forward;
                            yield return game.LightingStill("auditorium",eye,eye+view);
                        }
                    }
                    continue;
                }
                var before=inside;
                yield return visit.Current;
                if(t.stage=="enter"||t.stage=="exit"){
                    yield return end;
                    game.LightingRead(id+"-"+t.stage,before!=inside);
                }
            }
            if(!approached||t.error!=null||!t.entered||!t.exited||inside!=null)
                throw new InvalidOperationException($"lighting {id} {t.stage} {t.error}");
            var room=live[i];
            yield return game.LightingStill(id+"-return",room.World(.35f,-2,1.6f),room.World(0,2,1.35f));
        }
    }
}
#endif
