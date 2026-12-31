using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// How the devices feel before a player changes anything. What the player chooses is in <see cref="InputOptions"/> and
    /// multiplies the speeds here.
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Player Input Config", fileName = "PlayerInputConfig")]
    public sealed class PlayerInputConfig : ScriptableObject
    {
        [Header("Mouse")]
        [SerializeField, Tooltip("Degrees the view turns for each count the mouse reports, sideways and up. Not per second: a mouse reports distance.")]
        private Vector2 mouseDegreesPerCount = new(0.105f, 0.085f);

        [Header("Sticks")]
        [SerializeField, Tooltip("Left stick: walking, swinging and steering.")]
        private StickShape move = new(0.18f, 0.95f, 1.2f);
        [SerializeField, Tooltip("Right stick: the view.")]
        private StickShape look = new(0.15f, 0.95f, 1.8f);
        [SerializeField, Tooltip("Fastest turn of the view, sideways and up, degrees per second.")]
        private Vector2 lookDegreesPerSecond = new(210f, 130f);

        [Header("Triggers")]
        [SerializeField, Range(0f, 0.5f), Tooltip("Share of the way in that still counts as resting.")]
        private float triggerDeadZone = 0.06f;

        [Header("Which device the player is using")]
        [SerializeField, Range(0.05f, 1f), Tooltip("How far a stick has to go, after its dead zone, before the prompts change to the controller.")]
        private float stickSwitch = 0.3f;
        [SerializeField, Min(1f), Tooltip("Counts the mouse has to move within the time below before the prompts change to mouse and keyboard.")]
        private float mouseSwitchCounts = 40f;
        [SerializeField, Min(0.02f), Tooltip("Seconds.")]
        private float mouseSwitchTime = 0.3f;

        [Header("Changing keys and speeds in the settings")]
        [SerializeField, Range(0.05f, 0.5f), Tooltip("How much one press changes a speed. 0.1 is 10 %.")]
        private float speedStep = 0.1f;
        [SerializeField, Min(3f), Tooltip("Seconds the page waits for the new key or button before it gives up.")]
        private float rebindTime = 8f;
        [SerializeField, Range(0.05f, 1f), Tooltip("The menu hears nothing for this long after a key was picked, seconds. Otherwise the same press would also move through the menu.")]
        private float rebindQuiet = 0.25f;

        public Vector2 MouseDegreesPerCount => mouseDegreesPerCount;
        public StickShape Move => move;
        public StickShape Look => look;
        public Vector2 LookDegreesPerSecond => lookDegreesPerSecond;
        public float TriggerDeadZone => triggerDeadZone;
        public float StickSwitch => stickSwitch;
        public float MouseSwitchCounts => mouseSwitchCounts;
        public float MouseSwitchTime => mouseSwitchTime;
        public float SpeedStep => speedStep;
        public float RebindTime => rebindTime;
        public float RebindQuiet => rebindQuiet;
    }
}
