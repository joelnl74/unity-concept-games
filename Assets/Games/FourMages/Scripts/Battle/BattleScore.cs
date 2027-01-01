namespace ConceptGames.FourMages
{
    /// <summary>
    /// The counts that tell whether the hook works: how often two mages finish a spell together,
    /// and how often the chance is missed or taken by an AI mage.
    /// </summary>
    public sealed class BattleScore
    {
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

        public void CountCombo(Mage setter, Mage finisher, int marks)
        {
            MostMarks = System.Math.Max(MostMarks, marks);
            if (setter == finisher)
            {
                Alone++;
            }
            else if (finisher.IsHuman)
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

        public void CountCast(bool isMiscast)
        {
            if (isMiscast)
            {
                PlayerMiscasts++;
                return;
            }
            PlayerCasts++;
        }

        public void CountMissedMark() => MissedMarks++;

        public void CountKill() => Kills++;

        public void CountTeamUp() => TeamUps++;

        public void AddFightTime(float seconds) => FightSeconds += seconds;
    }
}
