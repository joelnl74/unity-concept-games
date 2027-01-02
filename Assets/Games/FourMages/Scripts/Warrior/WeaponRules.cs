using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>What two buttons make together, and which enemies a move reaches. Nothing here changes the fight.</summary>
    public static class WeaponRules
    {
        /// <summary>A third button pushes the first one out.</summary>
        public const int LongestMove = 2;

        /// <summary>An enemy this close is hit by an arc from any side, metres between the bodies.</summary>
        private const float TouchingDistance = 0.45f;

        /// <summary>Without a button it is a plain sweep, so a click always does something.</summary>
        public static WeaponMove Read(Mage warrior, bool isAround, in WarriorSettings settings)
        {
            int count = warrior.RuneCount;
            WeaponKind weapon = count > 0 ? (WeaponKind)warrior.RuneAt(count - 1) : WeaponKind.Sword;
            WeaponKind? first = count > 1 ? (WeaponKind)warrior.RuneAt(0) : (WeaponKind?)null;
            WeaponMoveSettings move = (isAround ? settings.Around : settings.Forward)[(int)weapon];
            return new WeaponMove(weapon, first, isAround, Mix(move, weapon, first, settings.Mix));
        }

        public static bool Covers(in WeaponMoveSettings move, Vector2 from, Vector2 facing, in Enemy enemy)
        {
            Vector2 toEnemy = enemy.Position - from;
            switch (move.shape)
            {
                case WeaponShape.Arc:
                    float distance = toEnemy.magnitude - enemy.Radius;
                    return distance <= move.reach &&
                        (distance <= TouchingDistance || Vector2.Angle(toEnemy, facing) <= move.width * 0.5f);
                case WeaponShape.Circle:
                    return (toEnemy - facing * move.ahead).magnitude <= move.reach + enemy.Radius;
                default:
                    float along = Vector2.Dot(toEnemy, facing);
                    return along >= 0f && along <= move.reach + enemy.Radius &&
                        (toEnemy - facing * along).magnitude <= move.width + enemy.Radius;
            }
        }

        private static WeaponMoveSettings Mix(WeaponMoveSettings move, WeaponKind weapon, WeaponKind? first, in MixSettings mix)
        {
            if (first == weapon)
            {
                move.damage *= mix.heavyPower;
                move.reach *= mix.heavySize;
                move.seconds += mix.heavySeconds;
                move.push = weapon == WeaponKind.Hammer ? mix.heavyHammerPush : move.push;
                return move;
            }
            switch (first)
            {
                case WeaponKind.Sword:
                    move.width *= mix.swordWidth;
                    move.reach *= move.shape == WeaponShape.Circle ? mix.swordWidth : 1f;
                    break;
                case WeaponKind.Hammer:
                    move.push = Mathf.Max(move.push, mix.hammerPush);
                    break;
                case WeaponKind.Chain:
                    move.strikeSeconds = Mathf.Max(move.strikeSeconds, mix.chainSeconds);
                    move.seconds = Mathf.Max(move.seconds, move.strikeSeconds);
                    break;
            }
            return move;
        }
    }
}
