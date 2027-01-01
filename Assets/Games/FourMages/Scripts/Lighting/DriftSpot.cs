using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A place in a room where something drifts.</summary>
    public sealed class DriftSpot : MonoBehaviour
    {
        [SerializeField] private DriftConfig config;

        public DriftConfig Config => config;
        public Vector2 Place => transform.position;
    }
}
