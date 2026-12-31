using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The camera while something of the home is chosen: it stands where the prefab says. Like the camera of the wardrobe it takes
    /// over the camera of the game and gives it back where it was, and works while time stands still.
    /// </summary>
    [DefaultExecutionOrder(55)]     // after the chase camera, before the HUD
    public sealed class HomeView : MonoBehaviour
    {
        [SerializeField, Range(20f, 90f), Tooltip("Field of view, degrees.")]
        private float fieldOfView = 50f;
        [SerializeField, Range(0f, 1f), Tooltip("Time to get to the next place, seconds. At once with Reduce motion.")]
        private float blendTime = 0.35f;

        private SandboxGame game;
        private Vector3 homePosition, fromPosition;
        private Quaternion homeRotation, fromRotation;
        private float homeFieldOfView, fromFieldOfView, share;
        private Transform place;

        /// <summary>From Show until the camera is back where it was.</summary>
        public bool IsActive { get; private set; }

        public void Show(SandboxGame owner, Transform at)
        {
            game = owner;
            Transform eye = game.Cam.Cam.transform;
            if (!IsActive)
            {
                homePosition = eye.position;
                homeRotation = eye.rotation;
                homeFieldOfView = game.Cam.Cam.fieldOfView;
                game.Cam.enabled = false;
                IsActive = true;
            }
            if (place == at)
            {
                return;
            }
            place = at;
            fromPosition = eye.position;
            fromRotation = eye.rotation;
            fromFieldOfView = game.Cam.Cam.fieldOfView;
            share = 0f;
        }

        public void Close()
        {
            if (!IsActive)
            {
                return;
            }
            IsActive = false;
            place = null;
            if (game == null || game.Cam == null)
            {
                return;
            }
            game.Cam.Cam.fieldOfView = homeFieldOfView;
            game.Cam.Cam.transform.SetPositionAndRotation(homePosition, homeRotation);
            game.Cam.enabled = true;
        }

        private void OnDisable() => Close();

        private void LateUpdate()
        {
            if (!IsActive)
            {
                return;
            }
            bool isAtOnce = blendTime <= 0f || game.Options.ReduceMotion;
            share = isAtOnce ? 1f : Mathf.MoveTowards(share, 1f, Time.unscaledDeltaTime / blendTime);
            float eased = Mathf.SmoothStep(0f, 1f, share);
            game.Cam.Cam.fieldOfView = Mathf.Lerp(fromFieldOfView, fieldOfView, eased);
            game.Cam.Cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPosition, place.position, eased), Quaternion.Slerp(fromRotation, place.rotation, eased));
        }
    }
}
