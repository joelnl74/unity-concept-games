using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Keeps the AI mages from all helping a warrior at once: now and then one of them sends a spell past the
    /// warrior to charge the weapon.
    /// </summary>
    public sealed class WarriorHelp
    {
        private readonly AiMageSettings settings;
        private float waitSeconds;

        public WarriorHelp(in AiMageSettings settings)
        {
            this.settings = settings;
        }

        public void Tick(float deltaSeconds) => waitSeconds -= deltaSeconds;

        /// <summary>A warrior with enemies close and an empty weapon. Whoever gets one has promised to help.</summary>
        public bool TryPromise(Battle battle, Mage helper, out Mage warrior)
        {
            warrior = null;
            if (waitSeconds > 0f)
            {
                return false;
            }
            foreach (Mage mage in battle.Mages)
            {
                if (mage.Warrior == null || mage.IsDown || mage.Warrior.IsCharged ||
                    (mage.Position - helper.Position).magnitude > settings.HelpDistance ||
                    battle.Crowd.FindNearest(mage.Position, settings.HelpEnemyDistance) < 0 ||
                    !battle.Arena.CanSee(helper.Position, mage.Position))
                {
                    continue;
                }
                warrior = mage;
                waitSeconds = settings.HelpWaitSeconds;
                return true;
            }
            return false;
        }

        /// <summary>A little behind the warrior, so that the spell flies past and still lands among the enemies.</summary>
        public Vector2 AimPast(Mage helper, Mage warrior)
        {
            return warrior.Position + (warrior.Position - helper.Position).normalized * settings.HelpBehind;
        }
    }
}
