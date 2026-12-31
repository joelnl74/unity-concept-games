using System;
using ConceptGames;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// The ways out of the pause menu that cannot be taken back. Quit is one press up from Resume, so each of them asks first,
    /// with the answer that changes nothing in front.
    /// </summary>
    public sealed partial class SandboxMenus
    {
        private const string HostText = "You are the host, so this ends the game for both of you.";
        private const string GuestText = "You leave the game. Your friend plays on.";

        private AskPanel leaving;
        private Label pauseReason;
        private Button askedFrom;

        private bool IsHost => game.IsShared && game.DecidesWorld;

        private void BindLeaving()
        {
            leaving = new AskPanel(Find<VisualElement>("leaveAsk"));
            pauseReason = Find<Label>("pauseReason");
            // together, starting again is only a way back to the start for this one: CoopSession sees to that
            AskFirst("restart", "Start again?", () => game.IsShared ? "You go back to the start. Your friend stays where they are." : "The town starts again from the beginning.",
                "Start again", ConceptRuntime.ReloadCurrentScene);
            AskFirst("hub", "Leave the town?", () => WordsFor("The town starts from the beginning the next time."), "Leave", ConceptRuntime.BackToHub);
            AskFirst("quit", "Quit the game?", () => WordsFor("The game closes."), "Quit", ConceptRuntime.Quit);
        }

        private string WordsFor(string alone) => IsHost ? HostText : game.IsShared ? GuestText : alone;

        private void AskFirst(string button, string title, Func<string> text, string yes, Action leave)
        {
            var from = Find<Button>(button);
            from.clicked += () =>
            {
                askedFrom = from;
                leaving.Open(title, text(), 0f, ("Cancel", () => TakeBackLeaving()), (yes, () =>
                {
                    Resume();
                    leave();
                }));
                ShowHelp(Screen);
                Focus(leaving.First);
            };
        }

        /// <summary>One step back closes the question. False when there is none.</summary>
        private bool TakeBackLeaving()
        {
            if (leaving == null || !leaving.IsOpen)
            {
                return false;
            }
            leaving.Close();
            ShowHelp(Screen);
            Focus(askedFrom);
            return true;
        }

        private void CloseLeaving() => leaving.Close();

        /// <summary>The game can stop by itself, and then the card says why.</summary>
        private void ShowPauseReason()
        {
            string reason = game.LocalPlayer != null ? game.LocalPlayer.PauseReason : null;
            pauseReason.text = reason ?? "";
            pauseReason.style.display = string.IsNullOrEmpty(reason) ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
