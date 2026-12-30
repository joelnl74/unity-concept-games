using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>A further piece of an item that is worn on more than one part of the body, such as the second shoe.</summary>
    [Serializable]
    public sealed class CosmeticPiece
    {
        [SerializeField, Tooltip("Models only, no colliders.")]
        private GameObject prefab;
        [SerializeField, Tooltip("The part of the body it moves with.")]
        private CosmeticSocket socket;
        [SerializeField, Tooltip("Moves it from the socket, metres.")]
        private Vector3 position;
        [SerializeField, Tooltip("Turns it, degrees.")]
        private Vector3 rotation;

        public GameObject Prefab => prefab;
        public CosmeticSocket Socket => socket;
        public Vector3 Position => position;
        public Quaternion Rotation => Quaternion.Euler(rotation);
    }
}
