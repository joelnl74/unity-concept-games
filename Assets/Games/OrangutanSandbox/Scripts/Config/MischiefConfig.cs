using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What the townspeople do about an orangutan that walks by, spoils their pictures or takes their hat.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Mischief Config", fileName = "MischiefConfig")]
    public class MischiefConfig : ScriptableObject
    {
        [Header("Walking by")]
        [Tooltip("After a small reaction, only their eyes follow for this long, s.")]
        [Min(0f)] public float RemarkAgain = 5f;
        [Tooltip("How long a small reaction lasts, s.")]
        [Min(0.5f)] public float RemarkTime = 2.1f;
        [Tooltip("An orangutan slower than this counts as standing still, m/s.")]
        [Min(0f)] public float StandingSpeed = 0.7f;
        [Tooltip("They step aside when it comes this close, m.")]
        [Min(0f)] public float StepAsideRange = 5f;
        [Min(0f)] public float StepAsideSpeed = 1.7f;
        [Tooltip("How near a friend has to stand to be nudged, m.")]
        [Min(0f)] public float FriendRange = 3.2f;
        [Tooltip("They hug what they carry when it is this close, m.")]
        [Min(0f)] public float ClutchRange = 6f;
        [Tooltip("From how far they applaud a landing they could see, m.")]
        [Min(0f)] public float ApplaudRange = 40f;
        [Min(0.5f)] public float ApplaudTime = 2.8f;
        [Tooltip("Startled only by an orangutan that was out of sight for this long, s.")]
        [Min(0f)] public float ForgetAfter = 4f;

        [Header("Pictures")]
        [Tooltip("From raising the camera to the first flash, s. The red light blinks fast just before.")]
        [Min(0.3f)] public float FirstPicture = 1.5f;
        [Min(0.3f)] public float PictureEvery = 1.8f;
        [Tooltip("The red light blinks fast for this long before the flash, s.")]
        [Min(0f)] public float Warning = 0.6f;

        [Header("Knocking a camera out of their hands")]
        [Tooltip("Slowest prop that does it, m/s. Any prop, also an apple.")]
        [Min(0f)] public float KnockSpeed = 1.8f;
        [Tooltip("A prop that passes the raised camera this close hits it, m.")]
        [Min(0f)] public float KnockRadius = 0.34f;
        [Tooltip("Wind from the leaf blower that does it, 0 to 1.")]
        [Range(0f, 1f)] public float KnockWind = 0.3f;
        [Tooltip("An orangutan that lands or swings past this close does it as well, m.")]
        [Min(0f)] public float KnockLanding = 2.4f;
        [Min(0f)] public float KnockSwingSpeed = 4.5f;
        [Tooltip("Slowest fall that counts as a landing, m/s. A jump is about 6.")]
        [Min(0f)] public float KnockFallSpeed = 3f;
        [Tooltip("How fast the camera flies, m/s: along with the hit, and up.")]
        public Vector2 KnockAway = new Vector2(2.6f, 3.4f);

        [Header("Getting things back")]
        [Tooltip("Hands on their head before they fetch it, s.")]
        [Min(0f)] public float GaspTime = 1f;
        [Tooltip("They fetch what lies this near, m.")]
        [Min(0f)] public float FetchRange = 14f;
        [Tooltip("Shaking it and staring at the cracks, s.")]
        [Min(0.5f)] public float InspectTime = 3f;
        [Min(0.5f)] public float ThankTime = 1.7f;

        [Header("Snatching")]
        [Tooltip("How near the orangutan has to stand, m.")]
        [Min(0.3f)] public float SnatchReach = 1.45f;
        [Tooltip("Handing something back works from a little further away, m.")]
        [Min(0.3f)] public float GiveBackReach = 2f;
        [Tooltip("How long they stand there speechless, s.")]
        [Min(0f)] public float ProtestTime = 0.6f;
        [Min(0f)] public float ChaseSpeed = 3.6f;
        [Tooltip("They give up after this many metres...")]
        [Min(0f)] public float ChaseDistance = 7f;
        [Tooltip("...or seconds.")]
        [Min(0f)] public float ChaseTime = 4.5f;
        [Tooltip("Shaking a fist after giving up, s.")]
        [Min(0f)] public float GiveUpTime = 1.7f;
    }
}
