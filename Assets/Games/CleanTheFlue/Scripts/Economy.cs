using System;
using UnityEngine;

namespace CleanTheFlue
{
    public enum UpgradeId { Brush = 0, Bristles = 1, Sack = 2, Merchant = 3, Rotary = 4 }

    public class UpgradeDef
    {
        public UpgradeId Id;
        public string Name;
        public string Blurb;
        public int[] Costs;      // cost of level 1, 2, 3 ...
        public float[] Values;   // value at level 0, 1, 2, 3 ...
        public Func<float, string> Format;
    }

    /// <summary>The five upgrades in the playtest. Tune costs and values here.</summary>
    public class Upgrades
    {
        public readonly UpgradeDef[] Defs =
        {
            new UpgradeDef
            {
                Id = UpgradeId.Brush, Name = "Wider brush head", Blurb = "Scrub a bigger patch",
                Costs = new[] { 15, 45, 120 }, Values = new[] { 0.22f, 0.32f, 0.44f, 0.6f },
                Format = v => Mathf.RoundToInt(v * 100) + " cm"
            },
            new UpgradeDef
            {
                Id = UpgradeId.Bristles, Name = "Stiffer bristles", Blurb = "Break caked soot and tar faster",
                Costs = new[] { 20, 60, 160 }, Values = new[] { 1f, 1.8f, 3.2f, 5.5f },
                Format = v => "x" + v.ToString("0.#")
            },
            new UpgradeDef
            {
                Id = UpgradeId.Sack, Name = "Bigger soot sack", Blurb = "Carry more before you must sell",
                Costs = new[] { 10, 40, 110 }, Values = new[] { 40f, 100f, 240f, 600f },
                Format = v => Mathf.RoundToInt(v) + " soot"
            },
            new UpgradeDef
            {
                Id = UpgradeId.Merchant, Name = "Soot merchant", Blurb = "Gardeners pay more per sack",
                Costs = new[] { 25, 80, 210 }, Values = new[] { 1f, 1.5f, 2.25f, 3.5f },
                Format = v => "$" + v.ToString("0.##") + " each"
            },
            new UpgradeDef
            {
                Id = UpgradeId.Rotary, Name = "Rotary power brush", Blurb = "A machine that sweeps for you",
                Costs = new[] { 90, 220, 480 }, Values = new[] { 0f, 1.2f, 2.2f, 4f },
                Format = v => v <= 0 ? "off" : "power " + v.ToString("0.#")
            },
        };

        readonly int[] levels = new int[5];
        public event Action<UpgradeId> Bought;
        public int TotalBought { get; private set; }

        /// <summary>Debug helper: set every upgrade to its max level.</summary>
        public void MaxAll()
        {
            for (int i = 0; i < levels.Length; i++)
            {
                while (levels[i] < Defs[i].Costs.Length)
                {
                    levels[i]++;
                    TotalBought++;
                    Bought?.Invoke((UpgradeId)i);
                }
            }
        }

        public UpgradeDef Def(UpgradeId id) => Defs[(int)id];
        public int Level(UpgradeId id) => levels[(int)id];
        public int MaxLevel(UpgradeId id) => Def(id).Costs.Length;
        public bool IsMaxed(UpgradeId id) => Level(id) >= MaxLevel(id);
        public float Value(UpgradeId id) => Def(id).Values[Level(id)];
        public float NextValue(UpgradeId id) => IsMaxed(id) ? Value(id) : Def(id).Values[Level(id) + 1];
        public int NextCost(UpgradeId id) => IsMaxed(id) ? 0 : Def(id).Costs[Level(id)];

        /// <summary>Talent-tree gates: buying level N of an upgrade can require levels of others.</summary>
        static readonly (UpgradeId id, int level, UpgradeId needs, int needLevel)[] Gates =
        {
            (UpgradeId.Brush, 3, UpgradeId.Bristles, 2),
            (UpgradeId.Merchant, 3, UpgradeId.Sack, 2),
            (UpgradeId.Rotary, 1, UpgradeId.Bristles, 1),
            (UpgradeId.Rotary, 1, UpgradeId.Merchant, 1),
            (UpgradeId.Rotary, 2, UpgradeId.Brush, 2),
            (UpgradeId.Rotary, 3, UpgradeId.Bristles, 3),
        };

        /// <summary>Requirements for buying the given level (1-based) of an upgrade.</summary>
        public System.Collections.Generic.List<(UpgradeId id, int level)> RequirementsFor(UpgradeId id, int level)
        {
            var list = new System.Collections.Generic.List<(UpgradeId, int)>();
            foreach (var g in Gates)
                if (g.id == id && g.level == level) list.Add((g.needs, g.needLevel));
            return list;
        }

        public bool RequirementsMet(UpgradeId id, int level)
        {
            foreach (var r in RequirementsFor(id, level))
                if (Level(r.id) < r.level) return false;
            return true;
        }

        /// <summary>True when the next level is gated behind another upgrade.</summary>
        public bool IsLocked(UpgradeId id) => !IsMaxed(id) && !RequirementsMet(id, Level(id) + 1);

        public string MissingText(UpgradeId id, int level)
        {
            var parts = new System.Collections.Generic.List<string>();
            foreach (var r in RequirementsFor(id, level))
                if (Level(r.id) < r.level) parts.Add(Def(r.id).Name + " Lv " + r.level);
            return parts.Count == 0 ? "" : "Needs " + string.Join(" and ", parts);
        }

        public bool TryBuy(UpgradeId id, Economy economy)
        {
            if (IsMaxed(id)) return false;
            if (IsLocked(id)) return false;
            if (!economy.Spend(NextCost(id))) return false;
            levels[(int)id]++;
            TotalBought++;
            Bought?.Invoke(id);
            return true;
        }
    }

    /// <summary>Coins and the soot sack.</summary>
    public class Economy
    {
        readonly Upgrades upgrades;
        public Economy(Upgrades upgrades) { this.upgrades = upgrades; }

        public int Coins { get; private set; }
        public float SackAmount { get; private set; }
        public int TotalEarned { get; private set; }
        public float SpilledSoot { get; private set; }

        public float Capacity => upgrades.Value(UpgradeId.Sack);
        public float Price => upgrades.Value(UpgradeId.Merchant);
        public bool SackFull => SackAmount >= Capacity - 0.001f;
        public int SackWorth => Mathf.RoundToInt(SackAmount * Price);

        public event Action Changed;
        public event Action<int> Sold;
        public event Action BecameFull;

        /// <summary>Adds soot to the sack. Returns false (and spills it) if the sack is full.</summary>
        public bool AddSoot(float units)
        {
            if (SackFull)
            {
                SpilledSoot += units;
                return false;
            }
            SackAmount = Mathf.Min(Capacity, SackAmount + units);
            if (SackFull) BecameFull?.Invoke();
            Changed?.Invoke();
            return true;
        }

        public int SellAll()
        {
            int coins = SackWorth;
            if (coins <= 0) return 0;
            SackAmount = 0;
            Coins += coins;
            TotalEarned += coins;
            Sold?.Invoke(coins);
            Changed?.Invoke();
            return coins;
        }

        public bool Spend(int amount)
        {
            if (Coins < amount) return false;
            Coins -= amount;
            Changed?.Invoke();
            return true;
        }

        public void Grant(int amount)
        {
            Coins += amount;
            TotalEarned += amount;
            Changed?.Invoke();
        }
    }
}
