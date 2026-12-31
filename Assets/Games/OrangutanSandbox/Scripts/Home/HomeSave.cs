using System;
using System.Collections.Generic;

namespace OrangutanSandbox
{
    /// <summary>
    /// The part of a save that is about the treehouse: what was built, how each spot looks and what hangs on the rack. In a shared
    /// town the window of the guest gets one of these from the host and only shows it.
    /// IDs this version does not know stay in it. So a place can have a line this version understands and others it does not: the
    /// last one it understands counts, and only that one is ever replaced.
    /// </summary>
    [Serializable]
    public sealed class HomeSave
    {
        public List<string> upgrades = new List<string>();
        /// <summary>Spot and the variant chosen there.</summary>
        public List<PlacedItem> variants = new List<PlacedItem>();
        /// <summary>Hook and the equipment on it.</summary>
        public List<PlacedItem> stored = new List<PlacedItem>();

        public bool Has(string upgrade) => upgrades.Contains(upgrade);

        /// <summary>False when it was in there already.</summary>
        public bool Add(string upgrade)
        {
            if (string.IsNullOrEmpty(upgrade) || upgrades.Contains(upgrade))
            {
                return false;
            }
            upgrades.Add(upgrade);
            return true;
        }

        /// <summary>What is in that place. Null for nothing, and for something this version does not know.</summary>
        public static string At(List<PlacedItem> list, string place, Predicate<string> isKnown)
        {
            PlacedItem found = list.FindLast(line => line.place == place && isKnown(line.item));
            return found?.item;
        }

        /// <summary>Null empties the place.</summary>
        public static void Put(List<PlacedItem> list, string place, string item, Predicate<string> isKnown)
        {
            list.RemoveAll(line => line.place == place && isKnown(line.item));
            if (!string.IsNullOrEmpty(item))
            {
                list.Add(new PlacedItem(place, item));
            }
        }

        public HomeSave Copy()
        {
            return new HomeSave { upgrades = new List<string>(upgrades), variants = CopyOf(variants), stored = CopyOf(stored) };
        }

        /// <summary>After reading a file: a missing list is empty, and lines without an ID or twice the same are gone.</summary>
        public void Tidy()
        {
            upgrades = upgrades ?? new List<string>();
            HashSet<string> seen = new HashSet<string>();
            upgrades.RemoveAll(id => string.IsNullOrEmpty(id) || !seen.Add(id));
            variants = Tidied(variants);
            stored = Tidied(stored);
        }

        private static List<PlacedItem> CopyOf(List<PlacedItem> list) => list.ConvertAll(line => new PlacedItem(line.place, line.item));

        private static List<PlacedItem> Tidied(List<PlacedItem> list)
        {
            if (list == null)
            {
                return new List<PlacedItem>();
            }
            HashSet<(string, string)> seen = new HashSet<(string, string)>();
            list.RemoveAll(line => line == null || string.IsNullOrEmpty(line.place) || string.IsNullOrEmpty(line.item) || !seen.Add((line.place, line.item)));
            return list;
        }
    }
}
