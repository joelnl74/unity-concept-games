using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// The page where the player changes keys and buttons: one list for keyboard and mouse, one for a controller. The lists
    /// are in UI/Settings.uxml. A taken key is never given away silently: the player swaps, picks another one or leaves it.
    /// </summary>
    public sealed class ControlsPage
    {
        private const string Mouse1 = "<Mouse>/leftButton", PadMenu = "<Gamepad>/start";
        private const float LongestHold = 3f;       // seconds: a trigger that sticks must not lock the menu

        private static readonly string[] DeviceNames = { "Keyboard and mouse", "Controller" };
        private static readonly string[] StickNames = { "Left walks, right looks", "Right walks, left looks" };
        private static readonly string[] RumbleNames = { "Off", "Low", "Full" };

        private readonly LocalPlayerInput player;
        private readonly AskPanel ask;
        private readonly VisualElement[] lists;
        private readonly List<BindingRow>[] rows = { new(), new() };
        private readonly List<InputRebindConflict> conflicts = new();
        private readonly OptionRow device, sticks, vibration;
        private readonly Button reset;
        private PlayerInputReader listeningOn;
        private InputActionRebindingExtensions.RebindingOperation operation;
        private VisualElement backTo;
        private ButtonControl picked;
        private float deafUntil = float.MinValue;
        private float pickedUntil;
        private int list;

        public ControlsPage(VisualElement root, LocalPlayerInput player)
        {
            this.player = player;
            ask = new AskPanel(root.Q("ask"));
            ask.TimeUp += Cancel;
            lists = new[] { root.Q("keyboardList"), root.Q("controllerList") };
            for (int i = 0; i < lists.Length; i++)
            {
                lists[i].Query<BindingRow>().ToList(rows[i]);
                foreach (var row in rows[i])
                {
                    row.Chosen += Choose;
                }
            }
            device = root.Q<OptionRow>("device");
            device.Bind(() => DeviceNames[list], _ => ShowList(1 - list));
            sticks = root.Q<OptionRow>("sticks");
            sticks.Bind(() => StickNames[Rebinds.AreSticksSwapped ? 1 : 0], _ => Rebinds.AreSticksSwapped = !Rebinds.AreSticksSwapped);
            vibration = root.Q<OptionRow>("vibration");
            vibration.Bind(() => RumbleNames[RumbleLevel], StepRumble);
            reset = root.Q<Button>("resetBindings");
            reset.clicked += AskForReset;
            ShowList(0);
        }

        /// <summary>A question is open. Only its buttons can have the focus.</summary>
        public bool IsAsking => ask.IsOpen;

        public AskPanel Ask => ask;

        /// <summary>The page waits for a key or button.</summary>
        public bool IsListening => operation != null;

        /// <summary>0 for keyboard and mouse, 1 for a controller.</summary>
        public int List => list;

        /// <summary>
        /// Just after a key was picked the menu ignores everything. Many controllers send their state all the time, so the
        /// press that was just bound would arrive once more and confirm or move something here.
        /// </summary>
        public bool IsDeaf => Time.realtimeSinceStartup < deafUntil || picked != null;

        public event Action<VisualElement> FocusWanted;

        private InputRebinds Rebinds => player.Player.Rebinds;

        private InputOptions Options => player.Player.Options;

        private string Scheme => list == 0 ? InputNames.KeyboardMouse : InputNames.Gamepad;

        /// <summary>Names as printed on the controller in the player's hands, or else on the one that is plugged in.</summary>
        private PromptDevice Device
        {
            get
            {
                if (list == 0)
                {
                    return PromptDevice.KeyboardMouse;
                }
                if (player.Player.Device != PromptDevice.KeyboardMouse)
                {
                    return player.Player.Device;
                }
                return UnityEngine.InputSystem.Gamepad.current != null ? PromptDevices.Of(UnityEngine.InputSystem.Gamepad.current) : PromptDevice.Xbox;
            }
        }

        /// <summary>Opens with the list for the device the player is using.</summary>
        public void Enter() => ShowList(player.Player.Device == PromptDevice.KeyboardMouse ? 0 : 1);

        /// <summary>The page goes away, for whatever reason. Nothing keeps listening.</summary>
        public void Leave()
        {
            ask.Close();
            operation?.Cancel();
        }

        public void Tick(float seconds)
        {
            // only until it is let go: the next press of the same button is meant for the menu
            if (picked != null && (!picked.isPressed || Time.realtimeSinceStartup > pickedUntil))
            {
                picked = null;
            }
            ask.Tick(seconds);
        }

        public void ShowList(int which)
        {
            list = which;
            for (int i = 0; i < lists.Length; i++)
            {
                lists[i].style.display = i == which ? DisplayStyle.Flex : DisplayStyle.None;
            }
            reset.text = which == 0 ? "Reset all keys" : "Reset all buttons";
            Refresh();
        }

        public void Refresh()
        {
            if (listeningOn != null && listeningOn != player.Player)
            {
                Cancel();       // two players: this one has just been given another orangutan
            }
            foreach (var row in rows[list])
            {
                row.Show(player.Player.Actions, Rebinds, Device);
            }
            device.Refresh();
            sticks.Refresh();
            vibration.Refresh();
        }

        /// <summary>One step back closes the question and leaves everything as it was. False when there is none.</summary>
        public bool TakeBack()
        {
            if (ask.IsOpen)
            {
                Cancel();
                return true;
            }
            return IsDeaf;
        }

        // ------------------------------------------------------------------ one key
        private void Choose(BindingRow row)
        {
            backTo = row;
            if (row.IsFixed)
            {
                bool isLook = row.Input.name == InputNames.Look;
                Open("\u201c" + row.Label + "\u201d stays as it is", isLook ? "The mouse always does this. Its speed is on the page Camera." : "So that you can always get into the menu and out again.", ("OK", Close));
            }
            else if (row.Column == BindingRow.ResetColumn)
            {
                ResetOne(row, false);
            }
            else
            {
                Listen(row, row.Column);
            }
        }

        private void Listen(BindingRow row, int slot)
        {
            bool isController = list == 1;
            if (isController && UnityEngine.InputSystem.Gamepad.all.Count == 0)
            {
                Open("No controller found", "Connect a controller to change its buttons.", ("OK", Close));
                return;
            }
            float seconds = player.Player.Config.RebindTime;
            string what = isController ? "Press the new button on the controller. " + NameOf(PadMenu) + " cancels." : "Press the new key or mouse button. Esc cancels.";
            ask.Open(row.Label, what, seconds, ("Cancel", Cancel));
            listeningOn = player.Player;
            operation = Rebinds.Listen(row.Input, row.BindingAt(slot), path => OnHeard(row, slot, path));
            FocusWanted?.Invoke(ask.First);
        }

        private void OnHeard(BindingRow row, int slot, string path)
        {
            StopListening();
            GoDeaf(path);
            if (path == null || path == Mouse1 && ask.IsPointerOnFirst)
            {
                Close();
                return;
            }
            var answer = Rebinds.Check(row.Input, row.BindingAt(slot), path, conflicts, out var blocker);
            if (answer is RebindAnswer.Free or RebindAnswer.Same)
            {
                Rebinds.TrySet(row.Input, row.BindingAt(slot), path, false, conflicts);
                Close();
                return;
            }
            string key = NameOf(path);
            (string, Action) another = ("Choose another", () => Listen(row, slot));
            (string, Action) keep = ("Cancel", Close);
            string old = row.Input.bindings[row.BindingAt(slot)].effectivePath;
            switch (answer)
            {
                case RebindAnswer.Taken:
                    string users = Users();
                    string trade = string.IsNullOrEmpty(old) ? "If you take it, the other " + Word + " still does that." : "If you swap, " + NameOf(old) + " goes there.";
                    Open(key + " is taken", "It is used for " + users + ". " + trade, keep, another, (string.IsNullOrEmpty(old) ? "Take it" : "Swap", () =>
                    {
                        Rebinds.TrySet(row.Input, row.BindingAt(slot), path, true, conflicts);
                        Close();
                    }));
                    break;
                case RebindAnswer.OnlyOne:
                    Open(key + " is taken", "It is the only " + Word + " for " + LabelOf(blocker) + ". Give that another " + Word + " first.", keep, another);
                    break;
                case RebindAnswer.Crossed:
                    Open(key + " is taken", "It is used for " + Users() + ", and that cannot have " + NameOf(old) + " in return: it is needed for " + LabelOf(blocker) + ".", keep, another);
                    break;
                default:
                    Open(key + " cannot be used", "It always opens a menu of the game.", keep, another);
                    break;
            }
        }

        private void ResetOne(BindingRow row, bool swap)
        {
            var answer = Rebinds.Reset(row.Input, Scheme, row.Part, swap, conflicts, out var blocker);
            if (answer == RebindAnswer.Taken)
            {
                Open(row.Label, "Its standard " + Word + " is used for " + Users() + " now. If you swap, the present one goes there.", ("Cancel", Close), ("Swap", () => ResetOne(row, true)));
            }
            else if (answer is RebindAnswer.Crossed or RebindAnswer.OnlyOne)
            {
                Open(row.Label, "Its standard " + Word + " is used for " + Users() + " now, and " + LabelOf(blocker) + " is in the way of a swap. Change that one first, or reset all.", ("OK", Close));
            }
            else
            {
                Close();
            }
        }

        private void AskForReset()
        {
            backTo = reset;
            Open(reset.text + "?", list == 0 ? "The controller keeps its buttons." : "The keyboard keeps its keys.", ("Keep mine", Close), ("Reset all", () =>
            {
                Rebinds.Reset(Scheme);
                Close();
            }));
        }

        // ------------------------------------------------------------------ the question
        private void Open(string title, string text, params (string, Action)[] answers)
        {
            ask.Open(title, text, 0f, answers);
            FocusWanted?.Invoke(ask.First);
        }

        private void Cancel()
        {
            if (operation != null)
            {
                operation.Cancel();     // comes back through OnHeard, without a path
            }
            else
            {
                Close();
            }
        }

        private void Close()
        {
            if (!ask.IsOpen)
            {
                return;
            }
            ask.Close();
            FocusWanted?.Invoke(backTo);
        }

        private void StopListening()
        {
            listeningOn = null;
            var ended = operation;
            operation = null;
            ended?.Dispose();
        }

        private void GoDeaf(string path)
        {
            float now = Time.realtimeSinceStartup;
            deafUntil = now + player.Player.Config.RebindQuiet;
            pickedUntil = now + LongestHold;
            picked = path != null ? InputSystem.FindControl(path) as ButtonControl : null;
        }

        // ------------------------------------------------------------------ words
        private string Word => list == 0 ? "key" : "button";

        private string NameOf(string path) => ControlNames.OfPath(path, Device).Text;

        private string LabelOf(InputRebindConflict conflict)
        {
            foreach (var row in rows[list])
            {
                if (row.Covers(conflict.Action, conflict.Binding))
                {
                    return "\u201c" + row.Label + "\u201d";
                }
            }
            return "\u201c" + conflict.Action.name + "\u201d";
        }

        private string Users()
        {
            string all = "";
            for (int i = 0; i < conflicts.Count; i++)
            {
                all += (i == 0 ? "" : i == conflicts.Count - 1 ? " and " : ", ") + LabelOf(conflicts[i]);
            }
            return all;
        }

        // ------------------------------------------------------------------ vibration
        private int RumbleLevel
        {
            get
            {
                float strength = Options.Rumble;
                float low = player.Rumble != null ? player.Rumble.Config.LowStrength : 1f;
                return strength <= 0f ? 0 : strength < (low + 1f) * 0.5f ? 1 : 2;
            }
        }

        private void StepRumble(int direction)
        {
            int level = (RumbleLevel + direction + RumbleNames.Length) % RumbleNames.Length;
            Options.Rumble = level == 0 ? 0f : level == 1 && player.Rumble != null ? player.Rumble.Config.LowStrength : 1f;
            if (player.Rumble != null)
            {
                player.Rumble.PlaySample();
            }
        }
    }
}
