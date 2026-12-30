namespace Amherst
{
    // Door crossings still use the shared run threshold and stick demand.
    internal static class Move33
    {
        internal const float RunDelay=.8f;
        internal static float Demand(float gait,float radius)=>radius*(gait==Weight134Body.Walk?Weight134Body.Jog:gait);
    }
}
