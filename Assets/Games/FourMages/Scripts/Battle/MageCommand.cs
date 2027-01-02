using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// What one mage wants to do this step. A player, an AI mage and later a player far away all fill in the
    /// same form, so the fight cannot tell them apart.
    /// </summary>
    public struct MageCommand
    {
        public Vector2 Move;
        public Vector2 AimPoint;
        public Element? Rune;
        public bool CastForward;
        public bool CastAround;
        public bool Dodge;
        public bool PointOut;

        /// <summary>Put the circle for the big spell of the party where the aim is.</summary>
        public bool TeamUp;

        /// <summary>Only from AI mages: the element they will open with, shown in the list of the party.</summary>
        public Element? Attuned;
    }
}
