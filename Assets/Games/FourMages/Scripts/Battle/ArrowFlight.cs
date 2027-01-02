using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>An arrow on its way. It stops at the first mage or the first thing that stands in its way.</summary>
    public struct ArrowFlight
    {
        public bool IsActive;
        public Vector2 Position;
        public Vector2 PreviousPosition;
        public Vector2 Velocity;
        public float RemainingMetres;
        public float Damage;

        /// <summary>A shield sent it back, so it hits enemies now.</summary>
        public bool IsReturned;
    }
}
