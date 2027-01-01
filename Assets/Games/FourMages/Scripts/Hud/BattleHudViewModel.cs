using System;

namespace ConceptGames.FourMages
{
    /// <summary>Exactly what is on screen during a fight. Equal view models look the same, so the second is not drawn.</summary>
    public readonly struct BattleHudViewModel : IEquatable<BattleHudViewModel>
    {
        public BattleHudViewModel(
            BattlePhase phase, in LevelViewModel level, int wave, int enemiesLeft, in PartyViewModel party, in RunesViewModel runes, int comboNumber,
            in BoonsViewModel boons = default, in WeaponsViewModel weapons = default, in TeamUpViewModel teamUp = default)
        {
            Phase = phase;
            Level = level;
            Wave = wave;
            EnemiesLeft = enemiesLeft;
            Party = party;
            Runes = runes;
            ComboNumber = comboNumber;
            Boons = boons;
            Weapons = weapons;
            TeamUp = teamUp;
        }

        public BattlePhase Phase { get; }
        public LevelViewModel Level { get; }
        public int Wave { get; }
        public int EnemiesLeft { get; }
        public PartyViewModel Party { get; }
        public RunesViewModel Runes { get; }
        public BoonsViewModel Boons { get; }

        /// <summary>Instead of the runes when you are a warrior.</summary>
        public WeaponsViewModel Weapons { get; }

        public TeamUpViewModel TeamUp { get; }

        /// <summary>Goes up with every party combo, so the view knows that there is a new one to announce.</summary>
        public int ComboNumber { get; }

        public bool Equals(BattleHudViewModel other)
        {
            return Phase == other.Phase && Level.Equals(other.Level) && Wave == other.Wave && EnemiesLeft == other.EnemiesLeft &&
                Party.Equals(other.Party) && Runes.Equals(other.Runes) && ComboNumber == other.ComboNumber && Boons.Equals(other.Boons) &&
                Weapons.Equals(other.Weapons) && TeamUp.Equals(other.TeamUp);
        }

        public override bool Equals(object obj) => obj is BattleHudViewModel other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Phase, Level, Wave, EnemiesLeft, Party, HashCode.Combine(Runes, Weapons, TeamUp), ComboNumber, Boons);
    }
}
