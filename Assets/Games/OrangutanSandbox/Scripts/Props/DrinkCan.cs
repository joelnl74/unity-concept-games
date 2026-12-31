using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Something to drink, full or crushed and empty. It is only the look and what is in it: with a Prop Item above it, it lies about in
    /// the town and is carried and thrown; without one it is just held in a hand, as on the first screen.
    /// </summary>
    public sealed class DrinkCan : MonoBehaviour
    {
        [SerializeField, Tooltip("How it is drunk.")]
        private DrinkConfig config;
        [SerializeField] private Renderer fullLook;
        [SerializeField] private Renderer emptyLook;
        [SerializeField, Tooltip("The collider of the prop. It takes the shape of the crushed can when that is empty.")]
        [OptionalReference("One that is only held is not solid.")]
        private MeshCollider solid;
        [SerializeField] private Mesh fullShape;
        [SerializeField] private Mesh emptyShape;

        public DrinkConfig Config => config;
        public bool IsEmpty { get; private set; }
        /// <summary>What is seen of it now.</summary>
        public Renderer Look => IsEmpty ? emptyLook : fullLook;
        /// <summary>From its foot, in its own space.</summary>
        public Vector3 Middle => transform.InverseTransformPoint(Look.transform.TransformPoint(Look.localBounds.center));

        /// <summary>It was drunk or filled again in this window. Not raised by Show.</summary>
        public event Action<DrinkCan> Changed;
        /// <summary>It looks different now, whoever did it.</summary>
        public event Action LookChanged;

        /// <summary>Drunk.</summary>
        public void Empty() => Become(true);

        /// <summary>A new one stands in its place.</summary>
        public void Refill() => Become(false);

        private void Become(bool isEmpty)
        {
            if (IsEmpty == isEmpty)
            {
                return;
            }
            Show(isEmpty);
            Changed?.Invoke(this);
        }

        /// <summary>Only shows it so, for the window that did not decide it.</summary>
        public void Show(bool isEmpty)
        {
            if (IsEmpty == isEmpty)
            {
                return;
            }
            IsEmpty = isEmpty;
            fullLook.gameObject.SetActive(!isEmpty);
            emptyLook.gameObject.SetActive(isEmpty);
            if (solid != null)
            {
                solid.sharedMesh = isEmpty ? emptyShape : fullShape;
            }
            LookChanged?.Invoke();
        }
    }
}
