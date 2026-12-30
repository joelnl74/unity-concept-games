using ConceptGames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CleanTheFlue
{
    /// <summary>
    /// Everything the player does in Clean The Flue, from FlueActions. The brush follows the mouse, or a point that the left
    /// stick pushes over the screen. Maps are switched off while a menu is open, so a button that closed a menu has to be
    /// pressed again before it scrubs.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class FlueInput : MonoBehaviour
    {
        private const int BuyActions = 5;

        [SerializeField] private InputActionAsset actions;
        [SerializeField] private FlueInputConfig config;

        private readonly InputAction[] buy = new InputAction[BuyActions];
        private InputActionAsset own;
        private InputActionMap gameplay, shortcuts;
        private InputAction brush, point, moveBrush, pan, drag, dragMove, zoom, zoomHold, sell, talents, music, help;
        private ConceptInput shared;
        private bool hasPoint;

        public FlueInputConfig Config => config;
        public bool IsGamepad => shared.IsGamepad;

        /// <summary>Where the brush is, in pixels from the bottom left.</summary>
        public Vector2 BrushPoint { get; private set; }
        public bool BrushHeld => brush.IsPressed();
        public bool BrushPressed => brush.WasPressedThisFrame();

        /// <summary>Right and up, length 0 to 1.</summary>
        public Vector2 Pan => pan.activeControl?.device is Gamepad ? config.PanStick.Apply(pan.ReadValue<Vector2>()) : pan.ReadValue<Vector2>();

        /// <summary>Mouse counts this frame while the view is dragged.</summary>
        public Vector2 Drag => drag.IsPressed() ? dragMove.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>Wheel notches this frame, up is closer.</summary>
        public float Zoom => zoom.ReadValue<float>() + zoomHold.ReadValue<float>() * config.ZoomNotchesPerSecond * Time.unscaledDeltaTime;

        public bool SellPressed => sell.WasPressedThisFrame();
        public bool TalentsPressed => talents.WasPressedThisFrame();
        public bool MusicPressed => music.WasPressedThisFrame();
        public bool HelpPressed => help.WasPressedThisFrame();

        /// <summary>Which upgrade key went down, from 0, or -1.</summary>
        public int BuyPressed
        {
            get
            {
                for (int i = 0; i < BuyActions; i++)
                {
                    if (buy[i].WasPressedThisFrame())
                    {
                        return i;
                    }
                }
                return -1;
            }
        }

        private void Awake()
        {
            own = Instantiate(actions);
            shared = ConceptServices.Input;
            shared.GameActions = own;
            gameplay = own.FindActionMap("Gameplay", true);
            shortcuts = own.FindActionMap("Shortcuts", true);
            brush = gameplay.FindAction("Brush", true);
            point = gameplay.FindAction("Point", true);
            moveBrush = gameplay.FindAction("MoveBrush", true);
            pan = gameplay.FindAction("Pan", true);
            drag = gameplay.FindAction("Drag", true);
            dragMove = gameplay.FindAction("DragMove", true);
            zoom = gameplay.FindAction("Zoom", true);
            zoomHold = gameplay.FindAction("ZoomHold", true);
            sell = shortcuts.FindAction("Sell", true);
            talents = shortcuts.FindAction("Talents", true);
            music = shortcuts.FindAction("Music", true);
            help = shortcuts.FindAction("Help", true);
            for (int i = 0; i < BuyActions; i++)
            {
                buy[i] = shortcuts.FindAction("Buy" + (i + 1), true);
            }
        }

        private void OnDisable()
        {
            gameplay.Disable();
            shortcuts.Disable();
        }

        private void OnDestroy()
        {
            if (shared != null && shared.GameActions == own)
            {
                shared.GameActions = null;
            }
            Cursor.visible = true;
            Destroy(own);
        }

        /// <summary>What may be used now: the brush and the camera, and the keys for selling, buying and so on.</summary>
        public void Allow(bool canPlay, bool canUseShortcuts)
        {
            Switch(gameplay, canPlay);
            Switch(shortcuts, canUseShortcuts);
            Cursor.visible = !canPlay || !IsGamepad;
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
            if (!gameplay.enabled)
            {
                return;
            }
            if (!IsGamepad)
            {
                BrushPoint = point.ReadValue<Vector2>();
                hasPoint = true;
                return;
            }
            var size = new Vector2(Screen.width, Screen.height);
            var from = hasPoint ? BrushPoint : size * 0.5f;
            hasPoint = true;
            var to = from + config.BrushStick.Apply(moveBrush.ReadValue<Vector2>()) * (config.BrushSpeed * size.y * Time.deltaTime);
            BrushPoint = Vector2.Max(Vector2.zero, Vector2.Min(size, to));
        }
    }
}
