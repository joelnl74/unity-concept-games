using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Every sound the game plays by name, with a volume for each. Clips are made by Art/OrangutanSandbox/osb_audio.py.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Sound Library", fileName = "SoundLibrary")]
    public class SoundLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public AudioClip Clip;
            [Range(0f, 2f)] public float Volume = 1f;
        }

        [Tooltip("A sound is played by the name of its clip.")]
        public List<Entry> Sounds = new List<Entry>();

        [Header("Background, at full volume settings")]
        [Range(0f, 1f)] public float MusicVolume = 0.26f;
        [Range(0f, 1f)] public float BayVolume = 0.30f;

        Dictionary<string, Entry> byName;
        Dictionary<AudioClip, Entry> byClip;      // the name of a clip is a new string every time

        public bool TryGet(string clipName, out Entry entry)
        {
            Index();
            return byName.TryGetValue(clipName, out entry);
        }

        public float VolumeOf(AudioClip clip)
        {
            Index();
            return byClip.TryGetValue(clip, out var e) ? e.Volume : 1f;
        }

        void Index()
        {
            if (byName != null) return;
            byName = new Dictionary<string, Entry>(Sounds.Count);
            byClip = new Dictionary<AudioClip, Entry>(Sounds.Count);
            foreach (var s in Sounds) if (s.Clip != null) byName[s.Clip.name] = byClip[s.Clip] = s;
        }

        void OnEnable() => byName = null;
        void OnValidate() => byName = null;
    }
}
