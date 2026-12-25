using System;
using UnityEngine;

// The place where a frame generation plugin would connect. Unity 6000.7 and HDRP 17.7 have no frame generation: their
// NVIDIA module knows one feature (DLSS super resolution), their AMD module three (FSR 2, 3 and 4 upscaling), and the
// player owns the swap chain that every frame generator must replace. Nothing here pretends otherwise: without a
// registered plugin the option cannot be turned on.
//
// A plugin implements IGfx15FrameGen in its own assembly and calls Gfx15FrameGen.Register before the first scene. It must
//   - own or wrap the DXGI swap chain (NVIDIA Streamline: sl.interposer, sl.dlss_g, sl.reflex, nvngx_dlssg.dll; or AMD
//     FidelityFX SDK: amd_fidelityfx_framegeneration_dx12.dll),
//   - read depth, motion vectors and the picture without the HUD, and take the HUD as a layer of its own,
//   - run a latency reducer (Reflex or Anti-Lag 2) while it is on.
namespace Amherst
{
    public interface IGfx15FrameGen
    {
        string Name{get;}
        bool Supported{get;}
        bool LatencyReduction{set;}
        bool Active{set;}
    }
    public static class Gfx15FrameGen
    {
        public const float LeastFrames=45;      // real frames per second below which made-up frames do harm
        public static IGfx15FrameGen Plugin{get;private set;}
        public static bool Ready=>Plugin!=null&&Plugin.Supported;
        public static bool Running{get;private set;}
        public static bool TooSlow{get;private set;}
        static float mean=1/60f,wait;
        public static void Register(IGfx15FrameGen plugin)=>Plugin=plugin;
        // Every frame. Off below 45 real frames, on again only after two seconds above 50.
        internal static void Tick(bool wanted,float real){
            if(!Ready)return;
            mean=Mathf.Lerp(mean,Mathf.Clamp(real,.001f,.25f),.05f);
            float frames=1/mean;
            if(frames<LeastFrames){TooSlow=true;wait=2;}
            else if(TooSlow&&frames>LeastFrames+5&&(wait-=real)<=0)TooSlow=false;
            bool run=wanted&&!TooSlow;
            if(run==Running)return;
            Running=run;
            Plugin.LatencyReduction=run;Plugin.Active=run;
            Debug.Log($"AMHERST gfx frame generation {(run?"on":"off")} at {frames:F0} real frames per second");
        }
    }
}
