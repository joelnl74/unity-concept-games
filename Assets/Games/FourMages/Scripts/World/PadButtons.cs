using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace ConceptGames.FourMages
{
    /// <summary>What is printed on the buttons of the controller that somebody holds.</summary>
    public static class PadButtons
    {
        /// <summary>Steam sets this on a Steam Deck, for Windows games as well.</summary>
        private const string DeckVariable = "SteamDeck";

        public static bool IsSteamDeck => Environment.GetEnvironmentVariable(DeckVariable) == "1";

        /// <summary>In the order of HudTexts: the four elements, cast ahead, cast around, dodge, point out, start.</summary>
        public static string[] NamesOf(Gamepad pad)
        {
            return new[]
            {
                NameOf(pad.buttonSouth), NameOf(pad.buttonEast), NameOf(pad.buttonWest), NameOf(pad.buttonNorth),
                IsSteamDeck ? "R2" : NameOf(pad.rightTrigger), IsSteamDeck ? "R1" : NameOf(pad.rightShoulder),
                IsSteamDeck ? "L2" : NameOf(pad.leftTrigger), IsSteamDeck ? "L1" : NameOf(pad.leftShoulder),
                IsSteamDeck ? "Menu" : NameOf(pad.startButton)
            };
        }

        private static string NameOf(ButtonControl button)
        {
            return string.IsNullOrEmpty(button.shortDisplayName) ? button.displayName : button.shortDisplayName;
        }
    }
}
