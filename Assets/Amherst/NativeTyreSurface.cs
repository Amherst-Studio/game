using UnityEngine;

namespace Amherst
{
    // Set the two native slip curves on each wheel before the physics step.
    // The road and shoulder can share a collider, so the caller classifies the hit point.
    internal static class NativeTyreSurface
    {
        internal static float Apply(WheelCollider wheel, Drive10Surface surface, float wetness,
            float tyreGrip, float forwardScale, float lateralScale, VehicleTable row, int axle,
            float driveUse, float lockup, out float lateralPeak)
        {
            float grip, peak;
            switch (surface)
            {
                case Drive10Surface.Gravel: grip = Mathf.Lerp(.66f, .60f, wetness); peak = 2.2f; break;
                case Drive10Surface.Grass:  grip = Mathf.Lerp(.56f, .42f, wetness); peak = 1.9f; break;
                case Drive10Surface.Sand:   grip = .55f; peak = 2.4f; break;
                case Drive10Surface.Mud:    grip = Mathf.Lerp(.52f, .40f, wetness); peak = 3f; break;
                default:                    grip = Mathf.Lerp(1f, .66f, wetness); peak = 1f; break;
            }

            // Start from absolute values. Repeated calls must never compound stiffness.
            grip *= tyreGrip;
            wheel.forwardFriction = Curve(.24f * peak, 1.16f, .76f * peak, grip * forwardScale);
            float force = row.GripY[axle];
            float tail = Mathf.Min(.86f, .96f * force);
            lateralPeak = .18f;
            if (surface == Drive10Surface.Asphalt)
            {
                if (axle == 0)
                    tail = row.Layout == AxleDrive.RWD ? .84f : .89f;
                else
                {
                    // A driven or locked tire reaches its lateral limit earlier.
                    float front = row.GripY[0];
                    force = Mathf.Lerp(force, front * row.RearDriveGrip, driveUse);
                    float locked = row.Rally ? .78f : row.Layout == AxleDrive.RWD ? .55f : .62f;
                    force = Mathf.Lerp(force, front * locked, lockup);
                    // Move the peak with the force to preserve the small-slip slope.
                    lateralPeak *= Mathf.Min(1f, force / front);
                    tail = force * .97f;
                }
            }
            wheel.sidewaysFriction = Curve(lateralPeak * peak, force, .60f * peak, grip * lateralScale, tail);
            return grip;
        }

        static WheelFrictionCurve Curve(float peakSlip, float peakForce, float slideSlip, float stiffness, float tail = .86f)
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
