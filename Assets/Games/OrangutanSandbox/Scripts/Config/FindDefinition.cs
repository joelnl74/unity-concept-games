using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// One lost object that can be found in town: what it is called, what it looks like and where it stands on the shelf.
    /// Where it lies in the world belongs to the place it lies at, not here. Never changed while playing.
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Find Definition", fileName = "NewFind")]
    public class FindDefinition : ScriptableObject
    {
        /// <summary>Places on the shelf at the treehouse, PLACE_00 to PLACE_15.</summary>
        public const int ShelfPlaces = 16;

        [Tooltip("Stable ID used by saves, for example lost.rubber_duck. Never change it once players may have found the object.")]
        [SerializeField] private string id = "";
        [Tooltip("Key of the texts for translation, for example find.rubber_duck.")]
        [SerializeField] private string localizationKey = "";
        [Tooltip("English name.")]
        [SerializeField] private string displayName = "";
        [Tooltip("One line in English, shown when it is found.")]
        [SerializeField, TextArea(1, 3)] private string description = "";
        [Tooltip("The object itself: only its looks, no collider, its foot at the origin.")]
        [SerializeField] private GameObject prefab;
        [Tooltip("Square picture for the backpack, seen from the front with nothing behind it.")]
        [SerializeField] private Texture2D icon;
        [Tooltip("Its place on the shelf: 0 is the bottom left, 15 the top right.")]
        [SerializeField, Range(0, ShelfPlaces - 1)] private int shelfPlace;

        public string Id => id;
        public string LocalizationKey => localizationKey;
        public string DisplayName => displayName;
        public string Description => description;
        public GameObject Prefab => prefab;
        public Texture2D Icon => icon;
        public int ShelfPlace => shelfPlace;
    }
}
