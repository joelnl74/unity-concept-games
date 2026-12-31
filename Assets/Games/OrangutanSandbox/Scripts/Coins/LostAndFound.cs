using System;
using System.Collections.Generic;
using ConceptGames;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The lost objects of the town. Whoever touches one has found it, once for each save, and gets coins for it. In co-op everybody
    /// finds them for themselves, and nothing is sent.
    /// </summary>
    [DefaultExecutionOrder(50)]         // after the orangutan has moved
    public sealed class LostAndFound : MonoBehaviour
    {
        private const float RetryTime = 5f;     // s, when it could not be saved
        private const float EyeHeight = 0.35f;  // as for things to wear, m

        [SerializeField] private SandboxGame game;
        [SerializeField, Range(0.5f, 3f), Tooltip("Found when the middle of the orangutan comes this close to the middle of the object, m.")]
        private float reach = 1.35f;
        [SerializeField, Tooltip("{0} is its name, {1} its line, {2} how many were found and {3} how many there are.")]
        private string foundText = "{0}! {1} ({2} of {3})";
        [SerializeField, Tooltip("When the last one is found.")]
        private string allFoundText = "Every lost thing in town is found!";
        [SerializeField, Range(1f, 10f), Tooltip("Seconds.")]
        private float textTime = 5f;
        [SerializeField, Tooltip("{0} is its name.")]
        private string notSavedText = "{0} could not be saved. Try again.";

        private LostThing[] things;
        private PlayerProfile shown;
        private float nextTry;

        /// <summary>Every place of a lost object, in the order of the scene.</summary>
        public IReadOnlyList<LostThing> Things => things;
        public int Total => things.Length;
        /// <summary>How many the player of this window has found.</summary>
        public int Found { get; private set; }
        /// <summary>The player of this window found it, just now.</summary>
        public event Action<LostThing> JustFound;

        public bool HasFound(FindDefinition find) => game.Cosmetics.Store.Current.HasFound(find.Id);

        private void Awake() => things = GetComponentsInChildren<LostThing>();

        private void LateUpdate()
        {
            if (game.Cosmetics.Store.Current != shown)      // after every change of the save, and for another save
            {
                Refresh();
            }
            if (game.IsWaiting || Found == things.Length || Time.unscaledTime < nextTry)
            {
                return;
            }
            Vector3 player = game.Ape.Centre;
            for (int i = 0; i < things.Length; i++)
            {
                if (things[i].IsThere && (things[i].Point - player).sqrMagnitude < reach * reach && CollectRules.CanSee(player + Vector3.up * EyeHeight, things[i].Point))
                {
                    Keep(things[i]);
                    return;
                }
            }
        }

        private void Refresh()
        {
            shown = game.Cosmetics.Store.Current;
            Found = 0;
            for (int i = 0; i < things.Length; i++)
            {
                bool isFound = shown.HasFound(things[i].Find.Id);
                Found += isFound ? 1 : 0;
                things[i].Show(!isFound);
            }
        }

        private void Keep(LostThing thing)
        {
            FindDefinition find = thing.Find;
            if (!game.Wallet.AddFind(find.Id, game.Wallet.Rules.ForFinding(thing.Effort)))
            {
                nextTry = Time.unscaledTime + RetryTime;
                game.Toast(string.Format(notSavedText, find.DisplayName), ToastKind.Warning);
                return;
            }
            Refresh();
            game.Feedback.Reward(thing.Point);
            game.Toast(string.Format(foundText, find.DisplayName, find.Description, Found, Total), ToastKind.Unlock, textTime);
            if (Found == Total)
            {
                game.Toast(allFoundText, ToastKind.Unlock, textTime);
            }
            JustFound?.Invoke(thing);
        }
    }
}
