using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Streets downtown (workspace issue 115): six of Unity's box reflection probes stand in the streets, so wet paving,
// shop windows and cars show shop fronts and lamps that are off the screen. Screen space reflections stay on top of them: where
// their ray finds nothing, URP falls back to these probes, and outside the boxes to the sky as before.
namespace Amherst
{
    sealed class WetProbes18 : MonoBehaviour
    {
        sealed class Place{
            public ReflectionProbe probe;
            public Vector3 size,centre;
            public bool filled,open;
            public float hour,stops,wet,made=-1000;
            public int weather;
        }
        // Map metres (x east, y south): the point in the middle of the street, then the west, north, east and south
        // side of its box. A box ends 3 m behind the house fronts, because URP fades a probe out over blendDistance
        // inside its box and the walk in front of the windows must still have all of it. Neighbours overlap by 6 m or
        // more, so together they always add up to one.
        const float Fade=3;
        static readonly float[,] Streets={
            {-404.5f,1437, -426,1387,-386,1487},     // North Pleasant Street, upper block
            {-402,1518, -423.5f,1474,-385.5f,1562},  // North Pleasant Street, lower block
            {-400,1583, -432,1554,-372,1612},        // the crossing
            {-398,1664, -415,1606,-361,1722},        // South Pleasant Street, beside the common
            {-470,1575, -516,1554,-424,1594},        // Amity Street
            {-332,1590, -382,1574,-282,1614}};       // Main Street
        const float High=4.5f,Low=8,Top=16;     // the picture is taken this far above the street; bottom and top of a box
        const float Slow=8;                     // Save the larger downtown captures for slow traffic.
        const float Near=90;                    // m to the box. Farther away the houses do not stand in full detail
        const float Pause=8;                    // s between two pictures of the same street
        const int Patience=240;                 // frames until a picture that never finishes is given up
        Place[] places;
        int gloss151Road;
        int current=-1,ticket,started,misses;
        float lastWet=-1,lastStops;
        NightRig rig;
        EffectCards heads;
        bool announced;

        internal void Build(WorldData data){
            gloss151Road=Streets.GetLength(0);
            places=new Place[gloss151Road+1];
            for(int i=0;i<places.Length;i++){
                bool road=i==gloss151Road;
                var map=road?Valley.PlayerMap:new Vector2(Streets[i,0],Streets[i,1]);
                var at=data.World(map,High);
                var go=new GameObject("Wet street probe "+i);
                go.transform.SetParent(transform,false);go.transform.position=at;
                var middle=road?at:new Vector3((Streets[i,2]+Streets[i,4])*.5f,at.y-High+(Top-Low)*.5f,-(Streets[i,3]+Streets[i,5])*.5f);
                var probe=go.AddComponent<ReflectionProbe>();
                var place=places[i]=new Place{probe=probe,centre=middle-at,
                    size=road?new Vector3(76,24,76):new Vector3(Streets[i,4]-Streets[i,2],Top+Low,Streets[i,5]-Streets[i,3])};
                probe.mode=ReflectionProbeMode.Realtime;
                // Only when asked, and then one face in a frame: 14 frames for a picture with its blurred steps.
                probe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
                probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
                probe.resolution=road?64:128;probe.hdr=true;
                probe.clearFlags=ReflectionProbeClearFlags.Skybox;
                // The player's car (layer 8) would stay in the picture after it has driven on.
                probe.cullingMask=~(1<<8);
                probe.nearClipPlane=2.5f;probe.farClipPlane=road?48:220;
                // Takes effect only when Box Projection is on in the URP asset. Without it the pictures count as far away.
                probe.boxProjection=true;
                probe.blendDistance=road?10:Fade;
                if(road)probe.importance=0;
                Open(place,false);
            }
        }
        // A probe without a fitting picture has a box too small to touch anything, so the sky is reflected there as before.
        static void Open(Place p,bool open){
            p.open=open;
            p.probe.size=open?p.size:Vector3.one*.01f;
            p.probe.center=open?p.centre:Vector3.zero;
        }
        void OnEnable(){RenderPipelineManager.beginCameraRendering+=Begin;}
        void OnDisable(){
            RenderPipelineManager.beginCameraRendering-=Begin;
            // Switched off: whatever is in the pictures will be out of date when they are wanted again.
            current=-1;
            if(places!=null)foreach(var p in places)if(p.probe){p.filled=false;p.made=-1000;Open(p,false);}
        }
        void OnDestroy(){heads?.Release();}

