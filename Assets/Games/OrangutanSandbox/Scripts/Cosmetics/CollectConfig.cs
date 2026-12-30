using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>When something on a crate may be taken. The same numbers count for the player at this machine and for the host.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Collect Config", fileName = "CollectConfig")]
    public sealed class CollectConfig : ScriptableObject
    {
        [SerializeField, Range(0.5f, 4f), Tooltip("From the middle of the body to the item, metres.")]
        private float range = 1.7f;
        [SerializeField, Range(10f, 180f), Tooltip("The item may be this far off the direction the body faces, degrees.")]
        private float facingAngle = 70f;
        [SerializeField, Range(0f, 1f), Tooltip("Hands and feet have to be on the ground this long, seconds. Keeps a touch in passing from counting.")]
        private float settleTime = 0.1f;
        [SerializeField, Range(0f, 1f), Tooltip("Extra metres the host allows, because what it sees of another player is a moment old.")]
        private float hostSlack = 0.4f;
        [SerializeField, Range(1f, 10f), Tooltip("Without an answer for this long the player may ask again, seconds.")]
        private float answerTime = 3f;

        public float Range => range;
        public float FacingAngle => facingAngle;
        public float SettleTime => settleTime;
        public float HostSlack => hostSlack;
        public float AnswerTime => answerTime;
    }
}
