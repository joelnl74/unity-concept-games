using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// An orangutan that only stands somewhere and passes the time, such as beside the first screen: no player, no physics and no
    /// town around it. The usual pose draws it, so it moves exactly as in the game. What it does and wears is set here.
    /// </summary>
    [DefaultExecutionOrder(-20)]        // before the pose looks at it
    [RequireComponent(typeof(OrangutanPose), typeof(CosmeticWearer))]
    public sealed class MenuOrangutan : MonoBehaviour, IOrangutan
    {
        private const float CentreHeight = 0.55f;       // torso above the feet, as in OrangutanController

        [SerializeField] private OrangutanPose pose;
        [SerializeField] private CosmeticWearer wearer;
        [SerializeField, Tooltip("How it moves, the same as in the game.")]
        private OrangutanTuning tuning;
        [SerializeField, Tooltip("What it faces with its head. Set where it is placed.")]
        [OptionalReference("The prefab cannot know the scene. Without it, it looks straight ahead.")]
        private Transform looksAt;
        [SerializeField, Tooltip("It lies in this beach chair. What it holds hangs on its CarryHand. Set where it is placed.")]
        [OptionalReference("Without a chair it stands.")]
        private BeachChair liesIn;
        [SerializeField, Tooltip("Worn from the start. A place that is not named keeps what is built into the model, the sunglasses.")]
        private CosmeticDefinition[] outfit = { };
        [SerializeField, Tooltip("Takes off the sunglasses when the outfit has nothing for the eyes.")]
        private bool hasBareEyes;
        [SerializeField, Tooltip("What it does, one after the other, over and over.")]
        private IdleAct[] acts = { IdleAct.Wave, IdleAct.Scratch };
        [SerializeField, Range(0f, 10f), Tooltip("Before the first one, seconds. Different for each, so that they never move together.")]
        private float startsAfter = 0.5f;
        [SerializeField, Range(0f, 10f), Tooltip("Standing between two of them, seconds. Longer than the rest in the Motion Config and the pose chooses by itself.")]
        private float pause = 1f;

        private float waited;
        private int next;

        public ApeState State => ApeState.Ground;
        public float StateTime => Time.timeSinceLevelLoad;
        public Vector3 Centre => transform.position + Vector3.up * CentreHeight;
        public Vector3 Velocity => Vector3.zero;
        public Vector3 MoveInput => Vector3.zero;
        public float RunLimit => tuning.RunSpeed;
        public bool CarriesHeavy => false;
        public float Facing => transform.eulerAngles.y;
        public Vector3 AimForward => looksAt != null ? (looksAt.position - Centre).normalized : transform.forward;
        public bool LandedHard => false;
        public Grip Hold => null;
        public Vector3 HoldPoint => Centre;
        public int HandSide => 1;
        public Vector3 SwingUp => Vector3.up;
        public Grip Target => null;
        public Vector3 TargetPoint => Centre;
        public bool CartTargeted => false;
        public bool ReachingCart => false;
        public Vector3 WallNormal => -transform.forward;
        public Vector3 WallVelocity => Vector3.zero;
        public bool IsHeldBack => false;
        public Vector3 LedgePoint => Centre;
        public float MoveShare => 0f;
        public Vector3 ReachPoint => Centre;
        public bool RidesAlong => false;
        public PropItem Carried => null;
        public bool Blowing => false;
        public OrangutanTuning Tuning => tuning;

        public void Foresee(float seconds, out Vector3 moved, out Vector3 velocity, out float facing)
        {
            moved = velocity = Vector3.zero;
            facing = Facing;
        }

        private void Awake()
        {
            pose.Init(this, null);
            if (liesIn != null)
            {
                pose.LieIn(liesIn);
            }
            waited = pause - startsAfter;
        }

        private void Start()
        {
            if (hasBareEyes)
            {
                wearer.Show(CosmeticSlot.Eyes, null);
            }
            foreach (CosmeticDefinition item in outfit)
            {
                wearer.Show(item.Slot, item);
            }
        }

        private void Update()
        {
            if (acts.Length == 0 || pose.Act != IdleAct.None)
            {
                return;
            }
            waited += Time.deltaTime;
            if (waited >= pause)
            {
                waited = 0f;
                pose.Play(acts[next]);
                next = (next + 1) % acts.Length;
            }
        }
    }
}
