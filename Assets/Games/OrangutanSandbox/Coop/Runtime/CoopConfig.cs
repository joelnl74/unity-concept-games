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
        private int protocol = 5;
        [SerializeField, Range(10, 60), Tooltip("Network ticks per second. The same in both windows")]
        private int tickRate = 30;

        [Header("When the other window falls silent")]
        [SerializeField, Range(0.2f, 1f), Tooltip("Seconds between two signs of life")]
        private float signInterval = 0.5f;
        [SerializeField, Range(1f, 5f), Tooltip("Seconds of silence after which the player is told that the other one does not answer")]
        private float lateAfter = 2.5f;
        [SerializeField, Range(4f, 30f), Tooltip("Seconds of silence after which the other one counts as gone while both are in the town. Below 5 a stutter or a dragged window is enough")]
        private float goneAfter = 8f;
        [SerializeField, Range(20f, 180f), Tooltip("The same while one of them is loading, when a slow computer cannot answer for a long time")]
        private float loadingLimit = 60f;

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

        [Header("Shared things")]
        [SerializeField, Range(5, 60), Tooltip("Reports per second of a thrown or falling prop. At rest nothing is sent")]
        private int itemRate = 20;
        [SerializeField, Range(4, 30), Tooltip("Reports per second of a townsperson who moves or looks around. One who does nothing is not sent")]
        private int peopleRate = 12;
        [SerializeField, Range(2, 30), Tooltip("Reports per second of what the guest's camera shows, while it moves. The host needs it to send people home unseen")]
        private int viewRate = 10;
        [SerializeField, Range(0f, 1f), Tooltip("Seconds over which the difference is taken away when the other window takes over the cart or a prop")]
        private float handoverTime = 0.35f;
        [SerializeField, Min(0f), Tooltip("Metres. Further apart than this at that moment, it jumps instead")]
        private float handoverLimit = 5f;
        [SerializeField, Range(0.5f, 5f), Tooltip("Metres from this player, their cart or a prop they set moving, within which a prop that starts to move is taken to be their doing")]
        private float causeRadius = 2f;
        [SerializeField, Range(0.2f, 3f), Tooltip("Seconds until a prop that moved in one window only is put right again")]
        private float strayTime = 0.8f;
        [SerializeField, Range(1f, 60f), Tooltip("Seconds between two reports of where the flying gulls are")]
        private float gullInterval = 3f;
        [SerializeField, Range(1f, 60f), Tooltip("Seconds between two reports of the clock that waves, clouds and boats go by. A window that stood still shows them wrong for so long")]
        private float clockInterval = 2f;
        [SerializeField, Range(0f, 1f), Tooltip("Seconds the host waits for the guest to come into reach of something they want to collect. The guest is shown a moment late")]
        private float collectPatience = 0.5f;

        [Header("Texts about who is there")]
        [SerializeField, Tooltip("Seconds these texts stay")]
        private float newsTime = 5f;
        [SerializeField, Tooltip("{0} player")]
        private string joiningText = "Player {0} is coming.";
        [SerializeField, Tooltip("Somebody came later. {0} player")]
        private string hereText = "Player {0} is here.";
        [SerializeField, Tooltip("{0} player")]
        private string lateText = "No news from Player {0}. Waiting for them…";
        [SerializeField, Tooltip("After the silence. {0} player")]
        private string backText = "Player {0} is back.";
        [SerializeField, Tooltip("Told to the host when the guest left by the menu. {0} player")]
        private string leftText = "Player {0} left. You can play on; they can join again.";
        [SerializeField, Tooltip("Told to the host when the guest's game crashed or the network broke. {0} player")]
        private string lostText = "The connection to Player {0} broke. You can play on; they can join again.";
        [SerializeField, Tooltip("Told to the guest when the host closed the game. {0} player")]
        private string hostLeftText = "Player {0} closed the shared game. You play on alone from here.";
        [SerializeField, Tooltip("Told to the guest when the host's game crashed or the network broke. {0} player")]
        private string hostLostText = "The connection to Player {0} broke. You play on alone from here.";

        [Header("Texts")]
        [SerializeField, Tooltip("{0} player, {1} holds, {2} seconds")]
        private string stuntText = "Player {0}: {1} holds in {2:0.0} s";
        [SerializeField, Tooltip("Added when they landed beside the other player. {0} the one who drove")]
        private string caughtText = ", caught by Player {0}";
        [SerializeField, Tooltip("Dropped from a hold into the seat beside the other player, without a stunt. {0} player")]
        private string droppedInText = "Player {0} dropped in.";
        [SerializeField, Tooltip("The cart was called. {0} player")]
        private string cartCalledText = "Player {0} called the cart.";
        [SerializeField, Tooltip("Why the cart does not come. {0} the player who sits in it")]
        private string cartInUseText = "Player {0} is in the cart.";
        [SerializeField, Tooltip("Both picked it up at the same moment. {0} the player who has it")]
        private string itemLostText = "Player {0} was faster.";

        public int MaxPlayers => maxPlayers;
        public int Protocol => protocol;
        public uint TickRate => (uint)tickRate;
        public float SignInterval => signInterval;
        public float LateAfter => lateAfter;
        public float GoneAfter => goneAfter;
        public float LoadingLimit => loadingLimit;
        public float SendInterval => 1f / sendRate;
        public float RestInterval => 1f / restRate;
        public float InterpolationDelay => interpolationDelayMs * 0.001f;
        public float MaxExtrapolation => maxExtrapolationMs * 0.001f;
        public float JumpDistance => jumpDistance;
        public float PersonalSpace => personalSpace;
        public float ApproachRate => approachRate;
        public float GiveWayRate => giveWayRate;
        public float PartnerLead => partnerLeadMs * 0.001f;
        public float ItemInterval => 1f / itemRate;
        public float PeopleInterval => 1f / peopleRate;
        public float ViewInterval => 1f / viewRate;
        public float HandoverTime => handoverTime;
        public float HandoverLimit => handoverLimit;
        public float CauseRadius => causeRadius;
        public float StrayTime => strayTime;
        public float GullInterval => gullInterval;
        public float ClockInterval => clockInterval;
        public float CollectPatience => collectPatience;
        public float NewsTime => newsTime;
        public string JoiningText => joiningText;
        public string HereText => hereText;
        public string LateText => lateText;
        public string BackText => backText;
        public string LeftText => leftText;
        public string LostText => lostText;
        public string HostLeftText => hostLeftText;
        public string HostLostText => hostLostText;
        public string StuntText => stuntText;
        public string CaughtText => caughtText;
        public string DroppedInText => droppedInText;
        public string CartCalledText => cartCalledText;
        public string CartInUseText => cartInUseText;
        public string ItemLostText => itemLostText;
    }
}
