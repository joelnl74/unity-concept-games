using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Lamps that go on and off together: their hours, and the glowing materials that belong to them. New glowing materials, for
    /// example those of a rebuilt shop, only have to be added to the list of a group. Real lights point to a group too (Town Lamp).
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Lamp Group", fileName = "Lamps")]
    public sealed class LampGroup : ScriptableObject
    {
        [Serializable]
        public struct GlowEntry
        {
            [Tooltip("Needs Emission switched on. Off, it shows the glow it was made with.")]
            public Material Material;
            [Tooltip("Its glow while the lamps are on.")]
            [ColorUsage(false, true)] public Color Lit;
        }

        [Tooltip("Hour at which they go on. Give groups slightly different hours, so the town does not light up at one stroke.")]
        [SerializeField, Range(0f, 24f)] private float onHour = 19.2f;
        [Tooltip("Hour at which they go off.")]
        [SerializeField, Range(0f, 24f)] private float offHour = 6.4f;
        [Tooltip("Minutes on the town clock from dark to full.")]
        [SerializeField, Range(0f, 60f)] private float fadeMinutes = 3f;
        [SerializeField] private GlowEntry[] glows = Array.Empty<GlowEntry>();

        public float OnHour => onHour;
        public float OffHour => offHour;
        public ReadOnlySpan<GlowEntry> Glows => glows;

        /// <summary>0 is off, 1 is on.</summary>
        public float Level(float hour)
        {
            float since = Mathf.Repeat(hour - onHour, DayCycle.HoursPerDay), burns = Mathf.Repeat(offHour - onHour, DayCycle.HoursPerDay);
            if (since >= burns)
            {
                return 0f;
            }
            float fade = Mathf.Max(fadeMinutes / 60f, 1e-4f);
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(since, burns - since) / fade);
        }
    }
}
