using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OrangutanSandbox
{
    /// <summary>
    /// The player's own keys and buttons, on top of the ones in the actions asset. Keyboard with mouse and controller are
    /// saved apart, each as JSON in PlayerPrefs, so resetting one leaves the other alone.
    /// </summary>
    public sealed class InputRebinds
    {
        public const string DefaultStore = "osb.input.binds.";

        private static readonly string[] Schemes = { InputNames.KeyboardMouse, InputNames.Gamepad };

        private const string LeftStick = "<Gamepad>/leftStick", RightStick = "<Gamepad>/rightStick";

        private static readonly string[] MouseButtons = { "<Mouse>/leftButton", "<Mouse>/rightButton", "<Mouse>/middleButton", "<Mouse>/backButton", "<Mouse>/forwardButton" };

        // in the cart these do nothing, so the cart may use the same buttons
        private static readonly string[] OnlyOnFoot = { InputNames.Move, InputNames.Drop, InputNames.Use, InputNames.Aim, InputNames.TurnCamera };

        private readonly InputActionAsset actions;
        private readonly string store;
        private readonly List<InputRebindConflict> crossed = new();
        private readonly List<int> slots = new();
        private bool saves = true;

        /// <summary>"actions" is one player's own copy, never the asset itself. "store" is the start of the keys in PlayerPrefs.</summary>
        public InputRebinds(InputActionAsset actions, string store = DefaultStore)
        {
            this.actions = actions;
            this.store = store;
        }

        /// <summary>Some binding is different now. Prompts ask for their names again.</summary>
        public event Action Changed;

        /// <summary>From here on changes stay in this object. For tests and for a guest on someone else's machine.</summary>
        public void StopSaving() => saves = false;

        public static bool IsFor(InputBinding binding, string scheme)
        {
            return binding.groups != null && Array.IndexOf(binding.groups.Split(InputBinding.Separator), scheme) >= 0;
        }

        /// <summary>The pause key, the menus and the detection of the device in use keep their bindings, so nobody can lock themselves out.</summary>
        public static bool CanRebind(InputAction action) => action.actionMap.name is InputNames.GameplayMap or InputNames.CartMap || PathOf(action) == InputNames.Backpack;

        /// <summary>Keys and buttons that always open the menu or the debug panel. Nothing else can have them.</summary>
        public bool IsReserved(string path) => Answers(InputNames.Pause, path) || Answers(InputNames.Debug, path);

        private bool Answers(string name, string path)
        {
            foreach (var binding in actions.FindAction(name, true).bindings)
            {
                if (Overlaps(binding.effectivePath, path))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Which binding of an action to change. "part" is up, down, left or right for a direction made of keys. -1 if there is none.</summary>
        public static int FindBinding(InputAction action, string scheme, string part = null)
        {
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                var b = bindings[i];
                bool fits = part == null ? !b.isPartOfComposite : b.isPartOfComposite && string.Equals(b.name, part, StringComparison.OrdinalIgnoreCase);
                if (!b.isComposite && fits && IsFor(b, scheme))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>All bindings of an action, or of one of its directions, on this kind of device: the first key, the second key.</summary>
        public static void FindBindings(InputAction action, string scheme, string part, List<int> found)
        {
            found.Clear();
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                var b = bindings[i];
                if (!b.isComposite && IsFor(b, scheme) && (b.isPartOfComposite ? string.Equals(b.name, part, StringComparison.OrdinalIgnoreCase) : string.IsNullOrEmpty(part)))
                {
                    found.Add(i);
                }
            }
        }

        /// <summary>Every binding that would answer to the same control at the same time.</summary>
        public void FindConflicts(InputAction action, int binding, string path, List<InputRebindConflict> found)
        {
            found.Clear();
            if (string.IsNullOrEmpty(path))
            {
                return;
            }
            foreach (var map in actions.actionMaps)
            {
                foreach (var other in map.actions)
                {
                    if (!CanRebind(other) || !CanMeet(action, other))
                    {
                        continue;
                    }
                    var bindings = other.bindings;
                    for (int i = 0; i < bindings.Count; i++)
                    {
                        bool isItself = other == action && i == binding;
                        if (!isItself && !bindings[i].isComposite && Overlaps(bindings[i].effectivePath, path))
                        {
                            found.Add(new InputRebindConflict(other, i));
                        }
                    }
                }
            }
        }

        /// <summary>
        /// What would happen if this binding got that control. "conflicts" are the bindings that have it now. When they cannot
        /// take the old control in return, "blocker" says why: the action that would be left without any, or the one that
        /// needs the old control at the same time.
        /// </summary>
        public RebindAnswer Check(InputAction action, int binding, string path, List<InputRebindConflict> conflicts, out InputRebindConflict blocker)
        {
            blocker = default;
            conflicts.Clear();
            if (IsReserved(path))
            {
                return RebindAnswer.Reserved;
            }
            FindConflicts(action, binding, path, conflicts);
            bool wasOwn = conflicts.RemoveAll(c => IsSameUse(action, binding, c.Action, c.Binding)) > 0;
            if (conflicts.Count == 0)
            {
                return wasOwn ? RebindAnswer.Same : RebindAnswer.Free;
            }
            return CheckSwap(action, binding, conflicts, ref blocker);
        }

        private RebindAnswer CheckSwap(InputAction action, int binding, List<InputRebindConflict> conflicts, ref InputRebindConflict blocker)
        {
            string old = action.bindings[binding].effectivePath;
            foreach (var conflict in conflicts)
            {
                if (string.IsNullOrEmpty(old))
                {
                    if (!HasAnother(conflict.Action, conflict.Binding))
                    {
                        blocker = conflict;
                        return RebindAnswer.OnlyOne;
                    }
                    continue;
                }
                FindConflicts(conflict.Action, conflict.Binding, old, crossed);
                foreach (var third in crossed)
                {
                    bool isPartOfSwap = third.Action == action && third.Binding == binding || conflicts.Contains(third);
                    if (!isPartOfSwap)
                    {
                        blocker = third;
                        return RebindAnswer.Crossed;
                    }
                }
            }
            return RebindAnswer.Taken;
        }

        /// <summary>
        /// Binds a control. When it is taken nothing changes and the answer is false, unless "swap" is on: then the action that
        /// had it gets the old control of this one, so that none is ever left without. It stays false when that is impossible.
        /// </summary>
        public bool TrySet(InputAction action, int binding, string path, bool swap, List<InputRebindConflict> conflicts)
        {
            if (!CanRebind(action))
            {
                throw new ArgumentException(PathOf(action) + " cannot be rebound.", nameof(action));
            }
            var answer = Check(action, binding, path, conflicts, out _);
            if (answer == RebindAnswer.Same)
            {
                return true;
            }
            if (answer != RebindAnswer.Free && !(answer == RebindAnswer.Taken && swap))
            {
                return false;
            }
            Exchange(action, binding, path, conflicts);
            Finish();
            return true;
        }

        private static void Exchange(InputAction action, int binding, string path, List<InputRebindConflict> conflicts)
        {
            string old = action.bindings[binding].effectivePath ?? "";
            foreach (var conflict in conflicts)
            {
                Override(conflict.Action, conflict.Binding, old);
            }
            Override(action, binding, path);
        }

        /// <summary>
        /// The walking stick and the looking stick change places, also for steering. One choice and not three bindings, because
        /// each stick alone could only go where the other one still is.
        /// </summary>
        public bool AreSticksSwapped
        {
            get => PadPathOf(InputNames.Look) == LeftStick;
            set
            {
                SetPad(InputNames.Move, value ? RightStick : LeftStick);
                SetPad(InputNames.Steer, value ? RightStick : LeftStick);
                SetPad(InputNames.Look, value ? LeftStick : RightStick);
                Finish();
            }
        }

        private string PadPathOf(string name)
        {
            var action = actions.FindAction(name, true);
            return action.bindings[FindBinding(action, InputNames.Gamepad)].effectivePath;
        }

        private void SetPad(string name, string path)
        {
            var action = actions.FindAction(name, true);
            Override(action, FindBinding(action, InputNames.Gamepad), path);
        }

        /// <summary>
        /// Waits for the player to press what they want and hands over its path, or null when they cancel with Esc or Menu.
        /// Dispose the result when the page closes. It binds nothing by itself: pass the path to <see cref="TrySet"/>.
        /// </summary>
        public InputActionRebindingExtensions.RebindingOperation Listen(InputAction action, int binding, Action<string> done)
        {
            bool isController = IsFor(action.bindings[binding], InputNames.Gamepad);
            bool wasEnabled = action.enabled;
            action.Disable();
            var wait = action.PerformInteractiveRebinding(binding)
                .WithControlsHavingToMatchPath(isController ? "<Gamepad>" : "<Keyboard>")
                .WithExpectedControlType("Button")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithControlsExcluding(LeftStick)       // they walk and look, see AreSticksSwapped
                .WithControlsExcluding(RightStick)
                .WithCancelingThrough(isController ? "<Gamepad>/start" : "<Keyboard>/escape")
                .OnMatchWaitForAnother(0.1f)
                .OnApplyBinding((_, _) => { });     // the page decides, after looking at conflicts
            if (!isController)
            {
                foreach (string button in MouseButtons)
                {
                    wait.WithControlsHavingToMatchPath(button);
                }
            }
            void End(string path)
            {
                if (wasEnabled)
                {
                    action.Enable();
                }
                done(path);
            }
            wait.OnCancel(_ => End(null)).OnComplete(operation => End(GeneralPath(operation.selectedControl)));
            return wait.Start();
        }

        // ------------------------------------------------------------------ reset
        public void Reset(string scheme)
        {
            foreach (var map in actions.actionMaps)
            {
                foreach (var action in map.actions)
                {
                    Clear(action, scheme);
                }
            }
            Finish();
        }

        /// <summary>
        /// Gives one action, or one of its directions, its delivered controls back. Something else may have them by now: then
        /// it answers like <see cref="Check"/> and changes nothing, unless "swap" is on and a swap is possible.
        /// </summary>
        public RebindAnswer Reset(InputAction action, string scheme, string part, bool swap, List<InputRebindConflict> conflicts, out InputRebindConflict blocker)
        {
            blocker = default;
            FindBindings(action, scheme, part, slots);
            foreach (int slot in slots)
            {
                if (action.bindings[slot].hasOverrides)
                {
                    var answer = Check(action, slot, action.bindings[slot].path ?? "", conflicts, out blocker);
                    if (answer is RebindAnswer.Crossed or RebindAnswer.OnlyOne || answer == RebindAnswer.Taken && !swap)
                    {
                        return answer;
                    }
                }
            }
            foreach (int slot in slots)
            {
                if (action.bindings[slot].hasOverrides)
                {
                    string path = action.bindings[slot].path ?? "";
                    Check(action, slot, path, conflicts, out _);
                    Exchange(action, slot, path, conflicts);
                }
            }
            Finish();
            return RebindAnswer.Free;
        }

        public bool HasOwn(InputAction action, string scheme, string part)
        {
            FindBindings(action, scheme, part, slots);
            foreach (int slot in slots)
            {
                if (action.bindings[slot].hasOverrides)
                {
                    return true;
                }
            }
            return false;
        }

        public void ResetAll()
        {
            foreach (string scheme in Schemes)
            {
                Reset(scheme);
            }
        }

        // ------------------------------------------------------------------ JSON
        public string ToJson(string scheme)
        {
            var file = new SavedBindings { version = SavedBindings.CurrentVersion };
            foreach (var map in actions.actionMaps)
            {
                foreach (var binding in map.bindings)
                {
                    if (binding.hasOverrides && IsFor(binding, scheme))
                    {
                        file.bindings.Add(new SavedBinding { id = binding.id.ToString(), action = map.name + "/" + binding.action, path = binding.overridePath });
                    }
                }
            }
            return JsonUtility.ToJson(file);
        }

        /// <summary>
        /// Replaces everything set for this scheme. False when the text is damaged or from a newer version: then the defaults
        /// stay. A binding that no longer exists is skipped.
        /// </summary>
        public bool FromJson(string scheme, string json)
        {
            var file = Parse(json);
            foreach (var map in actions.actionMaps)
            {
                foreach (var action in map.actions)
                {
                    Clear(action, scheme);
                    var bindings = action.bindings;
                    for (int i = 0; file != null && CanRebind(action) && i < bindings.Count; i++)
                    {
                        string id = bindings[i].id.ToString();
                        var saved = file.bindings.Find(b => b.id == id);
                        if (saved != null && IsFor(bindings[i], scheme))
                        {
                            Override(action, i, saved.path ?? "");
                        }
                    }
                    if (file != null && CanRebind(action) && IsAnyEmpty(action, scheme))
                    {
                        Clear(action, scheme);      // a file somebody wrote by hand: nothing may be left without a control
                    }
                }
            }
            Changed?.Invoke();
            return file != null;
        }

        /// <summary>The same bindings as another player's, without saving them again.</summary>
        public void CopyFrom(InputRebinds other)
        {
            foreach (string scheme in Schemes)
            {
                FromJson(scheme, other.ToJson(scheme));
            }
        }

        public void Load()
        {
            foreach (string scheme in Schemes)
            {
                string json = PlayerPrefs.GetString(store + scheme, "");
                if (json.Length > 0 && !FromJson(scheme, json))
                {
                    Debug.LogWarning("The saved bindings for " + scheme + " cannot be read, so the standard ones are used. Changing any binding writes them anew.");
                }
            }
        }

        private void Finish()
        {
            if (saves)
            {
                foreach (string scheme in Schemes)
                {
                    PlayerPrefs.SetString(store + scheme, ToJson(scheme));
                }
                PlayerPrefs.Save();
            }
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------ details
        private static string PathOf(InputAction action) => action.actionMap.name + "/" + action.name;

        /// <summary>The first and the second key for one thing, for example both keys for walking left.</summary>
        private static bool IsSameUse(InputAction a, int first, InputAction b, int second)
        {
            return a == b && SchemeOf(a.bindings[first]) == SchemeOf(b.bindings[second]) && PartOf(a.bindings[first]) == PartOf(b.bindings[second]);
        }

        private static string PartOf(InputBinding binding) => binding.isPartOfComposite ? binding.name.ToLowerInvariant() : "";

        private static string SchemeOf(InputBinding binding) => IsFor(binding, InputNames.Gamepad) ? InputNames.Gamepad : InputNames.KeyboardMouse;

        /// <summary>Whether something is left for the same use when this binding goes.</summary>
        private static bool HasAnother(InputAction action, int binding)
        {
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                if (i != binding && !bindings[i].isComposite && !string.IsNullOrEmpty(bindings[i].effectivePath) && IsSameUse(action, i, action, binding))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsAnyEmpty(InputAction action, string scheme)
        {
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                if (!bindings[i].isComposite && IsFor(bindings[i], scheme) && string.IsNullOrEmpty(bindings[i].effectivePath) && !HasAnother(action, i))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Whether both actions can be of use at the same moment. On foot and in the cart never are.</summary>
        private static bool CanMeet(InputAction a, InputAction b)
        {
            return !(IsOnlyOnFoot(a) && IsOnlyInCart(b) || IsOnlyInCart(a) && IsOnlyOnFoot(b));
        }

        private static bool IsOnlyOnFoot(InputAction action) => Array.IndexOf(OnlyOnFoot, PathOf(action)) >= 0;

        private static bool IsOnlyInCart(InputAction action) => action.actionMap.name == InputNames.CartMap;

        /// <summary>The same control, or one that is part of the other, such as a stick and its upper half.</summary>
        private static bool Overlaps(string a, string b)
        {
            return !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b)
                && (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)
                    || a.StartsWith(b + "/", StringComparison.OrdinalIgnoreCase) || b.StartsWith(a + "/", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>"The upper face button of any controller" rather than of this very one.</summary>
        private static string GeneralPath(InputControl control)
        {
            string layout = control.device is UnityEngine.InputSystem.Gamepad ? "<Gamepad>" : control.device is Mouse ? "<Mouse>" : "<Keyboard>";
            return layout + control.path.Substring(control.device.path.Length);
        }

        private static void Override(InputAction action, int binding, string path)
        {
            if ((action.bindings[binding].path ?? "") == path)
            {
                action.RemoveBindingOverride(binding);
            }
            else
            {
                action.ApplyBindingOverride(binding, path);
            }
        }

        private static void Clear(InputAction action, string scheme)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                if (action.bindings[i].hasOverrides && IsFor(action.bindings[i], scheme))
                {
                    action.RemoveBindingOverride(i);
                }
            }
        }

        private static SavedBindings Parse(string json)
        {
            try
            {
                var file = JsonUtility.FromJson<SavedBindings>(json);
                return file != null && file.version >= 1 && file.version <= SavedBindings.CurrentVersion ? file : null;
            }
            catch (ArgumentException)
            {
                return null;        // not JSON
            }
        }

        [Serializable]
        private sealed class SavedBindings
        {
            public const int CurrentVersion = 1;
            public int version;
            public List<SavedBinding> bindings = new();
        }

        [Serializable]
        private sealed class SavedBinding
        {
            public string id;
            public string action;       // only for people who read the file: the id is what counts
            public string path;
        }
    }
}
