using System;
using ConceptGames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OrangutanSandbox
{
    /// <summary>
    /// What the person at this machine does besides playing: pause and debug keys, menus that hold back the game's input, and a
    /// controller that comes loose. One per machine, whatever the number of players.
    /// </summary>
    [DefaultExecutionOrder(-80)]        // after the reader, before the orangutan: a pause and a jump in one frame is a pause
    public sealed class LocalPlayerInput : MonoBehaviour
    {
        [SerializeField] private SandboxGame game;
        [SerializeField, Tooltip("The reader on the orangutan this person plays.")]
        private PlayerInputReader player;
        [SerializeField, Tooltip("Shown when the game pauses because the controller is gone.")]
        private string controllerLostText = "Controller disconnected. Plug it back in, or go on with keyboard and mouse.";
        [SerializeField, Min(1f), Tooltip("How long that stays, seconds.")]
        private float controllerLostTime = 8f;

        private PlayerActionLabels labels;
        private ConceptServices services;
        private PlayerRumble rumble;

        public PlayerInputReader Player => player;

        /// <summary>Null where nothing vibrates.</summary>
        public PlayerRumble Rumble => rumble != null || TryGetComponent(out rumble) ? rumble : null;

        /// <summary>For the HUD and menus of this person.</summary>
        public PlayerActionLabels Labels => labels ??= new PlayerActionLabels(player);

        /// <summary>Off in co-op: the other one plays on, so losing a controller only leaves this player's orangutan standing.</summary>
        public bool IsSolo { get; set; } = true;

        /// <summary>Why the game paused by itself. Null after the player did it, and once it goes on.</summary>
        public string PauseReason { get; private set; }

        /// <summary>The controller in use is gone. Carries the text to show.</summary>
        public event Action<string> ControllerLost;

        /// <summary>Next or previous page in a menu: 1 or -1.</summary>
        public event Action<int> PageTurned;

        /// <summary>The key of the backpack.</summary>
        public event Action BackpackAsked;

        /// <summary>This person plays another orangutan from now on. HUD and menus keep their labels, which follow along.</summary>
        public void Follow(PlayerInputReader reader)
        {
            if (reader == player)
            {
                return;
            }
            if (isActiveAndEnabled)
            {
                player.ControllerLost -= OnControllerLost;
                reader.ControllerLost += OnControllerLost;
            }
            reader.TakeOver(player);
            reader.StartWith(ConceptServices.Input.LastDevice);      // nobody read the old one while this window waited for the session
            player = reader;        // before the labels: who listens to them asks for the player at once
            Labels.Follow(reader);
            if (Rumble != null)
            {
                Rumble.Follow(reader);
            }
        }

        private void OnEnable()
        {
            services = ConceptServices.Ensure();
            services.LeavesKeysToGame = true;
            player.ControllerLost += OnControllerLost;
            player.StartWith(ConceptServices.Input.LastDevice);      // touched in the menu that led here
            ConceptRuntime.PauseChanged += OnPauseChanged;
        }

        private void OnDisable()
        {
            services.LeavesKeysToGame = false;
            player.ControllerLost -= OnControllerLost;
            ConceptRuntime.PauseChanged -= OnPauseChanged;
        }

        private void OnDestroy() => labels?.Dispose();

        private void Update()
        {
            var input = player.Current;
            if (input.Pause)
            {
                services.PressBack();
            }
            if (input.Debug)
            {
                services.PressDebug();
            }
            if (input.Backpack)
            {
                BackpackAsked?.Invoke();
            }
            if (input.Page != 0)
            {
                PageTurned?.Invoke(input.Page);
            }
            player.IsBlocked = game.InputBlocked;
            Labels.IsDriving = game.Ape.State == ApeState.Cart;
        }

        private void OnControllerLost(InputDevice device)
        {
            if (IsSolo && !game.InputBlocked)
            {
                PauseReason = controllerLostText;       // before the menu opens, because it says so
                services.PressBack();
                if (!ConceptRuntime.Paused)
                {
                    PauseReason = null;
                }
            }
            if (PauseReason != null)
            {
                game.Hud.Toasts.Note(controllerLostText, ToastKind.Warning);     // the pause card says it, and nobody needs to read it again afterwards
            }
            else
            {
                game.Toast(controllerLostText, ToastKind.Warning, controllerLostTime);
            }
            ControllerLost?.Invoke(controllerLostText);
        }

        private void OnPauseChanged(bool isPaused)
        {
            if (!isPaused)
            {
                PauseReason = null;
            }
        }
    }
}
