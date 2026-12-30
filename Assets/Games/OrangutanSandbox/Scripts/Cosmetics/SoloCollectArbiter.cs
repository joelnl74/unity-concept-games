using System;

namespace OrangutanSandbox
{
    /// <summary>One person plays: the answer comes in the same frame. No network, no waiting.</summary>
    public sealed class SoloCollectArbiter : ICollectArbiter
    {
        private readonly CollectConfig config;

        public SoloCollectArbiter(CollectConfig config)
        {
            this.config = config;
        }

        public void Ask(CollectRequest request, Action<CollectRequest, CollectVerdict> answer)
        {
            answer(request, CollectRules.Check(request.Player, CosmeticPickup.Find(request.PlacementId), config));
        }
    }
}
