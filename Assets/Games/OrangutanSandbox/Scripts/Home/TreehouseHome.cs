using System;
using System.Collections.Generic;
using ConceptGames;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The home as it stands in the town: shows what was built, how each spot looks and what hangs on the rack. Everything is
    /// placed in the prefab and only switched on. Alone and for the host that is the home in the own save. The guest of a shared
    /// town sees the one of the host, can change nothing there, and their own save is not touched.
    /// </summary>
    public sealed partial class TreehouseHome : MonoBehaviour
    {
        private const string BuiltSound = "fanfare", HangSound = "pickup";
        private const float BuiltVolume = 0.5f, HangVolume = 0.6f;

        [AutoStaticsCleanup]
        private static TreehouseHome placed;

        [SerializeField] private HomeCatalog catalog;
        [SerializeField] private HomePage page;
        [SerializeField] private HomeView view;
        [SerializeField, Tooltip("Where one stands to read the board.")]
        private StandingArea boardArea;
        [SerializeField, Tooltip("Where the sign with the key belongs at the board.")]
        private Transform boardSign;

        [Header("What can be built and chosen")]
        [SerializeField, Tooltip("One for each upgrade of the catalog.")]
        private HomeUpgradePlace[] upgrades = { };
        [SerializeField, Tooltip("One for each spot of the catalog.")]
        private HomeSpotPlace[] spots = { };

        [Header("The tool rack")]
        [SerializeField, Tooltip("Where one stands to use it. A part of the rack, so it is only there once that is built.")]
        private StandingArea rackArea;
        [SerializeField] private HomeHook[] hooks = { };

        [Header("Texts")]
        [SerializeField, Tooltip("{0} is what was hung up.")]
        private string hungText = "The {0} hangs on your rack now.";
        [SerializeField, Tooltip("{0} is what somebody else has.")]
        private string inUseText = "Somebody has the {0} right now.";
        [SerializeField] private string notSavedText = "That could not be saved. Nothing was changed.";
        [SerializeField, Tooltip("For the guest of a shared town.")]
        private string visitText = "This is the home of Player 1. Yours is waiting in your own town.";

        private HomeKeeper keeper;
        private HomeSave received;      // from the host; null in the own town

        /// <summary>The one in the town now. Null in a scene without one.</summary>
        public static TreehouseHome Placed => placed;

        public HomeCatalog Catalog => catalog;
        public HomePage Page => page;
        public HomeView View => view;
        public HomeKeeper Keeper => keeper;
        public IReadOnlyList<HomeUpgradePlace> Upgrades => upgrades;
        public IReadOnlyList<HomeSpotPlace> Spots => spots;
        public IReadOnlyList<HomeHook> Hooks => hooks;

        /// <summary>It belongs to the other player.</summary>
        public bool IsVisit => received != null || Game.IsShared && !Game.DecidesWorld;
        /// <summary>What is shown, apart from what is only tried out.</summary>
        public HomeSave Shown => received ?? keeper.Save;

        /// <summary>The home in the own save is another one now. Trying something out never comes here. For the other player.</summary>
        public event Action Changed;

        /// <summary>What the Interact key would do here. Asked in every frame.</summary>
        public HomeOffer OfferTo(OrangutanController who)
        {
            if (!who.OnFeet)
            {
                return default;
            }
            Vector3 feet = who.transform.position;
            // the workbench that waits for the toolbox stands right beside the board: there the key puts the toolbox down
            if (boardArea.Holds(feet) && (who.Carried == null || !DeliveryObjective.IsAwaited(who.Carried, feet)))
            {
                return new HomeOffer(IsVisit ? HomeUse.Visit : HomeUse.Plan, boardSign.position);
            }
            if (IsVisit || !rackArea.isActiveAndEnabled || !rackArea.Holds(feet))
            {
                return default;
            }
            HomeHook best = null;
            float least = float.MaxValue;
            for (int i = 0; i < hooks.Length; i++)
            {
                HomeHook hook = hooks[i];
                bool fits = who.Carried != null ? !hook.IsFull && hook.Gear.Prop == who.Carried.Definition : hook.IsFull;
                float gap = (hook.Point - feet).sqrMagnitude;
                if (fits && gap < least)
                {
                    best = hook;
                    least = gap;
                }
            }
            return best == null ? default : new HomeOffer(who.Carried != null ? HomeUse.HangUp : HomeUse.TakeDown, best.Point, best);
        }

        /// <summary>The Interact key. False when there is nothing to do here, so the key is free for something else.</summary>
        public bool TryUse(OrangutanController who)
        {
            HomeOffer offer = OfferTo(who);
            switch (offer.Use)
            {
                case HomeUse.Plan:
                    page.Open(Game);
                    return true;
                case HomeUse.Visit:
                    Game.Toast(visitText);
                    return true;
                case HomeUse.HangUp:
                    HangUp(offer.Hook, who);
                    return true;
                case HomeUse.TakeDown:
                    TakeDown(offer.Hook, who);
                    return true;
                default:
                    return false;
            }
        }

        public HomeResult Buy(HomeUpgrade upgrade)
        {
            HomeResult result = keeper.Buy(upgrade);
            if (result == HomeResult.Done)
            {
                Game.Wallet.Tell();
                Game.Audio.Play(BuiltSound, BuiltVolume, 0f);
                Tell();
            }
            return result;
        }

        public HomeResult Choose(HomeSpot spot, HomeVariant variant)
        {
            HomeResult result = keeper.Choose(spot, variant);
            if (result == HomeResult.Done)
            {
                Tell();
            }
            return result;
        }

        /// <summary>Shows an upgrade as if it was built, only in this window.</summary>
        public void Preview(HomeUpgradePlace place) => place.Built.SetActive(true);

        /// <summary>Shows a spot like that, only in this window.</summary>
        public void Preview(HomeSpotPlace place, HomeVariant variant) => place.Show(variant);

        /// <summary>Back to what is saved, or to what the host said.</summary>
        public void EndPreview()
        {
            HomeSave save = Shown;
            foreach (HomeUpgradePlace place in upgrades)
            {
                place.Built.SetActive(save.Has(place.Upgrade.Id));
            }
            foreach (HomeSpotPlace place in spots)
            {
                place.Show(HomeKeeper.VariantOf(save, place.Spot));
            }
            foreach (HomeHook hook in hooks)
            {
                hook.Show(keeper.GearOn(save, hook.Id) == hook.Gear);
            }
        }

        /// <summary>The home of the host, for the guest. It is only shown: nothing of it is saved here.</summary>
        public void ShowHost(HomeSave ofHost)
        {
            received = ofHost;
            page.Close();
            EndPreview();
        }

        /// <summary>The shared game is over.</summary>
        public void ShowOwn()
        {
            received = null;
            EndPreview();
        }

        // asked each time, because this can wake up before the game does
        private static SandboxGame Game => SandboxGame.Instance;

        private void OnEnable() => placed = this;

        private void OnDisable()
        {
            if (placed == this)
            {
                placed = null;
            }
        }

        private void Awake()
        {
            keeper = new HomeKeeper(catalog, () => SandboxGame.Instance.Cosmetics.Store);
        }

        private void Start() => EndPreview();

        private void Tell()
        {
            EndPreview();
            Changed?.Invoke();
        }

        private void HangUp(HomeHook hook, OrangutanController who)
        {
            PropItem prop = who.Carried;
            if (keeper.Hang(hook.Id, hook.Gear) != HomeResult.Done)
            {
                Game.Toast(notSavedText, ToastKind.Warning);
                return;
            }
            who.Forget(prop);
            prop.SendHome();
            Game.Audio.Play(HangSound, HangVolume, 0f);
            Game.Toast(string.Format(hungText, hook.Gear.DisplayName), ToastKind.Good);
            Tell();
        }

        /// <summary>The one from the town comes into the hand. Nothing leaves the rack while somebody else has it.</summary>
        private void TakeDown(HomeHook hook, OrangutanController who)
        {
            PropItem prop = Find(hook.Gear.Prop);
            if (prop == null || !Game.MayCarry)
            {
                Game.Toast(string.Format(inUseText, hook.Gear.DisplayName), ToastKind.Warning);
                return;
            }
            if (keeper.Hang(hook.Id, null) != HomeResult.Done)
            {
                Game.Toast(notSavedText, ToastKind.Warning);
                return;
            }
            who.Receive(prop);
            Game.Audio.Play(HangSound, HangVolume, 0f);
            Tell();
        }

        /// <summary>Best one that nobody has touched and that is no part of a chain reaction. Null when none is free.</summary>
        private PropItem Find(PropDefinition kind)
        {
            PropItem best = null;
            int bestRank = -1;
            foreach (PropItem prop in Game.Level.Props)
            {
                if (prop.Definition != kind || prop.Held || prop.IsMirror || prop.IsShopStock || prop.Belonging != null)
                {
                    continue;
                }
                int rank = (prop.Chain == null ? 2 : 0) + (prop.Handled ? 0 : 1);
                if (rank > bestRank)
                {
                    best = prop;
                    bestRank = rank;
                }
            }
            return best;
        }
    }
}
