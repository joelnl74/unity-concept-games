using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// How the orangutan moves on walls and trunks, over a lip and over low obstacles. How that looks is in ClimbPoseConfig.
    /// Assigned in OrangutanTuning, so every orangutan has it. Read only while the game runs.
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Climb", fileName = "ClimbConfig")]
    public sealed class ClimbConfig : ScriptableObject
    {
        [Header("Taking hold of a wall or trunk")]
        [Tooltip("From the middle of the body to the wall, on foot with the stick towards it, m.")]
        [SerializeField, Range(0.4f, 2f)] private float reachOnFoot = 0.95f;
        [Tooltip("The same without the stick, by the way it faces, m. Smaller, so that a jump in front of a wall stays a jump.")]
        [SerializeField, Range(0.4f, 2f)] private float reachStanding = 0.75f;
        [Tooltip("The same in the air, m.")]
        [SerializeField, Range(0.4f, 2.5f)] private float reachInAir = 1.35f;
        [Tooltip("Within this distance and with the stick straight at it, the wall comes before a hold, m.")]
        [SerializeField, Range(0.4f, 2f)] private float sureReach = 0.75f;
        [Tooltip("How far the wall may be off the way the stick points or the body faces, degrees.")]
        [SerializeField, Range(5f, 80f)] private float facingAngle = 38f;
        [Tooltip("The same in the air, degrees. Generous, because the stick says where it wants to go.")]
        [SerializeField, Range(5f, 89f)] private float airAngle = 62f;
        [Tooltip("On foot the wall has to go up at least this far above the middle of the body, m. Lower things are vaulted or jumped on.")]
        [SerializeField, Range(0f, 1.5f)] private float leastHeight = 0.95f;
        [Tooltip("Seconds in which the body swings in to the wall.")]
        [SerializeField, Range(0.02f, 0.5f)] private float settleSeconds = 0.17f;
        [Tooltip("Speed along the wall that a running or jumping start keeps, at most, m/s.")]
        [SerializeField, Range(0f, 6f)] private float keepSpeed = 3f;
        [Tooltip("After letting go, the same wall is left alone this long, s. Another wall is not.")]
        [SerializeField, Range(0f, 2f)] private float ignoreReleased = 0.45f;
        [Tooltip("The button does nothing for this long after taking hold, s. So one press is never two actions.")]
        [SerializeField, Range(0f, 0.5f)] private float releaseGuard = 0.14f;

        [Header("Moving on it")]
        [Tooltip("m/s.")]
        [SerializeField, Range(0.3f, 5f)] private float upSpeed = 1.75f;
        [Tooltip("m/s.")]
        [SerializeField, Range(0.3f, 5f)] private float downSpeed = 2.1f;
        [Tooltip("m/s, as the body moves.")]
        [SerializeField, Range(0.3f, 5f)] private float sideSpeed = 1.55f;
        [Tooltip("Starting and stopping, m/s2.")]
        [SerializeField, Range(1f, 60f)] private float pull = 13f;
        [Tooltip("Share of the speed left with something in one hand.")]
        [SerializeField, Range(0.1f, 1f)] private float oneHandShare = 0.62f;
        [Tooltip("Pressing the button with nothing else to do: a heave up at this speed, m/s.")]
        [SerializeField, Range(0f, 8f)] private float heaveSpeed = 4f;
        [Tooltip("Tilt of the stick before it counts as up, down or sideways.")]
        [SerializeField, Range(0.05f, 0.9f)] private float stickThreshold = 0.35f;
        [Tooltip("Middle of the body to the wall, m. More than the 0.3 of the capsule, or the ground would push it off.")]
        [SerializeField, Range(0.31f, 0.7f)] private float bodyGap = 0.37f;
        [Tooltip("Middle of the body below the top edge when it can get no higher, m. The hands are on the edge then.")]
        [SerializeField, Range(0.2f, 1.1f)] private float topRoom = 0.85f;
        [Tooltip("Middle of the body above the ground when it can get no lower, m.")]
        [SerializeField, Range(0.2f, 1f)] private float footRoom = 0.5f;
        [Tooltip("Pushing against something for this long shows that it cannot go on, s.")]
        [SerializeField, Range(0f, 1f)] private float heldBackAfter = 0.12f;

        [Header("What can be climbed")]
        [Tooltip("Upward part of the surface normal, 1 is level ground. Flatter than this is ground, steeper is a wall. 0.55 is 57 degrees, where walking stops.")]
        [SerializeField, Range(0.2f, 0.9f)] private float flattestWall = 0.55f;
        [Tooltip("How far a wall may hang over, as the downward part of its normal. 0.5 is 30 degrees past upright. More is a ceiling.")]
        [SerializeField, Range(0f, 0.95f)] private float mostOverhang = 0.5f;
        [Tooltip("Largest thing sticking out of the wall that it climbs round, such as a cornice, m.")]
        [SerializeField, Range(0f, 1f)] private float stepOut = 0.65f;
        [Tooltip("Largest step back in the wall that it reaches over, such as a window or the top of a cornice, m.")]
        [SerializeField, Range(0f, 1f)] private float stepIn = 0.6f;
        [Tooltip("Climbing straight up under something narrow such as a cable, it moves aside by itself this far at most, m.")]
        [SerializeField, Range(0f, 2f)] private float stepAside = 0.8f;
        [Tooltip("Turning along with the wall, degrees per second.")]
        [SerializeField, Range(30f, 1080f)] private float turnSpeed = 330f;
        [Tooltip("Swinging in to the wall while it takes hold, m/s.")]
        [SerializeField, Range(1f, 15f)] private float settleSpeed = 6f;
        [Tooltip("Back to its distance from the wall where that steps back, m/s.")]
        [SerializeField, Range(0.5f, 10f)] private float stepSpeed = 2.6f;
        [Tooltip("The body never moves faster than this over a wall, m/s.")]
        [SerializeField, Range(2f, 20f)] private float largestSpeed = 7f;

        [Header("Edges")]
        [Tooltip("In the air it reaches an edge this far above the middle of its body, m.")]
        [SerializeField, Range(0.3f, 2f)] private float edgeAbove = 1.15f;
        [Tooltip("From its feet to the edge, at most, m.")]
        [SerializeField, Range(0.2f, 1.5f)] private float edgeReach = 0.75f;
        [Tooltip("Along an edge by hand: the widest gap in it that an arm reaches over, m.")]
        [SerializeField, Range(0f, 0.9f)] private float handOver = 0.45f;
        [Tooltip("Along an edge by hand: a side at least this wide is worth going round the corner for. The end of a rail or beam is not, m.")]
        [SerializeField, Range(0.1f, 1f)] private float leastSide = 0.35f;
        [Tooltip("Lower than this below the edge there is no reason to climb down, m.")]
        [SerializeField, Range(0.5f, 5f)] private float leastDrop = 1.6f;
        [Tooltip("Seconds to get backwards over the edge.")]
        [SerializeField, Range(0.2f, 2f)] private float downSeconds = 0.7f;

        [Header("Leaping off")]
        [Tooltip("Away from the wall, up, and to the side the stick points, m/s.")]
        [SerializeField] private Vector3 leap = new Vector3(4.4f, 5.4f, 3.6f);

        [Header("Over the top")]
        [Tooltip("Seconds to get over a lip and on its feet.")]
        [SerializeField, Range(0.2f, 1.5f)] private float mantleSeconds = 0.5f;
        [Tooltip("Longer for every metre the feet go further up or down than the usual 1.2 m, s.")]
        [SerializeField, Range(0f, 0.5f)] private float mantlePerMetre = 0.12f;
        [Tooltip("Speed over the roof at the end when the stick points there, m/s.")]
        [SerializeField, Range(0f, 6f)] private float mantleExitSpeed = 2.8f;
        [Tooltip("How often to look again whether there is room above, s.")]
        [SerializeField, Range(0.05f, 1f)] private float lookAgain = 0.2f;
        [Tooltip("Faster than this on a rail or cornice it swings, and does not climb up yet, m/s.")]
        [SerializeField, Range(0f, 10f)] private float mantleBelowSpeed = 4.5f;
        [Tooltip("With another hold in reach it only climbs up when it hangs almost still and the stick points there, m/s.")]
        [SerializeField, Range(0f, 5f)] private float mantleStillSpeed = 1.2f;

        [Header("Vaulting")]
        [Tooltip("Lower than this is a step, higher than that is a wall, m.")]
        [SerializeField] private Vector2 vaultHeight = new Vector2(0.28f, 1.4f);
        [Tooltip("Slower than this it jumps, m/s.")]
        [SerializeField, Range(0f, 6f)] private float vaultFromSpeed = 2.6f;
        [Tooltip("How far ahead the obstacle may be: a fixed part, m, and seconds of running.")]
        [SerializeField] private Vector2 vaultAhead = new Vector2(0.55f, 0.27f);
        [Tooltip("Middle of the body above the top as it goes over, m.")]
        [SerializeField, Range(0.35f, 0.8f)] private float vaultClearance = 0.42f;
        [Tooltip("The ground where it lands may be this much lower than where it starts, m. Otherwise it is a jump, so nobody vaults into the bay.")]
        [SerializeField, Range(0f, 10f)] private float vaultDrop = 2f;
        [Tooltip("Share of the speed kept over the obstacle.")]
        [SerializeField, Range(0.8f, 1.1f)] private float vaultKeeps = 0.96f;
        [Tooltip("A hold comes before the vault when it is this close to the way it runs, degrees.")]
        [SerializeField, Range(0f, 90f)] private float vaultHoldAngle = 32f;

        public float ReachOnFoot => reachOnFoot;
        public float ReachStanding => reachStanding;
        public float ReachInAir => reachInAir;
        public float SureReach => sureReach;
        public float FacingAngle => facingAngle;
        public float AirAngle => airAngle;
        public float LeastHeight => leastHeight;
        public float SettleSeconds => settleSeconds;
        public float KeepSpeed => keepSpeed;
        public float IgnoreReleased => ignoreReleased;
        public float ReleaseGuard => releaseGuard;
        public float UpSpeed => upSpeed;
        public float DownSpeed => downSpeed;
        public float SideSpeed => sideSpeed;
        public float Pull => pull;
        public float OneHandShare => oneHandShare;
        public float HeaveSpeed => heaveSpeed;
        public float StickThreshold => stickThreshold;
        public float BodyGap => bodyGap;
        public float TopRoom => topRoom;
        public float FootRoom => footRoom;
        public float HeldBackAfter => heldBackAfter;
        public float FlattestWall => flattestWall;
        public float MostOverhang => mostOverhang;
        public float StepOut => stepOut;
        public float StepIn => stepIn;
        public float StepAside => stepAside;
        public float TurnSpeed => turnSpeed;
        public float SettleSpeed => settleSpeed;
        public float StepSpeed => stepSpeed;
        public float LargestSpeed => largestSpeed;
        public float EdgeAbove => edgeAbove;
        public float EdgeReach => edgeReach;
        public float HandOver => handOver;
        public float LeastSide => leastSide;
        public float LeastDrop => leastDrop;
        public float DownSeconds => downSeconds;
        public Vector3 Leap => leap;
        public float MantleSeconds => mantleSeconds;
        public float MantlePerMetre => mantlePerMetre;
        public float MantleExitSpeed => mantleExitSpeed;
        public float LookAgain => lookAgain;
        public float MantleBelowSpeed => mantleBelowSpeed;
        public float MantleStillSpeed => mantleStillSpeed;
        public Vector2 VaultHeight => vaultHeight;
        public float VaultFromSpeed => vaultFromSpeed;
        public Vector2 VaultAhead => vaultAhead;
        public float VaultClearance => vaultClearance;
        public float VaultDrop => vaultDrop;
        public float VaultKeeps => vaultKeeps;
        public float VaultHoldAngle => vaultHoldAngle;
    }
}
