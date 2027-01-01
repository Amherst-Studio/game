using UnityEngine;

namespace Amherst
{
    // Set the two native slip curves on each wheel before the physics step.
    // The road and shoulder can share a collider, so the caller classifies the hit point.
    internal static class NativeTyreSurface
    {
        internal static float Apply(WheelCollider wheel, Drive10Surface surface, float wetness,
            float tyreGrip, float forwardScale, float lateralScale, VehicleTable row, int axle, float lateralPeak)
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
            // Keep the rally tires' loose-surface grip on the shoulder and on stages.
            float force = axle == 1 && surface == Drive10Surface.Asphalt
                ? row.AsphaltRearGrip ?? row.GripY[1] : row.GripY[axle];
            // On pavement the front tires scrub first at large slip. Keep the rear curve flatter.
            bool rearDrive = surface == Drive10Surface.Asphalt && row.Layout == AxleDrive.RWD;
            float tail = rearDrive ? (axle == 0 ? .72f : .96f * force) : Mathf.Min(.86f, .96f * force);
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
