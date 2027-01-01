using System;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// A fight with its AI mages and a count of its steps. Two runners that begin with the same settings and seed,
    /// and take the same commands, stay the same. That is all that online play needs.
    /// </summary>
    public sealed class BattleRunner
    {
        private readonly BattleSettings settings;
        private readonly AiParty friends;
        private readonly MageCommand[] commands = new MageCommand[Battle.PartySize];
        private readonly float stepSeconds;

        public BattleRunner(BattleSettings settings, AiMageConfig aiConfig, int seed, float stepSeconds)
        {
            this.settings = settings;
            this.stepSeconds = stepSeconds;
            Battle = new Battle(settings, Array.Empty<int>(), seed);
            friends = new AiParty(aiConfig, Battle, seed);
        }

        public Battle Battle { get; }

        /// <summary>How many steps the fight has taken.</summary>
        public int StepCount { get; private set; }

        /// <param name="playerCommands">At the index of the slot. Those of AI mages are not looked at and not changed.</param>
        /// <param name="people">Bit 0 is slot 0. The computer plays the slots without a bit.</param>
        public void Step(MageCommand[] playerCommands, int people)
        {
            Battle.SetPeople(people);
            Array.Copy(playerCommands, commands, commands.Length);
            friends.Think(Battle, commands, stepSeconds);
            Battle.Tick(commands, stepSeconds);
            StepCount++;
        }

        /// <summary>Differs as soon as two fights that should be the same are not.</summary>
        public uint Checksum() => BattleChecksum.Of(Battle);

        /// <summary>Everything about the fight at this moment, for somebody who comes in later or got out of step.</summary>
        public byte[] Save() => BattleState.Save(settings, StepCount, Battle, friends);

        public void Load(byte[] state) => StepCount = BattleState.Load(state, settings, Battle, friends);
    }
}
