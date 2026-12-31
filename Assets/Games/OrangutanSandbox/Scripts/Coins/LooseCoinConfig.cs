using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>How the loose coins of the town look, are taken and come back. Read only while playing.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Loose Coin Config", fileName = "LooseCoinConfig")]
    public sealed class LooseCoinConfig : ScriptableObject
    {
        [Header("Taking")]
        [SerializeField, Min(1), Tooltip("Coins in the wallet for each.")]
        private int worth = 1;
        [SerializeField, Range(0.3f, 3f), Tooltip("Taken when the middle of the orangutan comes this close, m.")]
        private float reach = 1f;
        [SerializeField, Range(0.3f, 4f), Tooltip("The same in the cart, which is wider and faster, m.")]
        private float cartReach = 1.9f;
        [SerializeField, Range(0.5f, 10f), Tooltip("The notes go on rising while the next coin of the same trail is taken within this time, seconds.")]
        private float streakTime = 4f;

        [Header("Look")]
        [SerializeField, Range(0f, 360f), Tooltip("Degrees per second. With Reduce motion they stand still and face the camera.")]
        private float turnSpeed = 80f;
        [SerializeField, Range(10f, 300f), Tooltip("Not drawn farther away than this, m.")]
        private float seenFrom = 110f;
        [SerializeField, Range(1f, 50f), Tooltip("They grow to their full size over this distance, so none pops up, m.")]
        private float growsOver = 15f;
        [SerializeField, Range(0.05f, 1f), Tooltip("A taken coin flies up and shrinks for this long, seconds.")]
        private float flightTime = 0.25f;
        [SerializeField, Range(0f, 2f), Tooltip("How far it flies up, m.")]
        private float flightHeight = 0.7f;
        [SerializeField, Tooltip("Costs a pass per shadow cascade.")]
        private bool castsShadow;

        [Header("Coming back in the morning")]
        [SerializeField, Range(1f, 100f), Tooltip("Never while the orangutan is closer than this, m.")]
        private float returnsBeyond = 25f;

        public int Worth => worth;
        public float Reach => reach;
        public float CartReach => cartReach;
        public float StreakTime => streakTime;
        public float TurnSpeed => turnSpeed;
        public float SeenFrom => seenFrom;
        public float GrowsOver => growsOver;
        public float FlightTime => flightTime;
        public float FlightHeight => flightHeight;
        public bool CastsShadow => castsShadow;
        public float ReturnsBeyond => returnsBeyond;
    }
}
