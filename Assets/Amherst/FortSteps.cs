using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Vector2 fortStepLast;
        float fortStepPhase, fortStepQuiet;
        bool fortStepTracking, fortStepLeft;

        void FortSteps(float dt, float depth, float level)
        {
            fortStepQuiet = Mathf.Max(0f, fortStepQuiet - Mathf.Max(0f, dt));
            Vector2 delta = player - fortStepLast;
            fortStepLast = player;
            bool tracked = fortStepTracking;
            fortStepTracking = dt > 0f && dt <= .25f && depth > .045f && depth < Swim21Float;
            if (!tracked || !fortStepTracking)
            {
                fortStepPhase = 0f;
                return;
            }

            // Count only ground covered. Ignore shivers, blocked motion and position snaps.
            float moved = delta.magnitude;
            float speed = moved / dt;
            if (speed < .25f) return;
            if (speed > 11f || data.spans.At(player) != null)
            {
                fortStepPhase = 0f;
                return;
            }

            float pace = Mathf.InverseLerp(.25f, 4.5f, speed);
            float stride = Mathf.Max(Mathf.Lerp(.42f, 1.05f, pace), speed * .28f);
            fortStepPhase += moved / stride;
            if (fortStepPhase < 1f || fortStepQuiet > 0f) return;
            fortStepPhase = Mathf.Min(.5f, fortStepPhase - 1f);

            // In east/south coordinates a right turn takes east to south.
            Vector2 along = delta / moved;
            Vector2 right = new Vector2(-along.y, along.x);
            Vector2 foot = player + along * Mathf.Lerp(.07f, .2f, pace)
                                  + right * (fortStepLeft ? -.13f : .13f);
            // Use the animated ankle when this frame has a posed character.
            // Off-screen rigs can still be parked at the previous location.
            if (activePerson != null && activePerson.body.gameObject.activeInHierarchy)
            {
                var side = fortStepLeft ? activePerson.left : activePerson.right;
                if (side.ankle && side.toe)
                {
                    var shoe = Vector3.Lerp(side.ankle.position, side.toe.position, .55f);
                    var contact = new Vector2(shoe.x, -shoe.z);
                    if ((contact-player).sqrMagnitude < .64f) foot = contact;
                }
            }
            fortStepLeft = !fortStepLeft;

            // A foot can land on a dry bank or a raised deck while the centre is wet.
            if (data.spans.At(foot) != null || !Swim21Level(foot, out float surface)) return;
            if (Mathf.Abs(surface - level) > .2f) return;
            float wet = surface - town.FortGround(foot);
            if (wet <= .045f || wet >= Swim21Float) return;

            float skim = Mathf.InverseLerp(.045f, .18f, wet);
            float submerged = Mathf.InverseLerp(.45f, Swim21Float, depth);
            float force = pace * Mathf.Lerp(.5f, 1f, skim) * (1f - .55f * submerged);
            // Stay below the native plunge sound threshold. One ring and wet sound per step.
            int count = 2 + Mathf.RoundToInt(8f * force);
            Swim21Splash(foot, surface, count, Mathf.Lerp(.075f, .235f, force), true);
            if(OnSpray18)kitSpray18.FortDrops(new Vector3(foot.x,surface,-foot.y),
                new Vector3(along.x,0,-along.y),count,force);
            fortStepQuiet = .26f;
        }
    }

    internal sealed partial class Spray18
    {
        ParticleSystem fortDrops;

        // A short ballistic fan above the wider surface splash. The emitter
        // shares the spray kit lifetime but is independent of the rain switch.
        internal void FortDrops(Vector3 at,Vector3 along,int count,float force){
            if(!fortDrops){
                var ps=New("Fort River footsteps","Rain",96,out var look,out _);
                var main=ps.main;
                main.gravityModifier=1;
                main.loop=false;
                look.renderMode=ParticleSystemRenderMode.Stretch;
                look.velocityScale=.012f;
                look.maxParticleSize=.042f;
                var colour=ps.colorOverLifetime;
                colour.enabled=true;colour.color=Fade(0,.96f,.65f,.85f,1,0);
                fortDrops=Begin(ps);
            }
            Hold(fortDrops,false);
            for(int i=0;i<count*3;i++){
                float a=Chance()*Mathf.PI*2;
                var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                float up=(.64f+force*1.34f)*(.72f+.5f*Chance());
                fortDrops.Emit(new ParticleSystem.EmitParams{
                    position=at+radial*.055f+Vector3.up*.015f,
                    velocity=Vector3.up*up+radial*(.22f+.87f*Chance())+along*(.15f+.55f*force),
                    startLifetime=up*2/9.81f,startSize=.011f+.037f*Chance()},1);
            }
        }
    }
}
