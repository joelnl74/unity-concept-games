using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// What the orangutan does with clips made by hand, and for each of them whether it really does or is still calculated. Read only while
    /// playing: the switches of the debug panel are in ClipChoice.
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Orangutan Clips", fileName = "OrangutanClips")]
    public sealed class OrangutanClips : ScriptableObject
    {
        [Header("Drinking a can")]
        [SerializeField, Tooltip("On: the clip. Off: calculated, with the numbers of the Drink Config.")]
        private bool isDrinkClip;
        [SerializeField] private ActClip drink;

        [Header("Standing and waiting")]
        [SerializeField, Tooltip("On: it gets up on two feet and slouches as in the clip. Off: it waits on all fours, calculated.")]
        private bool isIdleClip;
        [SerializeField, Tooltip("Over and over. Its last moment has to be its first.")]
        private ActClip idle;
        [SerializeField, Tooltip("Once in a while in between. Every other time with the other hand.")]
        private ActClip idleMoment;
        [SerializeField, Range(1, 10), Tooltip("How often the first one is played before the second comes.")]
        private int loopsBefore = 1;
        [SerializeField, Range(0.2f, 10f), Tooltip("Seconds that it stands still before it gets up.")]
        private float idlesAfter = 1.2f;
        [SerializeField, Range(0f, 60f), Tooltip("Least seconds before it does something else by itself, such as sitting down.")]
        private float restSeconds = 11f;

        public bool IsDrinkClip => isDrinkClip;
        public bool IsIdleClip => isIdleClip;
        public ActClip Drink => drink;
        public ActClip Idle => idle;
        public ActClip IdleMoment => idleMoment;
        public float IdlesAfter => idlesAfter;
        public float RestSeconds => restSeconds;

        /// <summary>What it does so many seconds after it got up. The same in every window that sees it standing for as long.</summary>
        public ActClip IdleAt(float seconds, out float age, out bool isMirrored)
        {
            float first = idle.Seconds * loopsBefore, round = first + idleMoment.Seconds;
            int number = Mathf.FloorToInt(seconds / round);
            age = seconds - number * round;
            isMirrored = false;
            if (age < first)
            {
                age %= idle.Seconds;
                return idle;
            }
            age -= first;
            isMirrored = number % 2 == 1;
            return idleMoment;
        }
    }
}
