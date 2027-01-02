using System;
using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages.Online
{
    /// <summary>Everything the player reads in the lobby.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Lobby Texts", fileName = "LobbyTexts")]
    public sealed class LobbyTexts : ScriptableObject
    {
        [Header("Before there is a party")]
        [SerializeField] private string title = "Four Mages";
        [SerializeField] private string intro = "Play together, each on your own computer. The computer plays the empty places.";
        [SerializeField] private string nameLabel = "Your name";
        [SerializeField] private string namelessPlayer = "Mage";
        [SerializeField] private string heroLabel = "You play";
        [SerializeField] private string makeParty = "Make a party";
        [SerializeField] private string codeLabel = "Or type the code of a friend";
        [SerializeField] private string join = "Join";
        [SerializeField] private string alone = "Play alone";
        [SerializeField] private string back = "Back to all games";
        [SerializeField] private string connecting = "Connecting...";
        [SerializeField, Tooltip("{0} is the number of this try, {1} the most there will be.")]
        private string tryingAgain = "That did not work yet. Trying again ({0} of {1})...";

        [Header("Typing without a keyboard")]
        [SerializeField, Tooltip("One text per row, all equally long: a controller skips a shorter row.")]
        private string[] letterRows = { "ABCDEFGHI", "JKLMNOPQR", "STUVWXYZ0", "123456789" };
        [SerializeField] private string codeTitle = "The code of your friend";
        [SerializeField] private string space = "Space";
        [SerializeField] private string delete = "Delete";
        [SerializeField] private string paste = "Paste";
        [SerializeField] private string done = "Done";
        [SerializeField] private string closeLetters = "Back";
        [SerializeField, Tooltip("{0} is the button that picks, {1} the one that deletes.")]
        private string lettersHint = "{0} picks a letter, {1} deletes one";

        [Header("In a party")]
        [SerializeField] private string partyTitle = "Your party";
        [SerializeField] private string codeHint = "Friends join with this code";
        [SerializeField] private string copy = "Copy";
        [SerializeField] private string copied = "Copied";
        [SerializeField] private string start = "Into the dungeon";
        [SerializeField] private string hostHint = "Friends can also come in later.";
        [SerializeField] private string guestHint = "The host starts the dungeon.";
        [SerializeField] private string runningHint = "The party is still in the dungeon.";
        [SerializeField] private string leave = "Leave the party";
        [SerializeField, Tooltip("{0} is the name of this player.")] private string you = "{0} (you)";
        [SerializeField] private string computer = "Computer";
        [SerializeField, Tooltip("In the order of HeroClass.")] private string[] heroes = { "Mage", "Warrior" };

        [SerializeField, Tooltip("{0} is the class, {1} the level.")] private string heroLevel = "{0}, level {1}";

        [Header("When it does not work")]
        [SerializeField] private FaultText[] faults =
        {
            new FaultText(OnlineFault.NotSetUp, "Online play is not set up in this version of the game."),
            new FaultText(OnlineFault.NoInternet, "No internet connection. Check it and try again."),
            new FaultText(OnlineFault.WrongCode, "There is no party with this code. Check it, and ask if the party is still open."),
            new FaultText(OnlineFault.Full, "This party already has four players."),
            new FaultText(OnlineFault.OtherVersion, "You and the host have different versions of the game. Get the same download, then try again."),
            new FaultText(OnlineFault.NoAnswer, "The host did not answer. Ask if the party is still open, then try again."),
            new FaultText(OnlineFault.TooManyTries, "Too many tries in a short time. Wait a minute, then try again."),
            new FaultText(OnlineFault.HostLeft, "The party is over: the host left, or the connection was lost."),
            new FaultText(OnlineFault.Unknown, "That did not work. Try again in a moment.")
        };

        public string Title => title;
        public string Intro => intro;
        public string NameLabel => nameLabel;
        public string NamelessPlayer => namelessPlayer;
        public string HeroLabel => heroLabel;
        public string MakeParty => makeParty;
        public string CodeLabel => codeLabel;
        public string Join => join;
        public string Alone => alone;
        public string Back => back;
        public string Connecting => connecting;
        public string TryingAgain => tryingAgain;
        public IReadOnlyList<string> LetterRows => letterRows;
        public string CodeTitle => codeTitle;
        public string Space => space;
        public string Delete => delete;
        public string Paste => paste;
        public string Done => done;
        public string CloseLetters => closeLetters;
        public string LettersHint => lettersHint;
        public string PartyTitle => partyTitle;
        public string CodeHint => codeHint;
        public string Copy => copy;
        public string Copied => copied;
        public string StartRun => start;
        public string HostHint => hostHint;
        public string GuestHint => guestHint;
        public string RunningHint => runningHint;
        public string Leave => leave;
        public string You => you;
        public string Computer => computer;

        public string HeroLevel => heroLevel;

        public string NameOf(HeroClass hero) => heroes[(int)hero];

        public string TextOf(OnlineFault fault)
        {
            int at = Array.FindIndex(faults, each => each.Fault == fault);
            return at < 0 ? string.Empty : faults[at].Text;
        }

        /// <summary>One thing that can go wrong, in words for a player.</summary>
        [Serializable]
        private struct FaultText
        {
            [SerializeField] private OnlineFault fault;
            [SerializeField, TextArea] private string text;

            public FaultText(OnlineFault fault, string text)
            {
                this.fault = fault;
                this.text = text;
            }

            public OnlineFault Fault => fault;
            public string Text => text;
        }
    }
}
