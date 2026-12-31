using System;

namespace OrangutanSandbox
{
    /// <summary>One line of the save: something that is counted, by its lasting ID.</summary>
    [Serializable]
    public sealed class ProfileCounter
    {
        public string id;
        public int count;
    }
}
