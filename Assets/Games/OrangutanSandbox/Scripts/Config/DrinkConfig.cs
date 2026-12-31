using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// How the orangutan drinks something: the steps one after the other, where it holds the can, and what is heard. Lift, gulps,
    /// lower, burp, crush. Read only while playing.
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Drink Config", fileName = "NewDrink")]
    public sealed class DrinkConfig : ScriptableObject
    {
        [Header("Words")]
        [SerializeField, Tooltip("On the prompt while a full one is in hand.")]
        private string verb = "Drink";

        [Header("Steps, seconds")]
        [SerializeField, Range(0f, 1f), Tooltip("From the start until the can opens.")]
        private float openAfter = 0.25f;
        [SerializeField, Range(0.1f, 2f), Tooltip("From the hand at rest to the mouth, after it opened.")]
        private float liftSeconds = 0.5f;
        [SerializeField, Range(1, 6)] private int gulps = 3;
        [SerializeField, Range(0.2f, 2f), Tooltip("For each.")]
        private float gulpSeconds = 0.6f;
        [SerializeField, Range(0.1f, 2f), Tooltip("From the mouth back to rest.")]
        private float lowerSeconds = 0.45f;
        [SerializeField, Range(0f, 1f), Tooltip("The same when it is broken off: walking, jumping, letting go. Only the look of it, the player has control at once.")]
        private float breakOffSeconds = 0.3f;
        [SerializeField, Range(0f, 0.2f), Tooltip("And until the body is down on all fours. Longer than 0.2 and walking off feels held up.")]
        private float bodyDownSeconds = 0.2f;
        [SerializeField, Range(0f, 2f), Tooltip("Content silence before the burp.")]
        private float pauseSeconds = 0.3f;
        [SerializeField, Range(0.1f, 2f)] private float burpSeconds = 0.6f;
        [SerializeField, Range(0.1f, 2f), Tooltip("Presses the empty can together.")]
        private float crushSeconds = 0.5f;

        [Header("At the mouth, seen from the head")]
        [SerializeField, Tooltip("Where the rim rests, just under the line of the mouth: to the right, up and out of the face from the pivot of the head, m.")]
        private Vector3 lips = new Vector3(0f, 0.01f, 0.318f);
        [SerializeField, Tooltip("From the middle of the can to the rim that touches the lips while it stands upright, m.")]
        private Vector3 rim = new Vector3(0f, 0.1187f, -0.069f);
        [SerializeField, Range(0f, 140f), Tooltip("How far the can is tipped at the first and at the last gulp, degrees.")]
        private float firstTip = 40f;
        [SerializeField, Range(0f, 140f)] private float lastTip = 78f;
        [SerializeField, Range(0f, 60f), Tooltip("How far the head goes back at the last gulp, degrees.")]
        private float headBack = 30f;
        [SerializeField, Range(0f, 90f), Tooltip("How far to the left the head turns at most while the can is at the mouth, degrees. Further, and the right arm is too short.")]
        private float mostLeft = 15f;
        [SerializeField, Range(-30f, 60f), Tooltip("How far the head jerks forward at the burp, degrees.")]
        private float burpNod = 18f;
        [SerializeField, Range(0f, 8f), Tooltip("How hard the burp shakes the body. A landing is about 5.")]
        private float burpKick = 2.5f;
        [SerializeField, Tooltip("Where the hand goes to crush the can, from where it keeps it: right, up and ahead, m.")]
        private Vector3 crushAt = new Vector3(-0.04f, 0.1f, 0.08f);
        [SerializeField, Tooltip("The middle of the palm, from the middle of the can: outward, up along the can and ahead, m. Low on the can, so that its picture is seen.")]
        private Vector3 palm = new Vector3(0.06f, -0.05f, 0f);

        [Header("Foam when it opens")]
        [SerializeField, ColorUsage(false)] private Color foamColor = new Color(1f, 0.96f, 0.86f);
        [SerializeField, Range(0f, 10f), Tooltip("How fast it spurts, m/s. A fifth of it is left after the first moment.")]
        private float foamSpeed = 5f;

        [Header("Sounds")]
        [SerializeField] private AudioClip openSound;
        [SerializeField] private AudioClip gulpSound;
        [SerializeField] private AudioClip burpSound;
        [SerializeField] private AudioClip crushSound;

        public string Verb => verb;
        public int Gulps => gulps;
        public Vector3 Lips => lips;
        public Vector3 Rim => rim;
        public float HeadBack => headBack;
        public float MostLeft => mostLeft;
        public float BurpNod => burpNod;
        public float BurpKick => burpKick;
        public Vector3 CrushAt => crushAt;
        public Vector3 Palm => palm;
        public Color FoamColor => foamColor;
        public float FoamSpeed => foamSpeed;
        public AudioClip OpenSound => openSound;
        public AudioClip GulpSound => gulpSound;
        public AudioClip BurpSound => burpSound;
        public AudioClip CrushSound => crushSound;

        public float BreakOffSeconds => breakOffSeconds;
        public float BodyDownSeconds => bodyDownSeconds;
        public float OpensAt => openAfter;
        public float DrinksFrom => openAfter + liftSeconds;
        public float DrinksUntil => DrinksFrom + gulps * gulpSeconds;
        public float BurpsAt => DrinksUntil + lowerSeconds + pauseSeconds;
        public float CrushesAt => BurpsAt + burpSeconds;
        /// <summary>All of it, without getting up before and going down again after.</summary>
        public float Seconds => CrushesAt + crushSeconds;

        /// <summary>When it swallows for the so-manieth time, from 0.</summary>
        public float GulpAt(int number) => DrinksFrom + (number + 0.35f) * gulpSeconds;

        /// <summary>How the body and the can are so many seconds after the start. Every value begins and ends at nothing.</summary>
        public DrinkShape At(float age)
        {
            var shape = new DrinkShape();
            if (age <= 0f || age >= Seconds)
            {
                return shape;
            }
            shape.Lift = Ease(openAfter, DrinksFrom, age) * (1f - Ease(DrinksUntil, DrinksUntil + lowerSeconds, age));
            float drunk = Mathf.Clamp01((age - DrinksFrom) / (gulps * gulpSeconds));
            shape.Tip = Mathf.Lerp(firstTip, lastTip, drunk) * Mathf.Lerp(0f, 1f, Ease(0.55f, 1f, shape.Lift));
            shape.Back = Mathf.Lerp(0.45f, 1f, drunk) * shape.Lift;
            if (age > DrinksFrom && age < DrinksUntil)
            {
                shape.Gulp = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Repeat((age - DrinksFrom) / gulpSeconds, 1f)), 2f);
            }
            shape.Burp = Bump(BurpsAt - 0.12f, CrushesAt, age);
            shape.Crush = Bump(CrushesAt - 0.1f, Seconds, age);
            return shape;
        }

        private static float Ease(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));

        private static float Bump(float from, float to, float x) => x <= from || x >= to ? 0f : Mathf.Sin(Mathf.PI * (x - from) / (to - from));
    }
}
