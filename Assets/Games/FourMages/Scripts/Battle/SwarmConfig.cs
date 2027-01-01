using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The place of the fight and the waves that come through its three doors.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Swarm", fileName = "SwarmConfig")]
    public sealed class SwarmConfig : ScriptableObject
    {
        [SerializeField, Tooltip("Half the width and height of the floor, metres.")]
        private Vector2 arenaHalfSize = new Vector2(24f, 14f);
        [SerializeField, Tooltip("Middle of every door, metres from the middle of the floor.")]
        private Vector2[] doors;
        [SerializeField, Min(0f), Tooltip("How far skeletons spread out around a door, metres.")]
        private float doorSpread = 2f;
        [SerializeField, Tooltip("Places of the training dummies, metres from the middle of the floor.")]
        private Vector2[] dummies;
        [SerializeField, Min(0f), Tooltip("Rest before every wave, seconds.")]
        private float restSeconds = 4f;
        [SerializeField] private SwarmWave[] waves;

        /// <summary>A plain copy for the rules, so that a fight never touches the asset.</summary>
        public SwarmSettings ToSettings()
        {
            return new SwarmSettings
            {
                ArenaHalfSize = arenaHalfSize,
                Doors = (Vector2[])doors.Clone(),
                DoorSpread = doorSpread,
                Dummies = (Vector2[])dummies.Clone(),
                RestSeconds = restSeconds,
                Waves = (SwarmWave[])waves.Clone()
            };
        }
    }
}
