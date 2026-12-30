using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>One thing the orangutan may do while it waits, and how often.</summary>
    [System.Serializable]
    public struct IdleMove
    {
        public IdleAct Act;
        [Tooltip("Seconds it goes on, without getting up and going down again.")]
        [Range(0.2f, 20f)] public float Seconds;
        [Tooltip("How often it is chosen when it waits, compared with the others. 0 is never by itself.")]
        [Range(0f, 10f)] public float Chance;

        public IdleMove(IdleAct act, float seconds, float chance)
        {
            Act = act;
            Seconds = seconds;
            Chance = chance;
        }
    }
}
