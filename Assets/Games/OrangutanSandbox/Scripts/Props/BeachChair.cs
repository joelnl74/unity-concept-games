using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>A beach chair an orangutan can lie in. It only says where and how; OrangutanPose does the lying.</summary>
    public sealed class BeachChair : MonoBehaviour
    {
        [SerializeField, Tooltip("On the cloth in the crease between seat and back, z towards the feet.")]
        private Transform crease;
        [SerializeField, Tooltip("How it lies in this chair.")]
        private LoungePoseConfig pose;

        public Transform Crease => crease;
        public LoungePoseConfig Pose => pose;
    }
}
