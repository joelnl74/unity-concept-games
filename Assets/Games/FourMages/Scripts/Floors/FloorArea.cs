using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A named part of the floor.</summary>
    [Serializable]
    public struct FloorArea
    {
        public string title;
        [Tooltip("Metres from the middle of the floor.")]
        public Rect rect;
    }
}
