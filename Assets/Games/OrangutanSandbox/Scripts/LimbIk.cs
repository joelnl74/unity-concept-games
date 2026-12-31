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
        /// Turns the way a limb points from one direction towards another, by no more than most degrees. When they are nearly
        /// opposite the limb goes round its joint past over; the straight way would lead through the joint, where the limb turns
        /// round at once.
        /// </summary>
        public static Vector3 TurnTo(Vector3 from, Vector3 to, Vector3 over, float most)
        {
            const float step = 15f, sharp = 100f, opposite = 165f;       // degrees
            var way = from.normalized;
            to.Normalize();
            while (most > 0f)
            {
                float angle = Vector3.Angle(way, to);
                if (angle <= Mathf.Min(most, step))
                {
                    return to;
                }
                var aim = Vector3.Lerp(to, SideOf(over, way), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(sharp, opposite, angle)));
                way = Vector3.RotateTowards(way, aim.normalized, Mathf.Min(most, step) * Mathf.Deg2Rad, 0f).normalized;
                most -= step;
            }
            return way;
        }

        /// <summary>
        /// The side of a bone on the inside of the bend, square to the hinge of the middle joint. For a limb that reaches along and bends
        /// towards bend. The bend itself says nothing about a bone that points the same way: past that point its other side would face it,
        /// and the bone would roll half a turn.
        /// </summary>
        public static Vector3 InsideOf(Vector3 bone, Vector3 along, Vector3 bend) => Vector3.Cross(bone, Vector3.Cross(along, SideOf(bend, along)));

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
