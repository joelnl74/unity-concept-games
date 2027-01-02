using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>What this player has earned, for every class, on this computer.</summary>
    [Serializable]
    public sealed class ProgressSave
    {
        private const string Key = "FourMages.Progress";
        private const int ThisVersion = 1;

        [SerializeField] private int version = ThisVersion;
        [SerializeField] private int[] experience = new int[Enum.GetValues(typeof(HeroClass)).Length];
        [SerializeField] private int[] talents = new int[Enum.GetValues(typeof(HeroClass)).Length];

        /// <summary>Begins anew when there is nothing yet, or something this version cannot read.</summary>
        public static ProgressSave Load()
        {
            string text = PlayerPrefs.GetString(Key, string.Empty);
            return FromText(text);
        }

        public static ProgressSave FromText(string text)
        {
            var fresh = new ProgressSave();
            try
            {
                ProgressSave loaded = string.IsNullOrEmpty(text) ? null : JsonUtility.FromJson<ProgressSave>(text);
                bool isGood = loaded != null && loaded.version == ThisVersion && loaded.experience?.Length == fresh.experience.Length &&
                    loaded.talents?.Length == fresh.talents.Length;
                return isGood ? loaded : fresh;
            }
            catch (ArgumentException)
            {
                return fresh;
            }
        }

        public string ToText() => JsonUtility.ToJson(this);

        public void Save()
        {
            PlayerPrefs.SetString(Key, ToText());
            PlayerPrefs.Save();
        }

        public int ExperienceOf(HeroClass hero) => Mathf.Max(0, experience[(int)hero]);

        public void Add(HeroClass hero, int gained) => experience[(int)hero] = ExperienceOf(hero) + gained;

        public HeroProgress Of(HeroClass hero, ProgressConfig config)
        {
            // Less than all fights of the first floor are worth: this player never had all elements
            bool isNew = ExperienceOf(hero) < config.ExperienceFor(0, 1f);
            return new HeroProgress(config.LevelOf(ExperienceOf(hero)), talents[(int)hero], isNew).Clamped(hero);
        }

        public void Learn(HeroClass hero, Talent talent) => talents[(int)hero] |= 1 << (int)talent;
    }
}
