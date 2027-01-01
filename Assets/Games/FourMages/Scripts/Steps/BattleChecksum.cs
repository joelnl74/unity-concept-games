using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A fight as one number. It looks at the exact bits of places and health, so nothing is rounded away.</summary>
    public static class BattleChecksum
    {
        private const uint Begin = 2166136261;
        private const uint Prime = 16777619;

        public static uint Of(Battle battle)
        {
            uint sum = Add(Begin, (int)battle.Phase);
            sum = Add(sum, battle.RoomNumber);
            sum = Add(sum, battle.Score.Kills);
            sum = Add(sum, battle.PartyComboCount);
            foreach (Mage mage in battle.Mages)
            {
                sum = Add(sum, mage.Position);
                sum = Add(sum, mage.Health);
                sum = Add(sum, mage.RuneCount);
            }
            Enemy[] enemies = battle.Crowd.Enemies;
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i].IsAlive)
                {
                    sum = Add(sum, i);
                    sum = Add(sum, enemies[i].Position);
                    sum = Add(sum, enemies[i].Health);
                }
            }
            return sum;
        }

        private static uint Add(uint sum, Vector2 value) => Add(Add(sum, value.x), value.y);

        private static uint Add(uint sum, float value) => Add(sum, BitConverter.SingleToInt32Bits(value));

        private static uint Add(uint sum, int value)
        {
            unchecked
            {
                for (int shift = 0; shift < 32; shift += 8)
                {
                    sum = (sum ^ (byte)(value >> shift)) * Prime;
                }
                return sum;
            }
        }
    }
}
