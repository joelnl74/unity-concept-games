using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ConceptGames.FourMages
{
    /// <summary>Lets the controller shake for what happens to your own mage.</summary>
    public sealed class PadRumble : MonoBehaviour
    {
        /// <summary>The light motor feels weaker than the heavy one, so it gets a part of the strength.</summary>
        private const float LightMotorShare = 0.6f;

        [SerializeField] private RumbleConfig config;

        private Gamepad shaking;
        private float strength;

        private void OnDisable() => Stop();

        public void Play(IReadOnlyList<BattleEvent> events, int ownSlot)
        {
            for (int i = 0; i < events.Count; i++)
            {
                strength = Mathf.Max(strength, StrengthOf(events[i], ownSlot));
            }
        }

        /// <param name="pad">Null with mouse and keyboard.</param>
        public void Show(Gamepad pad, float deltaSeconds)
        {
            if (pad != shaking || ConceptRuntime.Paused || !ConceptSettings.ScreenShake)
            {
                Stop();
            }
            if (strength <= 0f || pad == null)
            {
                strength = 0f;
                return;
            }
            strength = Mathf.Max(0f, strength - deltaSeconds / config.FadeSeconds);
            shaking = pad;
            pad.SetMotorSpeeds(strength, strength * LightMotorShare);
        }

        private float StrengthOf(in BattleEvent happened, int ownSlot)
        {
            switch (happened.Kind)
            {
                case BattleEventKind.MageHurt when happened.Slot == ownSlot:
                    return config.Hurt;
                case BattleEventKind.MageFell when happened.Slot == ownSlot:
                    return config.Fallen;
                case BattleEventKind.ThreatLanded when happened.Enemy == EnemyKind.Boss:
                    return config.Slam;
                case BattleEventKind.Combo when happened.IsPartyCombo && happened.Slot == ownSlot:
                    return config.Combo;
                default:
                    return 0f;
            }
        }

        private void Stop()
        {
            strength = 0f;
            shaking?.ResetHaptics();
            shaking = null;
        }
    }
}
