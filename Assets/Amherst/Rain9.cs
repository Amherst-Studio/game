using UnityEngine;

// Sprint 9, rain and night.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        float rainMail=1;
        // A mailbox faces the headlights square on while the lawn beside it takes them at a
        // glance, so it came out several times brighter and looked lit from inside.
        void RainMailShade(){
            if(town==null)return;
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
        // With the street probes on (Wet18.cs) a trace that finds nothing has a soft picture of the street to fall
        // back on, so walks and pools may shine more again.
        void RainWalks(float wet){
            Shader.SetGlobalFloat("_Rain9Pool",1.6f);
            if(wet<=0)return;
            foreach(int k in new[]{8,12,13,17,19,22,29,30})
                fronts[k].SetFloat("_Smoothness",Mathf.Min(.7f,fronts[k].GetFloat("_Smoothness")));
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
