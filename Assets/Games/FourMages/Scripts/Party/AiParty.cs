namespace ConceptGames.FourMages
{
    /// <summary>The AI mages of a fight: one brain for every slot without a player, and what each opens with in this wave.</summary>
    public sealed class AiParty
    {
        private readonly AiMageConfig config;
        private readonly AiMage[] brains = new AiMage[Battle.PartySize];
        private readonly WarriorHelp help;
        private int preparedWave = -1;

        public AiParty(AiMageConfig config, Battle battle, int seed)
        {
            this.config = config;
            help = new WarriorHelp(config.ToSettings());
            foreach (Mage mage in battle.Mages)
            {
                if (!mage.IsHuman)
                {
                    brains[mage.Slot] = new AiMage(config.ToSettings(), mage, default, help, seed + mage.Slot);
                }
            }
        }

        /// <summary>Fills in the commands of the AI mages and leaves those of the players alone.</summary>
        public void Think(Battle battle, MageCommand[] commands, float deltaSeconds)
        {
            help.Tick(deltaSeconds);
            if (battle.WavesBegun != preparedWave)
            {
                Prepare(battle.WavesBegun);
            }
            for (int i = 0; i < brains.Length; i++)
            {
                if (brains[i] != null)
                {
                    commands[i] = brains[i].Think(battle, deltaSeconds);
                }
            }
        }

        private void Prepare(int waveNumber)
        {
            preparedWave = waveNumber;
            int aiIndex = 0;
            foreach (AiMage brain in brains)
            {
                if (brain != null)
                {
                    brain.Favourite = config.FavouriteOf(aiIndex, waveNumber);
                    aiIndex++;
                }
            }
        }
    }
}
