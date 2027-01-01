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

        /// <summary>The numbers for every place, as the rules use them.</summary>
        public HeroSettings[] ToSettings()
        {
            return System.Array.ConvertAll(classes, each => new HeroSettings(each, numbers[(int)each].ToSettings()));
        }
    }
}
