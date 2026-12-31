using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What the orangutan could do at the treehouse right now, and where the prompt for it belongs.</summary>
    public readonly struct HomeOffer
    {
        public readonly HomeUse Use;
        public readonly HomeHook Hook;
        public readonly Vector3 Point;

        public HomeOffer(HomeUse use, Vector3 point, HomeHook hook = null)
        {
            Use = use;
            Point = point;
            Hook = hook;
        }
    }
}
