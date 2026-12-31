using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>How hands and feet take hold of a surface and let go of it, how the spine bends, and how the orangutan moves on all fours. Read only while the game runs.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Motion", fileName = "MotionConfig")]
    public sealed class MotionConfig : ScriptableObject
    {
        [Header("Taking hold and letting go")]
        [Tooltip("Seconds in which a hand or foot settles on a new contact.")]
        [SerializeField, Range(0f, 0.5f)] private float plantBlendSeconds = 0.06f;
        [Tooltip("Seconds in which a released limb returns to the pose underneath.")]
        [SerializeField, Range(0f, 0.5f)] private float releaseBlendSeconds = 0.10f;
        [Tooltip("Seconds in which every contact is let go when the state changes, for example from Ground to Air.")]
        [SerializeField, Range(0f, 0.5f)] private float stateChangeBlendSeconds = 0.08f;
        [Tooltip("A contact further than this beyond the reach of its limb is dropped at once, metres. Catches teleports and lost supports.")]
        [SerializeField, Min(0.05f)] private float breakDistance = 0.6f;

        [Header("How fast a limb turns")]
        [Tooltip("Degrees per second an arm or leg in the air turns round its shoulder or hip at most: standing, and from half the speed of a run. A stride needs 1350 walking and 3000 running.")]
        [SerializeField] private Vector2 limbTurn = new Vector2(1600f, 3200f);

        [Header("Taking a hold in flight")]
        [Tooltip("Seconds in which the body gets going from all fours into the pose of a jump or a flight.")]
        [SerializeField, Range(0f, 0.4f)] private float takeOffSeconds = 0.12f;
        [Tooltip("How far the reaching hand may be behind its way to the hold, as a share of the time that is left. It closes on the hold together with the body.")]
        [SerializeField, Range(0.02f, 1f)] private float reachBehind = 0.2f;
        [Tooltip("Degrees the body turns towards a hold that is on the other side of it than the arm that holds on. Without it the arm lies across its throat.")]
        [SerializeField, Range(0f, 90f)] private float swingTurnIn = 70f;
        [Tooltip("Degrees per second it is drawn to turn round, hanging on a hold and in the air.")]
        [SerializeField, Range(90f, 1440f)] private float swingTurnRate = 540f;
        [Tooltip("It turns round on a hold only while it hangs below it: hardly any more from this angle on, degrees from hanging straight down.")]
        [SerializeField, Range(40f, 180f)] private float swingTurnBelow = 75f;
        [Tooltip("Seconds in which the body gets going from the pose of the flight into the swing.")]
        [SerializeField, Range(0f, 0.4f)] private float swingInSeconds = 0.14f;
        [Tooltip("How much of its speed the body loses against the hold when the hand closes: at 1 it stops there for a moment, above that it would go backwards.")]
        [SerializeField, Range(0f, 1.3f)] private float grabHangBack = 1f;
        [Tooltip("Seconds in which it loses that. At 0 the body stops from one frame to the next.")]
        [SerializeField, Range(0f, 0.2f)] private float grabSlowSeconds = 0.08f;

        [Header("Elbows and knees")]
        [Tooltip("The last metres of reach are used up gradually, so elbows and knees never snap straight.")]
        [SerializeField, Range(0f, 0.06f)] private float limbSoftness = 0.018f;
        [Tooltip("An arm that may stretch starts to give this long before it is straight, metres.")]
        [SerializeField, Range(0.005f, 0.1f)] private float stretchSoftness = 0.04f;
        [Tooltip("How far a planted hand or foot may stand off its wrist or ankle to stay exactly on the contact, metres. The fur hides it.")]
        [SerializeField, Range(0f, 0.04f)] private float jointPlay = 0.02f;

        [Header("Hands and feet")]
        [Tooltip("How far the wrist leans over the knuckles on the ground, degrees.")]
        [SerializeField, Range(0f, 30f)] private float knuckleLean = 15f;
        [Tooltip("How far the hand leans back under the bar it holds, degrees. 28 puts the bar in line with the forearm.")]
        [SerializeField, Range(0f, 28f)] private float gripLean = 14f;
        [Tooltip("How fast a hand or foot falls back in line with its limb after a contact, per second.")]
        [SerializeField, Min(1f)] private float relaxRate = 30f;

        [Header("Spine")]
        [Tooltip("Longest the spine may get beyond its 0.34 m between hips and shoulders, metres.")]
        [SerializeField, Range(0f, 0.2f)] private float spineMaxExtra = 0.18f;
        [Tooltip("Most the chest may be bent against the pelvis, degrees.")]
        [SerializeField, Range(0f, 45f)] private float spineMaxBend = 35f;
        [Tooltip("Share of a longer spine that the pelvis takes up by growing with it. The rest is the overlap between both parts sliding out.")]
        [SerializeField, Range(0f, 1f)] private float spinePelvisGrowth = 0.5f;
        [Tooltip("How much of a turn of the torso the pelvis makes. The chest makes up for the rest, so the back is curved.")]
        [SerializeField, Range(0f, 1f)] private float spinePelvisShare = 0.5f;
        [Tooltip("Longer spine in the air and while hanging, metres.")]
        [SerializeField, Range(0f, 0.2f)] private float spineAirExtra = 0.04f;
        [Tooltip("Longer spine while reaching for a hold, metres.")]
        [SerializeField, Range(0f, 0.2f)] private float spineReachExtra = 0.07f;

        [Header("On all fours")]
        [Tooltip("Longer spine while standing and walking, metres.")]
        [SerializeField, Range(0f, 0.2f)] private float fourSpineExtra = 0.18f;
        [Tooltip("How far the line from hips to shoulders leans forward from upright, degrees. 90 is level.")]
        [SerializeField, Range(30f, 80f)] private float fourPitch = 62f;
        [Tooltip("How much flatter than that line the pelvis lies, and how much steeper the chest stands, degrees.")]
        [SerializeField, Range(-15f, 15f)] private float fourBend = 8f;
        [Tooltip("Height of the hip joints above the ground, metres. At 0.45 the legs are straight.")]
        [SerializeField, Range(0.3f, 0.45f)] private float fourHipHeight = 0.42f;
        [Tooltip("Hips behind the middle of the capsule, metres.")]
        [SerializeField, Range(0f, 0.4f)] private float fourHipBack = 0.22f;
        [Tooltip("Hands beside the middle of the body, metres.")]
        [SerializeField, Range(0.15f, 0.4f)] private float fourHandSide = 0.25f;
        [Tooltip("Hands ahead of the shoulders, metres. Around zero the forearms are close to vertical.")]
        [SerializeField, Range(-0.15f, 0.2f)] private float fourHandAhead = 0.03f;

        [Header("Resting on all fours")]
        [Tooltip("Seconds on all fours before the orangutan does something by itself: the first time, and about that long after every time.")]
        [SerializeField] private Vector2 restSeconds = new Vector2(4.6f, 10f);
        [Tooltip("Seconds to rise on two feet, and to go down again when nothing hurries.")]
        [SerializeField, Range(0.1f, 1f)] private float riseSeconds = 0.45f;
        [Tooltip("Seconds it stays up and scratches.")]
        [SerializeField, Range(0.2f, 6f)] private float scratchSeconds = 2.2f;
        [Tooltip("Seconds to go down on all fours when the player moves.")]
        [SerializeField, Range(0.03f, 0.3f)] private float dropSeconds = 0.13f;
        [Tooltip("Lean of the back on two feet, degrees from upright.")]
        [SerializeField, Range(-10f, 40f)] private float uprightPitch = 5f;
        [Tooltip("Hip joints above the ground on two feet, metres.")]
        [SerializeField, Range(0.3f, 0.45f)] private float uprightHipHeight = 0.43f;
        [Tooltip("Hips behind the middle of the capsule on two feet, metres.")]
        [SerializeField, Range(0f, 0.3f)] private float uprightHipBack = 0.16f;
        [Tooltip("Feet beside the middle of the body, metres.")]
        [SerializeField, Range(0.08f, 0.3f)] private float fourFootSide = 0.16f;
        [Tooltip("Balls of the feet ahead of the hips, metres.")]
        [SerializeField, Range(-0.2f, 0.3f)] private float fourFootAhead = 0.02f;
        [Tooltip("Seconds for one hand or foot to step to a better place while standing.")]
        [SerializeField, Range(0.05f, 0.5f)] private float stepSeconds = 0.17f;
        [Tooltip("A hand or foot further than this from where it belongs takes such a step, metres.")]
        [SerializeField, Range(0.03f, 0.3f)] private float stepDistance = 0.10f;
        [Tooltip("The same for a hand or foot that is turned away from the way the body faces, degrees.")]
        [SerializeField, Range(5f, 90f)] private float stepTurn = 30f;

        [Header("Reaching out, and waiting")]
        [Tooltip("Walking: how much further ahead (x) and higher (y) a hand reaches before it comes down, metres.")]
        [SerializeField] private Vector2 walkReach = new Vector2(0.13f, 0.06f);
        [Tooltip("Bounding: how much further ahead (x) and higher (y) both hands stretch while nothing is on the ground, metres. All of it at full speed.")]
        [SerializeField] private Vector2 boundReach = new Vector2(0.30f, 0.20f);
        [Tooltip("Seconds after landing before hands and feet may stretch out like that. Until then they stay under the body.")]
        [SerializeField, Range(0f, 0.6f)] private float gatherSeconds = 0.28f;
        [Tooltip("How far the weight moves from side to side while it stands and waits, metres.")]
        [SerializeField, Range(0f, 0.04f)] private float idleSway = 0.014f;
        [Tooltip("How far the shoulders turn (x) and the head tilts (y) with that, degrees.")]
        [SerializeField] private Vector2 idleTurn = new Vector2(3f, 4f);
        [Tooltip("Seconds from one side to the other and back.")]
        [SerializeField, Range(1f, 12f)] private float idleSeconds = 5f;
        [Tooltip("How far the back rises and sinks with every breath, metres.")]
        [SerializeField, Range(0f, 0.02f)] private float breathHeight = 0.006f;

        [Header("Walk")]
        [Tooltip("Speed that goes with the walking stride below, metres per second.")]
        [SerializeField, Range(0.3f, 3f)] private float walkSpeed = 1.3f;
        [Tooltip("Seconds for one stride of all four limbs at that speed. 32 frames at 60 per second.")]
        [SerializeField, Range(0.3f, 1.5f)] private float walkCycleSeconds = 0.533f;
        [Tooltip("Seconds for one stride when it hardly moves.")]
        [SerializeField, Range(0.4f, 2f)] private float slowestCycleSeconds = 0.9f;
        [Tooltip("Share of a stride that each hand and foot is on the ground.")]
        [SerializeField, Range(0.5f, 0.8f)] private float walkStance = 0.6f;
        [Tooltip("How high a hand (x) and a foot (y) is lifted, metres.")]
        [SerializeField] private Vector2 walkLift = new Vector2(0.13f, 0.08f);
        [Tooltip("How far the weight moves over the standing side, metres.")]
        [SerializeField, Range(0f, 0.08f)] private float walkSway = 0.025f;
        [Tooltip("How far the shoulders turn along with the reaching hand, degrees.")]
        [SerializeField, Range(0f, 15f)] private float walkYaw = 6f;
        [Tooltip("How far the back goes up and down, metres.")]
        [SerializeField, Range(0f, 0.05f)] private float walkBob = 0.012f;

        [Header("Bound")]
        [Tooltip("Seconds for one stride at full speed. 18 frames at 60 per second.")]
        [SerializeField, Range(0.2f, 0.8f)] private float boundCycleSeconds = 0.30f;
        [Tooltip("From this speed on it bounds, metres per second.")]
        [SerializeField, Range(0.5f, 6f)] private float boundFromSpeed = 2.3f;
        [Tooltip("Below this speed it walks again, metres per second.")]
        [SerializeField, Range(0.5f, 6f)] private float walkFromSpeed = 1.8f;
        [Tooltip("Seconds in which one gait turns into the other.")]
        [SerializeField, Range(0.05f, 0.6f)] private float gaitChangeSeconds = 0.16f;
        [Tooltip("How much later the second hand and the second foot land, share of a stride.")]
        [SerializeField, Range(0f, 0.25f)] private float boundLead = 0.11f;
        [Tooltip("When the first foot lands after the first hand, share of a stride.")]
        [SerializeField, Range(0.2f, 0.6f)] private float boundFeetLand = 0.33f;
        [Tooltip("Longest share of a stride that a hand is on the ground.")]
        [SerializeField, Range(0.1f, 0.6f)] private float boundHandStance = 0.42f;
        [Tooltip("Longest share of a stride that a foot is on the ground.")]
        [SerializeField, Range(0.1f, 0.6f)] private float boundFootStance = 0.27f;
        [Tooltip("How high a hand (x) and a foot (y) is lifted, metres.")]
        [SerializeField] private Vector2 boundLift = new Vector2(0.16f, 0.12f);
        [Tooltip("How far the feet trail behind (x) and rise (y) after the push, metres. They come forward while the hands carry.")]
        [SerializeField] private Vector2 boundTrail = new Vector2(0.18f, 0.22f);
        [Tooltip("Hands (x) and feet (y) beside the middle of the body, metres. The feet land between the hands.")]
        [SerializeField] private Vector2 boundSides = new Vector2(0.23f, 0.12f);
        [Tooltip("Hands further ahead than while walking (below zero: closer), metres. The back is stretched further forward in a walk.")]
        [SerializeField, Range(-0.3f, 0.3f)] private float boundHandAhead = -0.06f;
        [Tooltip("Feet further ahead than while walking, metres. The hips come forward while the feet land, and without this they would land behind them.")]
        [SerializeField, Range(-0.3f, 0.3f)] private float boundFootAhead = 0.12f;
        [Tooltip("How much of the movement of the back below is used at the slowest bound. All of it at full speed.")]
        [SerializeField, Range(0f, 1f)] private float boundLeast = 0.6f;
        [Tooltip("The back through one bound, in order of the phase. Hands land first, the back rounds while the feet are gathered, stretches as they push off, and stays long in the air.")]
        [SerializeField] private BodyKey[] boundBody = 
        {
            new BodyKey { Phase = 0.00f, HipHeight = 0.48f, HipBack = 0.30f, Pitch = 80f, Bend = 0f, Extra = 0.16f },
            new BodyKey { Phase = 0.20f, HipHeight = 0.45f, HipBack = 0.19f, Pitch = 82f, Bend = 18f, Extra = 0.08f },
            new BodyKey { Phase = 0.40f, HipHeight = 0.37f, HipBack = 0.12f, Pitch = 67f, Bend = 16f, Extra = 0.05f },
            new BodyKey { Phase = 0.58f, HipHeight = 0.41f, HipBack = 0.22f, Pitch = 68f, Bend = 0f, Extra = 0.13f },
            new BodyKey { Phase = 0.72f, HipHeight = 0.49f, HipBack = 0.30f, Pitch = 73f, Bend = -10f, Extra = 0.18f },
            new BodyKey { Phase = 0.86f, HipHeight = 0.55f, HipBack = 0.33f, Pitch = 79f, Bend = -12f, Extra = 0.18f },
        };

        [Header("Reach of hands and feet on the ground")]
        [Tooltip("Longest way the body may move over a planted hand, metres. At speed this decides how long the hand stays.")]
        [SerializeField, Range(0.2f, 1.2f)] private float handTravel = 0.74f;
        [Tooltip("Longest way the body may move over a planted foot, metres.")]
        [SerializeField, Range(0.2f, 1f)] private float footTravel = 0.56f;
        [Tooltip("A planted hand lets go when the arm has to be this many times its length.")]
        [SerializeField, Range(1f, 1.4f)] private float handOverreach = 1.08f;
        [Tooltip("A planted foot lets go when the leg has to be this many times its length.")]
        [SerializeField, Range(0.9f, 1.1f)] private float footOverreach = 1.01f;
        [Tooltip("Seconds a hand or foot stays at least, unless it is out of reach.")]
        [SerializeField, Range(0f, 0.2f)] private float leastStance = 0.04f;
        [Tooltip("How far the heel comes up before the foot leaves the ground, degrees.")]
        [SerializeField, Range(0f, 70f)] private float heelLift = 40f;
        [Tooltip("The last metres of reach of a limb in the air are used up gradually, so that it does not snap straight.")]
        [SerializeField, Range(0f, 0.15f)] private float swingSoftness = 0.08f;
        [Tooltip("Shortest an arm (x) or leg (y) folds in the air, as a share of its length.")]
        [SerializeField] private Vector2 swingFold = new Vector2(0.5f, 0.68f);
        [Tooltip("While it sits: shortest a leg folds, as a share of its length (x), and how high a foot is lifted, metres (y). The hip is low then, and with a longer leg or a lower step the foot goes into the ground on its way.")]
        [SerializeField] private Vector2 seatStep = new Vector2(0.68f, 0.10f);
        [Tooltip("How far the knees point outwards on the ground, next to how far they point ahead. At 0 straight ahead, where they go into the belly; at 1 half to the side.")]
        [SerializeField, Range(0f, 1.5f)] private float kneesOut = 0.8f;
        [Tooltip("The same as below for a foot. A leg is only 0.37 m long: with much more it swings up into the belly.")]
        [SerializeField, Range(0f, 1.5f)] private float footFollowThrough = 0.35f;
        [Tooltip("How far a hand is carried on by the speed of the ground as it lifts and lands, metres.")]
        [SerializeField, Range(0f, 1.5f)] private float followThrough = 0.6f;

        [Header("Starting, stopping and turning")]
        [Tooltip("Moment in the stride at which a walk (x) and a bound (y) begins from standing.")]
        [SerializeField] private Vector2 startPhase = new Vector2(0.6f, 0.5f);
        [Tooltip("While braking: hips further back (x, metres) and lower (y, metres), and the back leans further forward (z, degrees).")]
        [SerializeField] private Vector3 brakeBody = new Vector3(0.08f, 0.07f, -4f);
        [Tooltip("How far ahead of their usual place the hands land to brake, metres.")]
        [SerializeField, Range(0f, 0.3f)] private float brakeReach = 0.08f;
        [Tooltip("A hand in the air is on the ground within this time when it brakes, seconds.")]
        [SerializeField, Range(0.02f, 0.2f)] private float brakeStepSeconds = 0.06f;
        [Tooltip("Most the body leans into a turn, degrees.")]
        [SerializeField, Range(0f, 30f)] private float turnLean = 13f;
        [Tooltip("Lean per metre per second squared of sideways pull, degrees.")]
        [SerializeField, Range(0f, 3f)] private float turnLeanRate = 0.5f;
        [Tooltip("Turning on the spot counts as walking round a circle of this size, metres.")]
        [SerializeField, Range(0f, 0.6f)] private float pivotRadius = 0.25f;
        [Tooltip("A planted hand or foot turned further than this away from the body lets go, degrees.")]
        [SerializeField, Range(20f, 90f)] private float pivotTurn = 38f;

        [Header("Ground")]
        [Tooltip("Hands and feet find steps up to this high above the ground they are on, metres.")]
        [SerializeField, Range(0.1f, 1f)] private float probeUp = 0.55f;
        [Tooltip("And down to this far below it, metres.")]
        [SerializeField, Range(0.1f, 1.5f)] private float probeDown = 0.6f;
        [Tooltip("Hands and feet stay this far away from a wall, metres.")]
        [SerializeField, Range(0f, 0.3f)] private float wallGap = 0.10f;
        [Tooltip("Room the head and shoulders need ahead of the middle of the capsule, metres. Close to a wall the body draws back and rises.")]
        [SerializeField, Range(0.3f, 1f)] private float headRoom = 0.78f;
        [Tooltip("How much the back rises there, degrees per metre.")]
        [SerializeField, Range(0f, 200f)] private float headRoomRise = 60f;
        [Tooltip("How much higher the hips are going down a slope, metres per metre of fall ahead. Too high and the feet do not reach the ground; below zero the knees bend more.")]
        [SerializeField, Range(-0.3f, 0.5f)] private float downhillRise = 0.18f;
        [Tooltip("Seconds in which the body follows a step or the start of a slope.")]
        [SerializeField, Range(0.01f, 0.3f)] private float groundSmoothSeconds = 0.06f;
        [Tooltip("Walking off a kerb counts as running on for this long, seconds, while there is ground within reach.")]
        [SerializeField, Range(0f, 0.5f)] private float stepDownSeconds = 0.22f;

        [Header("Landing and leaving the ground")]
        [Tooltip("Hands and feet reach for the ground this long before it is there, seconds.")]
        [SerializeField, Range(0f, 0.3f)] private float landReachSeconds = 0.10f;
        [Tooltip("Seconds in which the back goes from another state into the stride.")]
        [SerializeField, Range(0.02f, 0.5f)] private float landBlendSeconds = 0.16f;
        [Tooltip("How far the body sinks into its arms and legs per metre per second of the fall, metres.")]
        [SerializeField, Range(0f, 0.04f)] private float landDip = 0.011f;
        [Tooltip("Seconds in which most of that is gone again.")]
        [SerializeField, Range(0.02f, 0.5f)] private float landDipSeconds = 0.10f;
        [Tooltip("The feet stay behind on the ground for this long after a jump, seconds.")]
        [SerializeField, Range(0f, 0.3f)] private float pushOffSeconds = 0.11f;
        [Tooltip("The same for the hands.")]
        [SerializeField, Range(0f, 0.3f)] private float pushOffHandSeconds = 0.05f;
        [Tooltip("Lean of the body in a jump per metre per second ahead (x), and the most it leans (y), degrees.")]
        [SerializeField] private Vector2 jumpLean = new Vector2(6.5f, 44f);

        [Header("Life: idle moves, looking about and variety")]
        [Tooltip("What it does by itself while it waits, for how long and how often.")]
        [SerializeField] private IdleMove[] idleMoves =
        {
            new IdleMove(IdleAct.Scratch, 2.2f, 1f), new IdleMove(IdleAct.LookOut, 3.4f, 1.2f), new IdleMove(IdleAct.Stretch, 1.9f, 0.9f), new IdleMove(IdleAct.Sit, 10f, 3f),
            new IdleMove(IdleAct.Shake, 0.9f, 1f), new IdleMove(IdleAct.ScratchSide, 2f, 1.3f), new IdleMove(IdleAct.Sniff, 2.6f, 1.1f),
            new IdleMove(IdleAct.Wave, 1.7f, 0f), new IdleMove(IdleAct.Cheer, 1.9f, 0f), new IdleMove(IdleAct.Swat, 1.3f, 0f),
        };
        [Tooltip("Seconds of waiting before it may sit down.")]
        [SerializeField, Range(0f, 120f)] private float sitAfterSeconds = 14f;
        [Tooltip("Seconds to sit down, and to get up again when nothing hurries.")]
        [SerializeField, Range(0.1f, 2f)] private float sitDownSeconds = 0.7f;
        [Tooltip("Hip joints above the ground when it sits, metres.")]
        [SerializeField, Range(0.05f, 0.4f)] private float seatHeight = 0.14f;
        [Tooltip("Lean of the back while it sits, degrees from upright.")]
        [SerializeField, Range(-20f, 40f)] private float seatPitch = -6f;
        [Tooltip("Feet when it sits: beside the middle of the body (x) and ahead of the hips (y), metres.")]
        [SerializeField] private Vector2 seatFeet = new Vector2(0.24f, 0.42f);
        [Tooltip("Seconds it stands still with food in its hand before it nibbles at it.")]
        [SerializeField, Range(0f, 20f)] private float nibbleAfterSeconds = 1.2f;
        [Tooltip("It looks at people (x) and gulls (y) that are nearer than this, metres.")]
        [SerializeField] private Vector2 watchRange = new Vector2(8f, 12f);
        [Tooltip("Not at anybody further to the side than this, degrees.")]
        [SerializeField, Range(10f, 150f)] private float watchAngle = 95f;
        [Tooltip("Seconds that the player leaves the camera alone before the head looks at others by itself.")]
        [SerializeField, Range(0f, 10f)] private float aimSeconds = 1.2f;
        [Tooltip("It waves at people nearer than this, and at the other orangutan from half as far again, metres.")]
        [SerializeField, Range(0f, 15f)] private float greetRange = 4.5f;
        [Tooltip("It bats at a gull in the air nearer than this, metres.")]
        [SerializeField, Range(0f, 15f)] private float swatRange = 7f;
        [Tooltip("It sniffs at food nearer than this, metres.")]
        [SerializeField, Range(0f, 6f)] private float foodRange = 2.2f;
        [Tooltip("How far it rolls (x) and turns (y) to one side as it lands, degrees. Every landing is a little different.")]
        [SerializeField] private Vector2 landTwist = new Vector2(7f, 8f);
        [Tooltip("Share of the jumps without a hold in reach that are tucked or wide instead of long.")]
        [SerializeField, Range(0f, 1f)] private float leapVariety = 0.45f;
        [Tooltip("Share of the high releases that become a somersault.")]
        [SerializeField, Range(0f, 1f)] private float flipChance = 0.5f;
        [Tooltip("Slowest speed upwards for a somersault, metres per second.")]
        [SerializeField, Range(0f, 15f)] private float flipFromSpeed = 4f;
        [Tooltip("Seconds for a somersault. Only when it stays in the air for twice as long.")]
        [SerializeField, Range(0.3f, 1.5f)] private float flipSeconds = 0.55f;
        [Tooltip("Seconds on a hold before it dangles its legs and looks about.")]
        [SerializeField, Range(0.5f, 20f)] private float dangleAfterSeconds = 2.2f;

        [Header("Carrying on three limbs")]
        [Tooltip("Where a small thing is held, from the right shoulder: right, up and ahead, metres.")]
        [SerializeField] private Vector3 carryPlace = new Vector3(0.20f, -0.15f, 0.27f);
        [Tooltip("The walking hand beside the middle of the body while the other one carries, metres.")]
        [SerializeField, Range(0f, 0.3f)] private float carryHandSide = 0.13f;
        [Tooltip("Lean over the walking hand, degrees.")]
        [SerializeField, Range(0f, 15f)] private float carryLean = 5f;

        public float PlantBlendSeconds => plantBlendSeconds;
        public float ReleaseBlendSeconds => releaseBlendSeconds;
        public float StateChangeBlendSeconds => stateChangeBlendSeconds;
        public float BreakDistance => breakDistance;
        public Vector2 LimbTurn => limbTurn;
        public float TakeOffSeconds => takeOffSeconds;
        public float ReachBehind => reachBehind;
        public float SwingTurnIn => swingTurnIn;
        public float SwingTurnRate => swingTurnRate;
        public float SwingTurnBelow => swingTurnBelow;
        public float SwingInSeconds => swingInSeconds;
        public float GrabHangBack => grabHangBack;
        public float GrabSlowSeconds => grabSlowSeconds;
        public float LimbSoftness => limbSoftness;
        public float StretchSoftness => stretchSoftness;
        public float JointPlay => jointPlay;
        public float KnuckleLean => knuckleLean;
        public float GripLean => gripLean;
        public float RelaxRate => relaxRate;
        public float SpineMaxExtra => spineMaxExtra;
        public float SpineMaxBend => spineMaxBend;
        public float SpinePelvisGrowth => spinePelvisGrowth;
        public float SpinePelvisShare => spinePelvisShare;
        public float SpineAirExtra => spineAirExtra;
        public float SpineReachExtra => spineReachExtra;
        public float FourSpineExtra => fourSpineExtra;
        public float FourPitch => fourPitch;
        public float FourBend => fourBend;
        public float FourHipHeight => fourHipHeight;
        public float FourHipBack => fourHipBack;
        public float FourHandSide => fourHandSide;
        public float FourHandAhead => fourHandAhead;
        public Vector2 RestSeconds => restSeconds;
        public float RiseSeconds => riseSeconds;
        public float ScratchSeconds => scratchSeconds;
        public float DropSeconds => dropSeconds;
        public float UprightPitch => uprightPitch;
        public float UprightHipHeight => uprightHipHeight;
        public float UprightHipBack => uprightHipBack;
        public float FourFootSide => fourFootSide;
        public float FourFootAhead => fourFootAhead;
        public float StepSeconds => stepSeconds;
        public float StepDistance => stepDistance;
        public float StepTurn => stepTurn;
        public float WalkSpeed => walkSpeed;
        public float WalkCycleSeconds => walkCycleSeconds;
        public float SlowestCycleSeconds => slowestCycleSeconds;
        public Vector2 WalkReach => walkReach;
        public Vector2 BoundReach => boundReach;
        public float GatherSeconds => gatherSeconds;
        public float IdleSway => idleSway;
        public Vector2 IdleTurn => idleTurn;
        public float IdleSeconds => idleSeconds;
        public float BreathHeight => breathHeight;
        public float WalkStance => walkStance;
        public Vector2 WalkLift => walkLift;
        public float WalkSway => walkSway;
        public float WalkYaw => walkYaw;
        public float WalkBob => walkBob;
        public float BoundCycleSeconds => boundCycleSeconds;
        public float BoundFromSpeed => boundFromSpeed;
        public float WalkFromSpeed => walkFromSpeed;
        public float GaitChangeSeconds => gaitChangeSeconds;
        public float BoundLead => boundLead;
        public float BoundFeetLand => boundFeetLand;
        public float BoundHandStance => boundHandStance;
        public float BoundFootStance => boundFootStance;
        public Vector2 BoundLift => boundLift;
        public Vector2 BoundTrail => boundTrail;
        public Vector2 BoundSides => boundSides;
        public float BoundHandAhead => boundHandAhead;
        public float BoundFootAhead => boundFootAhead;
        public float BoundLeast => boundLeast;
        public BodyKey[] BoundBody => boundBody;
        public float HandTravel => handTravel;
        public float FootTravel => footTravel;
        public float HandOverreach => handOverreach;
        public float FootOverreach => footOverreach;
        public float LeastStance => leastStance;
        public float HeelLift => heelLift;
        public float SwingSoftness => swingSoftness;
        public Vector2 SwingFold => swingFold;
        public Vector2 SeatStep => seatStep;
        public float KneesOut => kneesOut;
        public float FollowThrough => followThrough;
        public float FootFollowThrough => footFollowThrough;
        public Vector2 StartPhase => startPhase;
        public Vector3 BrakeBody => brakeBody;
        public float BrakeReach => brakeReach;
        public float BrakeStepSeconds => brakeStepSeconds;
        public float TurnLean => turnLean;
        public float TurnLeanRate => turnLeanRate;
        public float PivotRadius => pivotRadius;
        public float PivotTurn => pivotTurn;
        public float ProbeUp => probeUp;
        public float ProbeDown => probeDown;
        public float WallGap => wallGap;
        public float HeadRoom => headRoom;
        public float HeadRoomRise => headRoomRise;
        public float DownhillRise => downhillRise;
        public float GroundSmoothSeconds => groundSmoothSeconds;
        public float StepDownSeconds => stepDownSeconds;
        public float LandReachSeconds => landReachSeconds;
        public float LandBlendSeconds => landBlendSeconds;
        public float LandDip => landDip;
        public float LandDipSeconds => landDipSeconds;
        public float PushOffSeconds => pushOffSeconds;
        public float PushOffHandSeconds => pushOffHandSeconds;
        public Vector2 JumpLean => jumpLean;
        public Vector3 CarryPlace => carryPlace;
        public float CarryHandSide => carryHandSide;
        public float CarryLean => carryLean;
        public IdleMove[] IdleMoves => idleMoves;
        public float SitAfterSeconds => sitAfterSeconds;
        public float SitDownSeconds => sitDownSeconds;
        public float SeatHeight => seatHeight;
        public float SeatPitch => seatPitch;
        public Vector2 SeatFeet => seatFeet;
        public float NibbleAfterSeconds => nibbleAfterSeconds;
        public Vector2 WatchRange => watchRange;
        public float WatchAngle => watchAngle;
        public float AimSeconds => aimSeconds;
        public float GreetRange => greetRange;
        public float SwatRange => swatRange;
        public float FoodRange => foodRange;
        public Vector2 LandTwist => landTwist;
        public float LeapVariety => leapVariety;
        public float FlipChance => flipChance;
        public float FlipFromSpeed => flipFromSpeed;
        public float FlipSeconds => flipSeconds;
        public float DangleAfterSeconds => dangleAfterSeconds;
    }
}
