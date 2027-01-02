using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Where the tip of the wand is in the pictures of the mages. The numbers are pixels from the feet, right
    /// and up. They belong to the pictures: change them only together.
    /// </summary>
    public static class WandTip
    {
        private const float PixelsPerMetre = 16f;
        private static readonly Vector2 Feet = new(0f, -0.4f);

        // Down, left, right, up
        private static readonly Vector2[] CastingTips = { new(14f, 4f), new(-15f, 12f), new(14f, 12f), new(-15f, 20f) };
        private static readonly Vector2[] RestingTips = { new(14f, 15f), new(-10f, 14f), new(11f, 15f), new(-15f, 15f) };

        /// <summary>Metres from the middle of the mage.</summary>
        public static Vector2 PlaceOf(Mage mage) => PlaceOf(mage, mage.IsCasting ? CastingTips : RestingTips);

        /// <summary>During a cast, in the room.</summary>
        public static Vector2 CastingTipOf(Mage mage) => mage.Position + PlaceOf(mage, CastingTips);

        private static Vector2 PlaceOf(Mage mage, Vector2[] tips)
        {
            return Feet + tips[WalkSheet.RowOf(mage.AimPoint - mage.Position)] / PixelsPerMetre;
        }
    }
}
