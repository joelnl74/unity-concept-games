using System;

namespace ConceptGames.FourMages
{
    /// <summary>The room you are in, as it is on screen.</summary>
    public readonly struct LevelViewModel : IEquatable<LevelViewModel>
    {
        public LevelViewModel(string title, int waves, int exits, int bossPercent, bool showsControls = false, bool isStairOpen = false)
        {
            Title = title;
            Waves = waves;
            Exits = exits;
            BossPercent = bossPercent;
            ShowsControls = showsControls;
            IsStairOpen = isStairOpen;
        }

        public string Title { get; }
        public int Waves { get; }
        public int Exits { get; }

        /// <summary>What the boss has left. 0 when there is none.</summary>
        public int BossPercent { get; }

        /// <summary>At the start of a dungeon floor.</summary>
        public bool ShowsControls { get; }
        public bool IsStairOpen { get; }

        public bool Equals(LevelViewModel other)
        {
            return Title == other.Title && Waves == other.Waves && Exits == other.Exits && BossPercent == other.BossPercent &&
                ShowsControls == other.ShowsControls && IsStairOpen == other.IsStairOpen;
        }

        public override bool Equals(object obj) => obj is LevelViewModel other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Title, Waves, Exits, BossPercent, ShowsControls, IsStairOpen);
    }
}
