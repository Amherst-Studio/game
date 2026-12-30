using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Trace the waterline up the animated leg. A submerged toe may be
        // half a stride away from the shin that actually parts the surface.
        Vector2 WaterLine(bool left, bool posed, Vector2 along, float lead)
        {
            Vector2 right = new Vector2(-along.y, along.x);
            Vector2 foot = player + along * lead + right * (left ? -.13f : .13f);
            if (!posed) return foot;
            var leg = left ? activePerson.left : activePerson.right;
            if (!leg.ankle || !leg.toe || !leg.knee || !leg.thigh) return foot;
            var ankle = leg.ankle.position;
            var knee = leg.knee.position;
            var shoe = Vector3.Lerp(ankle, leg.toe.position, .55f);
            if (Mathf.Abs(shoe.y - m10Y) > .52f) return foot;
            Vector3 At(Vector3 a, Vector3 b) => Vector3.Lerp(a, b, Mathf.InverseLerp(a.y, b.y, waterLevel));
            Vector3 hit = waterLevel < ankle.y ? At(shoe, ankle) :
                waterLevel < knee.y ? At(ankle, knee) : At(knee, leg.thigh.position);
            Vector2 point = new Vector2(hit.x, -hit.z);
            return (point - player).sqrMagnitude < .64f ? point : foot;
        }

        bool WaterFoot(bool left, bool posed, Vector2 along, float lead, float strength, bool sound = true)
        {
            Vector2 foot = WaterLine(left, posed, along, lead);
            // The other shoe may be on a bank, a deck or a different reach.
            if (data.spans.At(foot) != null || !Swim21Level(foot, out float surface) ||
                Mathf.Abs(surface - waterLevel) > .2f) return false;
            float local = surface - town.FortGround(foot) - town.WalkLift(foot);
            if (local <= 0f || local >= Swim21Float) return false;
            float skim = Mathf.Lerp(.35f, 1f, Mathf.InverseLerp(0f, .18f, local));
            float deep = Mathf.InverseLerp(.45f, Swim21Float, waterDepth);
            float power = Mathf.Clamp(strength * skim * (1f - .55f * deep), .1f, 1f);
            town.WaterKick(foot, along, power);
            town.ReachStrike(foot,along,power);
            if (!Valley.Headless)
            {
                WaterSpray(foot, surface, along, power, sound);
            }
            return true;
        }
    }
}
