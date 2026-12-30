namespace OrangutanSandbox
{
    /// <summary>One player wants what lies at one place. The place is named by its ID, so this can travel to a host as it is.</summary>
    public readonly struct CollectRequest
    {
        public CollectRequest(IOrangutan player, string placementId)
        {
            Player = player;
            PlacementId = placementId;
        }

        public IOrangutan Player { get; }
        public string PlacementId { get; }
    }
}
