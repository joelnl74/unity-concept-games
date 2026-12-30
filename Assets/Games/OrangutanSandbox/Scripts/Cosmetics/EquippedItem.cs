using System;

namespace OrangutanSandbox
{
    /// <summary>One line of the save: what is worn in one place.</summary>
    [Serializable]
    public sealed class EquippedItem
    {
        public string slot;
        public string item;
    }
}
