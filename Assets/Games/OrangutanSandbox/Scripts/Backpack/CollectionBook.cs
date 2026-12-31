using System.Collections.Generic;
using System.Globalization;

namespace OrangutanSandbox
{
    /// <summary>
    /// Counts what the player at this machine has found, owns, built and achieved. It keeps no numbers of its own: everything is
    /// read from the save, the catalogs and the places in the town. A group with nothing in this scene is left out.
    /// </summary>
    public static class CollectionBook
    {
        public const string Hidden = "Hidden", Clothes = "Clothes", Home = "Home", Lost = "Lost", Stunts = "Stunts";

        private const string Unknown = "?", StillHidden = "Still hidden somewhere in town.";
        private const string FoundNote = "Found", NotFoundNote = "Not found yet", YoursNote = "Yours", NotYoursNote = "Not yours yet";
        private const string BuiltNote = "Built", BuiltText = "It stands at your treehouse.", BuildHere = "Build it at the board of your treehouse.";
        private const string HoldsTitle = "Most holds", TimeTitle = "Fastest stunt", BestNote = "Your best", NoBestNote = "Not done yet", NoFigure = "\u2013";
        private const string HoldsText = "The most holds between leaping from the cart and landing in it again.";
        private const string TimeText = "The shortest time from the leap to landing in the cart again.";
        private const string HowTo = "Leap from the rolling cart, swing over the roofs and land back in the cart.";

        public static List<CollectionGroup> Read(SandboxGame game)
        {
            List<CollectionGroup> groups = new List<CollectionGroup>();
            HashSet<CosmeticDefinition> hidden = new HashSet<CosmeticDefinition>();
            foreach (CosmeticPickup place in CosmeticPickup.Placed)
            {
                hidden.Add(place.Item);
            }
            Add(groups, Hidden, ReadClothes(game, hidden, true));
            Add(groups, Clothes, ReadClothes(game, hidden, false));
            if (game.Home != null)
            {
                Add(groups, Home, ReadHome(game));
            }
            if (game.LostAndFound != null)
            {
                Add(groups, Lost, ReadLost(game.LostAndFound));
            }
            groups.Add(ReadStunts());
            return groups;
        }

        private static void Add(List<CollectionGroup> groups, string title, List<CollectionThing> things)
        {
            if (things.Count > 0)
            {
                groups.Add(new CollectionGroup(title, things));
            }
        }

        /// <summary>In the order of the catalog. Where something hidden lies stays a secret; what a shop sells or a job earns does not.</summary>
        private static List<CollectionThing> ReadClothes(SandboxGame game, HashSet<CosmeticDefinition> hidden, bool onlyHidden)
        {
            List<CollectionThing> things = new List<CollectionThing>();
            foreach (CosmeticDefinition item in game.Cosmetics.Catalog.Items)
            {
                if (item == null || onlyHidden && !hidden.Contains(item))
                {
                    continue;
                }
                bool isOwned = game.Cosmetics.Owns(item), isSecret = !isOwned && hidden.Contains(item);
                string note = onlyHidden ? isOwned ? FoundNote : NotFoundNote : isOwned ? YoursNote : NotYoursNote;
                things.Add(new CollectionThing(isSecret ? Unknown : item.DisplayName, note, isSecret ? StillHidden : item.SourceText, item.Icon, isOwned));
            }
            return things;
        }

        /// <summary>The own treehouse, also while visiting somebody else's.</summary>
        private static List<CollectionThing> ReadHome(SandboxGame game)
        {
            List<CollectionThing> things = new List<CollectionThing>();
            foreach (HomeUpgrade upgrade in game.Home.Catalog.Upgrades)
            {
                bool isBuilt = game.Home.Keeper.Save.Has(upgrade.Id);
                string note = isBuilt ? BuiltNote : upgrade.Price == 1 ? "1 coin" : upgrade.Price + " coins";
                things.Add(new CollectionThing(upgrade.DisplayName, note, isBuilt ? BuiltText : BuildHere, upgrade.Icon, isBuilt));
            }
            return things;
        }

        /// <summary>The lost objects of the town, in the order of the scene. What is not found keeps its name for itself too.</summary>
        private static List<CollectionThing> ReadLost(LostAndFound lost)
        {
            List<CollectionThing> things = new List<CollectionThing>();
            foreach (LostThing place in lost.Things)
            {
                FindDefinition find = place.Find;
                bool isFound = lost.HasFound(find);
                things.Add(new CollectionThing(isFound ? find.DisplayName : Unknown, isFound ? FoundNote : NotFoundNote, isFound ? find.Description : StillHidden, find.Icon, isFound));
            }
            return things;
        }

        private static CollectionGroup ReadStunts()
        {
            bool isDone = StuntBests.Any;
            string holds = isDone ? StuntBests.Holds.ToString() : NoFigure;
            string time = isDone ? StuntBests.Seconds.ToString("0.0", CultureInfo.InvariantCulture) + " s" : NoFigure;
            string note = isDone ? BestNote : NoBestNote;
            List<CollectionThing> things = new List<CollectionThing>
            {
                new CollectionThing(HoldsTitle, note, isDone ? HoldsText : HowTo, null, isDone, holds),
                new CollectionThing(TimeTitle, note, isDone ? TimeText : HowTo, null, isDone, time)
            };
            return new CollectionGroup(Stunts, things, time);
        }
    }
}
