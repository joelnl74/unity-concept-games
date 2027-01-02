using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Turns the right stick into a place. Push it and you aim at an enemy in that direction. Let go, for
    /// example to type an element with the same thumb, and it stays on a good target by itself.
    /// </summary>
    public sealed class PadAim
    {
        private readonly PadAimSettings settings;
        private Vector2 facing = Vector2.up;
        private int target = -1;
        private int targetGeneration;

        public PadAim(in PadAimSettings settings) => this.settings = settings;

        public Vector2 Find(EnemyCrowd crowd, Mage mage, Vector2 stick, Vector2 walk)
        {
            bool isPushed = stick.magnitude > settings.DeadZone;
            if (isPushed)
            {
                facing = stick.normalized;
            }
            target = PickTarget(crowd, mage, isPushed);
            if (target >= 0)
            {
                Enemy enemy = crowd.Enemies[target];
                targetGeneration = enemy.Generation;
                return enemy.Position;
            }
            if (!isPushed && walk.magnitude > settings.DeadZone)
            {
                facing = walk.normalized;
            }
            return mage.Position + facing * settings.FreeMetres;
        }

        private int PickTarget(EnemyCrowd crowd, Mage mage, bool isPushed)
        {
            int best = -1;
            float bestWorth = 0f;
            for (int i = 0; i < crowd.Enemies.Length; i++)
            {
                ref Enemy enemy = ref crowd.Enemies[i];
                Vector2 toEnemy = enemy.Position - mage.Position;
                float distance = toEnemy.magnitude;
                if (!enemy.IsAlive || distance > settings.Range)
                {
                    continue;
                }
                float worth = 1f - distance / settings.Range;
                if (isPushed)
                {
                    float angle = Vector2.Angle(facing, toEnemy);
                    if (angle > settings.ConeDegrees)
                    {
                        continue;
                    }
                    worth += settings.AngleWorth * (1f - angle / settings.ConeDegrees);
                }
                worth += enemy.Mark.IsActive && enemy.Mark.OwnerSlot != mage.Slot ? settings.FriendMarkWorth : 0f;
                worth += i == target && enemy.Generation == targetGeneration ? settings.StayWorth : 0f;
                if (best < 0 || worth > bestWorth)
                {
                    best = i;
                    bestWorth = worth;
                }
            }
            return best;
        }
    }
}
