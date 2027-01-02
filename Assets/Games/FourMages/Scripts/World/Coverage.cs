using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Whether a part of the picture with keys or panels hides somebody.</summary>
    public static class Coverage
    {
        private const float HalfWidth = 0.5f;
        private const float Height = 1.8f;
        private const float BossHalfWidth = 2f;
        private const float BossHeight = 5f;

        /// <param name="part">A part of the world, metres.</param>
        public static bool HidesSomebody(Battle battle, in Rect part)
        {
            foreach (Mage mage in battle.Mages)
            {
                if (Overlaps(part, mage.Position, HalfWidth, Height))
                {
                    return true;
                }
            }
            foreach (Enemy enemy in battle.Crowd.Enemies)
            {
                bool isBoss = enemy.Kind == EnemyKind.Boss;
                if (enemy.IsAlive && !enemy.IsDummy &&
                    Overlaps(part, enemy.Position, isBoss ? BossHalfWidth : HalfWidth, isBoss ? BossHeight : Height))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>An enemy stands farther away than this part and is hidden by it.</summary>
        /// <param name="part">What something tall on the floor hides, from its foot up, metres.</param>
        public static bool HasEnemyBehind(Battle battle, in Rect part)
        {
            foreach (Enemy enemy in battle.Crowd.Enemies)
            {
                bool isBoss = enemy.Kind == EnemyKind.Boss;
                if (enemy.IsAlive && enemy.Position.y > part.yMin &&
                    Overlaps(part, enemy.Position, isBoss ? BossHalfWidth : HalfWidth, isBoss ? BossHeight : Height))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool Overlaps(in Rect part, Vector2 feet, float halfWidth, float height)
        {
            return part.Overlaps(new Rect(feet.x - halfWidth, feet.y, halfWidth * 2f, height));
        }
    }
}
