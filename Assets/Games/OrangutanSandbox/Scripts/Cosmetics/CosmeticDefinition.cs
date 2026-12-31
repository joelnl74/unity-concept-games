using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// One thing that can be found and worn. A new one is an asset of this kind in the CosmeticCatalog and a CosmeticPickup in
    /// the scene, or a CosmeticObjective that gives it; no code. Only for the eye: nothing here changes how the orangutan moves.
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
        [SerializeField, Tooltip("What is worn: models only, no colliders. The same prefab lies where it is found. Carried by the part of the body its place belongs to; for shoes this is the left one.")]
        [OptionalReference("An item that is a part of the body's own model has none. CosmeticChecks reports it when that part is not named either.")]
        private GameObject wearablePrefab;
        [SerializeField, Tooltip("Moves it from the socket, metres. y is out of the crown, z to the face.")]
        private Vector3 position;
        [SerializeField, Tooltip("Turns it, degrees.")]
        private Vector3 rotation;
        [SerializeField, Range(0.5f, 2f), Tooltip("1 is the size it was made in.")]
        private float scale = 1f;
        [SerializeField, Tooltip("Parts of the model it takes the place of, by name, such as HeadCrown. A name the model does not have is skipped.")]
        private string[] hiddenParts = { };

        [SerializeField, Tooltip("Further pieces on other parts of the body: the second shoe, the skirt of an apron.")]
        private CosmeticPiece[] otherPieces = { };
        [SerializeField, Tooltip("For hats whose brim is in the way of a hand held above the eyes. The orangutan then never looks out like that by itself.")]
        private bool hasWideBrim;
        [SerializeField, Tooltip("For capes and the like: it hangs down over what the orangutan sits on, which then does not scratch itself there.")]
        private bool hangsOverSeat;
        [SerializeField, Range(0f, 30f), Tooltip("For hats: how far the neck pushes the back of it up when the head is tipped right back, as on all fours, degrees. 0 keeps it still.")]
        private float pushedUp;
        [SerializeField, Tooltip("For things on the back: they are put away while driving, where the seat would go through them.")]
        private bool isHiddenInCart;
        [SerializeField, Tooltip("Only for something that is a part of the body's own model, such as HeadGlasses: the name of that part. It then needs no prefab.")]
        private string builtInPart = "";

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
        public IReadOnlyList<CosmeticPiece> OtherPieces => otherPieces;
        public bool HasWideBrim => hasWideBrim;
        public bool HangsOverSeat => hangsOverSeat;
        public float PushedUp => pushedUp;
        public bool IsHiddenInCart => isHiddenInCart;
        public string BuiltInPart => builtInPart;
        public bool IsBuiltIn => !string.IsNullOrEmpty(builtInPart);
        /// <summary>The part of the body that carries the main piece.</summary>
        public CosmeticSocket MainSocket
        {
            get
            {
                switch (slot)
                {
                    case CosmeticSlot.Torso:
                    case CosmeticSlot.Back:
                        return CosmeticSocket.Chest;
                    case CosmeticSlot.Feet:
                        return CosmeticSocket.FootL;
                    default:
                        return CosmeticSocket.Head;
                }
            }
        }
        public bool CanBeTipped => canBeTipped;
        public Vector3 TipPoint => tipPoint;
    }
}
