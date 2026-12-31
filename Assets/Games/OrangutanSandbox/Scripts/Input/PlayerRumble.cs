using ConceptGames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OrangutanSandbox
{
    /// <summary>
    /// Lets the player feel the key moments in the controller they hold. Silent while they play with keyboard and mouse, and
    /// the motors stop by themselves in the menu, on losing focus, when the scene or the window closes and when the controller goes.
    /// </summary>
    public sealed class PlayerRumble : MonoBehaviour
    {
        [SerializeField] private RumbleConfig config;
        [SerializeField] private SandboxFeedback feedback;
        [SerializeField] private PlayerInputReader player;

        private UnityEngine.InputSystem.Gamepad pad;
        private float low, high, secondsLeft;
        private bool isSample;

        public bool IsRunning => pad != null;
        public RumbleConfig Config => config;

        /// <summary>Shows how strong the chosen strength is. The only thing that can be felt in a menu.</summary>
        public void PlaySample()
        {
            Stop();
            Shake(config.Sample.Low, config.Sample.High, config.Sample.Seconds);
            isSample = IsRunning;
        }

        /// <summary>The person at this machine plays another orangutan now.</summary>
        public void Follow(PlayerInputReader reader)
        {
            Stop();
            player = reader;
        }

        private void OnEnable()
        {
            feedback.Happened += OnHappened;
            feedback.Landed += OnLanded;
            feedback.Rewarded += OnRewarded;
            ConceptRuntime.PauseChanged += OnPauseChanged;
        }

        private void OnDisable()
        {
            feedback.Happened -= OnHappened;
            feedback.Landed -= OnLanded;
            feedback.Rewarded -= OnRewarded;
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
            // with two players the menu does not stop the time, so a blocked player counts as paused
            if (secondsLeft <= 0f || player.LastDevice != pad || !player.HasFocus || player.IsBlocked && !isSample)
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

        private void OnApplicationQuit() => Stop();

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
            if (CanFeel && config.TryGet(moment, speed, out float moreLow, out float moreHigh, out float seconds))
            {
                Shake(moreLow, moreHigh, seconds);
            }
        }

        private void OnLanded(float speed)
        {
            if (CanFeel && config.TryGetLanding(speed, out float moreLow, out float moreHigh, out float seconds))
            {
                Shake(moreLow, moreHigh, seconds);
            }
        }

        private void OnRewarded(bool isBig)
        {
            if (CanFeel)
            {
                RumblePulse pulse = isBig ? config.Find : config.Coin;
                Shake(pulse.Low, pulse.High, pulse.Seconds);
            }
        }

        private bool CanFeel => !ConceptRuntime.Paused && !player.IsBlocked;

        private void Shake(float moreLow, float moreHigh, float seconds)
        {
            float strength = player.Options.Rumble;
            if (strength <= 0f || !player.HasFocus || player.LastDevice is not UnityEngine.InputSystem.Gamepad now)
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
            isSample = false;
        }
    }
}
