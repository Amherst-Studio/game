using UnityEngine;

namespace Amherst
{
    // Set the two native slip curves on each wheel before the physics step.
    // The road and shoulder can share a collider, so the caller classifies the hit point.
    internal static class NativeTyreSurface
    {
        internal static float Apply(WheelCollider wheel, Drive10Surface surface, float wetness,
            float tyreGrip, float forwardScale, float lateralScale, float axleGrip)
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
            wheel.sidewaysFriction = Curve(.18f * peak, axleGrip, .60f * peak, grip * lateralScale);
            return grip;
        }

        static WheelFrictionCurve Curve(float peakSlip, float peakForce, float slideSlip, float stiffness)
            => new WheelFrictionCurve
            {
                extremumSlip = peakSlip,
                extremumValue = peakForce,
                asymptoteSlip = slideSlip,
                asymptoteValue = .86f,
                stiffness = stiffness
            };
    }
}
