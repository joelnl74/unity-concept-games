using System;

namespace OrangutanSandbox
{
    /// <summary>
    /// Changes the home in the save of the player at this machine, one step at a time: either it is on the disk and everything
    /// about it is true, or nothing has changed. Knows nothing about the scene.
    /// </summary>
    public sealed class HomeKeeper
    {
        private readonly HomeCatalog catalog;
        private readonly Func<ProfileStore> store;      // asked each time, because another profile brings another store
        private readonly Predicate<string> isGear;

        public HomeKeeper(HomeCatalog catalog, Func<ProfileStore> store)
        {
            this.catalog = catalog;
            this.store = store;
            isGear = id => catalog.FindGear(id) != null;
        }

        public HomeSave Save => store().Current.home;
        public int Coins => store().Current.coins;

        /// <summary>Pays and builds in one step.</summary>
        public HomeResult Buy(HomeUpgrade upgrade)
        {
            if (Save.Has(upgrade.Id))
            {
                return HomeResult.Already;
            }
            if (Coins < upgrade.Price)
            {
                return HomeResult.TooFewCoins;
            }
            return Commit(profile =>
            {
                profile.AddCoins(-upgrade.Price);
                profile.home.Add(upgrade.Id);
            });
        }

        public HomeResult Choose(HomeSpot spot, HomeVariant variant)
        {
            if (VariantOf(Save, spot) == variant)
            {
                return HomeResult.Already;
            }
            return Commit(profile => HomeSave.Put(profile.home.variants, spot.Id, variant.Id, id => spot.IndexOf(id) >= 0));
        }

        /// <summary>Null takes down what hangs there.</summary>
        public HomeResult Hang(string hook, HomeGear gear)
        {
            if (GearOn(Save, hook) == gear)
            {
                return HomeResult.Already;
            }
            return Commit(profile => HomeSave.Put(profile.home.stored, hook, gear != null ? gear.Id : null, isGear));
        }

        /// <summary>The first one until something was chosen, and for a choice this version does not know.</summary>
        public static HomeVariant VariantOf(HomeSave save, HomeSpot spot)
        {
            int index = spot.IndexOf(HomeSave.At(save.variants, spot.Id, id => spot.IndexOf(id) >= 0));
            return spot.Variants[Math.Max(0, index)];
        }

        /// <summary>Null for an empty hook.</summary>
        public HomeGear GearOn(HomeSave save, string hook) => catalog.FindGear(HomeSave.At(save.stored, hook, isGear));

        private HomeResult Commit(Action<PlayerProfile> change) => store().Commit(change) ? HomeResult.Done : HomeResult.NotSaved;
    }
}
