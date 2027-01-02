using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The room you are in, as it is on screen.</summary>
    public readonly struct LevelViewModel : IEquatable<LevelViewModel>
    {
        public LevelViewModel(string title, int waves, int exits, int bossPercent, bool showsControls = false, bool isStairOpen = false,
            bool isInDanger = false, StairGathering stair = null)
        {
            Title = title;
            Waves = waves;
            Exits = exits;
            BossPercent = bossPercent;
            ShowsControls = showsControls;
            IsStairOpen = isStairOpen;
            IsInDanger = isInDanger;
            bool isGathering = stair != null && stair.IsWaiting;
            AtStair = isGathering ? stair.Here : 0;
            People = isGathering ? stair.People : 0;
            SecondsToGather = isGathering ? Mathf.CeilToInt(stair.SecondsLeft) : 0;
        }

        public string Title { get; }
        public int Waves { get; }
        public int Exits { get; }

        /// <summary>What the boss has left. 0 when there is none.</summary>
        public int BossPercent { get; }

        /// <summary>At the start of a dungeon floor.</summary>
        public bool ShowsControls { get; }
        public bool IsStairOpen { get; }

        /// <summary>You stand in a red area.</summary>
        public bool IsInDanger { get; }

        /// <summary>Players who wait at the stairs for the others. 0 when nobody waits.</summary>
        public int AtStair { get; }
        public int People { get; }
        public int SecondsToGather { get; }

        public bool Equals(LevelViewModel other)
        {
            return Title == other.Title && Waves == other.Waves && Exits == other.Exits && BossPercent == other.BossPercent &&
                ShowsControls == other.ShowsControls && IsStairOpen == other.IsStairOpen &&
                IsInDanger == other.IsInDanger && AtStair == other.AtStair && People == other.People && SecondsToGather == other.SecondsToGather;
        }

        public override bool Equals(object obj) => obj is LevelViewModel other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Title, Waves, Exits, BossPercent, ShowsControls, IsStairOpen, IsInDanger);
    }
}
