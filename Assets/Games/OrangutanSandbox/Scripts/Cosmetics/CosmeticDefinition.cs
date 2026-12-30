using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// One thing that can be found and worn. A new one is an asset of this kind in the CosmeticCatalog and a CosmeticPickup in
    /// the scene; no code. Only for the eye: nothing here changes how the orangutan moves.
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Cosmetic", fileName = "Cosmetic")]
    public sealed class CosmeticDefinition : ScriptableObject
    {
        [Header("Who it is")]
        [SerializeField, Tooltip("Written into the save. Never change it once players can own the item.")]
        private string id = "head.new_item";
        [SerializeField, Tooltip("Where it is worn.")]
        private CosmeticSlot slot;
        [SerializeField, Tooltip("For translation tables, once the game has them.")]
        private string localizationKey = "cosmetic.new_item";

        [Header("What the player reads")]
        [SerializeField, Tooltip("Its name.")]
        private string displayName = "New item";
        [SerializeField, Tooltip("Where it came from, shown in the wardrobe.")]
        private string sourceText = "Found in town";
        [SerializeField, Tooltip("Square picture with a transparent background.")]
        private Texture2D icon;

        [Header("On the body")]
        [SerializeField, Tooltip("What is worn: models only, no colliders. The same prefab lies on the crate.")]
        private GameObject wearablePrefab;
        [SerializeField, Tooltip("Moves it from the socket, metres. y is out of the crown, z to the face.")]
        private Vector3 position;
        [SerializeField, Tooltip("Turns it, degrees.")]
        private Vector3 rotation;
        [SerializeField, Range(0.5f, 2f), Tooltip("1 is the size it was made in.")]
        private float scale = 1f;
        [SerializeField, Tooltip("Parts of the model it takes the place of, by name, such as HeadCrown. A name the model does not have is skipped.")]
        private string[] hiddenParts = { };

        [Header("Tipping it, right after putting it on")]
        [SerializeField, Tooltip("Off for things without a brim.")]
        private bool canBeTipped;
        [SerializeField, Tooltip("Where the right hand takes it, in its own space.")]
        private Vector3 tipPoint;

        public string Id => id;
        public CosmeticSlot Slot => slot;
        public string LocalizationKey => localizationKey;
        public string DisplayName => displayName;
        public string SourceText => sourceText;
        public Texture2D Icon => icon;
        public GameObject WearablePrefab => wearablePrefab;
        public Vector3 Position => position;
        public Quaternion Rotation => Quaternion.Euler(rotation);
        public float Scale => scale;
        public IReadOnlyList<string> HiddenParts => hiddenParts;
        public bool CanBeTipped => canBeTipped;
        public Vector3 TipPoint => tipPoint;
    }
}
