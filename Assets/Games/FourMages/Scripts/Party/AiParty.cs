namespace ConceptGames.FourMages
{
    /// <summary>
    /// The AI mages of a fight, and what each opens with in this wave. Every slot has a brain, which rests as long
    /// as a player has the slot: players can come and go during a run.
    /// </summary>
    public sealed class AiParty
    {
        private readonly AiMageConfig config;
        private readonly AiMage[] brains = new AiMage[Battle.PartySize];
        private readonly WarriorHelp help;
        private int preparedWave = -1;
        private int preparedPeople;

        public AiParty(AiMageConfig config, Battle battle, int seed)
        {
            this.config = config;
            help = new WarriorHelp(config.ToSettings());
            foreach (Mage mage in battle.Mages)
            {
                brains[mage.Slot] = new AiMage(config.ToSettings(), mage, default, help, seed + mage.Slot);
            }
        }

        /// <summary>Fills in the commands of the AI mages and leaves those of the players alone.</summary>
        public void Think(Battle battle, MageCommand[] commands, float deltaSeconds)
        {
            help.Tick(deltaSeconds);
            int people = PeopleIn(battle);
            if (battle.WavesBegun != preparedWave || people != preparedPeople)
            {
                preparedPeople = people;
                Prepare(battle);
            }
            for (int i = 0; i < brains.Length; i++)
            {
                if (!battle.Mages[i].IsHuman)
                {
                    commands[i] = brains[i].Think(battle, deltaSeconds);
                }
            }
        }

        private static int PeopleIn(Battle battle)
        {
            int people = 0;
            foreach (Mage mage in battle.Mages)
            {
                people |= mage.IsHuman ? 1 << mage.Slot : 0;
            }
            return people;
        }

        private void Prepare(Battle battle)
        {
            preparedWave = battle.WavesBegun;
            int aiIndex = 0;
            foreach (Mage mage in battle.Mages)
            {
                if (!mage.IsHuman)
                {
                    brains[mage.Slot].Favourite = config.FavouriteOf(aiIndex, preparedWave);
                    aiIndex++;
                }
            }
        }
    }
}
