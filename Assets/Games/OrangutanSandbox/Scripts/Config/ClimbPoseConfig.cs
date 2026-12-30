using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// How the orangutan looks on walls and trunks, over a lip and over low obstacles. Changes nothing about where it gets.
    /// Assigned in OrangutanTuning. Read only while the game runs.
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Climb Pose", fileName = "ClimbPoseConfig")]
    public sealed class ClimbPoseConfig : ScriptableObject
    {
        [Header("Hands and feet on a wall")]
        [Tooltip("Climbed in one full stride, both hands and both feet once, m.")]
        [SerializeField, Range(0.2f, 1.5f)] private float strideUp = 0.7f;
        [Tooltip("The same sideways, m.")]
        [SerializeField, Range(0.2f, 1.5f)] private float strideSide = 0.54f;
        [Tooltip("Share of a stride that each hand and foot holds on. Over a half, so there is always one hand and the foot of the other side on the wall.")]
        [SerializeField, Range(0.5f, 0.8f)] private float stance = 0.56f;
        [Tooltip("Middle of the range of a hand: beside and above the middle of the body, m.")]
        [SerializeField] private Vector2 hand = new Vector2(0.32f, 0.85f);
        [Tooltip("The same for the ball of a foot, m.")]
        [SerializeField] private Vector2 foot = new Vector2(0.37f, -0.27f);
        [Tooltip("Feet turned out: toes this much to the side for every part up.")]
        [SerializeField, Range(0f, 3f)] private float footOut = 2.4f;
        [Tooltip("Radius of the thickest post that hands close round, m. A lamp post is 0.08.")]
        [SerializeField, Range(0f, 0.3f)] private float thickestPole = 0.13f;
        [Tooltip("Holding still, one hand (x) is this much higher and the other lower, and the feet (y) the other way round, m.")]
        [SerializeField] private Vector2 restSplit = new Vector2(0.13f, 0.15f);
        [Tooltip("How far a hand (x) and a foot (y) come off the wall on the way, m.")]
        [SerializeField] private Vector2 lift = new Vector2(0.13f, 0.09f);
        [Tooltip("Seconds until the first and the second hand is on the wall after taking hold.")]
        [SerializeField] private Vector2 handArrives = new Vector2(0.08f, 0.15f);
        [Tooltip("The same for the feet.")]
        [SerializeField] private Vector2 footArrives = new Vector2(0.18f, 0.26f);
        [Tooltip("Seconds for a step to a better place while holding still.")]
        [SerializeField, Range(0.03f, 0.5f)] private float restStep = 0.16f;
        [Tooltip("A hand or foot further than this from there takes such a step, m.")]
        [SerializeField, Range(0.03f, 0.5f)] private float restDistance = 0.12f;
        [Tooltip("How far an arm may stretch, times its length.")]
        [SerializeField, Range(1f, 1.5f)] private float handStretch = 1.12f;

        [Header("Body on a wall")]
        [Tooltip("Hip joints (x) and shoulders (y) away from the wall, m.")]
        [SerializeField] private Vector2 bodyOut = new Vector2(0.29f, 0.35f);
        [Tooltip("Hip joints above the middle of the body, m.")]
        [SerializeField, Range(-0.4f, 0.2f)] private float hipUp = 0.06f;
        [Tooltip("Longer spine, m.")]
        [SerializeField, Range(0f, 0.18f)] private float spineExtra = 0.09f;
        [Tooltip("How far the back is rounded: chest towards the wall, seat out, degrees.")]
        [SerializeField, Range(-35f, 35f)] private float bend = 12f;
        [Tooltip("The hips move over the foot that carries, m.")]
        [SerializeField, Range(0f, 0.15f)] private float sway = 0.075f;
        [Tooltip("Leans this far the way it goes sideways, degrees per m/s. Below zero the head stays behind, clear of the arm that leads.")]
        [SerializeField, Range(-15f, 30f)] private float sideLean = -4f;
        [Tooltip("The shoulder of the reaching hand comes up, degrees.")]
        [SerializeField, Range(0f, 30f)] private float roll = 9f;
        [Tooltip("And closer to the wall, degrees.")]
        [SerializeField, Range(0f, 30f)] private float yaw = 9f;
        [Tooltip("The body rises on every pull, m.")]
        [SerializeField, Range(0f, 0.12f)] private float heave = 0.03f;
        [Tooltip("Seconds in which the body gets from another pose into this one.")]
        [SerializeField, Range(0.02f, 0.5f)] private float settleSeconds = 0.12f;
        [Tooltip("The head looks this far up and down the way it climbs, degrees.")]
        [SerializeField, Range(0f, 60f)] private float lookUp = 24f;
        [Tooltip("The head turned the way it goes along the wall, degrees.")]
        [SerializeField, Range(0f, 80f)] private float lookSide = 30f;
        [Tooltip("When it cannot go on: how far it pulls itself up and sinks back (x, m) and shakes its head (y, degrees).")]
        [SerializeField] private Vector2 heldBack = new Vector2(0.05f, 16f);
        [Tooltip("What it carries hangs here: right, up from the feet and ahead of the body, m. Below zero is away from the wall.")]
        [SerializeField] private Vector3 carryPlace = new Vector3(0.36f, 0.7f, -0.2f);

        [Header("Head and arms on a wall")]
        [Tooltip("Going sideways the hands take hold this much further out, so the arms stay beside the head, m.")]
        [SerializeField, Range(0f, 0.2f)] private float sideReach = 0.16f;
        [Tooltip("Going sideways a hand lets go when it is no further than this beside the middle of the body, m.")]
        [SerializeField, Range(0f, 0.3f)] private float handInside = 0.3f;
        [Tooltip("On the way there a hand goes round the head this far out, m.")]
        [SerializeField, Range(0f, 0.2f)] private float sideRound = 0.1f;
        [Tooltip("And the elbows point out this much more.")]
        [SerializeField, Range(0f, 2f)] private float sideElbow = 1.5f;
        [Tooltip("Room the middle of an arm keeps from the middle of the skull (x) and of the muzzle (y), m.")]
        [SerializeField] private Vector2 headRoom = new Vector2(0.28f, 0.23f);
        [Tooltip("To keep that room the head leans away at most this far, degrees.")]
        [SerializeField, Range(0f, 40f)] private float headLean = 26f;
        [Tooltip("And moves aside on the neck at most this far, m.")]
        [SerializeField, Range(0f, 0.08f)] private float headSlide = 0.05f;

        [Header("Over a lip")]
        [Tooltip("Hands on the lip beside the middle of the body, m.")]
        [SerializeField, Range(0.1f, 0.4f)] private float lipHandSide = 0.21f;
        [Tooltip("And in from the edge, m.")]
        [SerializeField, Range(0f, 0.3f)] private float lipHandIn = 0.16f;
        [Tooltip("Share of the way at which the hands let go.")]
        [SerializeField, Range(0.3f, 1f)] private float lipLetGo = 0.8f;
        [Tooltip("The first foot goes from the wall to the lip between these shares of the way.")]
        [SerializeField] private Vector2 firstFoot = new Vector2(0.14f, 0.5f);
        [Tooltip("The second foot.")]
        [SerializeField] private Vector2 secondFoot = new Vector2(0.55f, 0.92f);
        [Tooltip("Lean of the back at the start, half way and at the end, degrees from upright.")]
        [SerializeField] private Vector3 lipPitch = new Vector3(10f, 84f, 66f);

        [Header("Over an obstacle")]
        [Tooltip("Lean of the back at the start, over the obstacle and at the end, degrees from upright.")]
        [SerializeField] private Vector3 vaultPitch = new Vector3(70f, 72f, 64f);
        [Tooltip("Lean onto the hand that carries, degrees.")]
        [SerializeField, Range(0f, 40f)] private float vaultRoll = 20f;
        [Tooltip("The legs swing past beside that hand, degrees.")]
        [SerializeField, Range(0f, 60f)] private float vaultYaw = 16f;
        [Tooltip("Feet drawn up: beside, above and ahead of the hips, m.")]
        [SerializeField] private Vector3 vaultTuck = new Vector3(0.22f, -0.04f, 0.24f);
        [Tooltip("The hand is on the obstacle from this far ahead of the body until this far behind it, m.")]
        [SerializeField] private Vector2 vaultHand = new Vector2(0.55f, -0.42f);

        public float StrideUp => strideUp;
        public float StrideSide => strideSide;
        public float Stance => stance;
        public Vector2 Hand => hand;
        public Vector2 Foot => foot;
        public float FootOut => footOut;
        public float ThickestPole => thickestPole;
        public Vector2 RestSplit => restSplit;
        public Vector2 Lift => lift;
        public Vector2 HandArrives => handArrives;
        public Vector2 FootArrives => footArrives;
        public float RestStep => restStep;
        public float RestDistance => restDistance;
        public float HandStretch => handStretch;
        public Vector2 BodyOut => bodyOut;
        public float HipUp => hipUp;
        public float SpineExtra => spineExtra;
        public float Bend => bend;
        public float Sway => sway;
        public float SideLean => sideLean;
        public float Roll => roll;
        public float Yaw => yaw;
        public float Heave => heave;
        public float SettleSeconds => settleSeconds;
        public float LookUp => lookUp;
        public float LookSide => lookSide;
        public Vector2 HeldBack => heldBack;
        public Vector3 CarryPlace => carryPlace;
        public float SideReach => sideReach;
        public float HandInside => handInside;
        public float SideRound => sideRound;
        public float SideElbow => sideElbow;
        public Vector2 HeadRoom => headRoom;
        public float HeadLean => headLean;
        public float HeadSlide => headSlide;
        public float LipHandSide => lipHandSide;
        public float LipHandIn => lipHandIn;
        public float LipLetGo => lipLetGo;
        public Vector2 FirstFoot => firstFoot;
        public Vector2 SecondFoot => secondFoot;
        public Vector3 LipPitch => lipPitch;
        public Vector3 VaultPitch => vaultPitch;
        public float VaultRoll => vaultRoll;
        public float VaultYaw => vaultYaw;
        public Vector3 VaultTuck => vaultTuck;
        public Vector2 VaultHand => vaultHand;
    }
}
