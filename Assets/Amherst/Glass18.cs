using UnityEngine;

namespace Amherst
{
    // One glass for shop fronts, hand-made buildings and the plain windows of the town (workspace issue 112):
    // Unity's Lit with the painted room behind it, Resources/Fx/Glass18.shadergraph and Glass18.hlsl.
    //
    // Only panes with a painted room get it, so it is opaque. A building the player can walk into has no painted
    // room behind its glass: that glass must not be added here and stays see-through URP Lit.
    static class Glass18
    {
        // What stands behind the pane. The same numbers are in Glass18.hlsl.
        public const float Shop=0,Market=1,Classroom=2,House=3,Cherry=4,Town=5,Sash=6;
        const string ShaderName="Amherst/Fx/Glass18";
        static readonly int KindId=Shader.PropertyToID("_Kind"),RoomId=Shader.PropertyToID("_Glass18Room"),TownId=Shader.PropertyToID("_Glass18Town");
        static readonly int SashMapId=Shader.PropertyToID("_Glass18SashMap"),SashId=Shader.PropertyToID("_Glass18Sash");

        // The caller owns the clone. Town windows are the wall. Other panes have a wall casting the shadow.
        public static Material Create(float kind){
            var m=Valley.NewMaterial("Glass18Look");
            // A server can strip shaders. A player must never use the generic TownSurface for a room.
            if(!Valley.Headless&&(!m||!m.shader||m.shader.name!=ShaderName||!m.shader.isSupported||!m.HasProperty(KindId))){
                Object.Destroy(m);
                throw new System.InvalidOperationException("AMHERST glass18: Glass18Look missing or unsupported");
            }
            m.SetFloat(KindId,kind);
            m.SetShaderPassEnabled("MOTIONVECTORS",false);
            m.SetShaderPassEnabled("ShadowCaster",kind==Town||kind==Sash);
            return m;
        }

#if AMHERST_TESTS
        public static bool Matches(Material m,float kind)=>m&&m.shader.name==ShaderName&&m.HasProperty(KindId)&&
            m.GetFloat(KindId)==kind&&m.enableInstancing&&!m.GetShaderPassEnabled("MOTIONVECTORS")&&
            m.GetShaderPassEnabled("ShadowCaster")==(kind==Town||kind==Sash);
#endif
        // Once a frame and with every change of the sky, before anything is drawn.
        public static void Tick(){
            // The one setting for every room behind glass: its lamps are faint by day and full at night. They come up
            // with the light on the sidewalk (ShopDark in NightTown.cs). A global value, not one per material: a changed
            // material makes the bounced light read it again.
            float dark=Mathf.Max(NightRig.Ramp(.02f,.45f,Valley.Night),.6f*NightRig.Ramp(.7f,.95f,Valley.Dusk));
            float lamps=Mathf.Lerp(.05f,1,dark);
            Shader.SetGlobalVector(RoomId,new Vector4(lamps,dark,0,0));
            Shader.SetGlobalVector(TownId,Vector4.zero);       // NightDraw sets it while the lamps are on
            Shader.SetGlobalVector(SashId,Vector4.zero);
        }
        public static void LoadSashes(){
            var texture=Resources.Load<Texture2D>("Sashes");
            if(!texture&&!Valley.Headless)throw new System.InvalidOperationException("AMHERST glass18: Sashes missing");
            Shader.SetGlobalTexture(SashMapId,texture);
        }

        public static void SashWindows(Vector3 share,float light)=>
            Shader.SetGlobalVector(SashId,new Vector4(share.x,share.y,light,Valley.Time));

        // Plain town windows: how many are lit and how bright, 1 = white on screen.
        public static void TownWindows(float share,float light)=>Shader.SetGlobalVector(TownId,new Vector4(share,light,0,0));
    }
}
