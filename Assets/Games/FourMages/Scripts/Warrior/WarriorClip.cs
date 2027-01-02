using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One animation of the warrior: where its pictures are and how long each one shows.</summary>
    [System.Serializable]
    public struct WarriorClip
    {
        [Min(0), Tooltip("Number of its first picture.")]
        public int first;
        [Tooltip("Down, left, right and up after each other. Off: the same pictures for every direction.")]
        public bool hasDirections;
        [Tooltip("Seconds per picture.")]
        public float[] seconds;
        [Tooltip("Starts again from this picture. -1: the last one stays.")]
        public int loopFrom;

        /// <param name="elapsed">Seconds since it began.</param>
        public int Find(Vector2 facing, float elapsed)
        {
            return first + (hasDirections ? WalkSheet.RowOf(facing) * seconds.Length : 0) + FrameAt(elapsed);
        }

        private int FrameAt(float elapsed)
        {
            float total = 0f;
            float lead = 0f;
            for (int i = 0; i < seconds.Length; i++)
            {
                lead += i < loopFrom ? seconds[i] : 0f;
                total += seconds[i];
            }
            if (loopFrom >= 0 && elapsed >= total)
            {
                elapsed = lead + (elapsed - lead) % (total - lead);
            }
            for (int i = 0; i < seconds.Length; i++)
            {
                elapsed -= seconds[i];
                if (elapsed < 0f)
                {
                    return i;
                }
            }
            return seconds.Length - 1;
        }
    }
}
