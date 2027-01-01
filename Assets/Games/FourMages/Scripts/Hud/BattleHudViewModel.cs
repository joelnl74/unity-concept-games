using System;

namespace ConceptGames.FourMages
{
    /// <summary>Exactly what is on screen during a fight. Equal view models look the same, so the second is not drawn.</summary>
    public readonly struct BattleHudViewModel : IEquatable<BattleHudViewModel>
    {
        public BattleHudViewModel(
            BattlePhase phase, in LevelViewModel level, int wave, int enemiesLeft, in PartyViewModel party, in RunesViewModel runes, int comboNumber,
            in BoonsViewModel boons = default)
        {
            Phase = phase;
            Level = level;
            Wave = wave;
            EnemiesLeft = enemiesLeft;
            Party = party;
            Runes = runes;
            ComboNumber = comboNumber;
            Boons = boons;
        }

        public BattlePhase Phase { get; }
        public LevelViewModel Level { get; }
        public int Wave { get; }
        public int EnemiesLeft { get; }
        public PartyViewModel Party { get; }
        public RunesViewModel Runes { get; }
        public BoonsViewModel Boons { get; }

        /// <summary>Goes up with every party combo, so the view knows that there is a new one to announce.</summary>
        public int ComboNumber { get; }

        public bool Equals(BattleHudViewModel other)
        {
            return Phase == other.Phase && Level.Equals(other.Level) && Wave == other.Wave && EnemiesLeft == other.EnemiesLeft &&
                Party.Equals(other.Party) && Runes.Equals(other.Runes) && ComboNumber == other.ComboNumber && Boons.Equals(other.Boons);
        }

        public override bool Equals(object obj) => obj is BattleHudViewModel other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Phase, Level, Wave, EnemiesLeft, Party, Runes, ComboNumber, Boons);
    }
}
