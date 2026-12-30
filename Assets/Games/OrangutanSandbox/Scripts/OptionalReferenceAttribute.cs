using System;

namespace OrangutanSandbox
{
    /// <summary>
    /// Marks an Inspector slot that may stay empty, and says why. Every other object slot on this game's components and
    /// configs has to be filled: "Check The Scene" and the scene tests report it when it is not.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class OptionalReferenceAttribute : Attribute
    {
        public OptionalReferenceAttribute(string why)
        {
            Why = why;
        }

        /// <summary>What happens when it is empty, for whoever reads the code.</summary>
        public string Why { get; }
    }
}
