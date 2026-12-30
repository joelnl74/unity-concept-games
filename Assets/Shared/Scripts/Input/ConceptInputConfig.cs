using UnityEngine;

namespace ConceptGames
{
    /// <summary>How the shared menus find out which device the player is using.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Input Config", fileName = "ConceptInputConfig")]
    public sealed class ConceptInputConfig : ScriptableObject
    {
        [SerializeField, Range(0.1f, 1f), Tooltip("How far a stick has to go before the prompts change to the controller.")]
        private float stickSwitch = 0.45f;
        [SerializeField, Min(1f), Tooltip("Counts the mouse has to move within the time below before the prompts change to mouse and keyboard.")]
        private float mouseSwitchCounts = 40f;
        [SerializeField, Min(0.02f), Tooltip("Seconds.")]
        private float mouseSwitchTime = 0.3f;
        [SerializeField, Tooltip("Shown when the game pauses because the controller is gone.")]
        private string controllerLostText = "Controller disconnected. Plug it back in, or go on with keyboard and mouse.";
        [SerializeField, Min(1f), Tooltip("How long that stays, seconds.")]
        private float controllerLostTime = 8f;

        public float StickSwitch => stickSwitch;
        public float MouseSwitchCounts => mouseSwitchCounts;
        public float MouseSwitchTime => mouseSwitchTime;
        public string ControllerLostText => controllerLostText;
        public float ControllerLostTime => controllerLostTime;
    }
}
