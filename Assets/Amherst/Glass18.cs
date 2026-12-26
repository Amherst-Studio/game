using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // One glass for shop fronts, hand-made buildings and the plain windows of the town (workspace issue 112):
    // Unity's Lit with the painted room behind it, Resources/Fx/Glass18.shadergraph and Glass18.hlsl.
    // It replaces Shops12Glass, MarketGlass and TownPanes. Off: -gfxTune glass18=0.
    //
    // Only panes with a painted room get it, so it is opaque. A building the player can walk into has no painted
    // room behind its glass: that glass must not be added here and stays see-through URP Lit.
    //
    // Many renderers share one glass material, so the material changes its shader in place and nobody has to be
    // told. 'before' keeps the old look for the switch. Both go when the old look is deleted.
    static class Glass18
    {
        // What stands behind the pane. The same numbers are in Glass18.hlsl.
        public const float Shop=0,Market=1,Classroom=2,House=3,Cherry=4,Town=5;
        const string Name="Glass18";
        static readonly int KindId=Shader.PropertyToID("_Kind"),RoomId=Shader.PropertyToID("_Glass18Room"),TownId=Shader.PropertyToID("_Glass18Town");
        sealed class Pane
        {
            public Material shown,before;
            public float kind;
            public bool on,moves,shades;
            public int queue;
        }
        static readonly List<Pane> panes=new List<Pane>();
        static Material template;
        static bool looked;

        // True while the panes wear the new glass.
        public static bool Shown=>New18.On(New18.Glass)&&Ready;
        static bool Ready{
            get{
                if(!looked){
                    looked=true;
                    template=Valley.Template(Name);
                    if(template!=null&&(template.shader.name!="Amherst/Fx/"+Name||!template.shader.isSupported))template=null;
                    if(template==null)Debug.LogWarning("AMHERST glass18: no Glass18 shader in this build, the old glass stays");
                }
                return template!=null;
            }
        }
        // Hands a glass material over. It changes at the next Tick, so a copy made while loading still copies the old look.
        public static void Add(Material m,float kind){
            if(m==null)return;
            foreach(var p in panes)if(p.shown==m)return;
            panes.Add(new Pane{shown=m,kind=kind});
        }
        // Where the old look's own settings go: the material, or its copy while the new glass is on.
        public static Material Old(Material m){
            foreach(var p in panes)if(p.shown==m)return p.on?p.before:m;
            return m;
        }
        // Once a frame and with every change of the sky, before anything is drawn.
        public static void Tick(){
            bool on=Shown;
            for(int i=panes.Count-1;i>=0;i--){
                var p=panes[i];
                if(p.shown==null){
                    if(p.before!=null)Object.Destroy(p.before);
                    panes.RemoveAt(i);
                }else if(p.on!=on)Change(p,on);
            }
            // The one setting for every room behind glass: its lamps are faint by day and full at night. They come up
            // with the light on the sidewalk (ShopDark in NightTown.cs). A global value, not one per material: a changed
            // material makes the bounced light read it again.
            float dark=Mathf.Max(NightRig.Ramp(.02f,.45f,Valley.Night),.6f*NightRig.Ramp(.7f,.95f,Valley.Dusk));
            float lamps=Mathf.Lerp(G15.Get("glassDay18",.05f),G15.Get("glassNight18",1),dark);
            Shader.SetGlobalVector(RoomId,new Vector4(lamps,dark,0,0));
            Shader.SetGlobalVector(TownId,Vector4.zero);       // NightDraw sets it while the lamps are on
        }
        // Plain town windows: how many are lit and how bright, 1 = white on screen.
        public static void TownWindows(float share,float light)=>Shader.SetGlobalVector(TownId,new Vector4(share,light,0,0));

        static void Change(Pane p,bool on){
            var m=p.shown;
            if(on){
                if(p.before==null)p.before=new Material(m);
                else p.before.CopyPropertiesFromMaterial(m);
                p.queue=m.renderQueue;
                p.moves=m.GetShaderPassEnabled("MOTIONVECTORS");
                p.shades=m.GetShaderPassEnabled("ShadowCaster");
                m.shader=template.shader;
                m.CopyPropertiesFromMaterial(template);
                m.SetFloat(KindId,p.kind);
                m.renderQueue=template.renderQueue;
                m.SetShaderPassEnabled("MOTIONVECTORS",false);
                // Shop and house panes lie on a wall that already casts the shadow. Town windows are the wall.
                m.SetShaderPassEnabled("ShadowCaster",p.kind==Town);
            }else{
                m.shader=p.before.shader;
                m.CopyPropertiesFromMaterial(p.before);
                m.renderQueue=p.queue;
                m.SetShaderPassEnabled("MOTIONVECTORS",p.moves);
                m.SetShaderPassEnabled("ShadowCaster",p.shades);
            }
            m.enableInstancing=true;
            p.on=on;
        }
    }
}
