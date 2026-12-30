using System;
using UnityEngine;

namespace ConceptGames
{
    /// <summary>Turns the raw position of a stick into what the player meant. Works on the length, so diagonals feel like straight lines.</summary>
    [Serializable]
    public struct StickCurve
    {
        [SerializeField, Range(0f, 0.5f), Tooltip("Share of the way out that still counts as resting.")]
        private float innerDeadZone;

        [SerializeField, Range(0.55f, 1f), Tooltip("Share of the way out that counts as full.")]
        private float outerDeadZone;

        [SerializeField, Range(0.5f, 4f), Tooltip("1 is even. Higher gives finer control near the middle and the same at full tilt.")]
        private float curve;

        public StickCurve(float innerDeadZone, float outerDeadZone, float curve)
        {
            this.innerDeadZone = innerDeadZone;
            this.outerDeadZone = outerDeadZone;
            this.curve = curve;
        }

        /// <summary>Same direction, length 0 to 1.</summary>
        public Vector2 Apply(Vector2 raw)
        {
            float length = raw.magnitude;
            if (length <= innerDeadZone || length <= 0f)
            {
                return Vector2.zero;
            }
            float share = Mathf.Clamp01((length - innerDeadZone) / Mathf.Max(outerDeadZone - innerDeadZone, 0.01f));
            return raw * (Mathf.Pow(share, curve) / length);
        }
    }
}
