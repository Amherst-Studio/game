using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Vector2 waterLast;
        float waterDepth, waterLevel, waterClock, waterPhase, waterQuiet;
        int waterMask, waterPoseFrame = -1;
        double waterSampleTime;
        bool waterLeft, waterLanding;

        bool WaterStep107(Vector3 foot, float floorY, Vector2 along, float speed, float scale = 1f)
        {
            var point = new Vector2(foot.x, -foot.z);
            if (Valley.Headless || !town.WaterNearby(point) || data.spans.At(point) != null ||
                !town.Swim21Surface(point, out float level)) return false;
            float depth = level - floorY;
            if (depth <= 0 || depth >= Swim21Float || level <= town.FortGround(point)) return false;
            float pace = Mathf.InverseLerp(.25f, 4.5f, speed);
            float skim = Mathf.Lerp(.35f, 1f, depth / .18f);
            float power = scale * (.22f + .78f * pace) * skim;
            town.WaterKick(point, along, power, nearby:true);
            WaterSpray(point, level, along, power);
            return true;
        }

        void WaterContact(float dt, float depth, float level)
        {
            Vector2 delta = player - waterLast;
            bool gap = Time.timeAsDouble - waterSampleTime > Mathf.Max(.1f, dt * 2.5f);
            bool land = m10State == M10.Land && (!waterLanding || gap);
            // Several movement substeps can share a single animation sample.
            if (folk9Clock != waterClock) waterPoseFrame = Time.frameCount;
            bool posed = waterPoseFrame == Time.frameCount && activePerson != null &&
                          activePerson.body && activePerson.body.gameObject.activeInHierarchy;
            int mask = posed ? folk9Gait.contact & 3 : waterMask; // Left is bit 0.
            int down = mask & ~waterMask;
            bool wet = dt > 0f && dt <= .25f && depth > 0f && depth < Swim21Float &&
                       data.spans.At(player) == null;
            bool reset = !wet || waterDepth == 0f || gap || Mathf.Abs(level - waterLevel) > .2f ||
                         Mathf.Abs(depth - waterDepth) > .45f || delta.sqrMagnitude > 121f * dt * dt;
            waterSampleTime = Time.timeAsDouble;
            waterLanding = m10State == M10.Land;
            waterDepth = wet ? depth : 0f;
            waterLevel = level;
            waterLast = player;
            waterClock = folk9Clock;
            waterMask = mask;
            waterQuiet = Mathf.Max(0f, waterQuiet - dt);
            if (reset || land) waterPhase = waterQuiet = 0f;
            if (!wet || (reset && !land)) return;

            // Watch skips airborne frames. Never count the flight as stride distance.
            if (land)
            {
                Vector2 facing = Direction(bodyAngle);
                float impact = Mathf.Lerp(.48f, .88f, Mathf.InverseLerp(0f, 2f, m10LastLandFall));
                bool hit = WaterFoot(true, posed, facing, 0f, impact);
                hit |= WaterFoot(false, posed, facing, 0f, impact, !hit);
                if (hit) waterQuiet = .2f;
                return;
            }

            float moved = delta.magnitude;
            float speed = moved / dt;
            if (speed < .25f) return;
            float pace = Mathf.InverseLerp(.25f, 4.5f, speed);
            if (depth > .12f)
            {
                Vector2 along = delta / moved;
                town.WaterWade(WaterLine(true, posed, along, 0), WaterLine(false, posed, along, 0), delta);
            }
            float stride = Mathf.Max(Mathf.Lerp(.42f, 1.05f, pace), speed * .25f);
            waterPhase += moved / stride;
            // Let a fresh clip plant first. A parked or constant pose still has a distance limit.
            bool strike = posed && down != 0 && waterPhase >= .18f;
            if (waterQuiet > 0f || (!strike && waterPhase < (posed ? 1.45f : 1f))) return;
            int side = strike ? down : posed ? mask : 0;
            bool left = side == 1 || (side != 2 && waterLeft);
            waterLeft = !left;
            waterPhase = strike ? 0f : Mathf.Clamp(waterPhase - 1f, 0f, .35f);
            if (WaterFoot(left, posed, delta / moved, Mathf.Lerp(.07f, .2f, pace), .22f + .78f * pace))
                waterQuiet = .16f;
        }
    }
}
