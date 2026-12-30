using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Distance, angles, mouse feel and easing of the chase camera. Read every frame, so edits apply during Play mode.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Chase Camera Config", fileName = "ChaseCameraConfig")]
    public class ChaseCameraConfig : ScriptableObject
    {
        [Header("Mouse")]
        [Tooltip("Degrees per unit of mouse movement, sideways and up.")]
        public Vector2 MouseSpeed = new Vector2(2.1f, 1.7f);
        [Tooltip("Lowest and highest angle the mouse can reach, degrees.")]
        public Vector2 MousePitch = new Vector2(-38f, 68f);
        [Tooltip("Seconds without mouse movement before the camera turns towards the next hold.")]
        [Min(0f)] public float MouseRest = 0.5f;

        [Header("Distance, m")]
        [Min(1f)] public float DistanceOnFoot = 3.9f;
        [Min(1f)] public float DistanceFlying = 5f;
        [Min(1f)] public float DistanceDriving = 5.6f;
        [Tooltip("Extra distance per m/s while driving, at most 1 m.")]
        [Min(0f)] public float DistancePerSpeed = 0.08f;

        [Header("Framing")]
        [Tooltip("Height of the point looked at, above the middle of the body, m.")]
        public float FocusHeight = 0.5f;
        public float FocusHeightDriving = 0.85f;
        [Tooltip("Sideways offset on foot, m.")]
        public float ShoulderOnFoot = 0.35f;
        [Tooltip("Sideways offset on foot with something in hand, so the body does not cover what it is aimed at, m.")]
        public float ShoulderAiming = 1f;
        [Tooltip("Sideways offset in the air, so the body does not cover the next hold, m.")]
        public float ShoulderFlying = 1.3f;

        [Header("Field of view")]
        [Range(30f, 100f)] public float FieldOfView = 60f;
        [Tooltip("Degrees added at speed.")]
        [Range(0f, 40f)] public float SpeedWiden = 8f;
        [Tooltip("Speeds at which widening starts and is complete, m/s.")]
        public Vector2 SpeedWidenRange = new Vector2(4f, 12f);

        [Header("Turning by itself")]
        [Tooltip("Angles the camera may use to show a target, degrees.")]
        public Vector2 LeadPitch = new Vector2(-60f, 66f);
        [Tooltip("Steepest angle while falling into the cart, so it is already coming down behind it, degrees.")]
        public float DropPitch = 46f;
        [Tooltip("Seconds it takes to turn towards a target outside the picture, and the fastest turn in degrees per second.")]
        [Min(0.01f)] public float LeadTime = 0.17f;
        [Min(1f)] public float LeadTurn = 220f;
        [Tooltip("The same for a target that is already in the picture.")]
        [Min(0.01f)] public float LeadTimeInView = 0.3f;
        [Min(1f)] public float LeadTurnInView = 140f;
        [Tooltip("Seconds without mouse movement before the camera drifts behind the direction of travel.")]
        [Min(0f)] public float DriftDelay = 1.4f;
        [Min(0f)] public float DriftDelayDriving = 0.7f;
        [Tooltip("How strongly it drifts back.")]
        [Min(0f)] public float DriftRate = 0.9f;
        [Min(0f)] public float DriftRateDriving = 2.4f;
        [Tooltip("Downward angle it settles at, degrees.")]
        public float RestPitch = 9f;
        public float RestPitchDriving = 13f;

        [Header("Stepping around scenery")]
        [Tooltip("A sudden step is spread over about twice this many seconds.")]
        [Min(0.01f)] public float GlideTime = 0.13f;
        [Tooltip("Speed the camera may move against the orangutan without being smoothed, m/s.")]
        [Min(0f)] public float FreeStep = 2.5f;

        [Header("Shake")]
        [Tooltip("How fast a shake dies down, m/s.")]
        [Min(0.1f)] public float ShakeDecay = 1.1f;
    }
}
