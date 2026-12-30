using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Which groups of lamps there are, and how many real lights may burn at the same time.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Town Lamps Config", fileName = "TownLampsConfig")]
    public sealed class TownLampsConfig : ScriptableObject
    {
        [SerializeField] private LampGroup[] groups = Array.Empty<LampGroup>();

        [Header("Real lights")]
        [Tooltip("Only this many, the nearest ones. The others still glow, they just light nothing.")]
        [SerializeField, Range(0, 32)] private int mostLights = 12;
        [Tooltip("Metres in front of the camera from where the distance counts, because lamps behind it are not seen.")]
        [SerializeField, Min(0f)] private float ahead = 12f;
        [Tooltip("A light further away than this is off, m.")]
        [SerializeField, Min(1f)] private float farthest = 60f;
        [Tooltip("Metres over which a light fades in as you come nearer.")]
        [SerializeField, Min(0.1f)] private float fade = 12f;

        public ReadOnlySpan<LampGroup> Groups => groups;
        public int MostLights => mostLights;
        public float Ahead => ahead;
        public float Farthest => farthest;
        public float Fade => fade;
    }
}
