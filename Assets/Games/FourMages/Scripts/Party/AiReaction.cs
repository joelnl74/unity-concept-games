using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Lets an AI mage change what lies on the floor with a strong spell of its own element, once a player has
    /// shown in this run that it works. Hidden spells that are typed stay something for players.
    /// </summary>
    public sealed class AiReaction
    {
        private readonly AiMageSettings settings;
        private readonly Mage self;

        public AiReaction(in AiMageSettings settings, Mage self)
        {
            this.settings = settings;
            this.self = self;
        }

        /// <summary>It is typing for it.</summary>
        public bool IsPlanned { get; private set; }

        /// <summary>The middle of what lies there.</summary>
        public Vector2 Place { get; private set; }

        /// <summary>Looks for something on the floor that is worth it: many enemies in it, and it stays long enough to type.</summary>
        public bool TryPlan(Battle battle, Element element)
        {
            IsPlanned = false;
            int best = settings.ReactionCrowd - 1;
            foreach (SpellZone zone in battle.Zones)
            {
                if (zone.RemainingSeconds < settings.ReactionSeconds ||
                    !HiddenRecipes.TryReact(zone.Kind, element, out SpellKind made) || !battle.HasShown(made) ||
                    (zone.Position - self.Position).magnitude > settings.CastRange || !battle.Arena.CanSee(self.Position, zone.Position))
                {
                    continue;
                }
                int count = CountIn(battle.Crowd.Enemies, zone);
                if (count > best)
                {
                    best = count;
                    Place = zone.Position;
                    IsPlanned = true;
                }
            }
            return IsPlanned;
        }

        public void Finish() => IsPlanned = false;

        private static int CountIn(Enemy[] enemies, in SpellZone zone)
        {
            int count = 0;
            foreach (Enemy enemy in enemies)
            {
                count += enemy.IsAlive && (enemy.Position - zone.Position).sqrMagnitude <= zone.Radius * zone.Radius ? 1 : 0;
            }
            return count;
        }
    }
}
