namespace OrangutanSandbox
{
    /// <summary>Where the day clock gets its seconds from, and who may set it. Alone: game time. Together: the host.</summary>
    public interface IDayTimeSource
    {
        /// <summary>Seconds, the same for everyone who shares this source.</summary>
        double Now { get; }
        DayAnchor Anchor { get; }
        /// <summary>False for the guest of a shared game: only the host sets the clock.</summary>
        bool CanChange { get; }
        void Change(DayAnchor anchor);
    }
}
