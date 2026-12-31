using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Coins and lost things that lie about in the town.</summary>
    public partial class SandboxGame
    {
        [Header("Coins to find")]
        [OptionalReference("The comparison scene has no coins.")]
        [SerializeField] LooseCoins looseCoins;
        [OptionalReference("The comparison scene has nothing to find.")]
        [SerializeField] LostAndFound lostAndFound;

        public LooseCoins LooseCoins => looseCoins;
        /// <summary>For "found x of y": LostAndFound.Found and LostAndFound.Total.</summary>
        public LostAndFound LostAndFound => lostAndFound;
    }
}
