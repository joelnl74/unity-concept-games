using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ConceptGames
{
    /// <summary>
    /// The pause and debug keys, and which device the player holds. Everything that names a key gets the name here, so it is
    /// always one of the device in use. The keys of a game itself are read by that game.
    /// </summary>
    [DefaultExecutionOrder(-95)]        // before the games read their own keys: a pause and a jump in one frame is a pause
    public sealed class ConceptInput : MonoBehaviour
    {
        [SerializeField, Tooltip("Pause, debug, and one action for each kind of device to notice it.")]
        private InputActionAsset actions;
        [SerializeField] private ConceptInputConfig config;

        private readonly List<VisualElement> dressed = new();
        private readonly StringBuilder text = new();
        private InputActionAsset own;
        private InputActionMap always;
        private InputDevice lastDevice;
        private bool pausePressed, debugPressed;
        private float mouseTravel, mouseTime;

        public PromptDevice Device { get; private set; } = PromptDevice.KeyboardMouse;
        public bool IsGamepad => Device != PromptDevice.KeyboardMouse;
        public ConceptInputConfig Config => config;

        /// <summary>The device the player touched last, in whatever scene. Null before the first touch and after it was unplugged.</summary>
        public InputDevice LastDevice => lastDevice;

        /// <summary>The actions of the game that runs, for the names of its keys. Set by the game's own reader.</summary>
        public InputActionAsset GameActions { get; set; }

        public event Action DeviceChanged;

        /// <summary>The controller in use was unplugged.</summary>
        public event Action ControllerLost;

        private void Awake()
        {
            own = Instantiate(actions);
            always = own.FindActionMap("Always", true);
        }

        // Only callbacks here, nothing asks a control directly: this object outlives a test that swaps the whole Input System.
        private void OnEnable()
        {
            always["Pause"].performed += OnPause;
            always["Debug"].performed += OnDebug;
            always["AnyButton"].performed += OnButton;
            always["AnyStick"].performed += OnStick;
            always["AnyPointer"].performed += OnPointer;
            InputSystem.onDeviceChange += OnDeviceChange;
            always.Enable();
        }

        private void OnDisable()
        {
            always.Disable();
            InputSystem.onDeviceChange -= OnDeviceChange;
            always["Pause"].performed -= OnPause;
            always["Debug"].performed -= OnDebug;
            always["AnyButton"].performed -= OnButton;
            always["AnyStick"].performed -= OnStick;
            always["AnyPointer"].performed -= OnPointer;
        }

        private void OnDestroy() => Destroy(own);

        /// <summary>True once for each press.</summary>
        public bool TakePause()
        {
            bool was = pausePressed;
            pausePressed = false;
            return was;
        }

        public bool TakeDebug()
        {
            bool was = debugPressed;
            debugPressed = false;
            return was;
        }

        // ------------------------------------------------------------------ names of keys
        /// <summary>What to press for an action: "E", "RT". Empty when the device in use has nothing for it.</summary>
        public string LabelOf(string action)
        {
            var found = Find(action) ?? throw new ArgumentException("No action \"" + action + "\" in the actions of the game, of ConceptActions or of the project.");
            return ControlLabels.Of(found, Device);
        }

        /// <summary>Puts key names into a text: "Press {Shortcuts/Sell} to sell".</summary>
        public string Fill(string template)
        {
            if (string.IsNullOrEmpty(template) || template.IndexOf('{') < 0)
            {
                return template;
            }
            text.Clear();
            int at = 0;
            for (int open = template.IndexOf('{'); open >= 0; open = template.IndexOf('{', at))
            {
                int close = template.IndexOf('}', open);
                text.Append(template, at, open - at).Append(LabelOf(template.Substring(open + 1, close - open - 1)));
                at = close + 1;
            }
            return text.Append(template, at, template.Length - at).ToString();
        }

        /// <summary>Fills in all key names below this element, now and whenever the player changes to another device.</summary>
        public void Dress(VisualElement root)
        {
            if (!dressed.Contains(root))
            {
                dressed.Add(root);
            }
            Refresh(root);
        }

        private InputAction Find(string action)
        {
            InputAction found = GameActions != null ? GameActions.FindAction(action) : null;
            found ??= own.FindAction(action);
            return found ?? (InputSystem.actions != null ? InputSystem.actions.FindAction(action) : null);
        }

        private void Refresh(VisualElement root)
        {
            root.Query<KeyHint>().ForEach(hint => hint.Refresh(this));
            root.Query<KeyText>().ForEach(label => label.Refresh(this));
        }

        // ------------------------------------------------------------------ which device
        private void OnPause(InputAction.CallbackContext context) => pausePressed = true;

        private void OnDebug(InputAction.CallbackContext context) => debugPressed = true;

        private void OnButton(InputAction.CallbackContext context)
        {
            if (context.ReadValueAsButton())
            {
                Use(context.control.device);
            }
        }

        private void OnStick(InputAction.CallbackContext context)
        {
            if (context.ReadValue<Vector2>().magnitude > config.StickSwitch)
            {
                Use(context.control.device);
            }
        }

        /// <summary>A knock against the table is a few counts. Reaching for the mouse is a movement that goes on.</summary>
        private void OnPointer(InputAction.CallbackContext context)
        {
            float now = Time.unscaledTime;
            mouseTravel = Mathf.Max(0f, mouseTravel - config.MouseSwitchCounts / config.MouseSwitchTime * (now - mouseTime));
            mouseTravel += context.ReadValue<Vector2>().magnitude;
            mouseTime = now;
            if (mouseTravel >= config.MouseSwitchCounts)
            {
                mouseTravel = 0f;
                Use(context.control.device);
            }
        }

        private void Use(InputDevice device)
        {
            lastDevice = device;
            SetFamily(ControlLabels.FamilyOf(device));
        }

        private void SetFamily(PromptDevice family)
        {
            if (family == Device)
            {
                return;
            }
            Device = family;
            dressed.RemoveAll(root => root.panel == null);      // its scene is gone
            dressed.ForEach(Refresh);
            DeviceChanged?.Invoke();
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device != lastDevice || change != InputDeviceChange.Removed && change != InputDeviceChange.Disconnected)
            {
                return;
            }
            lastDevice = null;
            if (device is Gamepad)
            {
                SetFamily(PromptDevice.KeyboardMouse);      // prompts for buttons that are not there help nobody
                ControllerLost?.Invoke();
            }
        }
    }
}
