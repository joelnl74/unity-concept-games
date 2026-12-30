namespace OrangutanSandbox
{
    /// <summary>Physics layers used by this game, as named in Project Settings > Tags and Layers. The prefabs are already on them.</summary>
    public static class Layers
    {
        public const int Ape = 2;       // built-in "Ignore Raycast"
        public const int Cart = 8, Prop = 9, Person = 10;
        public const int PlayArea = 11;     // the unseen wall round the block: solid, but no aim, camera or ground check sees it
        public const int World = 1 << 0;
        public const int Everything = World | (1 << Cart) | (1 << Prop) | (1 << Person);
    }
}
