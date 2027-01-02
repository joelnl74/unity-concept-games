using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>What a good party looks like, and the numbers of every class.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Party", fileName = "PartyConfig")]
    public sealed class PartyConfig : ScriptableObject
    {
        [SerializeField, Tooltip("What a good party has, the most important first. The friends of the computer fill in what the players did not bring.")]
        private HeroClass[] wanted = { HeroClass.Warrior, HeroClass.Mage, HeroClass.Mage, HeroClass.Mage };
        [SerializeField, Tooltip("In the order of HeroClass.")]
        private MageConfig[] numbers;

        /// <summary>What a good party has, for <see cref="FriendClasses"/>. A copy.</summary>
        public HeroClass[] Wanted => (HeroClass[])wanted.Clone();

        /// <summary>The numbers for every place, as the rules use them.</summary>
        /// <param name="party">One class per place, of the players and of the computer.</param>
        /// <param name="progress">One per place. Null: everybody begins anew.</param>
        public HeroSettings[] ToSettings(HeroClass[] party, ProgressConfig levels = null, HeroProgress[] progress = null)
        {
            HeroSettings[] heroes = System.Array.ConvertAll(party, each => new HeroSettings(each, numbers[(int)each].ToSettings()));
            for (int i = 0; levels != null && progress != null && i < heroes.Length; i++)
            {
                heroes[i] = levels.Improve(heroes[i], progress[i]);
            }
            return heroes;
        }
    }
}
