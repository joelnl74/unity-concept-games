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
        private string foundLine = "{0} found. It is in your backpack.";

        [SerializeField, Tooltip("Shown when an objective gives something without the panel. {0} is its name.")]
        private string earnedLine = "{0} earned! It is in your backpack.";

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
        /// <summary>The last thing found since the game started. The backpack opens with it, once.</summary>
        public CosmeticDefinition Newest { get; private set; }
        /// <summary>Who decides. Null is not allowed; the solo one is there from the start.</summary>
        public ICollectArbiter Arbiter { get; set; }

        /// <summary>The player confirmed something else to wear, or null for nothing. Previews never come here. For the other players.</summary>
        public event Action<CosmeticSlot, CosmeticDefinition> WornChanged;

        /// <summary>What was confirmed and saved, or what everybody wears from the start. Null for nothing, and for an item this version does not know.</summary>
        public CosmeticDefinition Worn(CosmeticSlot slot)
        {
            string saved = store.Current.WornAt(slot);
            if (saved == null)
            {
                return catalog.StarterAt(slot);
            }
            CosmeticDefinition item = catalog.Find(saved);
            return Owns(item) && item.Slot == slot ? item : null;
        }

        /// <summary>Found, earned, or there from the start.</summary>
        public bool Owns(CosmeticDefinition item) => item != null && (catalog.IsStarter(item) || store.Current.Owns(item.Id));

        /// <summary>
        /// Something was earned. It is saved at once and only once, however often this is called. With the panel the player can
        /// put it on right away; without it only a line appears, for moments that must not be interrupted. False when it could
        /// not be saved.
        /// </summary>
        public bool Earn(CosmeticDefinition item, bool showsPanel)
        {
            Keep(item, showsPanel, earnedLine);
            return Owns(item);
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
                wearer.IsTryingOn = true;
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
            if (wearer != null)
            {
                wearer.IsTryingOn = false;
            }
        }

        /// <summary>Saves what is worn and shows it. Null takes it off. False when it could not be saved; what was confirmed before then stays.</summary>
        public bool Wear(CosmeticSlot slot, CosmeticDefinition item)
        {
            if (item != null && !Owns(item))
            {
                return false;
            }
            string bare = catalog.StarterAt(slot) != null ? PlayerProfile.Nothing : null;
            if (!store.Commit(profile => profile.Wear(slot, item != null ? item.Id : bare)))
            {
                return false;
            }
            if (wearer != null)
            {
                wearer.Show(slot, item);
            }
            if (item != null && item.CanBeTipped && dressed != null && dressed.TryGetComponent(out HatTip tip))
            {
                tip.Ask();
            }
            WornChanged?.Invoke(slot, item);
            return true;
        }

        /// <summary>Pays for it and keeps it, in one step. False when that could not be saved or paid; nothing has changed then.</summary>
        public bool Buy(CosmeticDefinition item, int price)
        {
            if (item == null || Owns(item) || store.Current.coins < price || !store.Commit(profile =>
            {
                profile.AddCoins(-price);
                profile.Add(item.Id);
            }))
            {
                return false;
            }
            Refresh();
            return true;
        }

        /// <summary>Gives it away for coins, in one step. What was worn comes off. False when nothing has changed.</summary>
        public bool Sell(CosmeticDefinition item, int price)
        {
            if (item == null || !store.Current.Owns(item.Id))
            {
                return false;
            }
            bool wasWorn = Worn(item.Slot) == item;
            string bare = catalog.StarterAt(item.Slot) != null ? PlayerProfile.Nothing : null;
            if (!store.Commit(profile =>
            {
                profile.AddCoins(price);
                profile.Remove(item.Id);
                if (wasWorn)
                {
                    profile.Wear(item.Slot, bare);
                }
            }))
            {
                return false;
            }
            Refresh();
            EndPreview();
            if (wasWorn)
            {
                WornChanged?.Invoke(item.Slot, null);
            }
            return true;
        }

        /// <summary>The backpack has shown it.</summary>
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

        /// <summary>The town closes: what was found or bought last has to be on the disk.</summary>
        private void OnDisable() => store.Flush();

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
                if (Owns(item))
                {
                    owned.Add(item);
                }
            }
            foreach (CosmeticPickup pickup in CosmeticPickup.Placed)
            {
                pickup.Show(pickup.Item != null && !Owns(pickup.Item));
            }
        }

        private void OnAnswer(CollectRequest request, CollectVerdict verdict)
        {
            asked = null;
            CosmeticPickup pickup = CosmeticPickup.Find(request.PlacementId);
            if (verdict == CollectVerdict.Granted && pickup != null)
            {
                Keep(pickup.Item, true, foundLine);
            }
        }

        /// <summary>An item leaves its place only once it is in the save. When that fails it stays, and the key can be pressed again.</summary>
        private void Keep(CosmeticDefinition item, bool showsPanel, string line)
        {
            if (Owns(item))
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
            if (!showsPanel || game.Menus.IsOpen)
            {
                game.Toast(string.Format(line, item.DisplayName), ToastKind.Unlock);
                return;
            }
            game.Menus.ShowFound(item);
        }
    }
}
