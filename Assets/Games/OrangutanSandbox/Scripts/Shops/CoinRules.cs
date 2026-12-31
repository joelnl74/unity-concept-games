using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>How the orangutan comes by coins, besides selling things.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Coin Rules", fileName = "CoinRules")]
    public sealed class CoinRules : ScriptableObject
    {
        [SerializeField, Min(0), Tooltip("For landing the cart stunt.")]
        private int stunt = 30;
        [SerializeField, Min(0), Tooltip("For finishing the job.")]
        private int job = 40;
        [SerializeField, Min(0), Tooltip("For giving somebody their belonging back.")]
        private int givingBack = 4;
        [SerializeField, Min(0f), Tooltip("The same person thanks with coins only once in this time, seconds. Otherwise taking and giving back would be a mint.")]
        private float givingBackPause = 120f;
        [SerializeField, Tooltip("In the event log. {0} is the number of coins.")]
        private string stuntText = "+{0} coins for the stunt";
        [SerializeField, Tooltip("In the event log. {0} is the number of coins.")]
        private string jobText = "+{0} coins for the job";
        [SerializeField, Tooltip("In the event log. {0} is the number of coins.")]
        private string givingBackText = "+{0} coins as a thank you";

        [SerializeField, Tooltip("In the event log, when the other player was faster at the counter. {0} is the number of coins.")]
        private string refundText = "You get your {0} coins back.";

        [SerializeField, Tooltip("When the disk failed after something was bought or found. It is tried again by itself.")]
        private string notSavedText = "Your progress cannot be saved right now. Trying again.";

        [Header("Lost things")]
        [SerializeField, Min(0), Tooltip("For finding one on the ground, out of the way.")]
        private int findHidden = 10;
        [SerializeField, Min(0), Tooltip("For one that needs a climb.")]
        private int findClimb = 15;
        [SerializeField, Min(0), Tooltip("For one high up, or at the end of a longer way.")]
        private int findHighUp = 25;

        [Header("Cans into a bin")]
        [SerializeField, Min(0), Tooltip("Deposit for an empty can.")]
        private int deposit = 1;
        [SerializeField, Min(0f), Tooltip("The same can pays only once in this time, seconds.")]
        private float depositPause = 120f;
        [SerializeField, Tooltip("Shown once in a game, when the first can is empty.")]
        private string depositHint = "Empty! There is a deposit on it: put it into any bin.";

        [Header("Into the hole of the golf course")]
        [SerializeField, Min(0)] private int hole = 5;
        [SerializeField, Min(0f), Tooltip("Thrown from closer than this it does not count, m.")]
        private float holeDistance = 4f;
        [SerializeField, Min(0f), Tooltip("The same hole pays only once in this time, seconds.")]
        private float holePause = 120f;
        [SerializeField, Tooltip("In the event log. {0} is the number of coins.")]
        private string holeText = "+{0} coins for a hole in one";

        [SerializeField, Min(1f), Tooltip("What was thrown may roll for this long, seconds.")]
        private float throwTime = 10f;

        [Header("Beside the coins")]
        [SerializeField, Tooltip("Follows +30.")]
        private string stuntReason = "for the stunt";
        [SerializeField, Tooltip("Follows +40.")]
        private string jobReason = "for the job";
        [SerializeField, Tooltip("Follows +4.")]
        private string givingBackReason = "as a thank you";
        [SerializeField, Tooltip("Follows the coins that come back when the other player was faster.")]
        private string refundReason = "given back";
        [SerializeField, Tooltip("Follows +15.")]
        private string findReason = "for a lost thing";
        [SerializeField, Tooltip("Follows +3, when the other player touched the coins.")]
        private string friendReason = "found together";
        [SerializeField, Tooltip("Follows +1.")]
        private string depositReason = "deposit";
        [SerializeField, Tooltip("Follows +5.")]
        private string holeReason = "for a hole in one";

        public int Stunt => stunt;
        public int Job => job;
        public int GivingBack => givingBack;
        public float GivingBackPause => givingBackPause;
        public string StuntText => stuntText;
        public string JobText => jobText;
        public string GivingBackText => givingBackText;
        public string RefundText => refundText;
        public string NotSavedText => notSavedText;
        public string StuntReason => stuntReason;
        public string JobReason => jobReason;
        public string GivingBackReason => givingBackReason;
        public string RefundReason => refundReason;
        public string FindReason => findReason;
        public string FriendReason => friendReason;
        public string DepositReason => depositReason;
        public string HoleReason => holeReason;
        public int Deposit => deposit;
        public float DepositPause => depositPause;
        public string DepositHint => depositHint;
        public int Hole => hole;
        public float HoleDistance => holeDistance;
        public float HolePause => holePause;
        public string HoleText => holeText;
        public float ThrowTime => throwTime;

        public int ForFinding(PlaceEffort effort) => effort switch
        {
            PlaceEffort.HighUp => findHighUp,
            PlaceEffort.Climb => findClimb,
            _ => findHidden
        };
    }
}
