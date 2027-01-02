using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A spell on its way from the mage to where it bursts.</summary>
    public struct SpellFlight
    {
        private int metSlot;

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

        /// <summary>Above 0: it waits at the mage before it goes.</summary>
        public float DelaySeconds;
        public float Power;

        /// <summary>Which hit of a spell that hits more than once, from 0.</summary>
        public int Repeat;

        /// <summary>A shield sent it another way. That happens once.</summary>
        public bool IsRedirected;

        /// <summary>The last warrior it touched, or -1. Everybody gets its magic once.</summary>
        public int MetSlot
        {
            get => metSlot - 1;
            set => metSlot = value + 1;
        }

        public bool IsFalling => FuseSeconds > 0f;
    }
}
