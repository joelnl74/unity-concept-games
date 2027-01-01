using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A spell on its way from the mage to where it bursts.</summary>
    public struct SpellFlight
    {
        public bool IsActive;
        public SpellKind Spell;
        public int OwnerSlot;
        public Vector2 Position;
        public Vector2 PreviousPosition;
        public Vector2 Velocity;
        public float RemainingMetres;

        /// <summary>Above 0: it does not fly, it comes down on its position after this many seconds.</summary>
        public float FuseSeconds;
        public float Radius;
        public float Power;

        public bool IsFalling => FuseSeconds > 0f;
    }
}
