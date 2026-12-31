using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Which loop a cart is driving along, and which way round. The nearest one counts, as long as the cart really heads along it.
    /// Where two loops meet it stays with the one it has until the other is clearly nearer, so it does not switch back and forth.
    /// </summary>
    public sealed class LoopFollower
    {
        /// <summary>Null while the cart is on none of them.</summary>
        public LoopPath Loop { get; private set; }
        /// <summary>1 in the order of its points, -1 against it.</summary>
        public float Way { get; private set; } = 1f;

        public void Track(IReadOnlyList<LoopPath> loops, Vector3 position, Vector3 forward, GolfCartConfig config)
        {
            LoopPath best = null;
            float bestWay = 1f, bestOffset = float.MaxValue;
            for (int i = 0; i < loops.Count; i++)
            {
                LoopPath loop = loops[i];
                float at = loop.Closest(position, out float offset);
                if (offset >= config.LoopReach)
                {
                    continue;
                }
                float along = Vector3.Dot(loop.Direction(at), forward);
                bool isAlong = along > config.LoopHeading || (loop.IsTwoWay && along < -config.LoopHeading);
                offset -= loop == Loop ? config.LoopHold : 0f;
                if (isAlong && offset < bestOffset)
                {
                    best = loop;
                    bestWay = Mathf.Sign(along);
                    bestOffset = offset;
                }
            }
            Loop = best;
            Way = bestWay;
        }
    }
}
