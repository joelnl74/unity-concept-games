using System;
using System.Collections.Generic;
using ConceptGames;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// What the player at this machine finds, owns and wears. One per window. The HUD asks it what lies in reach, the Interact
    /// key takes it, the menus change what is worn. Who may take something is up to an ICollectArbiter: alone the answer comes
    /// at once, in co-op the session puts one in its place that asks the host.
    /// </summary>
    public sealed class PlayerCosmetics : MonoBehaviour
    {
        private const string FoundSound = "pickup";
        private const float FoundVolume = 0.8f;

        [SerializeField] private SandboxGame game;
        [SerializeField] private CosmeticCatalog catalog;
        [SerializeField] private CollectConfig config;
        [SerializeField, Tooltip("The camera while the wardrobe is open.")]
        private WardrobeView view;
        [SerializeField, Tooltip("Shown when something found could not be saved. {0} is its name. It then stays where it is.")]
        private string notSavedText = "{0} could not be saved. Try again.";
        [SerializeField, Tooltip("Shown instead of the panel when a menu is open already. {0} is its name.")]
        private string foundText = "{0} found. It is in your wardrobe.";

        private readonly List<CosmeticDefinition> owned = new List<CosmeticDefinition>();
        private ProfileStore store;
        private OrangutanController dressed;
        private CosmeticWearer wearer;
        private CosmeticPickup asked;       // waiting for an answer about this one
        private float askedAt;

        public CosmeticCatalog Catalog => catalog;
        public CollectConfig Config => config;
        public WardrobeView View => view;
        public ProfileStore Store => store;
        /// <summary>Everything the player owns that this version of the game knows, in the order of the catalog.</summary>
        public IReadOnlyList<CosmeticDefinition> Owned => owned;
        /// <summary>The last thing found since the game started. The wardrobe opens with it, once.</summary>
        public CosmeticDefinition Newest { get; private set; }
        /// <summary>Who decides. Null is not allowed; the solo one is there from the start.</summary>
        public ICollectArbiter Arbiter { get; set; }

        /// <summary>The player confirmed something else to wear, or null for nothing. Previews never come here. For the other players.</summary>
        public event Action<CosmeticSlot, CosmeticDefinition> WornChanged;

        /// <summary>What was confirmed and saved. Null for nothing, and for an item this version does not know.</summary>
        public CosmeticDefinition Worn(CosmeticSlot slot)
        {
            CosmeticDefinition item = catalog.Find(store.Current.WornAt(slot));
            return item != null && item.Slot == slot && store.Current.Owns(item.Id) ? item : null;
        }

        /// <summary>What this orangutan could take right now. Null for nothing.</summary>
        public CosmeticPickup InReach(IOrangutan who)
        {
            IReadOnlyList<CosmeticPickup> placed = CosmeticPickup.Placed;
            for (int i = 0; i < placed.Count; i++)      // asked in every frame, so without an enumerator
            {
                CosmeticPickup pickup = placed[i];
                if (pickup.IsShown && pickup != asked && CollectRules.Check(who, pickup, config) == CollectVerdict.Granted)
                {
                    return pickup;
                }
            }
            return null;
        }

        /// <summary>The Interact key. False when there is nothing to take, so the key is free for something else.</summary>
        public bool TryCollect(OrangutanController who)
        {
            if (who != game.Ape)
            {
                return false;
            }
            CosmeticPickup pickup = InReach(who);
            if (pickup == null)
            {
                return false;
            }
            asked = pickup;
            askedAt = Time.unscaledTime;
            Arbiter.Ask(new CollectRequest(who, pickup.PlacementId), OnAnswer);
            return true;
        }

        /// <summary>Shows it on the orangutan without keeping it. Null shows it bare.</summary>
        public void Preview(CosmeticSlot slot, CosmeticDefinition item)
        {
            if (wearer != null)
            {
                wearer.Show(slot, item);
            }
        }

        /// <summary>Back to what was last confirmed.</summary>
        public void EndPreview()
        {
            foreach (CosmeticSlot slot in Slots)
            {
                Preview(slot, Worn(slot));
            }
        }

        /// <summary>Saves what is worn and shows it. Null takes it off. False when it could not be saved; what was confirmed before then stays.</summary>
        public bool Wear(CosmeticSlot slot, CosmeticDefinition item)
        {
            if (item != null && !store.Current.Owns(item.Id))
            {
                return false;
            }
            if (!store.Commit(profile => profile.Wear(slot, item != null ? item.Id : null)))
            {
                return false;
            }
            Preview(slot, item);
            if (item != null && dressed != null && dressed.TryGetComponent(out HatTip tip))
            {
                tip.Ask();
            }
            WornChanged?.Invoke(slot, item);
            return true;
        }

        /// <summary>The wardrobe has shown it.</summary>
        public void SeenNewest() => Newest = null;

        /// <summary>Reads the profile again and shows what is in it. For another profile, and for tests.</summary>
        public void Reload()
        {
            store = new ProfileStore(ProfileStore.Folder);
            store.Load();
            Newest = null;
            Refresh();
            EndPreview();
        }

        private static CosmeticSlot[] Slots { get; } = (CosmeticSlot[])Enum.GetValues(typeof(CosmeticSlot));

        private void Awake()
        {
            Arbiter = new SoloCollectArbiter(config);
            store = new ProfileStore(ProfileStore.Folder);
            store.Load();
        }

        private void Start()
        {
            Refresh();
            Dress();
        }

        private void Update()
        {
            if (game.Ape != dressed)        // in co-op the orangutan of this window arrives later
            {
                Dress();
            }
            if (asked != null && Time.unscaledTime - askedAt > config.AnswerTime)
            {
                asked = null;
            }
        }

        private void Dress()
        {
            dressed = game.Ape;
            wearer = dressed.GetComponent<CosmeticWearer>();
            EndPreview();
        }

        private void Refresh()
        {
            owned.Clear();
            foreach (CosmeticDefinition item in catalog.Items)
            {
                if (item != null && store.Current.Owns(item.Id))
                {
                    owned.Add(item);
                }
            }
            foreach (CosmeticPickup pickup in CosmeticPickup.Placed)
            {
                pickup.Show(pickup.Item != null && !store.Current.Owns(pickup.Item.Id));
            }
        }

        private void OnAnswer(CollectRequest request, CollectVerdict verdict)
        {
            asked = null;
            CosmeticPickup pickup = CosmeticPickup.Find(request.PlacementId);
            if (verdict == CollectVerdict.Granted && pickup != null)
            {
                Keep(pickup.Item);
            }
        }

        /// <summary>The item leaves its crate only once it is in the save. When that fails it stays, and the key can be pressed again.</summary>
        private void Keep(CosmeticDefinition item)
        {
            if (store.Current.Owns(item.Id))
            {
                Refresh();
                return;
            }
            if (!store.Commit(profile => profile.Add(item.Id)))
            {
                game.Toast(string.Format(notSavedText, item.DisplayName), ToastKind.Warning);
                return;
            }
            Newest = item;
            Refresh();
            game.Audio.Play(FoundSound, FoundVolume, 0f);
            if (game.Menus.IsOpen)
            {
                game.Toast(string.Format(foundText, item.DisplayName), ToastKind.Unlock);
                return;
            }
            game.Menus.ShowFound(item);
        }
    }
}
