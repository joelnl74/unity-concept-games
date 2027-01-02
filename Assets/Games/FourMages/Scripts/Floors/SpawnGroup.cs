using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A pack that comes out of one gate, once.</summary>
    [Serializable]
    public struct SpawnGroup
    {
        [Tooltip("The name of the gate in the map.")]
        public string gate;
        [Tooltip("Where they appear, metres from the middle of the floor.")]
        public Vector2[] points;
        [Min(0f), Tooltip("Seconds after the fight has begun.")]
        public float delay;
        [Min(0)] public int skeletons;
        [Min(0)] public int runners;
        [Min(0)] public int brutes;
        [Min(0)] public int archers;
        [Min(0)] public int bombers;
        [Min(0), Tooltip("When it falls, everybody else falls too.")] public int bosses;
    }
}
