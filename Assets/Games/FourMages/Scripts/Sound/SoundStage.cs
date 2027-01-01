using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A fixed number of loudspeakers. When all are busy the oldest sound stops.</summary>
    public sealed class SoundStage : MonoBehaviour, ISoundStage
    {
        [SerializeField] private SoundConfig config;
        [SerializeField] private AudioSource[] speakers;
        [SerializeField, Tooltip("Left and right are seen from here.")]
        private Camera view;

        private float[] lastTimes;
        private int next;

        private void Awake()
        {
            lastTimes = new float[config.CueCount];
            for (int i = 0; i < lastTimes.Length; i++)
            {
                lastTimes[i] = float.NegativeInfinity;
            }
        }

        public void Play(SoundKind kind, Vector2 place, float share = 1f)
        {
            SoundCue cue = config.Of(kind);
            float now = Time.time;
            if (now - lastTimes[(int)kind] < cue.GapSeconds)
            {
                return;
            }
            lastTimes[(int)kind] = now;
            AudioSource speaker = speakers[next];
            next = (next + 1) % speakers.Length;
            speaker.clip = cue.Clips[Random.Range(0, cue.Clips.Length)];
            speaker.volume = cue.Volume * share * ConceptSettings.Master * ConceptSettings.Sfx;
            speaker.pitch = 1f + Random.Range(-cue.PitchSpread, cue.PitchSpread);
            float halfScreen = view.orthographicSize * view.aspect;
            speaker.panStereo = Mathf.Clamp((place.x - view.transform.position.x) / halfScreen, -1f, 1f) * config.Width;
            speaker.Play();
        }
    }
}
