using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>How the computer plays a warrior: whom it goes for, when it raises the shield and how long it rests.</summary>
    [Serializable]
    public struct AiWarriorSettings
    {
        [Header("Whom it goes for")]
        [Min(0f), Tooltip("It goes for an enemy this close, metres.")]
        public float reach;
        [Min(0f), Tooltip("But not for one that is farther than this from the player it stays with, metres.")]
        public float leash;
        [Min(0), Tooltip("When no more than this many are left, it goes for every enemy it sees, also far from the player. So nobody has to look for the last archer.")]
        public int stragglers;
        [Min(0.1f), Tooltip("An enemy this close to another friend is a danger to them, metres.")]
        public float protectMetres;
        [Min(0f), Tooltip("How much it prefers those. 1 counts as one metre closer. Twice as much beside a fallen friend.")]
        public float protectWeight;
        [Min(0f), Tooltip("With magic in the weapon: how much it prefers an enemy with a mark it may finish, metres.")]
        public float comboWeight;
        [Min(0f), Tooltip("How much it prefers the enemy it already goes for, metres.")]
        public float stickWeight;

        [Header("Hitting")]
        [Min(0f), Tooltip("It stops this far from an enemy, metres.")]
        public float gap;
        [Min(0f), Tooltip("It swings from this distance, metres.")]
        public float strike;
        [Min(0f), Tooltip("It throws the chain at an enemy up to this distance, metres.")]
        public float chainReach;
        [Min(1), Tooltip("From this many enemies around it, it swings all round.")]
        public int crowd;
        [Min(0f), Tooltip("Shortest rest after a move, seconds.")]
        public float restSecondsMin;
        [Min(0f), Tooltip("Longest rest after a move, seconds.")]
        public float restSecondsMax;

        [Header("Staying alive")]
        [Range(0f, 1f), Tooltip("With less health than this and more than one enemy around, it keeps away like a mage and only hits what comes close.")]
        public float carefulHealthShare;
        [Min(0f), Tooltip("From one time with the shield up to the next, seconds.")]
        public float guardWaitSeconds;
        [Min(1), Tooltip("It raises the shield when this many enemies stand around a friend, so that they come to the warrior.")]
        public int guardCrowd;
        [Min(0.1f), Tooltip("Around a friend means this close, metres.")]
        public float guardMetres;
    }
}
