using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Something tall on a wall that the picture should show whole while your hero stands in front of it.</summary>
    [Serializable]
    public struct Sight
    {
        [Tooltip("Where your hero stands then, metres from the middle of the floor.")]
        public Rect zone;
        [Tooltip("The upper edge of what you should see, metres from the middle of the floor.")]
        public float top;
    }
}
