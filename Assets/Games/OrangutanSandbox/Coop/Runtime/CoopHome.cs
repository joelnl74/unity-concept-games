using System.Collections.Generic;
using Unity.Netcode;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Both players see the treehouse of the host. It is told by IDs, all of it to whoever comes in later and after that only what
    /// changed; what the host merely tries out is never told. The guest shows it and saves nothing of it. Moving parts such as the
    /// lift need no word: they go by the world clock.
    /// </summary>
    public sealed class CoopHome : NetworkBehaviour
    {
        private readonly List<HomeLine> now = new List<HomeLine>();
        private NetworkList<HomeLine> lines;
        private TreehouseHome home;
        private bool isStale;

        /// <summary>The home of the host as both windows know it.</summary>
        public HomeSave Told
        {
            get
            {
                now.Clear();
                foreach (HomeLine line in lines)
                {
                    now.Add(line);
                }
                return Read(now);
            }
        }

        private void Awake() => lines = new NetworkList<HomeLine>();

        public override void OnNetworkSpawn()
        {
            isStale = true;
            lines.OnListChanged += OnTold;
        }

        public override void OnNetworkDespawn()
        {
            lines.OnListChanged -= OnTold;
            Leave();
        }

        private void Update()
        {
            if (!IsSpawned)
            {
                return;
            }
            if (home != TreehouseHome.Placed)
            {
                Leave();
                home = TreehouseHome.Placed;
                isStale = true;
                if (home != null && IsServer)
                {
                    home.Changed += OnChanged;
                }
            }
            if (!isStale || home == null)
            {
                return;
            }
            isStale = false;
            if (IsServer)
            {
                Tell();
            }
            else
            {
                home.ShowHost(Told);
            }
        }

        private void OnChanged() => isStale = true;

        // several lines can change in one go; they are shown together in the next Update
        private void OnTold(NetworkListEvent<HomeLine> change) => isStale = true;

        private void Leave()
        {
            if (home == null)
            {
                return;
            }
            home.Changed -= OnChanged;
            if (!IsServer)
            {
                home.ShowOwn();
            }
            home = null;
        }

        /// <summary>Host: only lines that are different are sent.</summary>
        private void Tell()
        {
            Write(home, now);
            for (int i = 0; i < now.Count; i++)
            {
                if (i >= lines.Count)
                {
                    lines.Add(now[i]);
                }
                else if (!lines[i].Equals(now[i]))
                {
                    lines[i] = now[i];
                }
            }
            while (lines.Count > now.Count)
            {
                lines.RemoveAt(lines.Count - 1);
            }
        }

        /// <summary>What this version understands of the save. The rest is of no use to the other window, which has the same version.</summary>
        public static void Write(TreehouseHome home, List<HomeLine> into)
        {
            into.Clear();
            HomeSave save = home.Shown;
            foreach (HomeUpgradePlace place in home.Upgrades)
            {
                if (save.Has(place.Upgrade.Id))
                {
                    into.Add(new HomeLine { Item = place.Upgrade.Id });
                }
            }
            foreach (HomeSpotPlace place in home.Spots)
            {
                into.Add(new HomeLine { Place = place.Spot.Id, Item = HomeKeeper.VariantOf(save, place.Spot).Id });
            }
            foreach (HomeHook hook in home.Hooks)
            {
                HomeGear gear = home.Keeper.GearOn(save, hook.Id);
                if (gear != null)
                {
                    into.Add(new HomeLine { Place = hook.Id, Item = gear.Id, IsStored = true });
                }
            }
        }

        /// <summary>The home as the guest shows it.</summary>
        public static HomeSave Read(List<HomeLine> lines)
        {
            HomeSave save = new HomeSave();
            foreach (HomeLine line in lines)
            {
                if (line.Place.IsEmpty)
                {
                    save.Add(line.Item.ToString());
                }
                else
                {
                    (line.IsStored ? save.stored : save.variants).Add(new PlacedItem(line.Place.ToString(), line.Item.ToString()));
                }
            }
            return save;
        }
    }
}
