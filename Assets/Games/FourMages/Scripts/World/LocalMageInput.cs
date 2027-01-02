using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Turns keys and sticks into the command of your mage. Presses wait in line and go in the order you made
    /// them, so typing faster than the fight steps never loses or swaps an element.
    /// </summary>
    public sealed class LocalMageInput : MonoBehaviour
    {
        private const int LongestQueue = 8;
        private const string StartAction = "Start";
        private const string PauseAction = "Pause";
        private const string BackAction = "Back";
        private const string ClassAction = "ChangeClass";
        private const string PointerAction = "Pointer";
        /// <summary>A mouse that lies still may tremble this much, pixels.</summary>
        private const float PointerRest = 3f;

        [SerializeField] private InputActionAsset controls;
        [SerializeField] private Camera view;
        [SerializeField] private PadAimConfig padAim;
        [SerializeField, Min(0.1f), Tooltip("Hold the button to point out for so long to call the big spell of the party, seconds.")]
        private float teamUpHoldSeconds = 0.4f;

        private readonly Queue<Press> presses = new Queue<Press>(LongestQueue);
        private InputActionMap map;
        private InputAction move;
        private InputAction aimStick;
        private InputAction pointer;
        private InputAction pointOut;
        private float pointOutSince = -1f;
        private Vector2? lastPointer;
        private PadAim aim;
        private int lastPauseFrame = -1;

        /// <summary>The key to start the swarm was pressed.</summary>
        public event Action StartRequested;

        /// <summary>Open the menu, or close what is open.</summary>
        public event Action PauseRequested;

        /// <summary>Play the other class. Means something before the first fight only.</summary>
        public event Action ClassRequested;

        /// <summary>One of the four buttons for elements or weapons, 0 to 3. The fight gets it as well.</summary>
        public event Action<int> RunePressed;

        /// <summary>You changed between a controller and mouse and keyboard.</summary>
        public event Action DeviceChanged;

        /// <summary>The controller you play with. Null with mouse and keyboard.</summary>
        public Gamepad Pad { get; private set; }

        private enum Press
        {
            Fire,
            Water,
            Storm,
            Earth,
            CastForward,
            CastAround,
            Dodge,
            PointOut
        }

        private void Awake()
        {
            map = controls.FindActionMap("Mage", true);
            move = map.FindAction("Move", true);
            aimStick = map.FindAction("AimStick", true);
            pointer = map.FindAction(PointerAction, true);
            pointOut = map.FindAction(nameof(Press.PointOut), true);
            aim = new PadAim(padAim.ToSettings());
            Pad = FindPadInUse();
        }

        private void OnEnable()
        {
            map.actionTriggered += OnAction;
            InputSystem.onDeviceChange += OnConnectionChange;
            map.Enable();
        }

        private void OnDisable()
        {
            map.actionTriggered -= OnAction;
            InputSystem.onDeviceChange -= OnConnectionChange;
            map.Disable();
        }

        // On a Steam Deck the controller can come a moment after the game
        private void OnConnectionChange(InputDevice device, InputDeviceChange change)
        {
            if (change == InputDeviceChange.Added && device is Gamepad pad && Pad == null && PadButtons.IsSteamDeck)
            {
                Use(pad);
            }
        }

        // After a new start of the scene you still hold the same thing
        private static Gamepad FindPadInUse()
        {
            Gamepad pad = Gamepad.current;
            if (pad == null || PadButtons.IsSteamDeck)
            {
                return pad;
            }
            double others = Math.Max(Keyboard.current?.lastUpdateTime ?? 0d, Mouse.current?.lastUpdateTime ?? 0d);
            return pad.lastUpdateTime > others ? pad : null;
        }

        private void Use(Gamepad pad)
        {
            if (pad == Pad)
            {
                return;
            }
            Pad = pad;
            DeviceChanged?.Invoke();
        }

        /// <summary>The command for the next step of the fight. Takes one press out of the line.</summary>
        public MageCommand NextCommand(Mage mage, EnemyCrowd crowd)
        {
            Vector2 walk = move.ReadValue<Vector2>();
            var command = new MageCommand { Move = walk, AimPoint = FindAimPoint(mage, crowd, walk), TeamUp = IsCallingTeamUp() };
            if (presses.Count == 0)
            {
                return command;
            }
            bool isCast = presses.Peek() == Press.CastForward || presses.Peek() == Press.CastAround;
            if (isCast && !mage.IsDown && !mage.CanCast)
            {
                return command;
            }
            Fill(ref command, presses.Dequeue());
            return command;
        }

        /// <summary>True once for every time the button is held long enough.</summary>
        private bool IsCallingTeamUp()
        {
            if (!pointOut.IsPressed())
            {
                pointOutSince = -1f;
                return false;
            }
            if (pointOutSince < 0f)
            {
                pointOutSince = Time.unscaledTime;
            }
            bool isHeld = Time.unscaledTime - pointOutSince >= teamUpHoldSeconds;
            pointOutSince = isHeld ? float.MaxValue : pointOutSince;
            return isHeld;
        }

        private static void Fill(ref MageCommand command, Press press)
        {
            switch (press)
            {
                case Press.CastForward:
                    command.CastForward = true;
                    break;
                case Press.CastAround:
                    command.CastAround = true;
                    break;
                case Press.Dodge:
                    command.Dodge = true;
                    break;
                case Press.PointOut:
                    command.PointOut = true;
                    break;
                default:
                    command.Rune = (Element)press;
                    break;
            }
        }

        private void OnAction(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }
            string action = context.action.name;
            if (action != PointerAction)
            {
                Use(context.control.device as Gamepad);
            }
            bool isPaused = ConceptRuntime.Paused;
            if (action == ClassAction && !isPaused)
            {
                ClassRequested?.Invoke();
                return;
            }
            if (action == PauseAction || (isPaused && (action == BackAction || ((action == StartAction || action == ClassAction) && Pad != null))))
            {
                lastPauseFrame = Time.frameCount;
                PauseRequested?.Invoke();
                return;
            }
            // The button that closed the menu does nothing else
            if (isPaused || lastPauseFrame == Time.frameCount)
            {
                return;
            }
            if (action == StartAction)
            {
                StartRequested?.Invoke();
                return;
            }
            if (presses.Count < LongestQueue && Enum.TryParse(action, out Press press))
            {
                presses.Enqueue(press);
                if (press <= Press.Earth)
                {
                    RunePressed?.Invoke((int)press);
                }
            }
        }

        private Vector2 FindAimPoint(Mage mage, EnemyCrowd crowd, Vector2 walk)
        {
            Vector2 pointed = pointer.ReadValue<Vector2>();
            if (lastPointer.HasValue && (pointed - lastPointer.Value).magnitude > PointerRest)
            {
                Use(null);
            }
            if (!lastPointer.HasValue || Pad == null || (pointed - lastPointer.Value).magnitude > PointerRest)
            {
                lastPointer = pointed;
            }
            return Pad != null
                ? aim.Find(crowd, mage, aimStick.ReadValue<Vector2>(), walk)
                : (Vector2)view.ScreenToWorldPoint(pointed);
        }
    }
}
