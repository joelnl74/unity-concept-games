using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Where the hand with the wand is in the pictures of the mages, metres from the middle of the mage.
    /// These numbers belong to the pictures: change them only together.
    /// </summary>
    public static class WandHand
    {
        /// <summary>From the hand to the glowing tip.</summary>
        private const float WandMetres = 0.85f;

        // Down, left, right, up
        private static readonly Vector2[] CastingHands = { new(-0.6f, 0f), new(-0.5f, 0.3f), new(0.5f, 0.3f), new(0.5f, 0.55f) };
        private static readonly Vector2[] RestingHands = { new(-0.5f, -0.3f), new(-0.15f, -0.25f), new(0.15f, -0.25f), new(0.5f, -0.3f) };

        public static Vector2 PlaceOf(Mage mage)
        {
            return (mage.IsCasting ? CastingHands : RestingHands)[WalkSheet.RowOf(mage.AimPoint - mage.Position)];
        }

        /// <summary>The glowing tip during a cast, in the room.</summary>
        public static Vector2 CastingTipOf(Mage mage)
        {
            Vector2 toAim = mage.AimPoint - mage.Position;
            return mage.Position + CastingHands[WalkSheet.RowOf(toAim)] + toAim.normalized * WandMetres;
        }
    }
}
