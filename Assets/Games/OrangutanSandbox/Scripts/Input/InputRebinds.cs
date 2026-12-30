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

        // in the cart these do nothing, so the cart may use the same buttons
        private static readonly string[] OnlyOnFoot = { InputNames.Move, InputNames.Drop, InputNames.Use };

        private readonly InputActionAsset actions;
        private readonly string store;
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

        /// <summary>Menus and the detection of the device in use keep their bindings, so nobody can lock themselves out.</summary>
        public static bool CanRebind(InputAction action)
        {
            string map = action.actionMap.name;
            return map == InputNames.GameplayMap || map == InputNames.CartMap || PathOf(action) is InputNames.Pause or InputNames.Debug;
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
        /// Binds a control. When it is taken nothing changes and the answer is false, unless "swap" is on: then the action that
        /// had it gets the old control of this one, so that none is ever left without.
        /// </summary>
        public bool TrySet(InputAction action, int binding, string path, bool swap, List<InputRebindConflict> conflicts)
        {
            if (!CanRebind(action))
            {
                throw new ArgumentException(PathOf(action) + " cannot be rebound.", nameof(action));
            }
            FindConflicts(action, binding, path, conflicts);
            if (conflicts.Count > 0 && !swap)
            {
                return false;
            }
            string old = action.bindings[binding].effectivePath;
            foreach (var conflict in conflicts)
            {
                Override(conflict.Action, conflict.Binding, old);
            }
            Override(action, binding, path);
            Finish();
            return true;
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
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithCancelingThrough(isController ? "<Gamepad>/start" : "<Keyboard>/escape")
                .OnMatchWaitForAnother(0.1f)
                .OnApplyBinding((_, _) => { });     // the page decides, after looking at conflicts
            if (!isController)
            {
                wait.WithControlsHavingToMatchPath("<Mouse>/leftButton").WithControlsHavingToMatchPath("<Mouse>/rightButton").WithControlsHavingToMatchPath("<Mouse>/middleButton");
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
                            Override(action, i, saved.path);
                        }
                    }
                }
            }
            Changed?.Invoke();
            return file != null;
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
            if (action.bindings[binding].path == path)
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
