namespace ConceptGames.FourMages.Online
{
    /// <summary>Replaces the commands of the person at this computer by those of a pilot.</summary>
    internal sealed class PilotedSteps : IBattleSteps
    {
        private readonly IBattleSteps steps;
        private readonly AutoPilot pilot;
        private readonly float stepSeconds;
        private Battle battle;

        public PilotedSteps(IBattleSteps steps, AutoPilot pilot, float stepSeconds)
        {
            this.steps = steps;
            this.pilot = pilot;
            this.stepSeconds = stepSeconds;
        }

        /// <summary>Where the fight is, for the log of a test.</summary>
        public string Report => battle == null ? string.Empty
            : $"floor {battle.RoomNumber + 1} {battle.Phase}, {battle.Crowd.SkeletonCount} skeletons, boss {battle.Crowd.FindBoss() >= 0}, team-ups {battle.Score.TeamUps}";

        public void Offer(in MageCommand own) => steps.Offer(battle == null ? own : pilot.Think(battle, stepSeconds));

        public bool TryStep(BattleRunner runner)
        {
            battle = runner.Battle;
            return steps.TryStep(runner);
        }
    }
}
