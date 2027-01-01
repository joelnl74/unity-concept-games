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
    }
}
