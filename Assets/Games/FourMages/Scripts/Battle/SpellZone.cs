using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Steam, magma or mud on the floor.</summary>
    public struct SpellZone
    {
        public ZoneKind Kind;
        public int OwnerSlot;
        public Vector2 Position;
        public float Radius;
        public float RemainingSeconds;
        public float DamagePerSecond;
        public float SpeedShare;

        public bool IsActive => RemainingSeconds > 0f;
    }
}
