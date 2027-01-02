using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>All sounds and music, and how loud they are beside each other.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Sound", fileName = "SoundConfig")]
    public sealed class SoundConfig : ScriptableObject
    {
        [SerializeField, Tooltip("In the order of SoundKind.")]
        private SoundCue[] cues;
        [SerializeField, Range(0f, 1f), Tooltip("Spells of your friends, beside your own.")]
        private float friendsVolume = 0.45f;
        [SerializeField, Min(1f), Tooltip("A spell this large or larger also booms, metres.")]
        private float boomRadius = 3.4f;
        [SerializeField, Min(1), Tooltip("A combo with this many marks gets the big chime.")]
        private int bigComboMarks = 4;
        [SerializeField, Range(0f, 1f), Tooltip("How far to the left or right a sound at the edge of the screen comes from.")]
        private float width = 0.5f;

        [Header("Music")]
        [SerializeField, Tooltip("In the order of the rooms in SwarmConfig.")]
        private AudioClip[] roomMusic;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;
        [SerializeField, Range(0f, 1f), Tooltip("Part of the music volume while nobody attacks.")]
        private float calmShare = 0.6f;
        [SerializeField, Min(0.1f), Tooltip("From one music to the next, seconds.")]
        private float fadeSeconds = 1.5f;

        public float FriendsVolume => friendsVolume;
        public float BoomRadius => boomRadius;
        public int BigComboMarks => bigComboMarks;
        public float Width => width;
        public float MusicVolume => musicVolume;
        public float CalmShare => calmShare;
        public float FadeSeconds => fadeSeconds;
        public int CueCount => cues.Length;

        public SoundCue Of(SoundKind kind) => cues[(int)kind];

        public AudioClip MusicOf(int room) => roomMusic[room];
    }
}
