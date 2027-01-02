using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Everything the player reads during the fight.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/HUD Texts", fileName = "HudTexts")]
    public sealed class HudTexts : ScriptableObject
    {
        [SerializeField, Tooltip("In the order of the slots.")]
        private string[] mageNames = { "You", "Ember", "Brook", "Flint" };
        [SerializeField, Tooltip("Your own row, whichever slot you have.")]
        private string ownName = "You";
        [SerializeField, Tooltip("Beside a fallen friend.")]
        private string friendDownText = "down: help!";
        [SerializeField, Tooltip("Beside your own name when you have fallen.")]
        private string ownDownText = "down: wait";

        [Header("Top of the screen")]
        [SerializeField] private string practiceTitle = "Practice yard";
        [SerializeField, TextArea] private string practiceHint =
            "Your friends mark the dummies. Hit a mark with a different element to finish it together.\nPress Enter when you are ready for the swarm.";
        [SerializeField, TextArea, Tooltip("Shown in the practice yard only.")]
        private string controls =
            "Move: W A S D\nType up to three elements: Q E R F\nCast where you aim: left click\nCast around you: right click\n" +
            "Dodge: Space\nPoint at an enemy: middle click";
        [SerializeField, TextArea, Tooltip("In place of the controls while a new mage has one element only.")]
        private string firstControls =
            "Walk: W A S D, dodge: Space\nYour first element, up to three times: Q\nAhead: left click, around: right click\n" +
            "Every fight you win gives you one more element";
        [SerializeField, TextArea, Tooltip("The same with a controller, with the numbers of Pad Controls.")]
        private string padFirstControls =
            "Walk: left stick, dodge: {6}\nYour first element, up to three times: {0}\nAhead: {4}, around: {5}\n" +
            "Every fight you win gives you one more element";
        [SerializeField, TextArea, Tooltip("The same with a controller. {0} starts the swarm.")]
        private string padPracticeHint =
            "Your friends mark the dummies. Hit a mark with a different element to finish it together.\nPress {0} when you are ready for the swarm.";
        [SerializeField, TextArea, Tooltip("The same with a controller. {0} to {3} are the elements, {4} cast ahead, {5} cast around, {6} dodge, {7} point.")]
        private string padControls =
            "Move: left stick\nAim: right stick, or let go and it aims for you\nType up to three elements: {0} {1} {2} {3}, or the D-pad\n" +
            "Cast where you aim: {4}\nCast around you: {5}\nDodge: {6}\nPoint at an enemy: {7}";
        [SerializeField, Tooltip("The keys of the four elements.")]
        private string[] keyNames = { "Q", "E", "R", "F" };
        [SerializeField, Tooltip("{0} is the wave, {1} the number of waves.")]
        private string waveTitle = "Wave {0} of {1}";
        [SerializeField, Tooltip("{0} is the number of skeletons.")]
        private string enemiesLeft = "Skeletons left: {0}";
        [SerializeField, Tooltip("When the room is empty and there is more than one door.")]
        private string chooseTitle = "Choose a door";
        [SerializeField] private string chooseHint = "Left, the graveyard: archers.\nRight, the chapel: bombers.";
        [SerializeField, Tooltip("When the room is empty and there is one door.")]
        private string leaveTitle = "The door is open";
        [SerializeField] private string leaveHint = "Walk into the light.";
        [SerializeField] private string bossName = "The Bone Warden";
        [SerializeField, Tooltip("During the fight with the boss.")]
        private string bossHint = "Step out of the red";

        [Header("Dungeon floor")]
        [SerializeField] private string exploreHint = "Find the stair down";
        [SerializeField] private string stairOpenHint = "The stair down is open";
        [SerializeField] private string gatherTitle = "Going on together";
        [SerializeField, Tooltip("{0} players at the stairs, {1} players in all, {2} seconds left.")]
        private string gatherHint = "{0} of {1} at the stairs, leaving in {2}";
        [SerializeField, Tooltip("A player is not in the room of the boss yet.")]
        private string doorsShuttingTitle = "The gates are closing";
        [SerializeField, Tooltip("{0} players inside, {1} players in all, {2} seconds left.")]
        private string doorsShuttingHint = "{0} of {1} inside, closed in {2}";
        [SerializeField, Tooltip("Nobody gets out before the boss falls.")]
        private string doorsShutTitle = "The gates are shut";

        [Header("Upgrades")]
        [SerializeField] private string boonsTitle = "Choose your upgrade";
        [SerializeField, Tooltip("When the others have chosen. {0}: seconds left.")]
        private string boonsHurry = "Your friends wait: {0}";
        [SerializeField, Tooltip("When you have chosen and another player has not. {0}: seconds left.")]
        private string boonsWaiting = "A friend still chooses: {0}";
        [SerializeField, Tooltip("0: the key.")] private string boonsSwap = "{0}: show three others, once";

        [Header("Casting")]
        [SerializeField, Tooltip("A mixed pair with one element doubled. {0} is the spell.")]
        private string chargedSpell = "Strong {0}";
        [SerializeField, Tooltip("The same, short, for above a key.")]
        private string chargedKey = "{0} +";
        [SerializeField, Tooltip("While you aim at a friend's mark. {0} is the spell you make together, {1} the friend.")]
        private string foreseen = "{0} with {1}";

        [Header("Party combo")]
        [SerializeField, Tooltip("{0} is the spell.")]
        private string comboTitle = "{0}!";
        [SerializeField, Tooltip("{0} set it up, {1} finished it.")]
        private string comboCredits = "{0} + {1}";
        [SerializeField, Tooltip("When more than one mark went into it. {0} set it up, {1} finished it, {2} is the number of marks.")]
        private string comboCreditsWithMarks = "{0} + {1}, {2} marks";

        [Header("Secret spells")]
        [SerializeField, Tooltip("Under the name of a spell that you made for the first time. {0} is how many you found, {1} how many there are.")]
        private string foundSpell = "You found a secret spell: {0} of {1}";
        [SerializeField, Tooltip("The same for a spell that is no secret, only new to you.")]
        private string newSpell = "New spell: {0} of {1}";
        [SerializeField, Tooltip("Under the name of an element that opens for a new mage. {0}: its key.")]
        private string elementOpened = "A new element. Press {0}, also together with the others";
        [SerializeField, Tooltip("In place of the name of a spell that you have not made yet.")]
        private string unknownSpell = "?";

        [Header("The page with your spells")]
        [SerializeField] private string spellsTitle = "Your spells";
        [SerializeField, Tooltip("{0} found, {1} that there are.")]
        private string spellsCount = "{0} of {1} found";
        [SerializeField, Tooltip("Between two casts onto the same place.")]
        private string spellsThen = "then";
        [SerializeField, Tooltip("In the place of a spell that you have not found yet.")]
        private string spellsEmpty = "?";
        [SerializeField] private string spellsBack = "Back";
        [SerializeField, Tooltip("With a controller. {0} is the button.")]
        private string spellsBackPad = "Back ({0})";

        [Header("Team-up")]
        [SerializeField] private string teamUpTitle = "Team-up";
        [SerializeField, Tooltip("When the meter is full. {0} is the button.")]
        private string teamUpReady = "Team-up: hold {0}";
        [SerializeField, Tooltip("When the circle is on the floor.")]
        private string teamUpJoin = "Cast into the circle";
        [SerializeField, Tooltip("When you are in and wait for the others.")]
        private string teamUpJoined = "You are in";
        [SerializeField, Tooltip("Under the name of the spell.")]
        private string teamUpCredits = "all together";
        [SerializeField, Tooltip("The key to call it without a controller.")]
        private string teamUpKey = "C";

        [Header("End")]
        [SerializeField] private string wonTitle = "The Bone Warden is beaten";
        [SerializeField, Tooltip("{0} is the button or key.")]
        private string restart = "Play again ({0})";
        [SerializeField, Tooltip("The same button online. {0} is the button or key.")]
        private string toLobby = "Back to the lobby ({0})";
        [SerializeField] private string restartKey = "Enter";
        [SerializeField] private string lostTitle = "All four of you are down";
        [SerializeField, TextArea, Tooltip("{0} finished by you, {1} set up by you, {2} between AI mages, {3} alone, {4} missed marks, {5} casts, {6} casts with nothing typed, {7} seconds, {8} most marks in one combo.")]
        private string results =
            "Friends' marks you finished: {0}\nYour marks that friends finished: {1}\nCombos between the others: {2}\n" +
            "Combos made alone: {3}\nMost marks in one combo: {8}\nMarks nobody used: {4}\nYour casts: {5}, with nothing typed: {6}\nTime: {7} seconds";

        public string FoundSpell => foundSpell;
        public string NewSpell => newSpell;
        public string ElementOpened => elementOpened;
        public string UnknownSpell => unknownSpell;
        public string SpellsTitle => spellsTitle;
        public string SpellsCount => spellsCount;
        public string SpellsThen => spellsThen;
        public string SpellsEmpty => spellsEmpty;
        public string SpellsBack => spellsBack;
        public string SpellsBackPad => spellsBackPad;
        public string TeamUpTitle => teamUpTitle;
        public string TeamUpReady => teamUpReady;
        public string TeamUpJoin => teamUpJoin;
        public string TeamUpJoined => teamUpJoined;
        public string TeamUpCredits => teamUpCredits;
        public string TeamUpKey => teamUpKey;
        public string FriendDownText => friendDownText;
        public string OwnDownText => ownDownText;
        public string ChargedSpell => chargedSpell;
        public string ChargedKey => chargedKey;
        public string Foreseen => foreseen;
        public string ComboCreditsWithMarks => comboCreditsWithMarks;
        public string PracticeTitle => practiceTitle;
        public string PracticeHint => practiceHint;
        public string Controls => controls;
        public string PadPracticeHint => padPracticeHint;
        public string PadControls => padControls;
        public string FirstControls => firstControls;
        public string PadFirstControls => padFirstControls;
        public string Restart => restart;
        public string ToLobby => toLobby;
        public string OwnName => ownName;
        public string RestartKey => restartKey;
        public string ChooseTitle => chooseTitle;
        public string ChooseHint => chooseHint;
        public string LeaveTitle => leaveTitle;
        public string LeaveHint => leaveHint;
        public string BossName => bossName;
        public string BossHint => bossHint;
        public string BoonsTitle => boonsTitle;
        public string BoonsHurry => boonsHurry;
        public string BoonsWaiting => boonsWaiting;
        public string BoonsSwap => boonsSwap;
        public string ExploreHint => exploreHint;
        public string StairOpenHint => stairOpenHint;
        public string GatherTitle => gatherTitle;
        public string GatherHint => gatherHint;
        public string DoorsShuttingTitle => doorsShuttingTitle;
        public string DoorsShuttingHint => doorsShuttingHint;
        public string DoorsShutTitle => doorsShutTitle;
        public string WaveTitle => waveTitle;
        public string EnemiesLeft => enemiesLeft;
        public string ComboTitle => comboTitle;
        public string ComboCredits => comboCredits;
        public string WonTitle => wonTitle;
        public string LostTitle => lostTitle;
        public string Results => results;

        public string KeyOf(Element element) => keyNames[(int)element];

        public string NameOf(int slot) => mageNames[slot];
    }
}
