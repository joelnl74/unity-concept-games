using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Distance, angles, limits and easing of the chase camera. Read every frame, so edits apply during Play mode.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Chase Camera Config", fileName = "ChaseCameraConfig")]
    public class ChaseCameraConfig : ScriptableObject
    {
        [Header("Mouse and stick. Their speeds are in PlayerInputConfig")]
        [Tooltip("Lowest and highest angle the player can reach, degrees.")]
        public Vector2 MousePitch = new Vector2(-38f, 68f);
        [Tooltip("Seconds without looking around before the camera turns towards the next hold.")]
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
        [Tooltip("Seconds without looking around before the camera drifts behind the direction of travel.")]
        [Min(0f)] public float DriftDelay = 1.4f;
        [Min(0f)] public float DriftDelayDriving = 0.7f;
        [Tooltip("How strongly it drifts back.")]
        [Min(0f)] public float DriftRate = 0.9f;
        [Min(0f)] public float DriftRateDriving = 2.4f;
        [Tooltip("The same on foot while hardly anything of the orangutan can be seen, for example just round a corner.")]
        [Min(0f)] public float DriftRateLost = 5f;
        [Tooltip("Degrees per second it turns at most while doing that. Above 400 it looks like a jump.")]
        [Range(90f, 400f)] public float DriftSpeedLost = 320f;
        [Tooltip("Downward angle it settles at, degrees.")]
        public float RestPitch = 9f;
        public float RestPitchDriving = 13f;

        [Tooltip("On a wall or trunk: seconds without looking around before the camera comes round behind the climber, and how strongly.")]
        [Min(0f)] public float ClimbDelay = 0.6f;
        [Min(0f)] public float ClimbRate = 1.9f;
        [Tooltip("The angle it settles at on a wall, degrees (below zero looks up): going up, at an edge at the top, going down.")]
        public Vector3 ClimbPitch = new Vector3(-9f, 9f, 16f);
        [Tooltip("On a wall: how far the camera stands back, m, and how far above the climber it looks, m, so the way up is in the picture.")]
        [Min(1f)] public float ClimbDistance = 4.8f;
        public float ClimbFocusUp = 0.6f;

        [Header("Stepping around scenery")]
        [Tooltip("A sudden step is spread over about twice this many seconds.")]
        [Min(0.01f)] public float GlideTime = 0.13f;
        [Tooltip("Speed the camera may move against the orangutan without being smoothed, m/s.")]
        [Min(0f)] public float FreeStep = 2.5f;
        [Tooltip("How far the camera turns to see more of the orangutan past beams and railings. At 5 it turns up to 70 degrees for one that would be completely hidden. 0 is not at all.")]
        [Range(0f, 15f)] public float HiddenWeight = 5f;
        [Tooltip("Longest time the camera slides round a beam or post in its way, seconds. After that it skips to the other side.")]
        [Min(0f)] public float GoRoundTime = 0.6f;
        [Tooltip("Longest time a smooth move may cost the sight of the orangutan, seconds. After that the camera skips to its place. While the orangutan is completely hidden the time runs 1.7 times as fast.")]
        [Min(0f)] public float LostTime = 0.24f;
        [Tooltip("After this many of those seconds it flies to where the orangutan can be seen, when nothing is in the way. Keep it well below Lost Time.")]
        [Min(0f)] public float FlyTime = 0.1f;
        [Tooltip("Metres per second of that flight. Above 28 it looks like a jump.")]
        [Range(5f, 28f)] public float LostSpeed = 18f;

        [Header("Looking past what is in the way, on foot")]
        [Tooltip("Seconds without looking around before the camera helps. The player's own angle comes back when the view is free again.")]
        [Min(0f)] public float ReliefDelay = 0.6f;
        [Tooltip("How bad the view has to be: 1 is a quarter of the orangutan hidden, or a quarter of the picture taken up right in front of the lens.")]
        [Min(0.1f)] public float ReliefFrom = 1.1f;
        [Tooltip("About half the seconds that this turn takes.")]
        [Min(0.01f)] public float ReliefTime = 0.3f;

        [Header("Leaves and small things in front of the lens")]
        [Tooltip("They are thinned out when they are nearer to the camera than this, m. 0 switches it off.")]
        [Min(0f)] public float ThinNear = 2.8f;
        [Tooltip("How wide the view to the orangutan is kept open through them, m to each side of it.")]
        [Min(0f)] public float ThinWide = 1.5f;

        [Header("Shake")]
        [Tooltip("How fast a shake dies down, m/s.")]
        [Min(0.1f)] public float ShakeDecay = 1.1f;
    }
}
