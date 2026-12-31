using System;
using System.Collections.Generic;

namespace OrangutanSandbox
{
    /// <summary>
    /// What one player owns and wears, as it is saved. IDs this version does not know stay in it, so an older version of the
    /// game takes nothing away. The fields are public and in lower case because they are the names in the file.
    /// </summary>
    [Serializable]
    public sealed class PlayerProfile
    {
        public const int CurrentVersion = 2;
        public const int MostCoins = 999999;
        /// <summary>Saved for a place where the player took off what everybody wears from the start.</summary>
        public const string Nothing = "none";

        /// <summary>0 in a file from before there were versions.</summary>
        public int version;
        public List<string> owned = new List<string>();
        public List<EquippedItem> equipped = new List<EquippedItem>();

        /// <summary>Since version 2. 0 in an older file.</summary>
        public int coins;

        public static PlayerProfile CreateNew() => new PlayerProfile { version = CurrentVersion };

        public bool Owns(string id) => owned.Contains(id);

        /// <summary>False when it was in there already.</summary>
        public bool Add(string id)
        {
            if (string.IsNullOrEmpty(id) || owned.Contains(id))
            {
                return false;
            }
            owned.Add(id);
            return true;
        }

        /// <summary>It was sold. What is worn is taken off.</summary>
        public void Remove(string id)
        {
            owned.Remove(id);
            equipped.RemoveAll(entry => entry.item == id);
        }

        /// <summary>Never less than nothing, and never so many that the number turns over.</summary>
        public void AddCoins(int amount) => coins = (int)Math.Min(MostCoins, Math.Max(0L, (long)coins + amount));

        /// <summary>The ID worn there. Null when nothing was ever chosen, <see cref="Nothing"/> when the place was left bare on purpose.</summary>
        public string WornAt(CosmeticSlot slot)
        {
            string name = slot.ToString();
            foreach (EquippedItem entry in equipped)
            {
                if (entry.slot == name)
                {
                    return entry.item;
                }
            }
            return null;
        }

        /// <summary>Null forgets what was chosen there.</summary>
        public void Wear(CosmeticSlot slot, string id)
        {
            string name = slot.ToString();
            equipped.RemoveAll(entry => entry.slot == name);
            if (!string.IsNullOrEmpty(id))
            {
                equipped.Add(new EquippedItem { slot = name, item = id });
            }
        }

        public PlayerProfile Copy()
        {
            PlayerProfile copy = new PlayerProfile { version = version, coins = coins, owned = new List<string>(owned) };
            foreach (EquippedItem entry in equipped)
            {
                copy.equipped.Add(new EquippedItem { slot = entry.slot, item = entry.item });
            }
            return copy;
        }

        /// <summary>Brings what was read from a file to the current version: a missing list is empty, a missing place wears nothing, and nothing is in there twice.</summary>
        public void Migrate()
        {
            owned = owned ?? new List<string>();
            equipped = equipped ?? new List<EquippedItem>();
            HashSet<string> seen = new HashSet<string>();
            owned.RemoveAll(id => string.IsNullOrEmpty(id) || !seen.Add(id));
            seen.Clear();
            equipped.RemoveAll(entry => entry == null || string.IsNullOrEmpty(entry.slot) || string.IsNullOrEmpty(entry.item) || !seen.Add(entry.slot));
            coins = Math.Min(MostCoins, Math.Max(0, coins));
            version = CurrentVersion;
        }
    }
}
