using ConceptGames;
using UnityEngine;

namespace CleanTheFlue
{
    /// <summary>How keys, mouse and sticks feel in Clean The Flue.</summary>
    [CreateAssetMenu(menuName = "Clean The Flue/Input Config", fileName = "FlueInputConfig")]
    public sealed class FlueInputConfig : ScriptableObject
    {
        [Header("Camera")]
        [SerializeField, Min(0f), Tooltip("Metres the view moves for one count of a dragged mouse, for each metre the camera is away.")]
        private float dragPerCount = 0.00132f;
        [SerializeField, Range(0.01f, 0.5f), Tooltip("Share of the distance that one notch of the wheel takes off.")]
        private float zoomPerNotch = 0.1f;
        [SerializeField, Min(0f), Tooltip("Notches per second while a zoom button of the controller is held.")]
        private float zoomNotchesPerSecond = 9f;
        [SerializeField, Tooltip("Stick that moves the view.")]
        private StickCurve panStick = new StickCurve(0.18f, 0.95f, 1.3f);

        [Header("Brush with a controller")]
        [SerializeField, Tooltip("Stick that moves the brush.")]
        private StickCurve brushStick = new StickCurve(0.15f, 0.95f, 1.8f);
        [SerializeField, Min(0.05f), Tooltip("Screen heights per second at full tilt.")]
        private float brushSpeed = 0.95f;

        public float DragPerCount => dragPerCount;
        public float ZoomPerNotch => zoomPerNotch;
        public float ZoomNotchesPerSecond => zoomNotchesPerSecond;
        public StickCurve PanStick => panStick;
        public StickCurve BrushStick => brushStick;
        public float BrushSpeed => brushSpeed;
    }
}
