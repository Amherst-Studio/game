using System;

namespace Amherst
{
    // Translate a signed throttle/brake axis into a command. WheelCollider owns the motion.
    // A held accelerator stays an accelerator even when gravity wins on a hill.
    internal struct DrivePedals
    {
        internal const float Stopped = .5f; // m/s, same band as the existing parking hold
        const float ShiftPause = .21f;

        int direction;
        float pause;

        internal bool Service { get; private set; }
        internal float Brake { get; private set; }
        internal bool Coasting { get; private set; }

        internal void Sample(float axis, float speed, float footBrake, float dt)
        {
            int wanted = axis > 0 ? 1 : axis < 0 ? -1 : 0;
            bool movingAgainst = wanted > 0 ? speed < -Stopped : wanted < 0 && speed > Stopped;
            if (wanted != direction)
            {
                direction = wanted;
                pause = movingAgainst ? ShiftPause : 0;
            }

            // Arm a direction change only on a fresh request. Brake to walking pace,
            // then allow a short stop before applying the opposite drive torque.
            bool slowing = pause > 0 && movingAgainst;
            if (!slowing) pause = Math.Max(0, pause - dt);
            Service = slowing || footBrake > 0;
            Brake = Math.Max(footBrake, pause > 0 ? Math.Abs(axis) : 0);
            Coasting = wanted == 0 && Brake == 0;
        }

        internal float Demand(float speed, float serviceTorque, bool analog, float hold)
        {
            if (Brake > 0) return serviceTorque * (analog ? Brake : 1);
            if (!Coasting) return 0;
            return Math.Abs(speed) < Stopped ? hold : 92;
        }
    }
}
