using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>How taking pictures with a stolen camera feels, and what is kept of them.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Photo Config", fileName = "PhotoConfig")]
    public sealed class PhotoConfig : ScriptableObject
    {
        [Header("Looking through it")]
        [SerializeField, Range(0f, 0.3f), Tooltip("From the ordinary view to the viewfinder, seconds. With reduced motion it is there at once.")]
        private float raiseSeconds = 0.14f;
        [SerializeField, Range(0f, 0.3f), Tooltip("And back, seconds. The keys work again from the first moment.")]
        private float lowerSeconds = 0.12f;
        [SerializeField, Range(15f, 70f), Tooltip("Upright angle of a picture, degrees.")]
        private float pictureAngle = 38f;
        [SerializeField, Range(30f, 90f), Tooltip("The same for a selfie, degrees.")]
        private float selfieAngle = 58f;
        [SerializeField, Range(0.4f, 0.95f), Tooltip("Height of the frame of the picture, as a share of the screen.")]
        private float frameShare = 0.76f;
        [SerializeField, Range(0.2f, 1.5f), Tooltip("How fast it turns compared with the ordinary view.")]
        private float lookSpeed = 0.75f;
        [SerializeField, Tooltip("How far down and up it looks, degrees.")]
        private Vector2 pitchLimits = new Vector2(-60f, 65f);
        [SerializeField, Range(0.1f, 1f), Tooltip("Walking speed while looking through it, as a share of running.")]
        private float walkShare = 0.45f;

        [Header("Where it is held")]
        [SerializeField, Range(0.1f, 0.8f), Tooltip("In front of the middle of the head, m.")]
        private float heldAhead = 0.36f;
        [SerializeField, Range(0f, 0.3f), Tooltip("From there to the glass, m. Nothing of the camera may be in the picture.")]
        private float glassAhead = 0.12f;
        [SerializeField, Range(0.3f, 1f), Tooltip("For a selfie: in front of the middle of the head, m.")]
        private float selfieReach = 0.66f;
        [SerializeField, Range(-0.2f, 0.4f), Tooltip("For a selfie: above the middle of the head, m.")]
        private float selfieHeight = 0.12f;
        [SerializeField, Range(-0.2f, 0.4f), Tooltip("For a selfie: how far below the middle of the head it looks, m. This brings the mouth into the picture.")]
        private float selfieDown = 0.035f;
        [SerializeField, Range(0f, 0.4f), Tooltip("The view follows the head this late, seconds, so that it does not bob.")]
        private float steadySeconds = 0.12f;

        [Header("Taking a picture")]
        [SerializeField, Range(0.2f, 2f), Tooltip("Shortest time between two pictures, seconds.")]
        private float pauseSeconds = 0.6f;
        [SerializeField, Range(0f, 1f), Tooltip("How white the screen gets. Nothing with reduced flashing.")]
        private float whiteness = 0.85f;
        [SerializeField, Range(0.05f, 0.6f), Tooltip("How long that takes to fade, seconds.")]
        private float whiteSeconds = 0.24f;
        [SerializeField, Range(0f, 1f), Tooltip("How often his finger is in front of the glass.")]
        private float fingerChance = 0.14f;
        [SerializeField, Range(0.5f, 6f), Tooltip("How long the picture stays in the corner, seconds.")]
        private float cardSeconds = 2f;

        [Header("People in the picture")]
        [SerializeField, Range(1f, 20f), Tooltip("So near they notice that they are in it, m.")]
        private float peopleRange = 8f;
        [SerializeField, Range(5f, 60f), Tooltip("From the middle of the picture, degrees.")]
        private float peopleAngle = 25f;
        [SerializeField, Range(0.05f, 1f), Tooltip("How often they are asked, seconds.")]
        private float lookEvery = 0.2f;
        [SerializeField, Range(1f, 10f), Tooltip("Before they try something else, seconds.")]
        private float poseSeconds = 3.5f;
        [SerializeField, Range(0f, 10f), Tooltip("After it, before they do it again, seconds.")]
        private float posePause = 2f;
        [SerializeField, Range(0f, 3f), Tooltip("How often they strike a pose. What somebody is like comes on top.")]
        private float posingShare = 0.8f;
        [SerializeField, Range(0f, 3f), Tooltip("How often they hide their face. What somebody is like comes on top.")]
        private float hidingShare = 0.2f;

        [Header("Keeping them")]
        [SerializeField, Tooltip("Pixels.")]
        private Vector2Int size = new Vector2Int(960, 640);
        [SerializeField, Range(40, 100), Tooltip("Quality of the file, percent.")]
        private int quality = 82;
        [SerializeField, Range(1, 200), Tooltip("So many are kept. The oldest one goes first.")]
        private int kept = 24;

        [Header("Words")]
        [SerializeField] private string plainCaption = "Click!";
        [SerializeField] private string selfieCaption = "Selfie!";
        [SerializeField] private string fingerCaption = "Nice thumb.";
        [SerializeField, Tooltip("At least one person looks into the camera.")]
        private string peopleCaption = "Say banana!";
        [SerializeField] private string notSavedText = "The last photo could not be saved. Is the disk full?";

        public float RaiseSeconds => raiseSeconds;
        public float LowerSeconds => lowerSeconds;
        public float PictureAngle => pictureAngle;
        public float SelfieAngle => selfieAngle;
        public float FrameShare => frameShare;
        public float LookSpeed => lookSpeed;
        public Vector2 PitchLimits => pitchLimits;
        public float WalkShare => walkShare;
        public float HeldAhead => heldAhead;
        public float GlassAhead => glassAhead;
        public float SelfieReach => selfieReach;
        public float SelfieHeight => selfieHeight;
        public float SelfieDown => selfieDown;
        public float SteadySeconds => steadySeconds;
        public float PauseSeconds => pauseSeconds;
        public float Whiteness => whiteness;
        public float WhiteSeconds => whiteSeconds;
        public float FingerChance => fingerChance;
        public float CardSeconds => cardSeconds;
        public float PeopleRange => peopleRange;
        public float PeopleAngle => peopleAngle;
        public float LookEvery => lookEvery;
        public float PoseSeconds => poseSeconds;
        public float PosePause => posePause;
        public float PosingShare => posingShare;
        public float HidingShare => hidingShare;
        public Vector2Int Size => size;
        public int Quality => quality;
        public int Kept => kept;
        public string PlainCaption => plainCaption;
        public string SelfieCaption => selfieCaption;
        public string FingerCaption => fingerCaption;
        public string PeopleCaption => peopleCaption;
        public string NotSavedText => notSavedText;
    }
}
