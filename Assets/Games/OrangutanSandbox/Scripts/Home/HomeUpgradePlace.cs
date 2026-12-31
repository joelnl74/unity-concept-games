using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Where an upgrade stands. The model is placed in the prefab and only switched on once it is built.</summary>
    [Serializable]
    public sealed class HomeUpgradePlace
    {
        [SerializeField] private HomeUpgrade upgrade;
        [SerializeField, Tooltip("The placed model, with everything it can do.")]
        private GameObject built;
        [SerializeField, Tooltip("The camera of the page stands here and looks along the blue axis while this upgrade is chosen.")]
        private Transform view;

        public HomeUpgrade Upgrade => upgrade;
        public GameObject Built => built;
        public Transform View => view;
    }
}
