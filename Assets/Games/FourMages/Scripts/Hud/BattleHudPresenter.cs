using System;

namespace ConceptGames.FourMages
{
    /// <summary>Between the fight and the screen: draws only what changed, and passes on the wish to play again.</summary>
    public sealed class BattleHudPresenter : IDisposable
    {
        private readonly Battle battle;
        private readonly IBattleHudView view;
        private readonly int ownSlot;
        private readonly FoundSpells found;
        private BattleHudViewModel shown;

        /// <summary>As far as the player was told.</summary>
        private int closedElements;

        public BattleHudPresenter(Battle battle, IBattleHudView view, int ownSlot, FoundSpells found = null)
        {
            this.battle = battle;
            this.view = view;
            this.ownSlot = ownSlot;
            this.found = found ?? new FoundSpells(false);
            battle.Changed += OnBattleChanged;
            view.RestartRequested += OnRestartRequested;
            shown = BattleHudViewModelMapper.Map(battle, ownSlot);
            closedElements = shown.Runes.ClosedCount;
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
            bool isNewSpell = TryFindNewSpell(out SpellKind made);
            Refresh(!isNewSpell);
            if (isNewSpell)
            {
                view.AnnounceFound(made, found.Count);
            }
            TryAnnounceElement();
        }

        /// <param name="announces">False: something rarer than a combo takes that place on the screen.</param>
        private void Refresh(bool announces)
        {
            BattleHudViewModel next = BattleHudViewModelMapper.Map(battle, ownSlot);
            if (next.Equals(shown))
            {
                return;
            }
            bool hasNewCombo = next.ComboNumber != shown.ComboNumber;
            bool hasNewTeamUp = next.TeamUp.CastCount != shown.TeamUp.CastCount;
            bool isNowOver = battle.IsOver && next.Phase != shown.Phase;
            shown = next;
            view.Render(next);
            // What the other mages do between them is not for you to read in the middle of a fight
            BattleEvent combo = battle.LatestPartyCombo;
            if (announces && hasNewTeamUp)
            {
                view.AnnounceTeamUp(battle.LatestTeamUp);
            }
            else if (announces && hasNewCombo && (combo.Slot == ownSlot || combo.SetterSlot == ownSlot))
            {
                view.Announce(BattleHudViewModelMapper.MapCombo(combo));
            }
            if (isNowOver)
            {
                view.ShowResults(battle.Phase == BattlePhase.Won, BattleHudViewModelMapper.MapResults(battle.Score, ownSlot));
            }
        }

        /// <summary>It says which key to press, so it waits while that key chooses an upgrade.</summary>
        private void TryAnnounceElement()
        {
            int closed = shown.Runes.ClosedCount;
            if (closed >= closedElements)
            {
                closedElements = closed;
                return;
            }
            if (shown.Boons.IsOpen || view.IsAnnouncing)
            {
                return;
            }
            // Two fights won at once open two: one after the other
            closedElements--;
            view.AnnounceElement((Element)(FloorRun.ElementCount - closedElements - 1));
        }

        /// <summary>What you cast, what the floor made of it, and what came out of a mark that you finished.</summary>
        private bool TryFindNewSpell(out SpellKind made)
        {
            bool isNew = false;
            made = default;
            for (int i = 0; i < battle.Events.Count; i++)
            {
                BattleEvent happened = battle.Events[i];
                bool isMade = happened.Kind == BattleEventKind.Reaction || happened.Kind == BattleEventKind.Cast ||
                    happened.Kind == BattleEventKind.Combo;
                if (isMade && happened.Slot == ownSlot && found.TryAdd(happened.Spell))
                {
                    isNew = true;
                    made = happened.Spell;
                }
            }
            return isNew;
        }

        private void OnRestartRequested() => RestartRequested?.Invoke();
    }
}
