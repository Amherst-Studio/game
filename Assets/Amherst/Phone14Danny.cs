using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Danny's body is a model of his own (Danny27.cs). Here is how he sits in his Highlander: one arm on the open window.
        const int Danny14 = -2;
        static readonly Vector3 Sill14 = new Vector3(-.84f, 1.145f, .204f);

        static void RestOnSill14(BodySide arm, in Matrix4x4 pose){
            var hand = arm.wrist;
            var fingers = arm.digits;
            var palm = Quaternion.LookRotation(fingers[2,0].position - hand.position,
                                               fingers[1,0].position - fingers[4,0].position);
            var aim = pose.rotation * Quaternion.LookRotation(new Vector3(-.33f, -.085f, 1), Vector3.right);
            var relaxed = aim * Quaternion.Inverse(palm) * hand.rotation;
            Reach(arm.upper, arm.lower, hand, pose.MultiplyPoint3x4(Sill14),
                  pose.MultiplyVector(new Vector3(-1, .07f, -.2f)));
            hand.rotation = relaxed;
            // The seated clip leaves the thumb hanging through the inner lip of
            // the door. Rest it alongside the palm, above the weather strip.
            var thumb = fingers[0,0];
            var alongSill = pose.MultiplyVector(new Vector3(.34f, .12f, 1));
            thumb.rotation = Quaternion.FromToRotation(fingers[0,2].position - thumb.position, alongSill) * thumb.rotation;
        }
    }
}
