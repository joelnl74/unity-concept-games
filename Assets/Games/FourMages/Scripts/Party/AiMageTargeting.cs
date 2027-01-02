using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// What an AI mage casts at. It answers the player's marks, and sets up new ones close to where the player
    /// aims, in an element that fits what the player is typing.
    /// </summary>
    public sealed class AiMageTargeting
    {
        private const int ElementCount = 4;
        // More than any crowd can be worth, so it always goes first
        private const float PointedOutValue = 1000f;

        private readonly AiMageSettings settings;
        private readonly Mage self;

        public AiMageTargeting(in AiMageSettings settings, Mage self)
        {
            this.settings = settings;
            this.self = self;
        }

        /// <summary>The favourite, unless the player has already typed it: then a mark of it would be no use to them.</summary>
        public Element PickOpener(Battle battle, Element favourite)
        {
            Mage player = FindPlayer(battle);
            if (player == null || !player.HasTyped(favourite))
            {
                return favourite;
            }
            for (int i = 1; i < ElementCount; i++)
            {
                var other = (Element)(((int)favourite + i) % ElementCount);
                if (!player.HasTyped(other))
                {
                    return other;
                }
            }
            return favourite;
        }

        /// <summary>
        /// A mark of the player that has stood for a moment, or a friend's that is about to run out.
        /// It takes another element to finish it.
        /// </summary>
        public bool TryFindMarkToFinish(Battle battle, Element favourite, out EnemyId target, out Element element)
        {
            Enemy[] enemies = battle.Crowd.Enemies;
            float best = float.MaxValue;
            int found = -1;
            for (int i = 0; i < enemies.Length; i++)
            {
                ref readonly Enemy enemy = ref enemies[i];
                bool isFriends = enemy.IsAlive && enemy.Mark.IsActive && enemy.Mark.OwnerSlot != self.Slot;
                if (!isFriends || !IsInRange(battle, enemy.Position))
                {
                    continue;
                }
                bool isPlayers = battle.Mages[enemy.Mark.OwnerSlot].IsHuman;
                bool isOld = battle.MarkSeconds - enemy.Mark.RemainingSeconds >= settings.AnswerSeconds;
                bool isMine = isPlayers && isOld && IsNearestHelper(battle, enemy.Position);
                // The player's marks first, and of those the one that runs out first
                float order = enemy.Mark.RemainingSeconds + (isMine ? 0f : battle.MarkSeconds);
                if ((isMine || enemy.Mark.RemainingSeconds < settings.StepInSeconds) && order < best)
                {
                    best = order;
                    found = i;
                }
            }
            target = found >= 0 ? battle.Crowd.IdOf(found) : default;
            element = found >= 0 && enemies[found].Mark.Element == favourite ? Next(favourite) : favourite;
            return found >= 0;
        }

        /// <summary>The thickest crowd that nobody else has marked or aims at, most of all where the player looks.</summary>
        public bool TryFindCrowd(Battle battle, Element opener, int fewestRunes, out EnemyId target, out int crowdSize)
        {
            Enemy[] enemies = battle.Crowd.Enemies;
            Mage player = FindPlayer(battle);
            float radius = RadiusOf(battle, opener, Mathf.Max(2, fewestRunes));
            float best = 0f;
            target = default;
            crowdSize = 0;
            for (int i = 0; i < enemies.Length; i++)
            {
                if (!enemies[i].IsAlive || !IsInRange(battle, enemies[i].Position))
                {
                    continue;
                }
                Vector2 place = enemies[i].Position;
                int count = CountFresh(enemies, place, radius, opener);
                bool isPointedOut = battle.PointedOut.Index == i && battle.PointedOut.IsAlive(enemies);
                if (count <= 0 && !isPointedOut)
                {
                    continue;
                }
                float value = count + 1f - (place - self.Position).magnitude / settings.CastRange;
                if (player != null)
                {
                    float toAim = (player.AimPoint - place).magnitude;
                    value += settings.FocusWeight * Mathf.Clamp01(1f - toAim / settings.FocusMetres);
                }
                value *= IsTakenByAFriend(battle, place) ? settings.SameTargetShare : 1f;
                value += isPointedOut ? PointedOutValue : 0f;
                if (value > best)
                {
                    best = value;
                    crowdSize = count;
                    target = battle.Crowd.IdOf(i);
                }
            }
            return best > 0f;
        }

        /// <summary>
        /// True when a hit here would use up a mark that the player can still finish. Never for the enemy that a
        /// player pointed out: that one they asked for.
        /// </summary>
        public bool WouldStealCombo(Battle battle, EnemyId target, Vector2 centre, float radius, Element opener)
        {
            bool isPointedOut = battle.PointedOut.IsAlive(battle.Crowd.Enemies) && battle.PointedOut.Index == target.Index;
            return !isPointedOut && CountFresh(battle.Crowd.Enemies, centre, radius, opener) < 0;
        }

        /// <summary>How large the spell of this many runes of one element is, metres.</summary>
        public float RadiusOf(Battle battle, Element element, int runes)
        {
            SpellRecipe recipe = runes >= RecipeRules.LongestRecipe
                ? RecipeRules.Combine(element, element, element)
                : new SpellRecipe(runes == 2 ? RecipeRules.Combine(element, element) : RecipeRules.Single(element), false);
            return battle.RadiusOf(recipe);
        }

        /// <summary>Enemies here without a fresh mark. -1 when a mark of another element is among them.</summary>
        private int CountFresh(Enemy[] enemies, Vector2 centre, float radius, Element opener)
        {
            int count = 0;
            for (int i = 0; i < enemies.Length; i++)
            {
                ref readonly Enemy enemy = ref enemies[i];
                float reach = radius + enemy.Radius;
                if (!enemy.IsAlive || (enemy.Position - centre).sqrMagnitude > reach * reach)
                {
                    continue;
                }
                if (enemy.Mark.IsActive && enemy.Mark.Element != opener)
                {
                    return -1;
                }
                int worth = enemy.Kind == EnemyKind.Boss ? settings.BossWorth : 1;
                count += enemy.Mark.RemainingSeconds < settings.FreshMarkSeconds ? worth : 0;
            }
            return count;
        }

        private bool IsTakenByAFriend(Battle battle, Vector2 place)
        {
            foreach (Mage mage in battle.Mages)
            {
                bool isBusy = mage != self && !mage.IsHuman && !mage.IsDown && mage.RuneCount > 0;
                if (isBusy && (mage.AimPoint - place).magnitude < settings.SameTargetMetres)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Of the computer mages. A warrior is often closer, but has nothing to finish a mark with most of the time.</summary>
        private bool IsNearestHelper(Battle battle, Vector2 place)
        {
            float own = (self.Position - place).sqrMagnitude;
            foreach (Mage mage in battle.Mages)
            {
                bool canHelp = mage != self && mage.Class == HeroClass.Mage && !mage.IsHuman && !mage.IsDown;
                if (canHelp && (mage.Position - place).sqrMagnitude < own)
                {
                    return false;
                }
            }
            return true;
        }

        private static Mage FindPlayer(Battle battle)
        {
            foreach (Mage mage in battle.Mages)
            {
                if (mage.IsHuman && !mage.IsDown)
                {
                    return mage;
                }
            }
            return null;
        }

        private bool IsInRange(Battle battle, Vector2 position)
        {
            return (position - self.Position).sqrMagnitude <= settings.CastRange * settings.CastRange &&
                battle.Arena.CanSee(self.Position, position);
        }

        private static Element Next(Element element) => (Element)(((int)element + 1) % ElementCount);
    }
}
