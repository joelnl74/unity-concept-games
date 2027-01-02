using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace ConceptGames.FourMages
{
    /// <summary>What is printed on the buttons of the controller that somebody holds.</summary>
    public static class PadButtons
    {
        /// <summary>The place in NamesOf of the button that goes back in a menu.</summary>
        public const int Back = 1;

        /// <summary>Steam sets this on a Steam Deck, for Windows games as well.</summary>
        private const string DeckVariable = "SteamDeck";

        /// <summary>The processors of the two Steam Decks. They tell it when the game was not started by Steam.</summary>
        private static readonly string[] DeckProcessors = { "AMD Custom APU 0405", "AMD Custom APU 0932" };

        public static bool IsSteamDeck => IsDeck(Environment.GetEnvironmentVariable(DeckVariable), SystemInfo.processorType);

        public static bool IsDeck(string variable, string processor)
        {
            return variable == "1" || Array.Exists(DeckProcessors, each => processor.Contains(each, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The controller whose buttons are shown, or null for the keys. The screen and the trackpads of a Steam Deck count
        /// as a mouse, but it has no keys: there the buttons stay.
        /// </summary>
        /// <param name="used">The one somebody plays with now, or null with mouse and keyboard.</param>
        public static Gamepad ShownFor(Gamepad used, Gamepad connected, bool isSteamDeck) => used ?? (isSteamDeck ? connected : null);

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
