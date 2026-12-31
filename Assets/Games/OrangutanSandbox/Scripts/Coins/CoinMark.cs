namespace OrangutanSandbox
{
    /// <summary>A loose coin was taken or came back, and the save does not know it yet.</summary>
    public readonly struct CoinMark
    {
        public CoinMark(string trail, int coin, bool isTaken)
        {
            Trail = trail;
            Coin = coin;
            IsTaken = isTaken;
        }

        public string Trail { get; }
        /// <summary>Counts within its trail, from 0.</summary>
        public int Coin { get; }
        public bool IsTaken { get; }
    }
}
