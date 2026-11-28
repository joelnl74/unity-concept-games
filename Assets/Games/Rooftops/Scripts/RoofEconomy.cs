using System;
using System.Collections.Generic;
using UnityEngine;

namespace CleanTheFlue.Rooftops
{
    public enum RoofUpgrade { Brush = 0, Bristles, Rods, Sack, Merchant, Gauge, Boots, Machines, Chute }

    public class RoofUpgradeDef
    {
        public RoofUpgrade Id;
        public string Name, Blurb;
        public int[] Costs;       // cost of level 1, 2, ...
        public float[] Values;    // value at level 0, 1, 2, ...
        public Func<float, string> Format;
    }

    /// <summary>The nine upgrades of the rooftop game. Tune costs and values here.</summary>
    public class RoofUpgrades
    {
        public readonly RoofUpgradeDef[] Defs =
        {
            new RoofUpgradeDef { Id = RoofUpgrade.Brush, Name = "Wider brush head", Blurb = "Scrub a bigger patch per stroke",
                Costs = new[] { 20, 70, 200 }, Values = new[] { 0.2f, 0.28f, 0.38f, 0.5f }, Format = v => Mathf.RoundToInt(v * 100) + " cm" },
            new RoofUpgradeDef { Id = RoofUpgrade.Bristles, Name = "Stiffer bristles", Blurb = "Break caked soot and tar faster",
                Costs = new[] { 25, 90, 260 }, Values = new[] { 1f, 1.8f, 3f, 5f }, Format = v => "x" + v.ToString("0.#") },
            new RoofUpgradeDef { Id = RoofUpgrade.Rods, Name = "Extension rods", Blurb = "Reach deeper down the flue",
                Costs = new[] { 30, 110, 320, 900 }, Values = new[] { 2.4f, 3.6f, 5.2f, 7.4f, 10.5f }, Format = v => v.ToString("0.0") + " m" },
            new RoofUpgradeDef { Id = RoofUpgrade.Sack, Name = "Bigger soot sack", Blurb = "Carry more between trips to the hopper",
                Costs = new[] { 15, 60, 180, 520 }, Values = new[] { 30f, 80f, 200f, 500f, 1200f }, Format = v => Mathf.RoundToInt(v) + " soot" },
            new RoofUpgradeDef { Id = RoofUpgrade.Merchant, Name = "Soot merchant", Blurb = "Better price per unit of soot",
                Costs = new[] { 40, 150, 450 }, Values = new[] { 1f, 1.5f, 2.2f, 3.2f }, Format = v => "$" + v.ToString("0.##") + " each" },
            new RoofUpgradeDef { Id = RoofUpgrade.Gauge, Name = "Draught gauge", Blurb = "Ticks faster near buried finds",
                Costs = new[] { 50, 200 }, Values = new[] { 0f, 2.5f, 5f }, Format = v => v <= 0 ? "none" : v.ToString("0.#") + " m range" },
            new RoofUpgradeDef { Id = RoofUpgrade.Boots, Name = "Roofer's boots", Blurb = "Move and climb faster",
                Costs = new[] { 35, 140 }, Values = new[] { 1f, 1.2f, 1.4f }, Format = v => "x" + v.ToString("0.#") + " speed" },
            new RoofUpgradeDef { Id = RoofUpgrade.Machines, Name = "Rotary machines", Blurb = "Install on a chimney (E) to sweep for you",
                Costs = new[] { 180, 500, 1400 }, Values = new[] { 0f, 1f, 2f, 3f }, Format = v => Mathf.RoundToInt(v) + " machine" + (v == 1 ? "" : "s") },
            new RoofUpgradeDef { Id = RoofUpgrade.Chute, Name = "Soot line", Blurb = "Lay chutes and downpipes (B) so machines ship bags to the cart",
                Costs = new[] { 250, 650, 1600 }, Values = new[] { 0f, 1f, 2f, 3f },
                Format = v => v <= 0 ? "locked" : v < 2 ? "licence" : v < 3 ? "greased chutes" : "second cart" },
        };

        /// <summary>Buying level N of an upgrade can need levels of others.</summary>
        static readonly (RoofUpgrade id, int level, RoofUpgrade needs, int needLevel)[] Gates =
        {
            (RoofUpgrade.Machines, 1, RoofUpgrade.Bristles, 1),
            (RoofUpgrade.Machines, 1, RoofUpgrade.Merchant, 1),
            (RoofUpgrade.Machines, 2, RoofUpgrade.Rods, 2),
            (RoofUpgrade.Chute, 1, RoofUpgrade.Machines, 1),
            (RoofUpgrade.Chute, 3, RoofUpgrade.Machines, 2),
            (RoofUpgrade.Gauge, 2, RoofUpgrade.Rods, 2),
            (RoofUpgrade.Merchant, 3, RoofUpgrade.Sack, 2),
        };

