namespace ConceptGames.FourMages
{
    /// <summary>One player at this computer and nobody far away: every offered command is a step.</summary>
    public sealed class SoloSteps : IBattleSteps
    {
        private readonly MageCommand[] commands = new MageCommand[Battle.PartySize];
        private readonly int ownSlot;
        private bool hasCommand;

        public SoloSteps(int ownSlot) => this.ownSlot = ownSlot;

        public void Offer(in MageCommand own)
        {
            commands[ownSlot] = own;
            hasCommand = true;
        }

        public bool TryStep(BattleRunner runner)
        {
            if (!hasCommand)
            {
                return false;
            }
            hasCommand = false;
            runner.Step(commands, 1 << ownSlot);
            return true;
        }
    }
}
