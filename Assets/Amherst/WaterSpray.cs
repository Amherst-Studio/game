using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        void WaterSpray(Vector2 point, float level, Vector2 direction, float force, bool sound = true)
        {
            if (Valley.Headless || force <= 0f) return;
            force = Mathf.Clamp01(force);
            if (sound) townAudio?.Swim21Step(point.x, point.y, Mathf.Lerp(-11f, -5f, force));
            if (!OnSpray18) return;

            var foot = new Vector3(point.x, level, -point.y);
            var along = new Vector3(direction.x, 0f, -direction.y).normalized;
            kitSpray18.ShoeSpray(foot, along, force);
        }
    }

    internal sealed partial class Spray18
    {
        ParticleSystem shoeDrops, shoeMist;

        void MakeShoeSpray()
        {
            var drops = New("Shoe glints", "Rain", 64, out var look, out _);
            var main = drops.main;
            main.loop = false;
            main.gravityModifier = 1f;
            look.renderMode = ParticleSystemRenderMode.Stretch;
            look.lengthScale = 1.25f;
            look.velocityScale = .005f;
            look.maxParticleSize = .009f;
            var colour = drops.colorOverLifetime;
            colour.enabled = true;
            colour.color = Fade(0,.35f, .18f,.72f, .42f,1, .58f,.68f, .8f,.48f, 1,0);
            shoeDrops = Begin(drops);

            var mist = New("Shoe mist", "TyreSpray", 12, out _, out var ink);
            softInks.Add(ink);
            if (!soft) ink.SetVector(SoftFade, Vector4.zero);
            main = mist.main;
            main.loop = false;
            var sheet = mist.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesY = 4;
            sheet.animation = ParticleSystemAnimationType.SingleRow;
            sheet.rowMode = ParticleSystemAnimationRowMode.Random;
            main.startRotation = Between(0, Mathf.PI * 2);
            var size = mist.sizeOverLifetime;
            size.enabled = true;
            size.size = Over(t => .65f + t * (2f - t));
            colour = mist.colorOverLifetime;
            colour.enabled = true;
            colour.color = Fade(0,0, .16f,.37f, .44f,.23f, 1,0);
            shoeMist = Begin(mist);
        }

        internal void ShoeSpray(Vector3 foot, Vector3 along, float force)
        {
            if (!shoeDrops) MakeShoeSpray();
            Hold(shoeDrops, false);
            Hold(shoeMist, false);
            var right = new Vector3(along.z, 0f, -along.x);
            float light = Mathf.Lerp(1f, .34f, Valley.Night);
            int count = 8 + Mathf.RoundToInt(16f * force);

            // Split the spray along the sole. Faster lateral jets stay lower.
            for (int i = 0; i < count; i++)
            {
                var side = (i % 2 == 0 ? right : -right);
                float toe = Chance() - .38f;
                var edge = foot + side * .052f + along * (.2f * toe);
                float jet = Chance();
                float up = (.94f + .98f * force) * (1f - .42f * jet);
                var outwards = side * (.34f + .64f * jet) + along * toe;
                float glint = light * (.75f + .25f * Chance());
                shoeDrops.Emit(new ParticleSystem.EmitParams {
                    position = edge + Vector3.up * .012f,
                    velocity = Vector3.up * up + outwards * (.43f + .58f * force),
                    startLifetime = 2f * up / 9.81f,
                    startSize = (.008f + .015f * Chance()) * (.86f + .28f * force),
                    startColor = new Color(.86f * glint, .95f * glint, glint, 1f)
                }, 1);

                // A brief veil at the shoe edge, gone before the high drops land.
                if (i >= (force > .6f ? 4 : 2)) continue;
                shoeMist.Emit(new ParticleSystem.EmitParams {
                    position = edge + Vector3.up * .025f,
                    velocity = outwards * .33f + Vector3.up * (.18f + .17f * force),
                    startLifetime = .11f + .08f * force,
                    startSize = .085f + .065f * force,
                    startColor = new Color(light, light, light, .55f + .4f * force)
                }, 1);
            }
        }
    }
}
