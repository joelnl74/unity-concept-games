using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>How a controller shakes for the key moments. The player's own strength setting multiplies all of it.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Rumble Config", fileName = "RumbleConfig")]
    public sealed class RumbleConfig : ScriptableObject
    {
        [SerializeField, Tooltip("Every moment that can be felt. One that is not listed stays quiet.")]
        private RumbleMoment[] moments =
        {
            new(Moment.Grab, 0.1f, 0.35f, 0.09f, new Vector2(1f, 12f)),
            new(Moment.CartLanding, 0.5f, 0.3f, 0.18f, new Vector2(-1f, 1f)),
            new(Moment.HardLanding, 0.75f, 0.35f, 0.26f, new Vector2(8f, 20f)),
            new(Moment.CartImpact, 0.7f, 0.5f, 0.22f, new Vector2(1.5f, 12f)),
        };

        [SerializeField, Range(0f, 1f), Tooltip("Share of the strength left at the lowest speed of a moment.")]
        private float weakest = 0.35f;

        /// <summary>Motor strengths for something that happened at this speed. False when it is not to be felt.</summary>
        public bool TryGet(Moment moment, float speed, out float low, out float high, out float seconds)
        {
            for (int i = 0; i < moments.Length; i++)
            {
                if (moments[i].Moment == moment)
                {
                    float share = Mathf.Lerp(weakest, 1f, Mathf.InverseLerp(moments[i].Speeds.x, moments[i].Speeds.y, speed));
                    low = moments[i].Low * share;
                    high = moments[i].High * share;
                    seconds = moments[i].Seconds;
                    return true;
                }
            }
            low = high = seconds = 0f;
            return false;
        }

        [Serializable]
        public struct RumbleMoment
        {
            [SerializeField] private Moment moment;
            [SerializeField, Range(0f, 1f), Tooltip("The heavy, slow motor: thumps.")]
            private float low;
            [SerializeField, Range(0f, 1f), Tooltip("The light, fast motor: clicks.")]
            private float high;
            [SerializeField, Range(0.02f, 1f), Tooltip("Seconds.")]
            private float seconds;
            [SerializeField, Tooltip("Speeds at which it is weakest and at which it is full, m/s. Landing in the cart reports 1 for the stunt and 0 otherwise.")]
            private Vector2 speeds;

            public RumbleMoment(Moment moment, float low, float high, float seconds, Vector2 speeds)
            {
                this.moment = moment;
                this.low = low;
                this.high = high;
                this.seconds = seconds;
                this.speeds = speeds;
            }

            public Moment Moment => moment;
            public float Low => low;
            public float High => high;
            public float Seconds => seconds;
            public Vector2 Speeds => speeds;
        }
    }
}
