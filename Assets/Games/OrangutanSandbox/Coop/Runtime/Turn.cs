namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// How two windows agree on who moves something without waiting for each other. Each change of hands adds one to a number. Whoever
    /// wants it adds one and goes ahead; a report with an older number is old news, and when both added one at the same moment the
    /// host wins. So every number has exactly one owner. The number is a byte and starts over.
    /// </summary>
    public static class Turn
    {
        /// <summary>Above 0: a is newer than b.</summary>
        public static int Compare(byte a, byte b) => (sbyte)(byte)(a - b);

        /// <summary>Whether a report of the other window counts. "Mine": this window moves the thing now.</summary>
        public static bool IsAccepted(bool isHost, bool isMine, byte theirs, byte own)
        {
            int newer = Compare(theirs, own);
            return newer > 0 || (newer == 0 && !(isHost && isMine));
        }
    }
}
