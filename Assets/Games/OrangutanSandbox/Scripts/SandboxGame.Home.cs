namespace OrangutanSandbox
{
    /// <summary>The treehouse as a home.</summary>
    public partial class SandboxGame
    {
        /// <summary>Null in a scene without one, and without coins to pay for it.</summary>
        public TreehouseHome Home => HasShops ? TreehouseHome.Placed : null;
        /// <summary>The page of the home is open. It is a menu of its own, beside those of SandboxMenus.</summary>
        public bool IsHomeOpen => Home != null && Home.Page.IsOpen;

        /// <summary>For the prompt.</summary>
        public HomeOffer HomeOffer => Home != null ? Home.OfferTo(ape) : default;

        /// <summary>The Interact key, after things to wear and shops.</summary>
        private bool TryHome(OrangutanController who) => who == ape && Home != null && Home.TryUse(who);
    }
}
