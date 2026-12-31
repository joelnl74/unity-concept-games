using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>One way a spot of the home can look.</summary>
    [Serializable]
    public sealed class HomeVariant
    {
        [SerializeField, Tooltip("Written into the save. Never change it once players can choose it.")]
        private string id = "new_variant";
        [SerializeField, Tooltip("Its name.")]
        private string displayName = "New variant";
        [SerializeField, Tooltip("Square picture with a transparent background.")]
        private Texture2D icon;

        public string Id => id;
        public string DisplayName => displayName;
        public Texture2D Icon => icon;
    }
}
