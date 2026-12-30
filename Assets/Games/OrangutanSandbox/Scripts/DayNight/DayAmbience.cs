using ConceptGames;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Fades the background sounds into each other by the day clock: birds in the morning, gulls and harbour by day, a calm
    /// evening, crickets at night. It follows the sound setting. A loop nobody hears is stopped and starts again when needed.
    /// </summary>
    public sealed class DayAmbience : MonoBehaviour
    {
        private const float Silent = 0.001f;

        [SerializeField] private DayClock clock;
        [SerializeField] private DayAmbienceConfig config;
        [Tooltip("Plays the harbour loop, which this only turns up and down.")]
        [SerializeField] private SandboxAudio sound;
        [Tooltip("One per loop in the config, in the same order.")]
        [SerializeField] private AudioSource[] sources = new AudioSource[0];

        private bool[] isOn;

        private void Awake()
        {
            isOn = new bool[sources.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                sources[i].clip = config[i].Clip;
                sources[i].loop = true;
                sources[i].volume = 0f;
            }
        }

        private void Update()
        {
            float hour = clock.Hour;
            sound.SetBayShare(config.BayShare(hour));
            for (int i = 0; i < sources.Length; i++)
            {
                float volume = config.Volume(i, hour) * ConceptSettings.Sfx;
                bool isHeard = volume > Silent;
                if (isHeard != isOn[i])
                {
                    isOn[i] = isHeard;
                    if (isHeard)
                    {
                        sources[i].Play();
                    }
                    else
                    {
                        sources[i].Stop();
                    }
                }
                sources[i].volume = isHeard ? volume : 0f;
            }
        }
    }
}
