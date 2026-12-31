using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Lies on the water and rides its waves: a moored boat beside the first screen.</summary>
    public sealed class FloatingThing : MonoBehaviour
    {
        [SerializeField] private WaterSurface water;
        [SerializeField, Min(0.5f), Tooltip("From the middle to the bow, m.")]
        private float halfLength = 4f;
        [SerializeField, Range(0f, 3f), Tooltip("How far it is raised out of the water, m.")]
        private float lift;

        private Vector3 moored;
        private Vector3 heading;
        private Quaternion rest;

        private void Awake()
        {
            moored = transform.position;
            rest = transform.rotation;
            heading = transform.forward;
        }

        private void Update()
        {
            water.Carry(transform, moored, heading, halfLength, lift, 0f, rest);
        }
    }
}
