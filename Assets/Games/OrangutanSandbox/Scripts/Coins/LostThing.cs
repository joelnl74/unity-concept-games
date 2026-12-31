using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>One of the lost objects, where it lies in the town. Its name in the scene is the lasting ID of the place; the save keeps the ID of the object.</summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class LostThing : MonoBehaviour
    {
        [SerializeField, Tooltip("What lies here.")]
        private FindDefinition find;
        [SerializeField, Tooltip("How hard it is to get here. The Coin Rules say what that is worth.")]
        private PlaceEffort effort;

        private Renderer look;

        public FindDefinition Find => find;
        public PlaceEffort Effort => effort;
        /// <summary>Its middle.</summary>
        public Vector3 Point { get; private set; }
        /// <summary>Not found yet by the player at this machine.</summary>
        public bool IsThere => look.enabled;

        public void Show(bool isThere) => look.enabled = isThere;

        private void Awake()
        {
            look = GetComponent<Renderer>();
            Point = look.bounds.center;
        }
    }
}
