using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>How long a day lasts and when the game starts. What each hour looks like is in the Day Look asset.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Day Night Config", fileName = "DayNightConfig")]
    public sealed class DayNightConfig : ScriptableObject
    {
        [Tooltip("Real minutes for a whole day of 24 hours.")]
        [SerializeField, Min(0.1f)] private float realMinutesPerDay = 24f;
        [Tooltip("Hour of the day when the game starts.")]
        [SerializeField, Range(0f, 24f)] private float startHour = 15f;

        [Header("A shorter night")]
        [Tooltip("Hour at which the night speed begins.")]
        [SerializeField, Range(0f, 24f)] private float nightFrom = 20.5f;
        [Tooltip("Hour at which it ends.")]
        [SerializeField, Range(0f, 24f)] private float nightTo = 5.5f;
        [Tooltip("How much faster an hour passes at night than by day. The whole day keeps its length.")]
        [SerializeField, Range(1f, 6f)] private float nightRate = 2f;

        [Header("Night for people and animals")]
        [Tooltip("Hour at which the night amount of the clock begins to rise from 0.")]
        [SerializeField, Range(12f, 24f)] private float duskFrom = 19f;
        [Tooltip("Hour at which it is 1.")]
        [SerializeField, Range(12f, 24f)] private float duskTo = 20.5f;
        [Tooltip("Hour at which it begins to fall from 1.")]
        [SerializeField, Range(0f, 12f)] private float dawnFrom = 5.5f;
        [Tooltip("Hour at which it is 0 again.")]
        [SerializeField, Range(0f, 12f)] private float dawnTo = 6.7f;

        public float StartHour => startHour;
        public DayCycle Cycle => new DayCycle(realMinutesPerDay * 60f, nightFrom, nightTo, nightRate);

        /// <summary>0 by day, 1 at night, in between at dusk and dawn.</summary>
        public float NightAmount(float hour)
        {
            return hour >= 12f ? Mathf.InverseLerp(duskFrom, duskTo, hour) : 1f - Mathf.InverseLerp(dawnFrom, dawnTo, hour);
        }
    }
}
