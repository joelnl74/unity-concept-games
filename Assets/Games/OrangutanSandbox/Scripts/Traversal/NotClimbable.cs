using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Everything solid in the world can be climbed. Put this on the few things that cannot, or on something above them: the cloth
    /// of an awning, for example. They are still solid. People, animals and the cart are on layers of their own and need no mark.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NotClimbable : MonoBehaviour
    {
        [Tooltip("Hands can still take its edges and pull the body up onto it, as with the front of an awning.")]
        [SerializeField] private bool hasEdges = true;

        public bool HasEdges => hasEdges;
    }
}
