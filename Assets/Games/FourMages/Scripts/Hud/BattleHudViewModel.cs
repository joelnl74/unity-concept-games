using System;

namespace ConceptGames.FourMages
{
    /// <summary>Exactly what is on screen during a fight. Equal view models look the same, so the second is not drawn.</summary>
    public readonly struct BattleHudViewModel : IEquatable<BattleHudViewModel>
    {
        public BattleHudViewModel(
            BattlePhase phase, int wave, int enemiesLeft, in PartyViewModel party, in RunesViewModel runes, int comboNumber)
        {
            Phase = phase;
            Wave = wave;
            EnemiesLeft = enemiesLeft;
            Party = party;
            Runes = runes;
            ComboNumber = comboNumber;
        }

        public BattlePhase Phase { get; }
        public int Wave { get; }
        public int EnemiesLeft { get; }
        public PartyViewModel Party { get; }
        public RunesViewModel Runes { get; }

        /// <summary>Goes up with every party combo, so the view knows that there is a new one to announce.</summary>
        public int ComboNumber { get; }

        public bool Equals(BattleHudViewModel other)
        {
            return Phase == other.Phase && Wave == other.Wave && EnemiesLeft == other.EnemiesLeft &&
                Party.Equals(other.Party) && Runes.Equals(other.Runes) && ComboNumber == other.ComboNumber;
        }

        public override bool Equals(object obj) => obj is BattleHudViewModel other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Phase, Wave, EnemiesLeft, Party, Runes, ComboNumber);
    }
}
