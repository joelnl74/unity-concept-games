using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Turns the raw position of a stick into what the player meant. Works on the length only, so a slow diagonal is as easy
    /// as a slow straight line and the direction never snaps to an axis.
    /// </summary>
    [Serializable]
    public struct StickShape
    {
        [SerializeField, Range(0f, 0.5f), Tooltip("Share of the way out that still counts as resting. Worn sticks need more.")]
        private float innerDeadZone;

        [SerializeField, Range(0.55f, 1f), Tooltip("Share of the way out that counts as full. Below 1 because many sticks never quite reach the edge.")]
        private float outerDeadZone;

        [SerializeField, Range(0.5f, 4f), Tooltip("1 is even. Higher gives finer control near the middle and the same at full tilt.")]
        private float curve;

        public StickShape(float innerDeadZone, float outerDeadZone, float curve)
        {
            this.innerDeadZone = innerDeadZone;
            this.outerDeadZone = outerDeadZone;
            this.curve = curve;
        }

        public float InnerDeadZone => innerDeadZone;
        public float OuterDeadZone => outerDeadZone;
        public float Curve => curve;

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
