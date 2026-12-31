using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>One short shake of a controller.</summary>
    [Serializable]
    public struct RumblePulse
    {
        [SerializeField, Range(0f, 1f), Tooltip("The heavy, slow motor: thumps.")]
        private float low;
        [SerializeField, Range(0f, 1f), Tooltip("The light, fast motor: clicks.")]
        private float high;
        [SerializeField, Range(0.02f, 1f), Tooltip("Seconds.")]
        private float seconds;
        [SerializeField, Tooltip("Speeds at which it is weakest and at which it is full, m/s.")]
        private Vector2 speeds;

        public RumblePulse(float low, float high, float seconds, Vector2 speeds)
        {
            this.low = low;
            this.high = high;
            this.seconds = seconds;
            this.speeds = speeds;
        }

        public float Low => low;
        public float High => high;
        public float Seconds => seconds;
        public Vector2 Speeds => speeds;
    }
}
