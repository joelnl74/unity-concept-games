using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace OrangutanSandbox
{
    /// <summary>
    /// Reads the devices of one player, once a frame, into <see cref="Current"/>. Every player has their own copy of the
    /// actions, so two of these never see each other's devices or bindings. Switched off it stays at rest: that is how the
    /// orangutan of somebody else on the network looks to this machine.
    /// </summary>
    [DefaultExecutionOrder(-90)]        // after the game, before anything that acts on input
    [DisallowMultipleComponent]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField, Tooltip("Shared asset. This player gets a copy when the game starts.")]
        private InputActionAsset actions;
        [SerializeField] private PlayerInputConfig config;

        private InputActionAsset own;
        private InputActionMap gameplayMap, cartMap, alwaysMap, uiMap;
        private InputAction move, look, traverse, drop, interact, use, callCart, aim, turnCamera;
        private InputAction steer, throttle, brake, handbrake, cartUse;
        private InputAction pause, debug, backpack, anyButton, anyStick, anyPointer, previousPage, nextPage;
        private InputDevice[] assigned;
        private InputDevice touched;
        private bool isUseLatched, isHandbrakeLatched, isTraverseLatched;
        private bool isBlocked;
        private float mouseTravel;

        /// <summary>What the player wants in this frame.</summary>
        public InputFrame Current { get; private set; }

        /// <summary>The kind of device they touched last. Prompts show the keys or buttons of this one.</summary>
        public PromptDevice Device { get; private set; } = PromptDevice.KeyboardMouse;

        /// <summary>The device itself. Null until something is touched and after it is unplugged.</summary>
        public InputDevice LastDevice { get; private set; }

        public bool HasFocus { get; private set; } = true;

        public PlayerInputConfig Config => config;
        public InputOptions Options { get; private set; }
        public InputRebinds Rebinds { get; private set; }

        /// <summary>This player's copy of the actions. Look things up in it, but leave switching maps on and off to this component.</summary>
        public InputActionAsset Actions
        {
            get
            {
                Prepare();
                return own;
            }
        }

        /// <summary>The player touched another kind of device than before.</summary>
        public event Action DeviceChanged;

        /// <summary>The controller this player was using is gone.</summary>
        public event Action<InputDevice> ControllerLost;

        /// <summary>
        /// On while a menu is open: the game gets nothing, the menu keys work. A button held when it goes off again has to be
        /// pressed anew, so confirming "Resume" does not make the orangutan jump.
        /// </summary>
        public bool IsBlocked
        {
            get => isBlocked;
            set
            {
                if (isBlocked == value)
                {
                    return;
                }
                isBlocked = value;
                LetGo();
                SwitchMaps();
            }
        }

        private void Awake() => Prepare();

        private void OnEnable()
        {
            anyButton.performed += OnAnyButton;
            InputSystem.onDeviceChange += OnDeviceChange;
            SwitchMaps();
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            anyButton.performed -= OnAnyButton;
            LetGo();
            SwitchMaps();
        }

        private void OnDestroy()
        {
            if (own != null)
            {
                own.Disable();
                Destroy(own);
            }
        }

        private void OnApplicationFocus(bool focus)
        {
            HasFocus = focus;
            LetGo();
            SwitchMaps();
        }

        private void Update() => Sample();

        /// <summary>Makes the copy of the actions. Safe to call early, for those who need labels before this component wakes up.</summary>
        public void Prepare()
        {
            if (own != null)
            {
                return;
            }
            own = Instantiate(actions);
            own.name = actions.name + " (" + name + ")";
            gameplayMap = own.FindActionMap(InputNames.GameplayMap, true);
            cartMap = own.FindActionMap(InputNames.CartMap, true);
            alwaysMap = own.FindActionMap(InputNames.AlwaysMap, true);
            uiMap = own.FindActionMap(InputNames.UiMap, true);
            move = own.FindAction(InputNames.Move, true);
            look = own.FindAction(InputNames.Look, true);
            traverse = own.FindAction(InputNames.Traverse, true);
            drop = own.FindAction(InputNames.Drop, true);
            interact = own.FindAction(InputNames.Interact, true);
            use = own.FindAction(InputNames.Use, true);
            callCart = own.FindAction(InputNames.CallCart, true);
            aim = own.FindAction(InputNames.Aim, true);
            turnCamera = own.FindAction(InputNames.TurnCamera, true);
            steer = own.FindAction(InputNames.Steer, true);
            throttle = own.FindAction(InputNames.Throttle, true);
            brake = own.FindAction(InputNames.Brake, true);
            handbrake = own.FindAction(InputNames.Handbrake, true);
            cartUse = own.FindAction(InputNames.CartUse, true);
            pause = own.FindAction(InputNames.Pause, true);
            debug = own.FindAction(InputNames.Debug, true);
            backpack = own.FindAction(InputNames.Backpack, true);
            anyButton = own.FindAction(InputNames.AnyButton, true);
            anyStick = own.FindAction(InputNames.AnyStick, true);
            anyPointer = own.FindAction(InputNames.AnyPointer, true);
            previousPage = own.FindAction(InputNames.PreviousPage, true);
            nextPage = own.FindAction(InputNames.NextPage, true);
            Options = new InputOptions();
            Rebinds = new InputRebinds(own);
            Rebinds.Load();
        }

        /// <summary>The same person plays with this one from now on, so it takes over their keys, speeds and other choices.</summary>
        public void TakeOver(PlayerInputReader from)
        {
            Prepare();
            from.Prepare();
            Options.CopyFrom(from.Options);
            Rebinds.CopyFrom(from.Rebinds);
            StartWith(from.LastDevice);
        }

        /// <summary>
        /// The player was using this one before, in a menu or with another orangutan, so the first prompts are for it. Does nothing
        /// when it is null, gone, or not one of this player's.
        /// </summary>
        public void StartWith(InputDevice device)
        {
            Prepare();
            bool isHere = device != null && InputSystem.GetDeviceById(device.deviceId) == device;
            if (isHere && device != LastDevice && (assigned == null || Array.IndexOf(assigned, device) >= 0))
            {
                SetDevice(device, PromptDevices.Of(device));
            }
        }

        /// <summary>
        /// Gives this player these devices and no others. Without a call, or with null, they may use everything that is
        /// plugged in, which is right as long as one person plays at this machine.
        /// </summary>
        public void AssignDevices(params InputDevice[] devices)
        {
            Prepare();
            assigned = devices;
            LetGo();
            own.devices = devices == null ? null : new ReadOnlyArray<InputDevice>(devices);
        }

        /// <summary>A toggled hold ends when there is nothing left to hold it for. Called by the orangutan every frame.</summary>
        public void SetContext(bool isDriving, bool holdsTool, bool isOffTheGround)
        {
            isTraverseLatched &= isOffTheGround;
            isHandbrakeLatched &= isDriving;
            isUseLatched &= holdsTool;
        }

        /// <summary>Fills <see cref="Current"/>. Update does this; only tests call it themselves.</summary>
        public void Sample()
        {
            NoticeDevice(Time.unscaledDeltaTime);
            var frame = new InputFrame();
            if (HasFocus)
            {
                frame.Pause = pause.WasPressedThisFrame();
                frame.Debug = debug.WasPressedThisFrame();
                frame.Backpack = backpack.WasPressedThisFrame() && !(isBlocked && IsMenuControl(backpack.activeControl));
                if (isBlocked)
                {
                    frame.Page = (nextPage.WasPressedThisFrame() ? 1 : 0) - (previousPage.WasPressedThisFrame() ? 1 : 0);
                }
                else
                {
                    ReadGameplay(ref frame);
                    ReadCart(ref frame);
                }
            }
            Current = frame;
        }

        /// <summary>A player can give the backpack a key that already moves, confirms or turns pages in the menus. There it keeps doing that.</summary>
        private bool IsMenuControl(InputControl control)
        {
            if (control == null)
            {
                return false;
            }
            foreach (InputAction action in uiMap.actions)
            {
                foreach (InputControl other in action.controls)
                {
                    if (other == control || other == control.parent && other is not InputDevice)
                    {
                        return true;
                    }
                }
            }
            return control is UnityEngine.InputSystem.Controls.KeyControl { keyCode: Key.Tab };      // UI Toolkit listens to this one by itself
        }

        // ------------------------------------------------------------------ reading
        private void ReadGameplay(ref InputFrame frame)
        {
            frame.Move = Longest(Keys(move), Stick(move, config.Move));
            ReadLook(ref frame);
            frame.Traverse = ReadTraverse();
            frame.Drop = drop.WasPressedThisFrame();
            frame.Interact = interact.WasPressedThisFrame();
            frame.CallCart = callCart.WasPressedThisFrame();
            frame.Aim = aim.WasPressedThisFrame();
            frame.TurnCamera = turnCamera.WasPressedThisFrame();
            bool usePressed = use.WasPressedThisFrame(), cartUsePressed = cartUse.WasPressedThisFrame();
            if (Options.ToggleUse && (usePressed || cartUsePressed))
            {
                isUseLatched = !isUseLatched;
            }
            frame.Use = new ButtonInput { Pressed = usePressed, Held = Options.ToggleUse ? isUseLatched : use.IsPressed() };
            frame.CartUse = new ButtonInput { Pressed = cartUsePressed, Held = Options.ToggleUse ? isUseLatched : cartUse.IsPressed() };
        }

        /// <summary>Toggled, the press that ends it is only that: the game sees the button come up.</summary>
        private ButtonInput ReadTraverse()
        {
            bool isPressed = traverse.WasPressedThisFrame();
            if (Options.KeepMoving != KeepMovingMode.Toggle)
            {
                return new ButtonInput { Pressed = isPressed, Held = traverse.IsPressed() };
            }
            isTraverseLatched ^= isPressed;
            return new ButtonInput { Pressed = isPressed && isTraverseLatched, Held = isTraverseLatched };
        }

        private void ReadCart(ref InputFrame frame)
        {
            float turn = Longest(Keys(steer), Stick(steer, config.Move)).x;
            float gas = Trigger(throttle) - Trigger(brake);
            if (gas != 0f && IsFromKeys(throttle.activeControl ?? brake.activeControl))
            {
                // two keys at once count as a diagonal, which is how the cart was tuned
                var both = Vector2.ClampMagnitude(new Vector2(turn, gas), 1f);
                turn = both.x;
                gas = both.y;
            }
            frame.Steer = turn;
            frame.Throttle = gas;
            if (Options.ToggleHandbrake && handbrake.WasPressedThisFrame())
            {
                isHandbrakeLatched = !isHandbrakeLatched;
            }
            frame.Handbrake = Options.ToggleHandbrake ? isHandbrakeLatched : handbrake.IsPressed();
        }

        private void ReadLook(ref InputFrame frame)
        {
            // a mouse says how far it went since the last frame, so time plays no part in it
            var counts = Pointer(look);
            var degrees = Vector2.Scale(Vector2.Scale(counts, config.MouseDegreesPerCount), Options.MouseSpeed);
            degrees = Flip(degrees, Options.InvertMouseX, Options.InvertMouseY);

            // a stick says how fast. Real seconds: slow motion does not slow down the thumb
            var tilt = Longest(Keys(look), Stick(look, config.Look));
            float seconds = Time.timeScale > 0f ? Time.deltaTime / Time.timeScale : 0f;
            var turn = Vector2.Scale(Vector2.Scale(tilt, config.LookDegreesPerSecond), Options.StickSpeed) * seconds;
            degrees += Flip(turn, Options.InvertStickX, Options.InvertStickY);

            frame.Look = degrees;
            frame.IsLooking = counts != Vector2.zero || tilt != Vector2.zero;
        }

        private static Vector2 Flip(Vector2 v, bool x, bool y) => new(x ? -v.x : v.x, y ? -v.y : v.y);

        private static Vector2 Longest(Vector2 a, Vector2 b) => a.sqrMagnitude >= b.sqrMagnitude ? a : b;

        private static bool IsFromKeys(InputControl control) => control != null && control.device is not UnityEngine.InputSystem.Gamepad;

        /// <summary>The direction given with keys or buttons.</summary>
        private static Vector2 Keys(InputAction action)
        {
            return action.activeControl is null or InputControl<Vector2> ? Vector2.zero : Vector2.ClampMagnitude(action.ReadValue<Vector2>(), 1f);
        }

        /// <summary>
        /// The stick that is furthest out. Read raw through the action's own controls: the value of the action has already been
        /// through the package's fixed dead zone, and a second one on top would spoil the curve.
        /// </summary>
        private static Vector2 Stick(InputAction action, StickShape shape)
        {
            var most = Vector2.zero;
            var controls = action.controls;
            for (int i = 0; i < controls.Count; i++)
            {
                if (controls[i] is InputControl<Vector2> stick && stick.device is not UnityEngine.InputSystem.Pointer)
                {
                    most = Longest(most, stick.ReadUnprocessedValue());
                }
            }
            return shape.Apply(most);
        }

        private static Vector2 Pointer(InputAction action)
        {
            var sum = Vector2.zero;
            var controls = action.controls;
            for (int i = 0; i < controls.Count; i++)
            {
                if (controls[i] is InputControl<Vector2> delta && delta.device is UnityEngine.InputSystem.Pointer)
                {
                    sum += delta.ReadValue();
                }
            }
            return sum;
        }

        private float Trigger(InputAction action) => Mathf.Clamp01((action.ReadValue<float>() - config.TriggerDeadZone) / (1f - config.TriggerDeadZone));

        // ------------------------------------------------------------------ letting go
        /// <summary>Everything held is released, at once and for everybody who asks later in this frame.</summary>
        private void LetGo()
        {
            Current = default;
            isUseLatched = isHandbrakeLatched = isTraverseLatched = false;
            mouseTravel = 0f;
            touched = null;
        }

        private void SwitchMaps()
        {
            bool isOn = isActiveAndEnabled && HasFocus;
            Switch(alwaysMap, isOn);
            Switch(gameplayMap, isOn && !isBlocked);
            Switch(cartMap, isOn && !isBlocked);
            Switch(uiMap, isOn && isBlocked);
        }

        private static void Switch(InputActionMap map, bool isOn)
        {
            if (map.enabled == isOn)
            {
                return;
            }
            if (isOn)
            {
                map.Enable();
            }
            else
            {
                map.Disable();
            }
        }

        // ------------------------------------------------------------------ which device
        private void OnAnyButton(InputAction.CallbackContext context)
        {
            if (context.ReadValueAsButton())
            {
                touched = context.control.device;
            }
        }

        private void NoticeDevice(float seconds)
        {
            if (!HasFocus)
            {
                return;
            }
            var now = touched;
            touched = null;
            if (now == null)
            {
                now = PushedStick() ?? MovedMouse(seconds);
            }
            if (now != null && now != LastDevice)
            {
                SetDevice(now, PromptDevices.Of(now));
            }
        }

        private InputDevice PushedStick()
        {
            var controls = anyStick.controls;
            for (int i = 0; i < controls.Count; i++)
            {
                if (config.Move.Apply(((InputControl<Vector2>)controls[i]).ReadUnprocessedValue()).magnitude > config.StickSwitch)
                {
                    return controls[i].device;
                }
            }
            return null;
        }

        /// <summary>A knock against the table is a few counts. Reaching for the mouse is a movement that goes on.</summary>
        private InputDevice MovedMouse(float seconds)
        {
            mouseTravel = Mathf.Max(0f, mouseTravel - config.MouseSwitchCounts / config.MouseSwitchTime * seconds) + Pointer(anyPointer).magnitude;
            if (mouseTravel < config.MouseSwitchCounts)
            {
                return null;
            }
            mouseTravel = 0f;
            return anyPointer.controls[0].device;
        }

        private void SetDevice(InputDevice device, PromptDevice family)
        {
            LastDevice = device;
            mouseTravel = 0f;
            if (family != Device)
            {
                Device = family;
                DeviceChanged?.Invoke();
            }
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            switch (change)
            {
                case InputDeviceChange.Added:
                case InputDeviceChange.Reconnected:
                    if (assigned != null && Array.IndexOf(assigned, device) >= 0)
                    {
                        own.devices = new ReadOnlyArray<InputDevice>(assigned);     // plugged in again: looks for its buttons once more
                    }
                    break;
                case InputDeviceChange.Removed:
                case InputDeviceChange.Disconnected:
                    if (device == LastDevice)
                    {
                        Lose(device);
                    }
                    break;
            }
        }

        private void Lose(InputDevice device)
        {
            LastDevice = null;
            LetGo();
            if (device is not UnityEngine.InputSystem.Gamepad)
            {
                return;
            }
            if (Keyboard.current != null && (assigned == null || Array.IndexOf(assigned, Keyboard.current) >= 0))
            {
                SetDevice(null, PromptDevice.KeyboardMouse);      // prompts for buttons that are not there help nobody
            }
            ControllerLost?.Invoke(device);
        }
    }
}
