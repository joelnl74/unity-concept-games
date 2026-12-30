using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The camera while something is tried on: in front of the orangutan, which stands beside the card. It takes the camera of
    /// the game over and gives it back where it was. Works while time stands still, and follows when the other player goes on.
    /// </summary>
    [DefaultExecutionOrder(55)]     // after the chase camera, before the HUD
    public sealed class WardrobeView : MonoBehaviour
    {
        /// <summary>Tried in this order until there is room for the camera, degrees from the direction the body faces.</summary>
        private static readonly float[] Sides = { -28f, 28f, -60f, 60f, -95f, 95f, -140f, 140f, 180f };

        [SerializeField] private SandboxGame game;
        [SerializeField, Range(1f, 8f), Tooltip("Distance to the middle of the body, metres.")]
        private float distance = 2.8f;
        [SerializeField, Range(-1f, 2f), Tooltip("Height of the camera over the middle of the body, metres.")]
        private float height = 0.08f;
        [SerializeField, Range(-1f, 1f), Tooltip("What it looks at, metres over the middle of the body.")]
        private float lookAt = 0.12f;
        [SerializeField, Range(-0.9f, 0.9f), Tooltip("Where the orangutan stands: 0 is the middle of the screen, 1 the right edge. The card is on the left.")]
        private float side = 0.4f;
        [SerializeField, Range(20f, 90f), Tooltip("Field of view, degrees.")]
        private float fieldOfView = 42f;
        [SerializeField, Range(0f, 1f), Tooltip("Time to get there and back, seconds. At once with Reduce motion.")]
        private float blendTime = 0.3f;
        [SerializeField, Range(90f, 1440f), Tooltip("How fast it goes round to the back and to the front, degrees per second. At once with Reduce motion.")]
        private float turnSpeed = 540f;
        [SerializeField, Range(0.05f, 0.5f), Tooltip("Free space kept around the camera, metres.")]
        private float radius = 0.25f;

        private Vector3 homePosition;
        private Quaternion homeRotation;
        private float homeFieldOfView, yaw, room, share, yawNow, roomNow;
        private bool isWanted, isBehind;

        /// <summary>From Open until the camera is back where it was.</summary>
        public bool IsActive { get; private set; }

        /// <summary>Shows the place where this is worn: from behind for a backpack and for shoes, which the arms hide in front, otherwise from the front.</summary>
        public void Open(CosmeticSlot slot = CosmeticSlot.Head)
        {
            bool wasActive = IsActive;
            isBehind = slot == CosmeticSlot.Back || slot == CosmeticSlot.Feet;
            if (!IsActive)
            {
                ChaseCamera chase = game.Cam;
                if (chase.BodyHidden)       // it was so close that only the shadow was drawn
                {
                    float before = chase.Yaw;
                    chase.Follow();
                    chase.Yaw = before;
                }
                Transform eye = chase.Cam.transform;
                homePosition = eye.position;
                homeRotation = eye.rotation;
                homeFieldOfView = chase.Cam.fieldOfView;
                chase.enabled = false;
                share = 0f;
                IsActive = true;
            }
            isWanted = true;
            ChooseSide();
            if (!wasActive)
            {
                yawNow = yaw;
                roomNow = room;
            }
            Place();
        }

        /// <summary>Back to the view of the game. At once when the game goes on.</summary>
        public void Close(bool atOnce)
        {
            isWanted = false;
            if (IsActive && atOnce)
            {
                GiveBack();
            }
        }

        private void OnDisable()
        {
            if (IsActive)
            {
                GiveBack();
            }
        }

        private void LateUpdate()
        {
            if (!IsActive)
            {
                return;
            }
            float step = blendTime <= 0f || game.Options.ReduceMotion ? 1f : Time.unscaledDeltaTime / blendTime;
            share = Mathf.MoveTowards(share, isWanted ? 1f : 0f, step);
            float left = Mathf.Abs(Mathf.DeltaAngle(yawNow, yaw));
            float turned = game.Options.ReduceMotion || left < 0.01f ? 1f : Mathf.Min(1f, turnSpeed * Time.unscaledDeltaTime / left);
            yawNow = Mathf.LerpAngle(yawNow, yaw, turned);
            roomNow = Mathf.Lerp(roomNow, room, turned);
            if (!isWanted && share <= 0f)
            {
                GiveBack();
                return;
            }
            Place();
        }

        private void GiveBack()
        {
            IsActive = false;
            if (game == null || game.Cam == null)
            {
                return;
            }
            game.Cam.Cam.fieldOfView = homeFieldOfView;
            game.Cam.Cam.transform.SetPositionAndRotation(homePosition, homeRotation);
            game.Cam.enabled = true;
        }

        private void Place()
        {
            Camera camera = game.Cam.Cam;
            Vector3 middle = game.Ape.Centre;
            Vector3 position = middle + Way(yawNow) * roomNow;
            Quaternion ahead = Quaternion.LookRotation(middle + Vector3.up * lookAt - position);
            float half = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad) * camera.aspect;
            Quaternion rotation = Quaternion.AngleAxis(-Mathf.Atan(half * side) * Mathf.Rad2Deg, Vector3.up) * ahead;
            float eased = Mathf.SmoothStep(0f, 1f, share);
            camera.fieldOfView = Mathf.Lerp(homeFieldOfView, fieldOfView, eased);
            camera.transform.SetPositionAndRotation(Vector3.Lerp(homePosition, position, eased), Quaternion.Slerp(homeRotation, rotation, eased));
        }

        private Vector3 Way(float at) => (Quaternion.Euler(0f, at, 0f) * Vector3.forward * distance + Vector3.up * height).normalized;

        private void ChooseSide()
        {
            Vector3 middle = game.Ape.Centre;
            room = 0f;
            foreach (float off in Sides)
            {
                float at = game.Ape.Facing + off + (isBehind ? 180f : 0f);
                bool isBlocked = Physics.SphereCast(middle, radius, Way(at), out RaycastHit hit, distance, Layers.World, QueryTriggerInteraction.Ignore);
                float free = isBlocked ? hit.distance : distance;
                if (free > room + 0.1f)
                {
                    room = free;
                    yaw = at;
                }
                if (!isBlocked)
                {
                    return;
                }
            }
        }
    }
}
