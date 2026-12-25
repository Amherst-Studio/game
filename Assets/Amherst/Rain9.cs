using UnityEngine;

// Sprint 9, rain and night.
//   -nopaintfix   car paint receives the wet screen-space reflections again (blotches on white roofs)
//   -nomailshade  town and kerb mailboxes keep full brightness in headlights at night
//   -nowalkblur   wet walks keep the old near-mirror finish (reflections break into dots)
//   -nosoftpool   puddles keep the mirror centre and hard edge
namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool rainPaintDone;
        float rainMail=1;
        // The reflections are traced for the ground. On curved paint the same pass lands as
        // grey and pink patches, so paint is left out of it and keeps the sky probe.
        void RainPaint(){
            if(rainPaintDone||Valley.Off("paintfix"))return;
            rainPaintDone=true;
            int count=0;
            foreach(var m in coachwork.Values)if(RainNoTrace(m))count++;
            foreach(var m in finish.Values)if(RainNoTrace(m))count++;
            count+=town.RainFleetPaint();
            Debug.Log($"AMHERST rain9: {count} paint materials left out of wet reflections");
        }
        static bool RainNoTrace(Material m){
            // HDRP marks pixels for the trace with bit 8 of the prepass stencil.
            if(!m||m.renderQueue>=2900||!m.HasProperty("_StencilRefDepth"))return false;
            m.SetFloat("_ReceivesSSR",0);
            m.SetFloat("_StencilRefDepth",(int)m.GetFloat("_StencilRefDepth")&~8);
            m.SetFloat("_StencilRefMV",(int)m.GetFloat("_StencilRefMV")&~8);
            m.SetFloat("_StencilRefGBuffer",(int)m.GetFloat("_StencilRefGBuffer")&~8);
            return true;
        }
        // A mailbox faces the headlights square on while the lawn beside it takes them at a
        // glance, so it came out several times brighter and looked lit from inside.
        void RainMailShade(){
            if(town==null||Valley.Off("mailshade"))return;
            float shade=lampHeadOn?Mathf.Lerp(1,.55f,Mathf.SmoothStep(0,1,(Valley.Night-.1f)/.6f)):1;
            if(Mathf.Abs(shade-rainMail)<.01f)return;
            rainMail=shade;
            town.RainMailShade(shade);
        }
    }
    public sealed partial class Neighborhood
    {
        Material rainPost;
        // The walks reflect shop windows full of small detail. Near mirror-smooth, the trace
        // returns it one sharp pixel at a time and it reads as speckle; a damp walk is rougher.
        float rainWalkCap=-1;
        void RainWalks(float wet){
            if(rainWalkCap<0){
                rainWalkCap=Valley.Off("walkblur")?1:.5f;
                Shader.SetGlobalFloat("_Rain9Pool",Valley.Off("softpool")?0:1);
            }
            if(wet<=0||rainWalkCap>=1)return;
            foreach(int k in new[]{8,12,13,17,19,22,29,30})
                fronts[k].SetFloat("_Smoothness",Mathf.Min(rainWalkCap,fronts[k].GetFloat("_Smoothness")));
        }
        internal int RainFleetPaint(){
            int count=0;
            foreach(var m in fleet.Paints)if(m){
                m.SetFloat("_ReceivesSSR",0);
                foreach(var n in new[]{"_StencilRefDepth","_StencilRefMV","_StencilRefGBuffer"})m.SetFloat(n,(int)m.GetFloat(n)&~8);
                count++;
            }
            return count;
        }
        internal void RainMailShade(float shade){
            var tint=new Color(shade,shade,shade,1);
            if(rainPost==null)rainPost=new Material(walls){name="Mailbox at night"};
            rainPost.SetColor("_BaseColor",tint);
            KerbsideProps.RainMailShade(tint);
        }
    }
    internal sealed partial class KerbsideProps
    {
        Material rainMailbox;
        internal static void RainMailShade(Color tint){
            var kerb=current;
            if(kerb==null||!kerb.field.material)return;
            if(kerb.rainMailbox==null){
                kerb.rainMailbox=new Material(kerb.field.material){name="Kerb mailbox",enableInstancing=true};
                kerb.field.Own((int)KerbsideKit.Kind.Mailbox,kerb.rainMailbox);
            }
            kerb.rainMailbox.SetColor("_BaseColor",tint);
        }
    }
}
