using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Experience, levels and talents: what stays after a run.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Progress", fileName = "ProgressConfig")]
    public sealed class ProgressConfig : ScriptableObject
    {
        [Header("Experience")]
        [SerializeField, Tooltip("For every finished floor, from the top down.")]
        private int[] floors = { 100, 150, 250 };
        [SerializeField, Range(0f, 1f), Tooltip("What the won fights of a floor that was not finished are worth.")]
        private float unfinishedShare = 0.5f;
        [SerializeField, Min(1), Tooltip("What level 2 costs.")]
        private int firstLevel = 100;
        [SerializeField, Min(0), Tooltip("Every next level costs so much more.")]
        private int morePerLevel = 75;

        [Header("Every level after the first")]
        [SerializeField, Range(0f, 0.2f)] private float healthPerLevel = 0.015f;
        [SerializeField, Range(0f, 0.2f)] private float damagePerLevel = 0.01f;

        [Header("Talents")]
        [SerializeField] private TalentSettings talents = new TalentSettings
        {
            markSeconds = 2f, ringSeconds = 3f, bondShare = 0.5f, masterHits = 2, lightHits = 2, lightHeal = 0.04f,
            circleHeal = 0.03f, circleSeconds = 4f, circleHammerShare = 0.7f
        };
        [SerializeField, Tooltip("In the order of the talents: three for the mage, three for the warrior.")]
        private TalentText[] texts =
        {
            new TalentText { title = "Elements", text = "Your marks last 2 seconds longer" },
            new TalentText { title = "Ward", text = "Earth around you leaves a ring that stops arrows" },
            new TalentText { title = "Bond", text = "Marks you finish fill the team-up 50% more" },
            new TalentText { title = "Weapon master", text = "Magic stays in your weapon 2 hits longer" },
            new TalentText { title = "Paladin", text = "Blocking puts light in your weapon: it heals friends through their marks" },
            new TalentText { title = "Priest", text = "Your hammer hits softer and leaves a circle that heals" }
        };

        [Header("Screen after a run")]
        [SerializeField, Tooltip("{0} is the class, {1} the level, {2} the experience of this run.")]
        private string levelText = "{0} level {1}   +{2} experience";
        [SerializeField, Tooltip("{0} is what is still needed.")]
        private string nextText = "{0} to the next level";
        [SerializeField] private string mostText = "Highest level of this test";
        [SerializeField, Tooltip("When there is something to choose.")]
        private string chooseText = "Learn something new for your next run";
        [SerializeField] private string learnedText = "Learned";
        [SerializeField, Tooltip("In the order of the classes.")]
        private string[] classNames = { "Mage", "Warrior" };

        public TalentSettings Talents => talents;
        public string ChooseText => chooseText;
        public string LearnedText => learnedText;

        public TalentText TextOf(Talent talent) => texts[(int)talent];

        public string LevelTextOf(HeroClass hero, int level, int gained) => string.Format(levelText, classNames[(int)hero], level, gained);

        public string NextTextOf(int experience)
        {
            int level = LevelOf(experience);
            return level == HeroProgress.MostLevels ? mostText : string.Format(nextText, CostOf(level + 1) - experience);
        }

        /// <summary>All the experience that somebody needs for this level.</summary>
        public int CostOf(int level)
        {
            int steps = level - 1;
            return steps * firstLevel + morePerLevel * steps * (steps - 1) / 2;
        }

        public int LevelOf(int experience)
        {
            int level = 1;
            while (level < HeroProgress.MostLevels && experience >= CostOf(level + 1))
            {
                level++;
            }
            return level;
        }

        /// <param name="finished">Floors that the party left by the stair.</param>
        /// <param name="wonShare">How many fights of the next floor it won, 0 to 1.</param>
        public int ExperienceFor(int finished, float wonShare)
        {
            int sum = 0;
            for (int i = 0; i < floors.Length && i < finished; i++)
            {
                sum += floors[i];
            }
            return finished < floors.Length ? sum + Mathf.RoundToInt(floors[finished] * unfinishedShare * wonShare) : sum;
        }

        /// <summary>The numbers of somebody with this level and these talents.</summary>
        public HeroSettings Improve(in HeroSettings hero, in HeroProgress progress)
        {
            int steps = Mathf.Max(0, progress.Level - 1);
            MageSettings numbers = hero.Numbers;
            numbers.Health *= 1f + healthPerLevel * steps;
            return new HeroSettings(hero.Class, numbers, progress, 1f + damagePerLevel * steps);
        }

        [Serializable]
        public struct TalentText
        {
            public string title;
            public string text;
        }
    }
}
