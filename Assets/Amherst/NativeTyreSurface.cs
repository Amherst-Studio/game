using UnityEngine;

namespace Amherst
{
    // Set the two native slip curves on each wheel before the physics step.
    // The road and shoulder can share a collider, so the caller classifies the hit point.
    internal static class NativeTyreSurface
    {
        internal const float WetGrip = .66f;

        // The traffic model and the player's contacts read the same roads.
        internal static void Road(Drive10Surface surface, float wetness, float shape,
            out float grip, out float peak, out float curve, out float rolling)
        {
            switch (surface)
            {
                case Drive10Surface.Gravel: grip = Mathf.Lerp(.62f, .56f, wetness); peak = 2.2f; curve = 1.22f; rolling = .035f; break;
                case Drive10Surface.Grass:  grip = Mathf.Lerp(.54f, .42f, wetness); peak = 1.9f; curve = 1.26f; rolling = .06f; break;
                case Drive10Surface.Sand:   grip = .55f; peak = 2.4f; curve = 1.15f; rolling = .11f; break;
                case Drive10Surface.Mud:    grip = Mathf.Lerp(.52f, .40f, wetness); peak = 3f; curve = 1.6f; rolling = .07f; break;
                default: grip = Mathf.Lerp(1f, WetGrip, wetness); peak = 1f; curve = shape; rolling = .013f; break;
            }
        }

        internal static float Apply(WheelCollider wheel, Drive10Surface surface, float wetness,
            float tyreGrip, float forwardScale, float lateralScale, VehicleTable row, int axle,
            float driveUse, float lockup, float lockedGrip, out float forwardPeak, out float lateralPeak)
        {
            Road(surface, wetness, row.Shape, out float grip, out float peak, out _, out _);

            // Start from absolute values. Repeated calls must never compound stiffness.
            grip *= tyreGrip;
            // Keep small-slip thrust as the peak falls. Rally gearing reads tread speed.
            forwardPeak = surface != Drive10Surface.Asphalt ? .24f : row.Rally ? row.PeakX : .20f;
            wheel.forwardFriction = Curve(forwardPeak * peak, row.GripX, .76f * peak, grip * forwardScale, .74f * row.GripX);
            float force = row.GripY[axle];
            float tail = Mathf.Min(.86f, .96f * force);
            lateralPeak = .18f;
            if (surface == Drive10Surface.Asphalt)
            {
                if (axle == 0)
                    tail = force * (row.Layout == AxleDrive.RWD ? .69f : .80f);
                else
                {
                    float front = row.GripY[0];
                    force = Mathf.Lerp(force, front * row.RearDriveGrip, driveUse);
                    // Keep the rolling tire's initial slope under power.
                    lateralPeak *= force / row.GripY[1];
                    // A locked tire scrubs sideways even at small slip angles.
                    force = Mathf.Lerp(force, front * lockedGrip, lockup);
                    lateralPeak = Mathf.Lerp(lateralPeak, .20f, lockup);
                    tail = force * .97f;
                }
            }
            wheel.sidewaysFriction = Curve(lateralPeak * peak, force, .60f * peak, grip * lateralScale, tail);
            return grip;
        }

        static WheelFrictionCurve Curve(float peakSlip, float peakForce, float slideSlip, float stiffness, float tail)
            => new WheelFrictionCurve
            {
                extremumSlip = peakSlip,
                extremumValue = peakForce,
                asymptoteSlip = slideSlip,
                asymptoteValue = tail,
                stiffness = stiffness
            };
    }
}
