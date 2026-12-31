using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Something that happens at one moment of a clip.</summary>
    [System.Serializable]
    public struct ClipMoment
    {
        public ClipEvent What;
        [Min(0f), Tooltip("Seconds from the start of the clip.")]
        public float At;
    }
}
