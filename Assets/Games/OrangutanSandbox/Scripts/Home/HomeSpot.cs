using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>A spot of the home whose look the player chooses. Free, and there from the start.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Home Spot", fileName = "HomeSpot")]
    public sealed class HomeSpot : ScriptableObject
    {
        [SerializeField, Tooltip("Written into the save. Never change it once players can have chosen something here.")]
        private string id = "home.new_spot";
        [SerializeField, Tooltip("On its tab. Short.")]
        private string displayName = "New spot";
        [SerializeField, TextArea, Tooltip("One line about it.")]
        private string text = "Choose how it looks.";
        [SerializeField, Tooltip("The first one is there until the player chooses.")]
        private HomeVariant[] variants = { };

        public string Id => id;
        public string DisplayName => displayName;
        public string Text => text;
        public IReadOnlyList<HomeVariant> Variants => variants;

        /// <summary>Its place in the list. -1 for one this version does not know.</summary>
        public int IndexOf(string variant)
        {
            for (int i = 0; i < variants.Length; i++)
            {
                if (variants[i].Id == variant)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
