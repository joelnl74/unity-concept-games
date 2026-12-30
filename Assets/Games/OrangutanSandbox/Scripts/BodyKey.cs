using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>How the torso is held on all fours, at one moment of a stride.</summary>
    [System.Serializable]
    public struct BodyKey
    {
        [Tooltip("Moment in the stride, 0 to 1. The first hand lands at 0.")]
        [Range(0f, 1f)] public float Phase;
        [Tooltip("Hip joints above the ground, metres.")]
        [Range(0.2f, 0.7f)] public float HipHeight;
        [Tooltip("Hips behind the middle of the capsule, metres.")]
        [Range(-0.1f, 0.5f)] public float HipBack;
        [Tooltip("Lean of the line from hips to shoulders, degrees from upright. 90 is level.")]
        [Range(0f, 110f)] public float Pitch;
        [Tooltip("How much further forward the chest is turned than the pelvis, degrees. Above zero the back is rounded, below it is hollow.")]
        [Range(-35f, 35f)] public float Bend;
        [Tooltip("Longer spine, metres.")]
        [Range(0f, 0.18f)] public float Extra;

        public static BodyKey Lerp(in BodyKey a, in BodyKey b, float t) => new BodyKey
        {
            Phase = a.Phase,
            HipHeight = Mathf.Lerp(a.HipHeight, b.HipHeight, t),
            HipBack = Mathf.Lerp(a.HipBack, b.HipBack, t),
            Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t),
            Bend = Mathf.Lerp(a.Bend, b.Bend, t),
            Extra = Mathf.Lerp(a.Extra, b.Extra, t),
        };

        /// <summary>A smooth curve through all keys that closes on itself. The keys have to be in order of their phase.</summary>
        public static BodyKey Loop(BodyKey[] keys, float phase)
        {
            int count = keys.Length;
            if (count == 0)
            {
                return default;
            }
            int next = 0;
            while (next < count && keys[next].Phase <= phase)
            {
                next++;
            }
            int b = next % count, a = (b + count - 1) % count, before = (a + count - 1) % count, after = (b + 1) % count;
            float whole = Gap(keys[a].Phase, keys[b].Phase), t = Mathf.Repeat(phase - keys[a].Phase, 1f) / whole;
            float t2 = t * t, t3 = t2 * t, comes = t3 - 2f * t2 + t, goes = t3 - t2;
            // the slope in a key is that of the line between its neighbours, so the body never stops in one
            float slopeA = whole / (Gap(keys[before].Phase, keys[a].Phase) + whole), slopeB = whole / (whole + Gap(keys[b].Phase, keys[after].Phase));
            float wBefore = -comes * slopeA, wA = 2f * t3 - 3f * t2 + 1f - goes * slopeB, wB = 3f * t2 - 2f * t3 + comes * slopeA, wAfter = goes * slopeB;
            float Mix(float p, float q, float r, float s) => p * wBefore + q * wA + r * wB + s * wAfter;
            return new BodyKey
            {
                Phase = phase,
                HipHeight = Mix(keys[before].HipHeight, keys[a].HipHeight, keys[b].HipHeight, keys[after].HipHeight),
                HipBack = Mix(keys[before].HipBack, keys[a].HipBack, keys[b].HipBack, keys[after].HipBack),
                Pitch = Mix(keys[before].Pitch, keys[a].Pitch, keys[b].Pitch, keys[after].Pitch),
                Bend = Mix(keys[before].Bend, keys[a].Bend, keys[b].Bend, keys[after].Bend),
                Extra = Mix(keys[before].Extra, keys[a].Extra, keys[b].Extra, keys[after].Extra),
            };
        }

        static float Gap(float from, float to)
        {
            float gap = Mathf.Repeat(to - from, 1f);
            return gap < 1e-4f ? 1f : gap;
        }
    }
}
