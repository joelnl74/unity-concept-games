using ConceptGames;

namespace OrangutanSandbox
{
    /// <summary>
    /// Clip or calculated, switched while the game runs, for everybody in this window. Null is what the Orangutan Clips say. Only for
    /// comparing: it is in the debug panel (F3, also in a build) and is not kept.
    /// </summary>
    public sealed class ClipChoice
    {
        public const string Label = "New idle and drinking (test)";

        public bool? Drink { get; set; }
        public bool? Idle { get; set; }

        /// <summary>The switches for the debug panel.</summary>
        public DebugToggleRow Row(OrangutanClips usual)
        {
            return new DebugToggleRow(Label,
                new DebugToggle("Drink", () => Drink ?? usual.IsDrinkClip, isOn => Drink = isOn),
                new DebugToggle("Idle", () => Idle ?? usual.IsIdleClip, isOn => Idle = isOn));
        }
    }
}
