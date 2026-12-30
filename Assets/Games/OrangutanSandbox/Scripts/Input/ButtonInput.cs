namespace OrangutanSandbox
{
    /// <summary>One button in one frame.</summary>
    public struct ButtonInput
    {
        /// <summary>Went down in this frame. True for exactly one frame, also when it came up again within it.</summary>
        public bool Pressed;

        /// <summary>Down now, or switched on when the player chose to toggle instead of hold.</summary>
        public bool Held;
    }
}
