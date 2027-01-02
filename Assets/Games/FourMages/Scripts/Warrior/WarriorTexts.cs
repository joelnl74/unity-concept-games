using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>What a player of the warrior reads.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Warrior Texts", fileName = "WarriorTexts")]
    public sealed class WarriorTexts : ScriptableObject
    {
        [SerializeField, Tooltip("Sword, shield, hammer, chain.")]
        private string[] moves = { "Sweep", "Shield", "Hammer", "Chain" };
        [SerializeField, Tooltip("The same button twice. {0} is the move.")]
        private string heavy = "Heavy {0}";
        [SerializeField, Tooltip("What the first button does to the move of the second: sword, shield, hammer, chain. {0} is the move.")]
        private string[] firsts = { "Wide {0}", "Guard + {0}", "Hard {0}", "Pull + {0}" };
        [SerializeField, Tooltip("Magic in the weapon. {0} is the element, {1} the number of hits.")]
        private string charged = "{0} in your weapon: {1} hits";
        [SerializeField, Tooltip("{0} is the element. For the last hit.")]
        private string chargedOnce = "{0} in your weapon: 1 hit";
        [SerializeField, Tooltip("Fire, water, storm, earth.")]
        private string[] elements = { "Fire", "Water", "Storm", "Earth" };
        [SerializeField, Tooltip("The name for the light of a paladin.")]
        private string light = "Light";
        [SerializeField, TextArea]
        private string controls =
            "Walk: W A S D, dodge: Space\nOne or two weapons: Q E R F\nAhead: left click, around: right click\n" +
            "Friends' spells charge your weapon";
        [SerializeField, TextArea, Tooltip("{0} to {3} are the weapons, {4} ahead, {5} around, {6} dodge.")]
        private string padControls =
            "Walk: left stick, dodge: {6}\nOne or two weapons: {0} {1} {2} {3}\nAhead: {4}, around: {5}\n" +
            "Friends' spells charge your weapon";
        [SerializeField, Tooltip("At the start. {0} is the key.")]
        private string becomeWarrior = "Play as the warrior: {0}";
        [SerializeField, Tooltip("At the start. {0} is the key.")]
        private string becomeMage = "Play as a mage: {0}";
        [SerializeField] private string classKey = "Tab";
        [SerializeField, Tooltip("The same on a controller.")]
        private string classButton = "View";

        public string Controls => controls;
        public string PadControls => padControls;

        public string NameOf(WeaponKind weapon, WeaponKind? first)
        {
            string plain = moves[(int)weapon];
            return !first.HasValue ? plain : string.Format(first == weapon ? heavy : firsts[(int)first.Value], plain.ToLowerInvariant());
        }

        public string ChargeOf(Element element, int hits) => Charged(elements[(int)element], hits);

        public string LightOf(int hits) => Charged(light, hits);

        private string Charged(string magic, int hits) => hits == 1 ? string.Format(chargedOnce, magic) : string.Format(charged, magic, hits);

        public string ChangeOf(bool isWarrior, bool isPad) => string.Format(isWarrior ? becomeMage : becomeWarrior, isPad ? classButton : classKey);
    }
}
