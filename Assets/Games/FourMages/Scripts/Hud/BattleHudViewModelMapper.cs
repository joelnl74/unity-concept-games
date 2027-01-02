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
                battle.Phase, MapLevel(battle, ownSlot), battle.WaveNumber, battle.EnemiesLeft, party, MapRunes(battle, battle.Mages[ownSlot]),
                battle.PartyComboCount, battle.Floor != null ? new BoonsViewModel(battle.Floor.Boons, ownSlot) : default,
                battle.Mages[ownSlot].Warrior != null ? new WeaponsViewModel(battle.Mages[ownSlot]) : default,
                new TeamUpViewModel(battle.TeamUp, battle.Score.TeamUps, ownSlot));
        }

        private static LevelViewModel MapLevel(Battle battle, int ownSlot)
        {
            if (battle.Floor != null)
            {
                string area = battle.Phase == BattlePhase.Fighting
                    ? battle.Floor.FightTitle
                    : battle.Floor.AreaAt(battle.Mages[ownSlot].Position) ?? string.Empty;
                int warden = battle.TryGetBossHealth(out float left) ? Mathf.CeilToInt(left * 100f) : 0;
                bool isStart = battle.RoomNumber == 0 && battle.Floor.Begun == 0;
                return new LevelViewModel(area, 0, 0, warden, isStart, battle.Floor.IsStairOpen, IsInDanger(battle, ownSlot), battle.Stair,
                    battle.Doors, battle.IsAwaitedInside(battle.Mages[ownSlot], out _));
            }
            RoomSettings room = battle.Room;
            int boss = battle.TryGetBossHealth(out float share) ? Mathf.CeilToInt(share * 100f) : 0;
            return new LevelViewModel(room.title, battle.WaveCount, room.exits?.Length ?? 0, boss, isInDanger: IsInDanger(battle, ownSlot));
        }

        private static bool IsInDanger(Battle battle, int ownSlot)
        {
            foreach (Threat threat in battle.Threats)
            {
                if (threat.IsActive && !threat.IsHarmless && threat.Covers(battle.Mages[ownSlot].Position, 0f))
                {
                    return true;
                }
            }
            return false;
        }

        public static ComboViewModel MapCombo(in BattleEvent combo)
        {
            return new ComboViewModel(combo.Spell, combo.SetterSlot, combo.Slot, combo.Marks);
        }

        public static ResultsViewModel MapResults(BattleScore score, int ownSlot)
        {
            return new ResultsViewModel(score, Mathf.RoundToInt(score.FightSeconds), ownSlot);
        }

        // Rounded up: a mage that still stands never shows an empty bar
        private static MageRowViewModel MapRow(Mage mage)
        {
            int health = mage.IsDown ? 0 : Mathf.CeilToInt(mage.HealthShare * 100f);
            return new MageRowViewModel(health, mage.IsDown, Mathf.CeilToInt(mage.RevivedShare * 100f), mage.Attuned);
        }

        private static RunesViewModel MapRunes(Battle battle, Mage mage)
        {
            int closed = FloorRun.ElementCount - battle.OpenElementsOf(mage);
            if (!mage.TryGetSpell(out SpellRecipe spell))
            {
                return new RunesViewModel(closed);
            }
            bool isShared = battle.TryForesee(mage, out int enemyIndex, out SpellRecipe foreseen);
            int friend = isShared ? battle.Crowd.Enemies[enemyIndex].Mark.OwnerSlot : -1;
            return new RunesViewModel(mage, spell, foreseen, friend, closed);
        }
    }
}
