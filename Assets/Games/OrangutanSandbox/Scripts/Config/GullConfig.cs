using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What scares gulls, how they fly and what they steal.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Gull Config", fileName = "GullConfig")]
    public class GullConfig : ScriptableObject
    {
        [Header("Frights")]
        [Tooltip("An orangutan that runs scares them from this far, m. How near it can walk up is on each gull.")]
        [Min(0f)] public float RunScare = 7.5f;
        [Tooltip("From this speed it counts as running, m/s.")]
        [Min(0f)] public float RunSpeed = 3f;
        [Min(0f)] public float CartScare = 5f;
        [Tooltip("A thrown prop scares them from this far, m.")]
        [Min(0f)] public float ThrowScare = 3.5f;
        [Tooltip("Slowest prop that counts as thrown, m/s.")]
        [Min(0f)] public float ThrowSpeed = 3.5f;
        [Tooltip("A prop that comes this close hits, m.")]
        [Min(0f)] public float HitRadius = 0.55f;
        [Tooltip("One scared gull takes the others within this distance along, m.")]
        [Min(0f)] public float Panic = 8f;
        [Tooltip("The others follow within this time, s.")]
        [Min(0f)] public float PanicDelay = 0.35f;

        [Header("Flight, m/s")]
        [Min(0.1f)] public float BurstSpeed = 9.5f;
        [Tooltip("How long they fly straight away from a fright, s.")]
        [Min(0f)] public float BurstTime = 1.1f;
        [Min(0.1f)] public float Agility = 16f;
        [Tooltip("They come down to land from this height above their spot, m.")]
        [Min(0f)] public float Approach = 5f;
        [Min(0.1f)] public float DiveSpeed = 11f;

        [Header("Stealing")]
        [Tooltip("Food has to lie still for this long, s.")]
        [Min(0f)] public float LyingTime = 2.5f;
        [Tooltip("The orangutan has to stay this far from it, m.")]
        [Min(0f)] public float KeepAway = 2.6f;
        [Tooltip("Only within this distance of the orangutan, so somebody sees it, m.")]
        [Min(0f)] public float NearPlayer = 40f;
        [Tooltip("How far a gull comes from, m.")]
        [Min(0f)] public float Range = 60f;
        [Tooltip("Shortest time between two thefts, s.")]
        [Min(0f)] public float StealAgain = 9f;
        [Tooltip("Shortest and longest time between snacks taken out of somebody's hand, s.")]
        public Vector2 SnackEvery = new Vector2(35f, 70f);
        [Tooltip("Only from people this near the orangutan, m.")]
        [Min(0f)] public float SnackNearPlayer = 22f;
        [Tooltip("Flies about with it for this long, s...")]
        [Min(0f)] public float CarryTime = 7f;
        [Tooltip("...and then eats it, s. After that it is back where it belongs.")]
        [Min(0f)] public float EatTime = 3f;

        [Header("Night")]
        [Tooltip("Share of the gulls that sleep at night, as far as there are roosts for them. The others carry on as by day.")]
        [Range(0f, 1f)] public float NightSleepers = 0.8f;
        [Tooltip("They leave for their roosts within this time after nightfall, shortest and longest, s.")]
        public Vector2 BedTime = new Vector2(1f, 25f);
        [Tooltip("They wake up within this time after daybreak, shortest and longest, s.")]
        public Vector2 WakeTime = new Vector2(1f, 20f);
        [Tooltip("From landing on a roost until the head is tucked in, s.")]
        [Min(0f)] public float DozeOff = 2.5f;
        [Tooltip("Height of their round above a roost, before they come down on it, m.")]
        [Min(0f)] public float RoostRound = 9f;
        [Tooltip("An orangutan that walks wakes a sleeping one from this near, m.")]
        [Min(0f)] public float SleepScare = 2f;
        [Tooltip("One that runs does so from this near, m.")]
        [Min(0f)] public float SleepRunScare = 4f;
        [Min(0f)] public float SleepCartScare = 3f;
        [Tooltip("A thrown prop wakes them from this near, m.")]
        [Min(0f)] public float SleepThrowScare = 1.5f;
        [Tooltip("One that is woken takes other sleepers within this distance along, m.")]
        [Min(0f)] public float SleepPanic = 2.5f;
        [Tooltip("Shortest time in the air after being woken, s.")]
        [Min(0f)] public float SleepAway = 6f;
    }
}
