using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Steam, magma, mud, a thundercloud or boiling mud on the floor.</summary>
    public struct SpellZone
    {
        public ZoneKind Kind;
        public int OwnerSlot;
        public Vector2 Position;
        public float Radius;
        public float RemainingSeconds;
        public float HealPerSecond;
        public float DamagePerSecond;
        public float SpeedShare;
        public float StrikesPerSecond;
        public float StrikeDamage;
        public float StrikeWaitSeconds;

        public bool IsActive => RemainingSeconds > 0f;
    }
}
