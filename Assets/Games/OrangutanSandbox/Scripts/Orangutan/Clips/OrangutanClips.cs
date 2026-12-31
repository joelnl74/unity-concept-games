using System.Collections.Generic;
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
        [SerializeField, Tooltip("On: it waits in rounds of all fours, standing up and scratching. Off: all of it is calculated.")]
        private bool isIdleClip;
        [SerializeField, Tooltip("Over and over. Its last moment has to be its first.")]
        private ActClip idle;
        [SerializeField, Tooltip("Once in a while: one of these, never the same twice in a row. They start and end as the other one starts.")]
        private ActClip[] idleMoments = { };
        [SerializeField, Range(0f, 1f), Tooltip("How much of the time in between it stands on two feet and looks round. The rest of it, and first, it waits on all fours. 0: gets up only to scratch itself, 1: never goes down.")]
        private float standingShare = 0.5f;
        [SerializeField, Tooltip("Seconds between two of them, least and most. The first comes after the least.")]
        private Vector2 everySeconds = new Vector2(8f, 20f);
        [SerializeField, Range(0f, 1f), Tooltip("How often it takes the other hand. It does none of this with anything in a hand.")]
        private float otherHandShare = 0.35f;
        [SerializeField, Range(0.2f, 10f), Tooltip("Seconds that it stands still before the first round begins.")]
        private float idlesAfter = 1.2f;
        [SerializeField, Range(0f, 60f), Tooltip("Only when it never goes down: least seconds before it does something calculated in between, such as sitting down. On all fours that comes as ever.")]
        private float restSeconds = 11f;

        public bool IsDrinkClip => isDrinkClip;
        public bool IsIdleClip => isIdleClip;
        public ActClip Drink => drink;
        public ActClip Idle => idle;
        public IReadOnlyList<ActClip> IdleMoments => idleMoments;
        public float StandingShare => standingShare;
        public Vector2 EverySeconds => everySeconds;
        public float OtherHandShare => otherHandShare;
        public float IdlesAfter => idlesAfter;
        public float RestSeconds => restSeconds;

        /// <summary>Everything that can be played, for ClipRig.</summary>
        public AnimationClip[] AllClips()
        {
            var all = new List<AnimationClip> { drink.Clip, idle.Clip };
            foreach (ActClip one in idleMoments)
            {
                all.Add(one.Clip);
            }
            return all.ToArray();
        }
    }
}
