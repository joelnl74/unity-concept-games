using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>What an AI mage casts at: it sets enemies up for the player, and finishes a mark only when time runs out.</summary>
    public sealed class AiMageTargeting
    {
        private const float FreshMarkSeconds = 2f;

        private readonly AiMageSettings settings;
        private readonly Mage self;
        private readonly Element favourite;

        public AiMageTargeting(in AiMageSettings settings, Mage self, Element favourite)
        {
            this.settings = settings;
            this.self = self;
            this.favourite = favourite;
        }

        /// <summary>A friend's mark that is about to run out. It takes another element to finish it.</summary>
        public bool TryFindMarkToFinish(Battle battle, out EnemyId target, out Element element)
        {
            Enemy[] enemies = battle.Crowd.Enemies;
            float best = settings.StepInSeconds;
            int found = -1;
            for (int i = 0; i < enemies.Length; i++)
            {
                ref readonly Enemy enemy = ref enemies[i];
                bool isFriends = enemy.IsAlive && enemy.Mark.IsActive && enemy.Mark.OwnerSlot != self.Slot;
                if (isFriends && enemy.Mark.RemainingSeconds < best && IsInRange(enemy.Position))
                {
                    best = enemy.Mark.RemainingSeconds;
                    found = i;
                }
            }
            target = found >= 0 ? battle.Crowd.IdOf(found) : default;
            element = found >= 0 && enemies[found].Mark.Element == favourite ? Other(favourite) : favourite;
            return found >= 0;
        }

        /// <summary>The thickest crowd that nobody else has marked, or the enemy the player pointed out.</summary>
        public bool TryFindCrowd(Battle battle, out EnemyId target, out int crowdSize)
        {
            Enemy[] enemies = battle.Crowd.Enemies;
            float radius = battle.SettingsOf(RecipeRules.Combine(favourite, favourite)).Radius;
            float best = 0f;
            target = default;
            crowdSize = 0;
            for (int i = 0; i < enemies.Length; i++)
            {
                if (!enemies[i].IsAlive || !IsInRange(enemies[i].Position))
                {
                    continue;
                }
                int count = CountFresh(enemies, enemies[i].Position, radius);
                float distance = (enemies[i].Position - self.Position).magnitude;
                bool isPointedOut = battle.PointedOut.Index == i && battle.PointedOut.IsAlive(enemies);
                float value = count <= 0 ? 0f : count + (isPointedOut ? 100f : 0f) + 1f - distance / settings.CastRange;
                if (value > best)
                {
                    best = value;
                    crowdSize = count;
                    target = battle.Crowd.IdOf(i);
                }
            }
            return best > 0f;
        }

        /// <summary>True when a hit here would use up a mark that the player can still finish.</summary>
        public bool WouldStealCombo(Battle battle, Vector2 centre, float radius)
        {
            return CountFresh(battle.Crowd.Enemies, centre, radius) < 0;
        }

        /// <summary>Enemies here without a fresh mark. -1 when a mark of another element is among them.</summary>
        private int CountFresh(Enemy[] enemies, Vector2 centre, float radius)
        {
            int count = 0;
            float reach = (radius + 0.5f) * (radius + 0.5f);
            for (int i = 0; i < enemies.Length; i++)
            {
                ref readonly Enemy enemy = ref enemies[i];
                if (!enemy.IsAlive || (enemy.Position - centre).sqrMagnitude > reach)
                {
                    continue;
                }
                if (enemy.Mark.IsActive && enemy.Mark.Element != favourite)
                {
                    return -1;
                }
                count += enemy.Mark.RemainingSeconds < FreshMarkSeconds ? 1 : 0;
            }
            return count;
        }

        private bool IsInRange(Vector2 position)
        {
            return (position - self.Position).sqrMagnitude <= settings.CastRange * settings.CastRange;
        }

        private static Element Other(Element element) => (Element)(((int)element + 1) % 4);
    }
}
