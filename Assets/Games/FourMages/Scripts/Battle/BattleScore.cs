namespace ConceptGames.FourMages
{
    /// <summary>
    /// The counts that tell whether the hook works: how often two mages finish a spell together,
    /// and how often the chance is missed or taken by an AI mage.
    /// </summary>
    public sealed class BattleScore
    {
        private readonly int[] finished;
        private readonly int[] setUp;
        private readonly int[] alone;
        private readonly int[] casts;
        private readonly int[] miscasts;

        public BattleScore(int partySize)
        {
            finished = new int[partySize];
            setUp = new int[partySize];
            alone = new int[partySize];
            casts = new int[partySize];
            miscasts = new int[partySize];
        }

        /// <summary>The player finished a friend's mark.</summary>
        public int FinishedByPlayer { get; private set; }

        /// <summary>A friend finished the player's mark.</summary>
        public int SetUpByPlayer { get; private set; }

        /// <summary>Two AI mages did it between them, so the player could not.</summary>
        public int BetweenAiMages { get; private set; }

        /// <summary>A mage finished its own mark, at normal strength.</summary>
        public int Alone { get; private set; }

        /// <summary>Marks of AI mages that ran out before anybody used them.</summary>
        public int MissedMarks { get; private set; }

        public int PlayerCasts { get; private set; }
        public int PlayerMiscasts { get; private set; }
        public int Kills { get; private set; }
        public float FightSeconds { get; private set; }

        /// <summary>The most marks of friends that went into one combo.</summary>
        public int MostMarks { get; private set; }

        /// <summary>Big spells of the whole party.</summary>
        public int TeamUps { get; private set; }

        public int PartyCombos => FinishedByPlayer + SetUpByPlayer + BetweenAiMages;

        /// <summary>Marks of friends that this one finished.</summary>
        public int FinishedBy(int slot) => finished[slot];

        /// <summary>Marks of this one that friends finished.</summary>
        public int SetUpBy(int slot) => setUp[slot];

        public int AloneBy(int slot) => alone[slot];

        public int CastsBy(int slot) => casts[slot];

        public int MiscastsBy(int slot) => miscasts[slot];

        public void CountCombo(Mage setter, Mage finisher, int marks)
        {
            MostMarks = System.Math.Max(MostMarks, marks);
            if (setter == finisher)
            {
                Alone++;
                alone[finisher.Slot]++;
                return;
            }
            finished[finisher.Slot]++;
            setUp[setter.Slot]++;
            if (finisher.IsHuman)
            {
                FinishedByPlayer++;
            }
            else if (setter.IsHuman)
            {
                SetUpByPlayer++;
            }
            else
            {
                BetweenAiMages++;
            }
        }

        public void CountCast(int slot, bool isMiscast)
        {
            if (isMiscast)
            {
                PlayerMiscasts++;
                miscasts[slot]++;
                return;
            }
            PlayerCasts++;
            casts[slot]++;
        }

        public void CountMissedMark() => MissedMarks++;

        public void CountKill() => Kills++;

        public void CountTeamUp() => TeamUps++;

        public void AddFightTime(float seconds) => FightSeconds += seconds;
    }
}
