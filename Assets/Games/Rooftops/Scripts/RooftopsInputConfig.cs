using ConceptGames;
using UnityEngine;

namespace CleanTheFlue.Rooftops
{
    /// <summary>How mouse and sticks feel in Rooftops.</summary>
    [CreateAssetMenu(menuName = "Clean The Flue/Rooftops Input Config", fileName = "RooftopsInputConfig")]
    public sealed class RooftopsInputConfig : ScriptableObject
    {
        [Header("Look")]
        [SerializeField, Min(0.001f), Tooltip("Degrees the view turns for one count of the mouse. 0.11 is the old 2.2 times the 0.05 the classic input made of a count.")]
        private float mouseDegreesPerCount = 0.11f;
        [SerializeField, Tooltip("Stick that turns the view.")]
        private StickCurve lookStick = new StickCurve(0.15f, 0.95f, 1.8f);
        [SerializeField, Min(1f), Tooltip("Degrees per second to the side at full tilt.")]
        private float stickYawSpeed = 210f;
        [SerializeField, Min(1f), Tooltip("Degrees per second up and down at full tilt.")]
        private float stickPitchSpeed = 130f;

        [Header("Move")]
        [SerializeField, Tooltip("Stick that walks.")]
        private StickCurve moveStick = new StickCurve(0.18f, 0.95f, 1.2f);

        public float MouseDegreesPerCount => mouseDegreesPerCount;
        public StickCurve LookStick => lookStick;
        public float StickYawSpeed => stickYawSpeed;
        public float StickPitchSpeed => stickPitchSpeed;
        public StickCurve MoveStick => moveStick;
    }
}
