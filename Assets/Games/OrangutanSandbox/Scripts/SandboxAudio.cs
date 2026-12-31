using ConceptGames;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>One-shots, positional sounds and background loops. What can be played, and how loud, is in the Sound Library asset.</summary>
    public class SandboxAudio : MonoBehaviour
    {
        [SerializeField] SoundLibrary library;
        [Tooltip("Copied for every sound that plays at the same time. Its rolloff and distances apply to all of them.")]
        [SerializeField] AudioSource voice;
        [Tooltip("How many sounds can play at the same time.")]
        [SerializeField, Range(1, 32)] int voices = 16;
        [SerializeField] AudioSource music;
        [SerializeField] AudioSource bay;

        public SoundLibrary Library => library;

        AudioSource[] pool;
        int next;
        float bayShare = 1f;

        public void Init()
        {
            pool = new AudioSource[voices];
            pool[0] = voice;
            for (int i = 1; i < pool.Length; i++) pool[i] = Instantiate(voice, transform);
            ConceptSettings.Changed += Volumes;
            Volumes();
        }

        void Volumes()
        {
            music.volume = library.MusicVolume * ConceptSettings.Music;
            bay.volume = library.BayVolume * bayShare * ConceptSettings.Sfx;
        }

        /// <summary>How much of the harbour is heard at this hour, 0 to 1. Set by DayAmbience.</summary>
        public void SetBayShare(float share)
        {
            if (Mathf.Approximately(share, bayShare)) return;
            bayShare = share;
            bay.volume = library.BayVolume * bayShare * ConceptSettings.Sfx;
        }

        void OnDestroy() => ConceptSettings.Changed -= Volumes;

        void Fire(AudioClip clip, Vector3 p, float volume, float blend, float jitter, float pitch = 1f)
        {
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.transform.position = p;
            s.spatialBlend = blend;
            s.pitch = pitch + Random.Range(-jitter, jitter);
            s.volume = volume * ConceptSettings.Sfx;
            s.clip = clip;
            s.Play();
        }

        void Fire(string clipName, Vector3 p, float volume, float blend, float jitter, float pitch = 1f)
        {
            if (library.TryGet(clipName, out var e)) Fire(e.Clip, p, volume * e.Volume, blend, jitter, pitch);
            else Debug.LogWarning("[OrangutanSandbox] The Sound Library has no " + clipName, library);
        }

        public void Play(string clipName, float volume = 1f, float jitter = 0.05f) => Fire(clipName, Vector3.zero, volume, 0f, jitter);
        /// <summary>For notes: 2 is an octave higher.</summary>
        public void PlayNote(string clipName, float volume, float pitch) => Fire(clipName, Vector3.zero, volume, 0f, 0f, pitch);
        public void PlayAt(string clipName, Vector3 p, float volume = 1f, float jitter = 0.1f) => Fire(clipName, p, volume, 1f, jitter);
        public void PlayAt(AudioClip clip, Vector3 p, float volume = 1f, float jitter = 0.1f)
        {
            if (clip != null) Fire(clip, p, volume * library.VolumeOf(clip), 1f, jitter);
        }
    }
}
