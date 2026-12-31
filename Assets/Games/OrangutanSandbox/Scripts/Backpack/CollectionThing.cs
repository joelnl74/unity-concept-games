using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>One line of the collection, ready to be shown.</summary>
    public readonly struct CollectionThing
    {
        public CollectionThing(string title, string note, string text, Texture2D icon, bool isFound, string figure = null)
        {
            Title = title;
            Note = note;
            Text = text;
            Icon = icon;
            IsFound = isFound;
            Figure = figure;
        }

        public string Title { get; }
        /// <summary>Under the title: whether the player has it, or what it costs.</summary>
        public string Note { get; }
        /// <summary>Where it came from, or how to get it.</summary>
        public string Text { get; }
        public Texture2D Icon { get; }
        public bool IsFound { get; }
        /// <summary>In the place of a picture, for a record. Null for everything else.</summary>
        public string Figure { get; }
    }
}
