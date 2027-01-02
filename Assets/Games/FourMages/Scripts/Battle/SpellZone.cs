using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Steam, magma, mud, a thundercloud or boiling mud on the floor.</summary>
    public struct SpellZone
    {
        public ZoneKind Kind;
        public int OwnerSlot;
        public Vector2 Position;
        public Vector2 PreviousPosition;
        public float Radius;
        public float RemainingSeconds;
        public float HealPerSecond;
        public float DamagePerSecond;
        public float SpeedShare;
        public float StrikesPerSecond;
        public float StrikeDamage;
        public float StrikeWaitSeconds;

        /// <summary>Everything below is only for spells that do something on the floor. Which one it is.</summary>
        public SpellKind Spell;
        public Vector2 Velocity;

        /// <summary>Of the hit at its end.</summary>
        public float Power;

        /// <summary>A trap does nothing until this is 0.</summary>
        public float ArmSeconds;

        public bool IsActive => RemainingSeconds > 0f;

        /// <summary>A circle of runes from a talent. Everything else is a spell.</summary>
        public bool IsCircle => Kind == ZoneKind.StoneRing || Kind == ZoneKind.HealingCircle;

        /// <summary>Enemies cannot find a mage in it.</summary>
        public bool Hides => Kind == ZoneKind.Steam || Kind == ZoneKind.StormFog;
    }
}
