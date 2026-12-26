using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Amherst.Town;

// Wet streets downtown (workspace issue 115): six of Unity's box reflection probes stand in the streets, so wet
// paving shows shop fronts and lamps that are off the screen. Screen space reflections stay on top of them: where
// their ray finds nothing, URP falls back to these probes, and outside the boxes to the sky as before.
//   -gfxTune wet18=0       the painted streaks and the duller paving again
//   -gfxTune wetProbe=256  size of one face in pixels (128)
//   -gfxTune wetWalk=.5    highest smoothness of wet walks and hand-built paving (.7; the old way has .5)
//   -gfxTune wetPool=0     mirror finish of the standing water on the streets, 0 is the old one (.6)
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
        const float Slow=8;                     // m/s. No refresh starts above this speed
        const float Near=90;                    // m to the box. Farther away the houses do not stand in full detail
        const float Pause=8;                    // s between two pictures of the same street
        const int Patience=240;                 // frames until a picture that never finishes is given up
        Place[] places;
        int current=-1,ticket,started,misses;
        float lastWet=-1,lastStops;
        NightRig rig;
        EffectCards heads;
        bool announced;

        internal void Build(WorldData data){
            int pixels=Mathf.ClosestPowerOfTwo(Mathf.Clamp((int)G15.Get("wetProbe",128),32,512));
            places=new Place[Streets.GetLength(0)];
            for(int i=0;i<places.Length;i++){
                var map=new Vector2(Streets[i,0],Streets[i,1]);
                var at=data.World(map,High);
                var go=new GameObject("Wet street probe "+i);
                go.transform.SetParent(transform,false);go.transform.position=at;
                var middle=new Vector3((Streets[i,2]+Streets[i,4])*.5f,at.y-High+(Top-Low)*.5f,-(Streets[i,3]+Streets[i,5])*.5f);
                var probe=go.AddComponent<ReflectionProbe>();
                var place=places[i]=new Place{probe=probe,centre=middle-at,
                    size=new Vector3(Streets[i,4]-Streets[i,2],Top+Low,Streets[i,5]-Streets[i,3])};
                probe.mode=ReflectionProbeMode.Realtime;
                // Only when asked, and then one face in a frame: 14 frames for a picture with its blurred steps.
                probe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
                probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
                probe.resolution=pixels;probe.hdr=true;
                probe.clearFlags=ReflectionProbeClearFlags.Skybox;
                // The player's car (layer 8) would stay in the picture after it has driven on.
                probe.cullingMask=~(1<<8);
                probe.nearClipPlane=2.5f;probe.farClipPlane=220;
                // Takes effect only when Box Projection is on in the URP asset. Without it the pictures count as far away.
                probe.boxProjection=true;
                probe.blendDistance=Fade;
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

        // Once a frame. Starts at most one picture, and never while the player drives fast.
        internal void Step(NightRig lamps,Vector3 eye,bool streamed){
            rig=lamps;
            // All light is divided by _TownNits, so its change in stops says how far an old picture is off.
            float stops=Mathf.Log(Mathf.Max(1e-4f,Shader.GetGlobalFloat(TownLight.NitsId)),2),wet=Valley.Wet;
            bool steady=Mathf.Abs(wet-lastWet)<.002f&&Mathf.Abs(stops-lastStops)<.01f;
            lastWet=wet;lastStops=stops;
            // On a dry street the pictures would only take the sky off the cars and the windows.
            if(wet<.05f){
                current=-1;
                foreach(var p in places){p.filled=false;if(p.open)Open(p,false);}
                return;
            }
            // Much too bright or too dark, and the player has been driving on: better the sky than that.
            foreach(var p in places)if(p.open&&Mathf.Abs(p.stops-stops)>2)Open(p,false);
            if(current>=0){
                var p=places[current];
                if(ticket>=0&&p.probe.IsFinishedRendering(ticket)){
                    p.filled=true;misses=0;current=-1;
                    if(Mathf.Abs(p.stops-stops)<=2)Open(p,true);
                    Announce();
                }else if(ticket<0||Time.frameCount-started>Patience){
                    current=-1;
                    if(++misses==3)Debug.LogWarning("AMHERST wet streets: reflection probes do not finish, the sky is reflected instead");
                }
                return;
            }
            if(misses>=3||!steady||!streamed||Valley.Paused||Mathf.Abs(Valley.Speed)>Slow||Valley.PlayerVel.sqrMagnitude>Slow*Slow)return;
            int next=-1;float best=Near;
            for(int i=0;i<places.Length;i++){
                var p=places[i];
                if(Time.unscaledTime-p.made<Pause||!Due(p,stops,wet))continue;
                float far=Away(p,eye);
                if(far<best){best=far;next=i;}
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
            float glow=Mathf.Max(NightRig.Lamps,.85f*NightRig.Ramp(.78f,.96f,Valley.Dusk))*rig.glowGain;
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
            foreach(var p in places)if(!p.filled)return;
            announced=true;
            Debug.Log($"AMHERST wet streets: {places.Length} probes ready, {places[0].probe.resolution} pixels a face");
        }
    }

    public sealed partial class Neighborhood
    {
        WetProbes18 wetProbes18;
        Vector3 wetLook18;
        static bool WetOn18=>New18.On(New18.Wet)&&!Valley.Off("wetstreets")&&!Valley.Headless;
        static float WetWalk18=>WetOn18?G15.Get("wetWalk",.7f):.5f;
        static float WetPool18=>WetOn18?1+G15.Get("wetPool",.6f):1;
        // True while the probes stand in for the painted streaks.
        bool Wet18Frame(Camera cam){
            bool on=WetOn18;
            // The switch was turned while the game runs: Rain() must set the paving again on the next frame.
            var look=new Vector3(on?1:0,WetWalk18,WetPool18);
            if(look!=wetLook18){wetLook18=look;damp=-1;}
            if(wetProbes18==null){
                if(!on)return false;
                var go=new GameObject("Wet street probes");
                go.transform.SetParent(transform,false);
                wetProbes18=go.AddComponent<WetProbes18>();
                wetProbes18.Build(Data);
            }
            if(wetProbes18.gameObject.activeSelf!=on)wetProbes18.gameObject.SetActive(on);
            if(on)wetProbes18.Step(nightRig,cam.transform.position,Queued==0);
            return on;
        }
    }
}
