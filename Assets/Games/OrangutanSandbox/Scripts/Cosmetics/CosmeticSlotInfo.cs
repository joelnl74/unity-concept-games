using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>How one place on the body appears in the wardrobe.</summary>
    [Serializable]
    public sealed class CosmeticSlotInfo
    {
        [SerializeField]
        private CosmeticSlot slot;
        [SerializeField, Tooltip("The name of its tab.")]
        private string title = "Head";
        [SerializeField, Tooltip("The picture for wearing nothing there.")]
        private Texture2D bareIcon;
        [SerializeField, Tooltip("Shown below it for wearing nothing there.")]
        private string bareText = "Just the fur";

        public CosmeticSlot Slot => slot;
        public string Title => title;
        public Texture2D BareIcon => bareIcon;
        public string BareText => bareText;
    }
}