        readonly int[] levels = new int[9];
        public event Action<RoofUpgrade> Bought;
        public int TotalBought { get; private set; }
        public int TotalLevels { get { int n = 0; foreach (var d in Defs) n += d.Costs.Length; return n; } }

        public RoofUpgradeDef Def(RoofUpgrade id) => Defs[(int)id];
        public int Level(RoofUpgrade id) => levels[(int)id];
        public int MaxLevel(RoofUpgrade id) => Def(id).Costs.Length;
        public bool IsMaxed(RoofUpgrade id) => Level(id) >= MaxLevel(id);
        public float Value(RoofUpgrade id) => Def(id).Values[Level(id)];
        public float NextValue(RoofUpgrade id) => IsMaxed(id) ? Value(id) : Def(id).Values[Level(id) + 1];
        public int NextCost(RoofUpgrade id) => IsMaxed(id) ? 0 : Def(id).Costs[Level(id)];

        public bool RequirementsMet(RoofUpgrade id, int level)
        {
            foreach (var g in Gates)
                if (g.id == id && g.level == level && Level(g.needs) < g.needLevel) return false;
            return true;
        }

        public bool IsLocked(RoofUpgrade id) => !IsMaxed(id) && !RequirementsMet(id, Level(id) + 1);

        public string MissingText(RoofUpgrade id)
        {
            int level = Level(id) + 1;
            var parts = new List<string>();
            foreach (var g in Gates)
                if (g.id == id && g.level == level && Level(g.needs) < g.needLevel) parts.Add(Def(g.needs).Name + " Lv " + g.needLevel);
            return parts.Count == 0 ? "" : "Needs " + string.Join(" and ", parts);
        }

        public bool TryBuy(RoofUpgrade id, RoofEconomy eco)
        {
            if (IsMaxed(id) || IsLocked(id)) return false;
            if (!eco.Spend(NextCost(id))) return false;
            levels[(int)id]++;
            TotalBought++;
            Bought?.Invoke(id);
            return true;
        }

        public void MaxAll()
        {
            for (int i = 0; i < levels.Length; i++)
                while (levels[i] < Defs[i].Costs.Length) { levels[i]++; TotalBought++; Bought?.Invoke((RoofUpgrade)i); }
        }
    }

    /// <summary>Coins and the soot sack carried on your back.</summary>
    public class RoofEconomy
    {
        readonly RoofUpgrades up;
        public RoofEconomy(RoofUpgrades up) { this.up = up; }

        public int Coins { get; private set; }
        public float Sack { get; private set; }
        public int TotalEarned { get; private set; }
        public float Spilled { get; private set; }
        public float Capacity => up.Value(RoofUpgrade.Sack);
        public float Price => up.Value(RoofUpgrade.Merchant);
        public bool SackFull => Sack >= Capacity - 0.001f;
        public int SackWorth => Mathf.RoundToInt(Sack * Price);
        public event Action BecameFull;

        public bool AddSoot(float units)
        {
            if (SackFull) { Spilled += units; return false; }
            Sack = Mathf.Min(Capacity, Sack + units);
            if (SackFull) BecameFull?.Invoke();
            return true;
        }

        /// <summary>Moves as much as fits into the sack; returns the amount taken.</summary>
        public float Take(float units)
        {
            float room = Mathf.Max(0f, Capacity - Sack);
            float taken = Mathf.Min(room, units);
            Sack += taken;
            if (taken > 0 && SackFull) BecameFull?.Invoke();
            return taken;
        }

        public void LoseSoot(float fraction) { Sack *= 1f - Mathf.Clamp01(fraction); }

        public int SellAll()
        {
            int coins = SackWorth;
            if (coins <= 0) return 0;
            Sack = 0;
            Coins += coins;
            TotalEarned += coins;
            return coins;
        }

        /// <summary>Sells soot that never went through the sack (machine bins via the chute).</summary>
        public int SellDirect(float units, float priceFactor)
        {
            int coins = Mathf.RoundToInt(units * Price * priceFactor);
            Coins += coins;
            TotalEarned += coins;
            return coins;
        }

        public bool Spend(int amount)
        {
            if (Coins < amount) return false;
            Coins -= amount;
            return true;
        }

        public void Grant(int amount) { Coins += amount; TotalEarned += amount; }
    }
}
