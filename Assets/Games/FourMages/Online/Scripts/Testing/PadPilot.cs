using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// A stand-in for somebody with only a controller, in a test of the lobby: walks with the D-pad, picks with the
    /// lower button, and never touches the screen or the party itself. The code comes from the file of -fmCodeFile.
    /// </summary>
    internal sealed class PadPilot
    {
        private const float PressSeconds = 0.06f;
        private const float WaitSeconds = 90f;
        private const int MostSteps = 40;
        private const float SameRow = 12f;
        private const string WrongCode = "ZZZZZZ";

        private readonly PartyOnline party;
        private readonly OnlineFlags flags;
        private readonly VisualElement root;
        private readonly CancellationToken cancel;
        private Gamepad pad;

        public PadPilot(PartyOnline party, OnlineFlags flags, VisualElement root, CancellationToken cancel)
        {
            this.party = party;
            this.flags = flags;
            this.root = root;
            this.cancel = cancel;
        }

        private VisualElement Focused => root.panel.focusController.focusedElement as VisualElement;

        public async Task PlayAsync()
        {
            // Without this a controller stops as soon as the window of another player is in front
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                await Awaitable.WaitForSecondsAsync(1f, cancel);
                await (flags.IsRelayHost ? HostAsync() : JoinAsync());
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
        }

        private async Task HostAsync()
        {
            await PickAsync(root.Q("host"));
            await UntilAsync(() => party.Room != null && party.Code.Length > 0, "a party");
            File.WriteAllText(flags.CodeFile, party.Code);
            await UntilAsync(() => party.Room.SeatAt(1).Player.HasValue, "a friend");
            await PickAsync(root.Q("start"));
            await UntilAsync(() => party.Room.IsRunning, "into the dungeon");
        }

        private async Task JoinAsync()
        {
            await PickAsync(root.Q("name"));
            await TypeAsync(flags.Name);
            await TryCodeAsync(WrongCode);
            await UntilAsync(() => !party.IsConnecting && party.Fault == OnlineFault.WrongCode, "the answer to a wrong code");
            await TryCodeAsync(File.ReadAllText(flags.CodeFile).Trim());
            await UntilAsync(() => party.Room != null, "the party of the friend");
        }

        private async Task TryCodeAsync(string code)
        {
            await PickAsync(root.Q("code"));
            await TypeAsync(code);
        }

        private async Task TypeAsync(string text)
        {
            VisualElement letters = root.Q("letters");
            for (int i = root.Q<Label>("lettersText").text.Length; i > 0; i--)
            {
                await PressAsync(GamepadButton.East);
            }
            foreach (char letter in text)
            {
                string key = char.ToUpperInvariant(letter).ToString();
                await PickAsync(letters.Query<Button>().Where(each => each.text == key).First());
            }
            await PickAsync(root.Q("lettersDone"));
        }

        private async Task PickAsync(VisualElement target)
        {
            for (int i = 0; i < MostSteps && Focused != target; i++)
            {
                Vector2 way = Focused == null ? Vector2.zero : target.worldBound.center - Focused.worldBound.center;
                await PressAsync(Mathf.Abs(way.y) > SameRow
                    ? way.y > 0f ? GamepadButton.DpadDown : GamepadButton.DpadUp
                    : way.x > 0f ? GamepadButton.DpadRight : GamepadButton.DpadLeft);
            }
            if (Focused != target)
            {
                throw new InvalidOperationException($"A controller cannot reach {target.name}.");
            }
            await PressAsync(GamepadButton.South);
            await Awaitable.WaitForSecondsAsync(PressSeconds, cancel);
        }

        private async Task PressAsync(GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
            await Awaitable.WaitForSecondsAsync(PressSeconds, cancel);
            InputSystem.QueueStateEvent(pad, new GamepadState());
            await Awaitable.WaitForSecondsAsync(PressSeconds, cancel);
        }

        private async Task UntilAsync(Func<bool> isDone, string what)
        {
            float end = Time.realtimeSinceStartup + WaitSeconds;
            while (!isDone())
            {
                if (Time.realtimeSinceStartup > end)
                {
                    throw new TimeoutException($"Waited too long for {what}.");
                }
                await Awaitable.NextFrameAsync(cancel);
            }
            Debug.Log($"Controller: got {what}.");
        }
    }
}
