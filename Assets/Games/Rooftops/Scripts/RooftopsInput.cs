using ConceptGames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CleanTheFlue.Rooftops
{
    /// <summary>
    /// Everything the player does in Rooftops, from RooftopsActions. Maps are switched off while a menu is open, so a button
    /// that closed a menu has to be pressed again before it jumps or sweeps. The build keys only work in build mode.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class RooftopsInput : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private RooftopsInputConfig config;

        private InputActionAsset own;
        private InputActionMap gameplay, build, shortcuts;
        private InputAction move, look, jump, run, use, interact, buildMode, headlamp;
        private InputAction chute, downpipe, nextPiece, scrollPiece, rotate, remove, leave, upgrades;
        private ConceptInput shared;
        private bool isRunning;

        public RooftopsInputConfig Config => config;
        public bool IsGamepad => shared.IsGamepad;

        /// <summary>To the right and forward, length 0 to 1.</summary>
        public Vector2 Move
        {
            get
            {
                var raw = move.ReadValue<Vector2>();
                return move.activeControl?.device is Gamepad ? config.MoveStick.Apply(raw) : Vector2.ClampMagnitude(raw, 1f);
            }
        }

        /// <summary>Degrees to turn this frame: right and up.</summary>
        public Vector2 Look
        {
            get
            {
                var raw = look.ReadValue<Vector2>();
                if (look.activeControl?.device is not Gamepad)
                {
                    return raw * config.MouseDegreesPerCount;
                }
                var tilt = config.LookStick.Apply(raw);
                return new Vector2(tilt.x * config.StickYawSpeed, tilt.y * config.StickPitchSpeed) * Time.deltaTime;
            }
        }

        public bool JumpPressed => jump.WasPressedThisFrame();

        /// <summary>Held on a keyboard. A stick is pressed once and it counts until the stick comes back to the middle.</summary>
        public bool Running => isRunning;

        public bool UsePressed => use.WasPressedThisFrame();
        public bool UseHeld => use.IsPressed();
        public bool InteractPressed => interact.WasPressedThisFrame();
        public bool BuildPressed => buildMode.WasPressedThisFrame();
        public bool HeadlampPressed => headlamp.WasPressedThisFrame();
        public bool UpgradesPressed => upgrades.WasPressedThisFrame();

        public bool ChutePressed => chute.WasPressedThisFrame();
        public bool DownpipePressed => downpipe.WasPressedThisFrame();
        public bool OtherPiecePressed => nextPiece.WasPressedThisFrame() || Mathf.Abs(scrollPiece.ReadValue<float>()) > 0.01f;
        public bool RotatePressed => rotate.WasPressedThisFrame();
        public bool RemovePressed => remove.WasPressedThisFrame();
        public bool LeavePressed => leave.WasPressedThisFrame();

        private void Awake()
        {
            own = Instantiate(actions);
            shared = ConceptServices.Input;
            shared.GameActions = own;
            gameplay = own.FindActionMap("Gameplay", true);
            build = own.FindActionMap("Build", true);
            shortcuts = own.FindActionMap("Shortcuts", true);
            move = gameplay.FindAction("Move", true);
            look = gameplay.FindAction("Look", true);
            jump = gameplay.FindAction("Jump", true);
            run = gameplay.FindAction("Run", true);
            use = gameplay.FindAction("Use", true);
            interact = gameplay.FindAction("Interact", true);
            buildMode = gameplay.FindAction("Build", true);
            headlamp = gameplay.FindAction("Headlamp", true);
            chute = build.FindAction("Chute", true);
            downpipe = build.FindAction("Downpipe", true);
            nextPiece = build.FindAction("NextPiece", true);
            scrollPiece = build.FindAction("ScrollPiece", true);
            rotate = build.FindAction("Rotate", true);
            remove = build.FindAction("Remove", true);
            leave = build.FindAction("Leave", true);
            upgrades = shortcuts.FindAction("Upgrades", true);
        }

        private void OnDisable()
        {
            gameplay.Disable();
            build.Disable();
            shortcuts.Disable();
        }

        private void OnDestroy()
        {
            if (shared != null && shared.GameActions == own)
            {
                shared.GameActions = null;
            }
            Destroy(own);
        }

        /// <summary>What may be used now: walking and working, the build keys on top of that, and the key for the upgrades.</summary>
        public void Allow(bool canPlay, bool canBuild, bool canOpenUpgrades)
        {
            Switch(gameplay, canPlay);
            Switch(build, canPlay && canBuild);
            Switch(shortcuts, canOpenUpgrades);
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

        private void Update()
        {
            if (run.activeControl?.device is Gamepad && run.WasPressedThisFrame())
            {
                isRunning = true;
            }
            else if (!IsGamepad || Move == Vector2.zero)
            {
                isRunning = !IsGamepad && run.IsPressed();
            }
        }
    }
}
