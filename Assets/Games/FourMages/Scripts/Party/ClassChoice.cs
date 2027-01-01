using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Remembers on this computer which class you like to play.</summary>
    public static class ClassChoice
    {
        private const string Key = "FourMages.Class";

        public static HeroClass Load() => (HeroClass)PlayerPrefs.GetInt(Key, (int)HeroClass.Mage);

        public static void Save(HeroClass choice)
        {
            PlayerPrefs.SetInt(Key, (int)choice);
            PlayerPrefs.Save();
        }
    }
}
