namespace OrangutanSandbox
{
    /// <summary>Physics layers used by this game, as named in Project Settings > Tags and Layers. The prefabs are already on them.</summary>
    public static class Layers
    {
        public const int Ape = 2;       // built-in "Ignore Raycast"
        public const int Cart = 8, Prop = 9, Person = 10;
        public const int PlayArea = 11;     // the unseen wall round the block: solid, but no aim, camera or ground check sees it
        public const int Detail = 12;       // drawn parts of small scenery and gulls, never with a collider: only how far their shadows are drawn hangs on it
        public const int World = 1 << 0;
        /// <summary>What the orangutan never gets into while no physics holds it back: on a wall, over a lip or over an obstacle.</summary>
        public const int Closed = World | (1 << PlayArea);
        public const int Everything = World | (1 << Cart) | (1 << Prop) | (1 << Person);
    }
}
