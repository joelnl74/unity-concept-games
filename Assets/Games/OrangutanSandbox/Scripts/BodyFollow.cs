using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Takes a body along with the same one in another window: by speed and not by place, so that it still pushes what is in its
    /// way here, and everything that reads its speed works.
    /// </summary>
    public static class BodyFollow
    {
        private const float SmallestTurn = 0.01f;       // degrees

        /// <summary>Call once per physics step. Further off than the longest correction (m) it is simply put there.</summary>
        public static void Steer(Rigidbody body, Vector3 position, Quaternion rotation, float longestCorrection, float dt)
        {
            var gap = position - body.position;
            if (gap.sqrMagnitude > longestCorrection * longestCorrection)
            {
                body.position = position;
                body.rotation = rotation;
                gap = Vector3.zero;
            }
            body.linearVelocity = gap / dt;
            (rotation * Quaternion.Inverse(body.rotation)).ToAngleAxis(out float angle, out var axis);
            if (angle > 180f)
            {
                angle -= 360f;
            }
            body.angularVelocity = Mathf.Abs(angle) < SmallestTurn || float.IsInfinity(axis.x) ? Vector3.zero : axis.normalized * (angle * Mathf.Deg2Rad / dt);
        }
    }
}
