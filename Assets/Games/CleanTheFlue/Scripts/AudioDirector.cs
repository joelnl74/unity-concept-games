using ConceptGames;
using UnityEngine;

namespace CleanTheFlue
{
    /// <summary>Music, ambience, the brush loop and pooled one-shot effects.</summary>
    public class AudioDirector : MonoBehaviour
    {
        AudioSource music, wind, brush;
        AudioSource[] pool;
        int next;
        float brushTarget;
        public bool MusicOn { get; private set; } = true;

        public void Init()
        {
            music = Loop("music_loop", 0.32f * ConceptSettings.Music);
            wind = Loop("wind_loop", 0.22f * ConceptSettings.Sfx);
            ConceptSettings.Changed += ApplyVolumes;
            brush = Loop("brush_loop", 0f);
            pool = new AudioSource[12];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = gameObject.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
            }
        }

        AudioSource Loop(string clip, float volume)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = GameAssets.Clip(clip);
            s.loop = true;
            s.volume = volume;
            s.playOnAwake = false;
            if (s.clip != null) s.Play();
            return s;
        }

        /// <summary>One-shot with optional random pitch, so repeated sounds don't machine-gun.</summary>
        public void Play(string clip, float volume = 1f, float pitchJitter = 0f, float pitch = 1f)
        {
            var c = GameAssets.Clip(clip);
            if (c == null) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.pitch = pitch + Random.Range(-pitchJitter, pitchJitter);
            s.volume = volume * ConceptSettings.Sfx;
            s.clip = c;
            s.Play();
        }

        /// <summary>0..1 how hard the player is scrubbing; the loop fades toward it.</summary>
        public void SetBrush(float amount, float pitch)
        {
            brushTarget = amount;
            if (brush != null) brush.pitch = pitch;
        }

        public void ToggleMusic()
        {
            MusicOn = !MusicOn;
            if (music != null) music.mute = !MusicOn;
        }

        void ApplyVolumes()
        {
            if (music != null) music.volume = 0.32f * ConceptSettings.Music;
            if (wind != null) wind.volume = 0.22f * ConceptSettings.Sfx;
        }

        void OnDestroy() { ConceptSettings.Changed -= ApplyVolumes; }

        void Update()
        {
            if (brush != null)
                brush.volume = Mathf.MoveTowards(brush.volume, brushTarget * 0.55f * ConceptSettings.Sfx, Time.unscaledDeltaTime * 3f);
        }
    }
}
