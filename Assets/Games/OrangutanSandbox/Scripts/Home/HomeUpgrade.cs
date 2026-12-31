using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Something that can be built at the treehouse once. A new one is an asset of this kind in the HomeCatalog and its model in the
    /// home prefab, named in the list of Treehouse Home; no code.
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Home Upgrade", fileName = "HomeUpgrade")]
    public sealed class HomeUpgrade : ScriptableObject
    {
        [SerializeField, Tooltip("Written into the save. Never change it once players can own it.")]
        private string id = "home.new_upgrade";
        [SerializeField, Tooltip("Its name.")]
        private string displayName = "New upgrade";
        [SerializeField, TextArea, Tooltip("One line about what it does.")]
        private string text = "What it is good for.";
        [SerializeField, Tooltip("Square picture with a transparent background.")]
        private Texture2D icon;
        [SerializeField, Min(0), Tooltip("Coins. A suggestion: the owner of the game has not settled the prices yet.")]
        private int price = 100;

        public string Id => id;
        public string DisplayName => displayName;
        public string Text => text;
        public Texture2D Icon => icon;
        public int Price => price;
    }
}
