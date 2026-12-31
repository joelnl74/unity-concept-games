using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>A while in which a hand is open. There are two models of every hand; without this the curled one is shown.</summary>
    [System.Serializable]
    public struct OpenHand
    {
        [Range(0, 1), Tooltip("0 left, 1 right.")]
        public int Hand;
        [Min(0f), Tooltip("Seconds from the start of the clip.")]
        public float From;
        [Min(0f)] public float Until;
    }
}
