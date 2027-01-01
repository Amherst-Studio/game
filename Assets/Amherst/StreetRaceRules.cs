using System;

namespace Amherst
{
    internal static class StreetRaceRules
    {
        // Only a target for the three street rivals. Driving, bends, blocked lanes
        // and contacts can all reduce it. The player's position never increases it.
        internal static float RivalTarget(int slot, bool night, bool dash, int postedMph = 0)
        {
            float top = 23f + 1.5f * slot;
            if (dash) top += 4f;
            if (night) top -= 1.5f;
            if (postedMph <= 0) return top;

            // Give the lead car room to pull away even on a 25 mph road.
            float road = (postedMph + 15f + 2f * slot) * .44704f;
            return Math.Min(top, road);
        }

        // A solo driver can save one moderate hit. The race clock, damage,
        // checkpoints and rivals keep running throughout the recovery.
        internal struct Recovery
        {
            const float SevereHit = 12f; // speed lost in m/s, supplied by Crash8
            float deadline, target;
            bool used;
            internal bool Pending { get; private set; }

            internal float SecondsLeft(float clock) => Math.Max(0, deadline - clock);
            internal float MetresLeft(float along) => Math.Max(0, target - along);

            // Pass zero between hard hits. Progress is measured along the gated
            // course, so spinning the wheels or reversing cannot clear the check.
            internal bool Wrecked(float clock, float along, float hardHit, bool disabled)
            {
                if (disabled) return true;
                if (hardHit > 0)
                {
                    if (used || hardHit >= SevereHit) return true;
                    used = Pending = true;
                    deadline = clock + 3f;
                    target = along + 8f;
                }
                if (!Pending) return false;
                if (clock > deadline) return true;
                if (along >= target) Pending = false;
                return Pending && clock >= deadline;
            }
        }
    }
}
