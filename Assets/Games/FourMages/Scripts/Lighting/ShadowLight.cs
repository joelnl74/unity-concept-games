using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A light that throws shadows in this frame.</summary>
    public readonly struct ShadowLight
    {
        public ShadowLight(Vector2 place, float reach, float strength)
        {
            Place = place;
            Reach = reach;
            Strength = strength;
        }

        public Vector2 Place { get; }
        public float Reach { get; }
        public float Strength { get; }

        /// <summary>How strongly it lights a point, 0 outside its reach.</summary>
        public float At(Vector2 point)
        {
            float distance = Vector2.Distance(point, Place);
            return distance < Reach ? Strength * (1f - distance / Reach) : 0f;
        }
    }
}
