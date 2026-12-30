using UnityEngine;

namespace Amherst
{
    // The Animator is on the imported Body child. Unity dispatches OnAnimatorIK there,
    // even though the parent People20Rig owns the manually sampled playable graph.
    [DefaultExecutionOrder(90), DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    internal sealed class HandContactIK : MonoBehaviour
    {
        People20Rig waiting;
        internal void QueueDoor(People20Rig rig) => waiting = rig;
        void LateUpdate()
        {
            if (waiting) waiting.PushDoor();
            waiting = null;
        }

        Animator body;
        AvatarIKGoal hand;
        AvatarIKHint elbow;
        Vector3 wrist, pole;
        Quaternion turn;
        float weight;
        internal bool Applied { get; private set; }

        internal void Request(Animator animator, bool right, Vector3 goal, Quaternion delta,
                              Vector3 hint, float blend)
        {
            body = animator;
            hand = right ? AvatarIKGoal.RightHand : AvatarIKGoal.LeftHand;
            elbow = right ? AvatarIKHint.RightElbow : AvatarIKHint.LeftElbow;
            wrist = goal;
            turn = delta;
            pole = hint;
            weight = blend;
            Applied = false;
        }

        internal void Clear() => weight = 0;

        void OnAnimatorIK(int layer)
        {
            if (!body || layer != 0) return;
            bool right = hand == AvatarIKGoal.RightHand;
            var freeHand = right ? AvatarIKGoal.LeftHand : AvatarIKGoal.RightHand;
            var freeElbow = right ? AvatarIKHint.LeftElbow : AvatarIKHint.RightElbow;
            body.SetIKPositionWeight(freeHand, 0);
            body.SetIKRotationWeight(freeHand, 0);
            body.SetIKHintPositionWeight(freeElbow, 0);
            body.SetIKPositionWeight(hand, weight);
            body.SetIKRotationWeight(hand, weight);
            body.SetIKHintPositionWeight(elbow, .7f * weight);
            if (weight <= 0) return;
            body.SetIKPosition(hand, wrist);
            body.SetIKRotation(hand, turn * body.GetIKRotation(hand));
            body.SetIKHintPosition(elbow, pole);
            Applied = true;
        }
    }
}
