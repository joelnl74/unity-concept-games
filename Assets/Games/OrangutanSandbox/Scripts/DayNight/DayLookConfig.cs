using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// What every hour looks like: a row of moments through the day, each a complete set of colours, and the ways of sun and moon.
    /// Moments instead of one gradient per colour: "make 18:30 warmer" is then one entry, it wraps past midnight, and there can be
    /// more than the eight keys a gradient holds.
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Day Look", fileName = "DayLook")]
    public sealed class DayLookConfig : ScriptableObject
    {
        [Tooltip("In the order of the clock. The last goes over into the first past midnight.")]
        [SerializeField] private DayMoment[] moments = Array.Empty<DayMoment>();

        [Header("Ways over the sky")]
        [SerializeField] private SkyPath sun;
        [SerializeField] private SkyPath moon;
        [Tooltip("Between these hours the one light of the scene is the sun, otherwise the moon. The light strength has to be 0 at both.")]
        [SerializeField, Range(0f, 12f)] private float sunLightFrom = 5.9f;
        [SerializeField, Range(12f, 24f)] private float sunLightTo = 19.9f;

        [Header("Calm shadows and reflections")]
        [Tooltip("The light turns in steps of this many degrees. Small steps look like a slow move; without steps every shadow edge shimmers all the time.")]
        [SerializeField, Range(0f, 2f)] private float lightStep = 0.1f;
        [Tooltip("Windows and water get a new picture of the sky at most this often, real seconds.")]
        [SerializeField, Min(0.1f)] private float reflectionSeconds = 4f;
        [Tooltip("And only once the time has moved on by this many hours.")]
        [SerializeField, Min(0f)] private float reflectionHours = 0.05f;

        [Header("Materials that follow the daylight")]
        [Tooltip("Their own glow is multiplied by Daylight, for example the clouds over the town. They are put back when the game stops.")]
        [SerializeField] private Material[] daylightMaterials = Array.Empty<Material>();

        public int Count => moments.Length;
        public DayMoment this[int index] => moments[index];
        public SkyPath Sun => sun;
        public SkyPath Moon => moon;
        public float SunLightFrom => sunLightFrom;
        public float SunLightTo => sunLightTo;
        public float LightStep => lightStep;
        public float ReflectionSeconds => reflectionSeconds;
        public float ReflectionHours => reflectionHours;
        public ReadOnlySpan<Material> DaylightMaterials => daylightMaterials;

        public bool IsSunLight(float hour)
        {
            return hour >= sunLightFrom && hour < sunLightTo;
        }

        /// <summary>The look at an hour.</summary>
        public void At(float hour, out DayMoment look)
        {
            int next = 0;
            while (next < moments.Length && moments[next].Hour <= hour)
            {
                next++;
            }
            int last = (next + moments.Length - 1) % moments.Length;
            next %= moments.Length;
            float length = Mathf.Repeat(moments[next].Hour - moments[last].Hour, DayCycle.HoursPerDay);
            float t = length > 0f ? Mathf.Repeat(hour - moments[last].Hour, DayCycle.HoursPerDay) / length : 0f;
            DayMoment.Blend(moments[last], moments[next], t, out look);
            look.Hour = hour;
        }
    }
}
