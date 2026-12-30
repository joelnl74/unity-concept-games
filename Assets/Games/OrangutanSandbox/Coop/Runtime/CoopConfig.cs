using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>Rates, delays and limits for two players in one town. Read only while playing.</summary>
    [CreateAssetMenu(menuName = "Orangutan/Coop Config")]
    public sealed class CoopConfig : ScriptableObject
    {
        [Header("Session")]
        [SerializeField, Range(2, 2), Tooltip("Players in one session, the host included. The town has two start places")]
        private int maxPlayers = 2;
        [SerializeField, Min(1), Tooltip("Raise this when windows of an older build can no longer play along. A different number is refused with a message")]
        private int protocol = 1;
        [SerializeField, Range(10, 60), Tooltip("Network ticks per second. The same in both windows")]
        private int tickRate = 30;

        [Header("What a player sends")]
        [SerializeField, Range(5, 60), Tooltip("Snapshots per second while anything changes")]
        private int sendRate = 30;
        [SerializeField, Range(1, 30), Tooltip("Snapshots per second while the orangutan stands still")]
        private int restRate = 5;

        [Header("How the other one is shown")]
        [SerializeField, Range(0f, 400f), Tooltip("Milliseconds the other player is shown behind the newest snapshot. Three snapshots cover one that got lost")]
        private int interpolationDelayMs = 100;
        [SerializeField, Range(0f, 500f), Tooltip("Milliseconds the other player keeps moving on when snapshots stay away")]
        private int maxExtrapolationMs = 150;
        [SerializeField, Min(0.5f), Tooltip("Metres between two snapshots, on top of what the speed explains, from which it is a jump to another place and not a movement")]
        private float jumpDistance = 2.5f;

        [Header("Room between the two")]
        [SerializeField, Range(0.4f, 1.5f), Tooltip("Metres between the middles of the two when they stand against each other. Their arms need more room than their capsules")]
        private float personalSpace = 0.78f;
        [SerializeField, Range(1f, 10f), Tooltip("How late they slow down: allowed speed towards each other per metre left, 1/s. Above 5 they start to bounce on a slow connection")]
        private float approachRate = 4f;
        [SerializeField, Range(0f, 10f), Tooltip("How quickly they give way when too close, metres per second for each metre, 1/s")]
        private float giveWayRate = 3f;
        [SerializeField, Range(0f, 300f), Tooltip("Milliseconds the other one is assumed to be further than shown. About the interpolation delay")]
        private int partnerLeadMs = 120;

        [Header("Who may touch shared things")]
        [SerializeField, Tooltip("The host drives, the guest sees the cart move. Both seats follow in N02")]
        private bool canHostDrive = true;
        [SerializeField, Tooltip("Off until carried things are shared: the other player would not see them")]
        private bool canCarry;

        public int MaxPlayers => maxPlayers;
        public int Protocol => protocol;
        public uint TickRate => (uint)tickRate;
        public float SendInterval => 1f / sendRate;
        public float RestInterval => 1f / restRate;
        public float InterpolationDelay => interpolationDelayMs * 0.001f;
        public float MaxExtrapolation => maxExtrapolationMs * 0.001f;
        public float JumpDistance => jumpDistance;
        public float PersonalSpace => personalSpace;
        public float ApproachRate => approachRate;
        public float GiveWayRate => giveWayRate;
        public float PartnerLead => partnerLeadMs * 0.001f;
        public bool CanHostDrive => canHostDrive;
        public bool CanCarry => canCarry;
    }
}
