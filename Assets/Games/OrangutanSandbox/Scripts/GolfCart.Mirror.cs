using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>The cart in the window of a player who does not move it. It is taken along with the real one instead of driving itself.</summary>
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
            mirrorSteer = steer;
        }

        /// <summary>This window moves it from now on, from where it is shown here and with the speed it has.</summary>
        public void EndMirror()
        {
            if (!IsMirror)
            {
                return;
            }
            IsMirror = false;
            Body.useGravity = true;
            Occupied = OwnSeat == CartSeat.Driver;
            Cruising = righting = handbrake = false;
            throttle = steerInput = overFor = 0f;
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
            BodyFollow.Steer(Body, mirrorPosition, mirrorRotation, LongestCorrection, Time.fixedDeltaTime);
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
            lastDrop[i] = drop;         // or the first step after taking over looks like a kerb
            wheels[i].position = Vector3.Lerp(wheels[i].position, transform.TransformPoint(a - Vector3.up * Mathf.Clamp(drop, -0.12f, config.Slack)), 0.5f);
            spin[i] += speed / config.WheelRadius * Mathf.Rad2Deg * Time.fixedDeltaTime;
            wheels[i].localRotation = Quaternion.Euler(0f, i < 2 ? steer : 0f, 0f) * Quaternion.Euler(spin[i] % 360f, 0f, 0f);
        }
    }
}
