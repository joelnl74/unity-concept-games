using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One short sound: what it sounds like, how loud it is and how often it may play.</summary>
    [Serializable]
    public sealed class SoundCue
    {
        [SerializeField, Tooltip("One of these, by chance.")]
        private AudioClip[] clips;
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField, Range(0f, 0.5f), Tooltip("How much higher or lower it may be each time, as a part of its pitch.")]
        private float pitchSpread = 0.06f;
        [SerializeField, Min(0f), Tooltip("Not again within this time, seconds. Keeps a hundred skeletons from becoming noise.")]
        private float gapSeconds = 0.05f;

        public AudioClip[] Clips => clips;
        public float Volume => volume;
        public float PitchSpread => pitchSpread;
        public float GapSeconds => gapSeconds;
    }
}
