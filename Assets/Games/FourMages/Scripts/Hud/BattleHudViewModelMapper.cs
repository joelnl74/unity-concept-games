using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A fight in, what is on screen out.</summary>
    public static class BattleHudViewModelMapper
    {
        public static BattleHudViewModel Map(Battle battle, int ownSlot)
        {
            var party = new PartyViewModel(
                MapRow(battle.Mages[0]), MapRow(battle.Mages[1]), MapRow(battle.Mages[2]), MapRow(battle.Mages[3]));
            return new BattleHudViewModel(
                battle.Phase, battle.WaveNumber, battle.EnemiesLeft, party, MapRunes(battle, battle.Mages[ownSlot]),
                battle.PartyComboCount);
        }

        public static ComboViewModel MapCombo(in BattleEvent combo)
        {
            return new ComboViewModel(combo.Spell, combo.SetterSlot, combo.Slot, combo.Marks);
        }

        public static ResultsViewModel MapResults(BattleScore score)
        {
            return new ResultsViewModel(score, Mathf.RoundToInt(score.FightSeconds));
        }

        // Rounded up: a mage that still stands never shows an empty bar
        private static MageRowViewModel MapRow(Mage mage)
        {
            int health = mage.IsDown ? 0 : Mathf.CeilToInt(mage.HealthShare * 100f);
            return new MageRowViewModel(health, mage.IsDown, Mathf.CeilToInt(mage.RevivedShare * 100f), mage.Attuned);
        }

        private static RunesViewModel MapRunes(Battle battle, Mage mage)
        {
            if (!mage.TryGetSpell(out SpellRecipe spell))
            {
                return default;
            }
            bool isShared = battle.TryForesee(mage, out int enemyIndex, out SpellRecipe foreseen);
            int friend = isShared ? battle.Crowd.Enemies[enemyIndex].Mark.OwnerSlot : -1;
            return new RunesViewModel(mage, spell, foreseen, friend);
        }
    }
}