        // Both sizes share one ticket so their faces never render together.
        internal void Step(NightRig lamps,Vector3 eye,bool streamed){
            rig=lamps;
            // From day to night the street changes by about four stops, which says how far an old picture is off.
            float stops=4*Valley.Night,wet=Valley.Wet;
            bool steady=Mathf.Abs(wet-lastWet)<.002f&&Mathf.Abs(stops-lastStops)<.01f;
            lastWet=wet;lastStops=stops;
            // A dry street needs Box Projection, which is on in the URP assets of High and Ultra. Without it every window would show
            // the same far away street, and the sky is better.
            bool boxes=UniversalRenderPipeline.asset.reflectionProbeBoxProjection;
            bool enabledHere=QualitySettings.GetQualityLevel()>0&&(wet>=.05f||boxes);
            if(!enabledHere){
                foreach(var p in places){p.filled=false;if(p.open)Open(p,false);}
                if(current<0)return;
            }
            // Much too bright or too dark, and the player has been driving on: better the sky than that.
            foreach(var p in places)if(p.open&&Mathf.Abs(p.stops-stops)>2)Open(p,false);
            if(current>=0){
                var p=places[current];
                if(ticket>=0&&p.probe.IsFinishedRendering(ticket)){
                    p.filled=enabledHere&&(current!=gloss151Road||boxes);misses=0;current=-1;
                    if(p.filled&&Mathf.Abs(p.stops-stops)<=2)Open(p,true);
                    if(p!=places[gloss151Road])Announce();
                }else if(ticket<0||Time.frameCount-started>Patience){
                    current=-1;
                    if(++misses==3)Debug.LogWarning("AMHERST wet streets: reflection probes do not finish, the sky is reflected instead");
                }
                return;
            }
            var road=places[gloss151Road];
            bool downtown=false;
            for(int i=0;i<gloss151Road;i++)if(places[i].open&&Away(places[i],eye)==0){downtown=true;break;}
            if(road.open&&(!boxes||downtown||Away(road,eye)>0)){
                Open(road,false);road.filled=false;
            }
            if(misses>=3||!steady||!streamed||Valley.Paused)return;
            int next=-1;float best=Near;
            bool slow=Mathf.Abs(Valley.Speed)<=Slow&&Valley.PlayerVel.sqrMagnitude<=Slow*Slow;
            for(int i=0;slow&&i<gloss151Road;i++){
                var p=places[i];
                if(Time.unscaledTime-p.made<Pause||!Due(p,stops,wet))continue;
                float far=Away(p,eye);
                if(far<best){best=far;next=i;}
            }
            // Share the street queue. Keep the capture fixed while Unity renders its six faces.
            if(next<0&&boxes&&!downtown&&Time.unscaledTime-road.made>=1.5f){
                var at=eye+Vector3.up*1.5f+Vector3.ClampMagnitude(Valley.PlayerVel*.42f,12);
                if(Due(road,stops,wet)||(at-road.probe.transform.position).sqrMagnitude>24*24){
                    road.probe.transform.position=at;
                    next=gloss151Road;
                }
            }
            if(next<0)return;
            var place=places[next];
            place.hour=Valley.Hour;place.stops=stops;place.wet=wet;place.weather=Valley.Weather;place.made=Time.unscaledTime;
            current=next;started=Time.frameCount;
            ticket=place.probe.RenderProbe();
        }
        // The hour or the weather has moved on. Half an hour of the town's clock is one real minute; shops close by it.
        static bool Due(Place p,float stops,float wet)=>!p.filled||p.weather!=Valley.Weather||Mathf.Abs(p.wet-wet)>.2f||
            Mathf.Abs(Mathf.DeltaAngle(p.hour*15,Valley.Hour*15))>=7.5f||Mathf.Abs(p.stops-stops)>.5f;
        static float Away(Place p,Vector3 eye){
            var d=eye-(p.probe.transform.position+p.centre);
            float x=Mathf.Max(0,Mathf.Abs(d.x)-p.size.x*.5f),z=Mathf.Max(0,Mathf.Abs(d.z)-p.size.z*.5f);
            return Mathf.Sqrt(x*x+z*z);
        }
        // Called for each face of a picture before URP reads the camera's settings and culls.
        void Begin(ScriptableRenderContext context,Camera cam){
            if(current<0||cam.cameraType!=CameraType.Reflection)return;
            var at=places[current].probe.transform.position;
            if((cam.transform.position-at).sqrMagnitude>1)return;
            // URP has no shadow setting on the probe itself, and a face would redraw all four sun shadow maps.
            cam.GetUniversalAdditionalCameraData().renderShadows=false;
            // The glow of a lamp head is a card that is drawn for the player's camera only. Without it the lamps would be
            // dark in the picture, so the same cards are drawn once more, turned to this camera.
            if(rig==null||rig.muted)return;
            float glow=Mathf.Max(NightRig.Lamps,.85f*NightRig.Ramp(.78f,.96f,Valley.Dusk));
            if(glow<=0)return;
            if(heads==null){
                var ink=Valley.NewMaterial("NightGlow");
                if(ink==null)return;
                heads=new EffectCards(ink,EffectCards.Shape.Halo);
            }
            heads.Begin(cam);
            foreach(var pair in rig.lamps)foreach(var lamp in pair.Value){
                float x=lamp.lens.x-at.x,z=lamp.lens.z-at.z;
                if(x*x+z*z<110*110)heads.Night(lamp.lens+Vector3.down*.04f,lamp.halo,lamp.pull,0,2.6f*glow,1.75f*glow,.92f*glow);
            }
            heads.Draw(cam);
        }
        void Announce(){
            if(announced)return;
            for(int i=0;i<gloss151Road;i++)if(!places[i].filled)return;
            announced=true;
            Debug.Log($"AMHERST wet streets: {gloss151Road} probes ready, {places[0].probe.resolution} pixels a face");
        }
    }

    public sealed partial class Neighborhood
    {
        WetProbes18 wetProbes18;
        void Wet18Frame(Camera cam){
            if(Valley.Headless)return;
            if(wetProbes18==null){
                var go=new GameObject("Wet street probes");
                go.transform.SetParent(transform,false);
                wetProbes18=go.AddComponent<WetProbes18>();
                wetProbes18.Build(Data);
            }
            wetProbes18.Step(nightRig,cam.transform.position,Queued==0);
        }
    }
}
