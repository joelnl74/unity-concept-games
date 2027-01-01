using System;

namespace ConceptGames.FourMages
{
    /// <summary>Between the fight and the screen: draws only what changed, and passes on the wish to play again.</summary>
    public sealed class BattleHudPresenter : IDisposable
    {
        private readonly Battle battle;
        private readonly IBattleHudView view;
        private readonly int ownSlot;
        private BattleHudViewModel shown;

        public BattleHudPresenter(Battle battle, IBattleHudView view, int ownSlot)
        {
            this.battle = battle;
            this.view = view;
            this.ownSlot = ownSlot;
            battle.Changed += OnBattleChanged;
            view.RestartRequested += OnRestartRequested;
            shown = BattleHudViewModelMapper.Map(battle, ownSlot);
            view.Render(shown);
        }

        public event Action RestartRequested;

        public void Dispose()
        {
            battle.Changed -= OnBattleChanged;
            view.RestartRequested -= OnRestartRequested;
        }

        private void OnBattleChanged()
        {
            BattleHudViewModel next = BattleHudViewModelMapper.Map(battle, ownSlot);
            if (next.Equals(shown))
            {
                return;
            }
            bool hasNewCombo = next.ComboNumber != shown.ComboNumber;
            bool isNowOver = battle.IsOver && next.Phase != shown.Phase;
            shown = next;
            view.Render(next);
            if (hasNewCombo)
            {
                view.Announce(BattleHudViewModelMapper.MapCombo(battle.LatestPartyCombo));
            }
            if (isNowOver)
            {
                view.ShowResults(battle.Phase == BattlePhase.Won, BattleHudViewModelMapper.MapResults(battle.Score));
            }
        }

        private void OnRestartRequested() => RestartRequested?.Invoke();
    }
}
