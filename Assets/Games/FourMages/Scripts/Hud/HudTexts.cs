using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Everything the player reads during the fight.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/HUD Texts", fileName = "HudTexts")]
    public sealed class HudTexts : ScriptableObject
    {
        [SerializeField, Tooltip("In the order of the slots.")]
        private string[] mageNames = { "You", "Ember", "Brook", "Flint" };
        [SerializeField] private string downText = "down: stand beside them";

        [Header("Top of the screen")]
        [SerializeField] private string practiceTitle = "Practice yard";
        [SerializeField, TextArea] private string practiceHint =
            "Your friends mark the dummies. Hit a mark with a different element to finish it together.\nPress Enter when you are ready for the swarm.";
        [SerializeField, TextArea, Tooltip("Shown in the practice yard only.")]
        private string controls =
            "Move: W A S D\nType up to two elements: Q E R F\nCast where you aim: left click\nCast around you: right click\n" +
            "Dodge: Space\nPoint at an enemy: middle click";
        [SerializeField] private string restTitle = "Get ready";
        [SerializeField, Tooltip("{0} is the wave, {1} the number of waves.")]
        private string waveTitle = "Wave {0} of {1}";
        [SerializeField, Tooltip("{0} is the number of skeletons.")]
        private string enemiesLeft = "Skeletons left: {0}";

        [Header("Party combo")]
        [SerializeField, Tooltip("{0} is the spell.")]
        private string comboTitle = "{0} x2";
        [SerializeField, Tooltip("{0} set it up, {1} finished it.")]
        private string comboCredits = "{0} set it up, {1} finished it";

        [Header("End")]
        [SerializeField] private string wonTitle = "The swarm is beaten";
        [SerializeField] private string lostTitle = "All four mages are down";
        [SerializeField, TextArea, Tooltip("{0} finished by you, {1} set up by you, {2} between AI mages, {3} alone, {4} missed marks, {5} casts, {6} casts with nothing typed, {7} seconds.")]
        private string results =
            "Friends' marks you finished: {0}\nYour marks that friends finished: {1}\nCombos between the other mages: {2}\n" +
            "Combos made alone: {3}\nMarks nobody used: {4}\nYour casts: {5}, with nothing typed: {6}\nTime: {7} seconds";

        public string DownText => downText;
        public string PracticeTitle => practiceTitle;
        public string PracticeHint => practiceHint;
        public string Controls => controls;
        public string RestTitle => restTitle;
        public string WaveTitle => waveTitle;
        public string EnemiesLeft => enemiesLeft;
        public string ComboTitle => comboTitle;
        public string ComboCredits => comboCredits;
        public string WonTitle => wonTitle;
        public string LostTitle => lostTitle;
        public string Results => results;

        public string NameOf(int slot) => mageNames[slot];
    }
}
