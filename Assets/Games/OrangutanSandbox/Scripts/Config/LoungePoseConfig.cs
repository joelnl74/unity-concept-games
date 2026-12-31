using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// How the orangutan lies in a beach chair and drinks there. Only looks. Places are seen from the crease between seat and back
    /// of the chair: x to its right hand, y up, z towards its feet. Assigned in BeachChair. Read only while the game runs.
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Lounge Pose", fileName = "LoungePoseConfig")]
    public sealed class LoungePoseConfig : ScriptableObject
    {
        [Header("Body")]
        [Tooltip("Back of the chair above level, degrees. As in the model.")]
        [SerializeField, Range(20f, 80f)] private float backDegrees = 46f;
        [Tooltip("Hip joints above (x) and ahead of (y) the crease, m.")]
        [SerializeField] private Vector2 hips = new Vector2(0.166f, 0.111f);
        [Tooltip("The chest leans this much further forward than the seat, degrees.")]
        [SerializeField, Range(-20f, 30f)] private float bend = 6f;
        [Tooltip("The chest goes up and down with the breath, degrees.")]
        [SerializeField, Range(0f, 5f)] private float breath = 1.1f;
        [Tooltip("Seconds for one breath in and out.")]
        [SerializeField, Range(1f, 10f)] private float breathSeconds = 3.8f;

        [Header("Head")]
        [Tooltip("The chin comes this much closer to the chest than when it stands, degrees. More and it is in the belly.")]
        [SerializeField, Range(0f, 45f)] private float headForward = 22f;
        [Tooltip("How far it looks to the sides, degrees.")]
        [SerializeField, Range(0f, 80f)] private float mostTurn = 45f;
        [Tooltip("Head tilted to one side while nothing happens, degrees.")]
        [SerializeField, Range(-20f, 20f)] private float headTilt = 5f;

        [Header("Left hand, behind the head")]
        [Tooltip("Palm on the back of the head, m: to the right, up and ahead of the neck, turning with the head.")]
        [SerializeField] private Vector3 behindHead = new Vector3(-0.07f, 0.12f, -0.14f);
        [Tooltip("Where its elbow goes then: outwards, up and ahead.")]
        [SerializeField] private Vector3 freeElbow = new Vector3(-1f, 0.55f, 0.15f);
        [Tooltip("The middle of a wave with it, m.")]
        [SerializeField] private Vector3 waveAt = new Vector3(-0.50f, 0.78f, 0.02f);
        [Tooltip("And on the belly when it scratches there, m: to the side, up and ahead, in the body.")]
        [SerializeField] private Vector3 onBelly = new Vector3(-0.07f, 0.52f, 0.235f);

        [Header("Right hand, with the can")]
        [Tooltip("Where the hand holds the can while it rests on the arm of the chair, m.")]
        [SerializeField] private Vector3 canRests = new Vector3(0.355f, 0.24f, 0.40f);
        [Tooltip("How far it leans there: ahead (x) and outwards (z), and how far its front turns outwards (y), degrees.")]
        [SerializeField] private Vector3 canLean = new Vector3(8f, 18f, 8f);
        [Tooltip("Where the elbow goes: outwards, up and ahead.")]
        [SerializeField] private Vector3 elbow = new Vector3(1f, -0.35f, -0.2f);
        [Tooltip("Lips from the neck, m: up and ahead, turning with the head.")]
        [SerializeField] private Vector2 lips = new Vector2(0.018f, 0.316f);
        [Tooltip("Where the middle of the lid goes for a gulp, from the neck, m: up and ahead. The rim then touches the lips.")]
        [SerializeField] private Vector2 lidAtMouth = new Vector2(-0.045f, 0.318f);
        [Tooltip("From the middle of the lid to its rim, m. Tilted, the rim is nearer to the face, and the can keeps away by that much.")]
        [SerializeField, Range(0f, 0.2f)] private float lidRadius = 0.069f;
        [Tooltip("From where the hand holds the can up to its lid, m.")]
        [SerializeField, Range(0.02f, 0.3f)] private float gripToLid = 0.1675f;
        [Tooltip("The hand holds it from behind, so that the front of the can is seen: middle of the fist behind the middle of the can, m.")]
        [SerializeField, Range(0f, 0.12f)] private float handBehind = 0.042f;
        [Tooltip("The can against the face before (x) and at the end of the last gulp (y), degrees. Above 0 its bottom is higher than its lid.")]
        [SerializeField] private Vector2 canTilt = new Vector2(-12f, 40f);
        [Tooltip("Held up to the player as a toast, m.")]
        [SerializeField] private Vector3 canRaised = new Vector3(0.42f, 0.66f, 0.30f);

        [Header("Legs")]
        [Tooltip("Ankle of the left leg, which lies stretched out, m.")]
        [SerializeField] private Vector3 leftAnkle = new Vector3(-0.135f, 0.115f, 0.46f);
        [Tooltip("Ball of the right foot, which stands on the cloth with the knee up, m.")]
        [SerializeField] private Vector3 rightFoot = new Vector3(0.14f, 0.0f, 0.43f);
        [Tooltip("The stretched out foot: toes back (x) and out (y), degrees.")]
        [SerializeField] private Vector2 leftToes = new Vector2(18f, 24f);
        [Tooltip("And how far it sways while it dozes, degrees.")]
        [SerializeField, Range(0f, 25f)] private float footSway = 9f;

        [Header("Drinking")]
        [Tooltip("Seconds for the can to come up to the mouth.")]
        [SerializeField, Range(0.2f, 3f)] private float liftSeconds = 1.0f;
        [SerializeField, Range(1, 6)] private int gulps = 3;
        [SerializeField, Range(0.2f, 2f)] private float gulpSeconds = 0.62f;
        [Tooltip("Seconds for the can to go down again.")]
        [SerializeField, Range(0.2f, 3f)] private float lowerSeconds = 1.1f;
        [Tooltip("Seconds of the contented sigh after that.")]
        [SerializeField, Range(0f, 4f)] private float sighSeconds = 1.6f;
        [Tooltip("The head goes back while it drinks, degrees.")]
        [SerializeField, Range(0f, 40f)] private float headBack = 15f;
        [Tooltip("It turns to the side with the can while it drinks, so that the can is seen from the side, degrees.")]
        [SerializeField, Range(-60f, 60f)] private float headAside = 50f;
        [Tooltip("The chest rises for the sigh and sinks again, degrees.")]
        [SerializeField, Range(0f, 10f)] private float sigh = 4f;

        [Header("Other things it does")]
        [SerializeField, Range(0.5f, 10f)] private float scratchSeconds = 2.6f;
        [SerializeField, Range(0.5f, 10f)] private float toastSeconds = 2.4f;
        [SerializeField, Range(0.5f, 10f)] private float waveSeconds = 2.2f;

        public float BackDegrees => backDegrees;
        public Vector2 Hips => hips;
        public float Bend => bend;
        public float Breath => breath;
        public float BreathSeconds => breathSeconds;
        public float HeadForward => headForward;
        public float MostTurn => mostTurn;
        public float HeadTilt => headTilt;
        public Vector3 BehindHead => behindHead;
        public Vector3 FreeElbow => freeElbow;
        public Vector3 WaveAt => waveAt;
        public Vector3 OnBelly => onBelly;
        public Vector3 CanRests => canRests;
        public Vector3 CanLean => canLean;
        public Vector3 Elbow => elbow;
        public Vector2 Lips => lips;
        public Vector2 LidAtMouth => lidAtMouth;
        public float LidRadius => lidRadius;
        public float GripToLid => gripToLid;
        public float HandBehind => handBehind;
        public Vector2 CanTilt => canTilt;
        public Vector3 CanRaised => canRaised;
        public Vector3 LeftAnkle => leftAnkle;
        public Vector3 RightFoot => rightFoot;
        public Vector2 LeftToes => leftToes;
        public float FootSway => footSway;
        public float LiftSeconds => liftSeconds;
        public int Gulps => gulps;
        public float GulpSeconds => gulpSeconds;
        public float LowerSeconds => lowerSeconds;
        public float SighSeconds => sighSeconds;
        public float HeadBack => headBack;
        public float HeadAside => headAside;
        public float Sigh => sigh;
        public float DrinkSeconds => liftSeconds + gulps * gulpSeconds + lowerSeconds + sighSeconds;

        /// <summary>How long one of the things it can do lying down takes, seconds. 0 for all others.</summary>
        public float SecondsOf(IdleAct act)
        {
            switch (act)
            {
                case IdleAct.Drink: return DrinkSeconds;
                case IdleAct.ScratchSide: return scratchSeconds;
                case IdleAct.Cheer: return toastSeconds;
                case IdleAct.Wave: return waveSeconds;
                default: return 0f;
            }
        }
    }
}
