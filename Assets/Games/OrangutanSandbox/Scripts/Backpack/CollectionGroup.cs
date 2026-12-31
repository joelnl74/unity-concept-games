using System.Collections.Generic;

namespace OrangutanSandbox
{
    /// <summary>Things that are counted together, such as what is built at the treehouse.</summary>
    public sealed class CollectionGroup
    {
        public CollectionGroup(string title, IReadOnlyList<CollectionThing> things, string count = null)
        {
            Title = title;
            Things = things;
            foreach (CollectionThing thing in things)
            {
                Found += thing.IsFound ? 1 : 0;
            }
            Count = count ?? Found + " of " + things.Count;
        }

        public string Title { get; }
        public IReadOnlyList<CollectionThing> Things { get; }
        public int Found { get; }
        /// <summary>"3 of 5", or the record itself.</summary>
        public string Count { get; }
    }
}
