using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The cart in the window of a player who does not own it. It is moved along with the real one instead of driving itself,
    /// by speed and not by place, so that it still knocks over a chair here and everything that reads its speed works.
    /// </summary>
    public partial class GolfCart
    {
        private const float LongestCorrection = 2f;     // further off than this it jumps, m

        private Vector3 mirrorPosition;
        private Quaternion mirrorRotation;
        private float mirrorSteer;

        /// <summary>True when another window decides where this cart is.</summary>
        public bool IsMirror { get; private set; }
        /// <summary>Angle of the front wheels, degrees.</summary>
        public float Steer => steer;

        public void BeginMirror()
        {
            IsMirror = true;
            Cruising = righting = false;
            Body.useGravity = false;
            mirrorPosition = Body.position;
            mirrorRotation = Body.rotation;
        }

        public void Mirror(Vector3 position, Quaternion rotation, float steerDegrees, bool isOccupied, bool isCruising)
        {
            mirrorPosition = position;
            mirrorRotation = rotation;
            mirrorSteer = steerDegrees;
            Occupied = isOccupied;
            Cruising = isCruising;
        }

        private void FollowReal()
        {
            float dt = Time.fixedDeltaTime;
            var gap = mirrorPosition - Body.position;
            if (gap.sqrMagnitude > LongestCorrection * LongestCorrection)
            {
                Body.position = mirrorPosition;
                Body.rotation = mirrorRotation;
                gap = Vector3.zero;
            }
            Body.linearVelocity = gap / dt;
            (mirrorRotation * Quaternion.Inverse(Body.rotation)).ToAngleAxis(out float angle, out var axis);
            if (angle > 180f)
            {
                angle -= 360f;
            }
            Body.angularVelocity = Mathf.Abs(angle) < 0.01f || float.IsInfinity(axis.x) ? Vector3.zero : axis.normalized * (angle * Mathf.Deg2Rad / dt);
            steer = mirrorSteer;
            float speed = Speed;
            for (int i = 0; i < wheels.Length; i++)
            {
                TurnWheel(i, speed);
            }
        }

        /// <summary>Only the look of a wheel: on the ground below it, rolling and steering.</summary>
        private void TurnWheel(int i, float speed)
        {
            var a = anchors[i];
            var top = transform.TransformPoint(new Vector3(a.x, a.y - config.WheelRadius + config.RayTop, a.z));
            grounded[i] = Physics.Raycast(top, -transform.up, out var hit, config.RayTop + config.Slack, Layers.World, QueryTriggerInteraction.Ignore);
            float drop = grounded[i] ? hit.distance - config.RayTop : config.Slack;
            wheels[i].position = Vector3.Lerp(wheels[i].position, transform.TransformPoint(a - Vector3.up * Mathf.Clamp(drop, -0.12f, config.Slack)), 0.5f);
            spin[i] += speed / config.WheelRadius * Mathf.Rad2Deg * Time.fixedDeltaTime;
            wheels[i].localRotation = Quaternion.Euler(0f, i < 2 ? steer : 0f, 0f) * Quaternion.Euler(spin[i] % 360f, 0f, 0f);
        }
    }
}
