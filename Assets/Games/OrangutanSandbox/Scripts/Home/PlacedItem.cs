using System;

namespace OrangutanSandbox
{
    /// <summary>One line of the save: what is in one place of the home. Both are lasting IDs.</summary>
    [Serializable]
    public sealed class PlacedItem
    {
        public string place;
        public string item;

        public PlacedItem() { }

        public PlacedItem(string place, string item)
        {
            this.place = place;
            this.item = item;
        }
    }
}
