using System;

namespace OrangutanSandbox
{
    /// <summary>The coins of one trail that were taken, as they are saved: a bit for each, the first coin is the lowest.</summary>
    [Serializable]
    public sealed class TakenCoins
    {
        public const int MostInTrail = 31;

        public string trail;
        public int coins;
    }
}
