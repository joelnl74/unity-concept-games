using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Who is in the party: one class per place, and the numbers of every class.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Party", fileName = "PartyConfig")]
    public sealed class PartyConfig : ScriptableObject
    {
        [SerializeField, Tooltip("One per place, in the order of the colours.")]
        private HeroClass[] classes = new HeroClass[Battle.PartySize];
        [SerializeField, Tooltip("In the order of HeroClass.")]
        private MageConfig[] numbers;

        /// <summary>The classes as they are set up here. A copy, so a lobby can change it.</summary>
        public HeroClass[] Classes => (HeroClass[])classes.Clone();

        /// <summary>The numbers for every place, as the rules use them.</summary>
        /// <param name="chosen">What the players chose in the lobby. Null: the party of this asset.</param>
        public HeroSettings[] ToSettings(HeroClass[] chosen = null)
        {
            return System.Array.ConvertAll(chosen ?? classes, each => new HeroSettings(each, numbers[(int)each].ToSettings()));
        }
    }
}
