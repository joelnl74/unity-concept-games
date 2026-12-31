namespace OrangutanSandbox
{
    /// <summary>What <see cref="InputRebinds"/> says to a control the player picked.</summary>
    public enum RebindAnswer
    {
        /// <summary>Nobody has it.</summary>
        Free,

        /// <summary>It does this already.</summary>
        Same,

        /// <summary>Something else has it, and the two can trade.</summary>
        Taken,

        /// <summary>Something else has it, nothing to give in return, and it would be left without any.</summary>
        OnlyOne,

        /// <summary>Something else has it and cannot have the old one, because a third action needs that at the same time.</summary>
        Crossed,

        /// <summary>It opens the menu or the debug panel.</summary>
        Reserved
    }
}
