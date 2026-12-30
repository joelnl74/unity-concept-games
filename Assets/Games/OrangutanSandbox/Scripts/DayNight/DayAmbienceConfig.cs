using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>The background sounds of the town and how loud each is at every hour.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Day Ambience", fileName = "DayAmbience")]
    public sealed class DayAmbienceConfig : ScriptableObject
    {
        [Serializable]
        public struct Loop
        {
            [Tooltip("Made by ambience() in Art/OrangutanSandbox/osb_audio.py.")]
            public AudioClip Clip;
            [Tooltip("Volume from hour 0 to 24, before the player's sound setting. Keep it well below the action sounds.")]
            public AnimationCurve Volume;
        }

        [Tooltip("One audio source each, in the same order, on the Day Ambience object.")]
        [SerializeField] private Loop[] loops = Array.Empty<Loop>();
        [Tooltip("Share of the harbour loop (Bay Volume in the Sound Library) from hour 0 to 24.")]
        [SerializeField] private AnimationCurve bayShare = AnimationCurve.Constant(0f, 24f, 1f);

        public int Count => loops.Length;
        public Loop this[int index] => loops[index];
        public float BayShare(float hour) => Mathf.Clamp01(bayShare.Evaluate(hour));
        public float Volume(int index, float hour) => Mathf.Clamp01(loops[index].Volume.Evaluate(hour));
    }
}
