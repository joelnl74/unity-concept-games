using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Two bones between a fixed joint and a target. No transforms, so it can be tested on its own.</summary>
    public static class LimbIk
    {
        const float LeastFold = 0.05f;      // m left between the joints of a limb that is folded up

        /// <summary>
        /// Distance the limb really spans for a wanted one. The last softness metres before full length are taken up
        /// gradually, so an elbow or knee never snaps straight.
        /// </summary>
        public static float SoftLength(float wanted, float length, float softness)
        {
            float from = length - softness;
            if (softness <= 0f)
            {
                return Mathf.Min(wanted, length);
            }
            return wanted <= from ? wanted : length - softness * Mathf.Exp(-(wanted - from) / softness);
        }

        /// <summary>The other end: a limb never folds shorter than least, and slows down over the last softness metres before that.</summary>
        public static float FoldedLength(float wanted, float least, float softness)
        {
            float over = wanted - least;
            if (softness <= 0f || over >= softness)
            {
                return Mathf.Max(wanted, least);
            }
            return over <= -softness ? least : least + (over + softness) * (over + softness) / (4f * softness);
        }

        /// <summary>
        /// Directions of both bones for a target at toTarget from the first joint. The middle joint bends towards bend. With
        /// isStraight the bones simply point at the target.
        /// </summary>
        public static void Solve(Vector3 toTarget, Vector3 bend, float first, float second, float softness, bool isStraight, out Vector3 firstDirection, out Vector3 secondDirection)
        {
            float wanted = toTarget.magnitude;
            var along = wanted > 1e-4f ? toTarget / wanted : Vector3.down;
            if (isStraight)
            {
                firstDirection = secondDirection = along;
                return;
            }
            float span = Mathf.Max(SoftLength(wanted, first + second, softness), Mathf.Abs(first - second) + LeastFold);
            float cos = Mathf.Clamp((first * first + span * span - second * second) / (2f * first * span), -1f, 1f);
            var middle = along * (first * cos) + SideOf(bend, along) * (first * Mathf.Sqrt(1f - cos * cos));
            firstDirection = middle.normalized;
            secondDirection = (along * span - middle).normalized;
        }

        /// <summary>
        /// Rotation of a part that hangs straight down at rest: it now points along direction and its front faces front as far
        /// as that allows.
        /// </summary>
        public static Quaternion Hanging(Vector3 direction, Vector3 front) => Quaternion.LookRotation(SideOf(front, direction), -direction);

        /// <summary>Unit vector square to axis, as close to wish as possible. Never zero.</summary>
        public static Vector3 SideOf(Vector3 wish, Vector3 axis)
        {
            var side = Vector3.ProjectOnPlane(wish, axis);
            if (side.sqrMagnitude < 1e-6f)
            {
                side = Vector3.ProjectOnPlane(Vector3.forward, axis);
            }
            if (side.sqrMagnitude < 1e-6f)
            {
                side = Vector3.ProjectOnPlane(Vector3.up, axis);
            }
            return side.normalized;
        }
    }
}
