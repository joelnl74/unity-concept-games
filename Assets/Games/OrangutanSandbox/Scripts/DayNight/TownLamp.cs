using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// A real light that belongs to a lamp. Put it on any Light in the scene or in a prefab, set how it looks when it is on, and
    /// choose its group: the hour and how near the camera is decide the rest (Town Lamps).
    /// </summary>
    [RequireComponent(typeof(Light))]
    public sealed class TownLamp : MonoBehaviour
    {
        [SerializeField] private LampGroup group;
        [SerializeField] private Light bulb;
        [Tooltip("Share of its light that is on by day as well, for lamps indoors.")]
        [SerializeField, Range(0f, 1f)] private float byDay;

        private float full;

        public LampGroup Group => group;
        public Light Bulb => bulb;

        public void Init()
        {
            full = bulb.intensity;
            bulb.enabled = false;
        }

        /// <summary>How bright it wants to be, 0 to 1, before distance counts.</summary>
        public float Wanted(float level)
        {
            return Mathf.Lerp(byDay, 1f, level);
        }

        public void Shine(float share)
        {
            bool isOn = share > 0.002f;
            if (bulb.enabled != isOn)
            {
                bulb.enabled = isOn;
            }
            if (isOn)
            {
                bulb.intensity = full * share;
            }
        }
    }
}
