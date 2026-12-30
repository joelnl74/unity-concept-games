using ConceptGames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OrangutanSandbox
{
    /// <summary>
    /// Lets the player feel the key moments in the controller they hold. Silent while they play with keyboard and mouse, and
    /// the motors stop by themselves on pause, on losing focus, when the scene closes and when the controller goes.
    /// </summary>
    public sealed class PlayerRumble : MonoBehaviour
    {
        [SerializeField] private RumbleConfig config;
        [SerializeField] private SandboxFeedback feedback;
        [SerializeField] private PlayerInputReader player;

        private UnityEngine.InputSystem.Gamepad pad;
        private float low, high, secondsLeft;

        public bool IsRunning => pad != null;

        /// <summary>The person at this machine plays another orangutan now.</summary>
        public void Follow(PlayerInputReader reader)
        {
            Stop();
            player = reader;
        }

        private void OnEnable()
        {
            feedback.Happened += OnHappened;
            ConceptRuntime.PauseChanged += OnPauseChanged;
        }

        private void OnDisable()
        {
            feedback.Happened -= OnHappened;
            ConceptRuntime.PauseChanged -= OnPauseChanged;
            Stop();
        }

        private void Update()
        {
            if (pad == null)
            {
                return;
            }
            secondsLeft -= Time.unscaledDeltaTime;
            if (secondsLeft <= 0f || player.LastDevice != pad || !player.HasFocus)
            {
                Stop();
            }
        }

        // the last frame before the game stops running in the background, so it cannot wait for Update
        private void OnApplicationFocus(bool focus)
        {
            if (!focus)
            {
                Stop();
            }
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                Stop();
            }
        }

        private void OnPauseChanged(bool isPaused)
        {
            if (isPaused)
            {
                Stop();
            }
        }

        private void OnHappened(Moment moment, float speed)
        {
            float strength = player.Options.Rumble;
            if (strength <= 0f || !player.HasFocus || ConceptRuntime.Paused || player.LastDevice is not UnityEngine.InputSystem.Gamepad now
                || !config.TryGet(moment, speed, out float moreLow, out float moreHigh, out float seconds))
            {
                return;
            }
            if (now != pad)
            {
                Stop();
                pad = now;
            }
            low = Mathf.Max(low, moreLow * strength);
            high = Mathf.Max(high, moreHigh * strength);
            secondsLeft = Mathf.Max(secondsLeft, seconds);
            pad.SetMotorSpeeds(low, high);
        }

        private void Stop()
        {
            if (pad != null && pad.added)
            {
                pad.SetMotorSpeeds(0f, 0f);
            }
            pad = null;
            low = high = secondsLeft = 0f;
        }
    }
}
