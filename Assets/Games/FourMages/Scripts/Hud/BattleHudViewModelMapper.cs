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
                battle.Phase, battle.WaveNumber, battle.EnemiesLeft, party, MapRunes(battle.Mages[ownSlot]),
                battle.PartyComboCount);
        }

        public static ComboViewModel MapCombo(in BattleEvent combo)
        {
            return new ComboViewModel(combo.Spell, combo.SetterSlot, combo.Slot);
        }

        public static ResultsViewModel MapResults(BattleScore score)
        {
            return new ResultsViewModel(score, Mathf.RoundToInt(score.FightSeconds));
        }

        // Rounded up: a mage that still stands never shows an empty bar
        private static MageRowViewModel MapRow(Mage mage)
        {
            float share = mage.IsDown ? mage.RevivedShare : mage.HealthShare;
            return new MageRowViewModel(Mathf.CeilToInt(share * 100f), mage.IsDown);
        }

        private static RunesViewModel MapRunes(Mage mage)
        {
            return mage.TryGetSpell(out SpellKind spell)
                ? new RunesViewModel(mage.RuneCount, mage.FirstRune, mage.SecondRune, spell)
                : default;
        }
    }
}
