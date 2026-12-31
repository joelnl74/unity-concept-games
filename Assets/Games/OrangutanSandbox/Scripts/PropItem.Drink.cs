namespace OrangutanSandbox
{
    /// <summary>A prop that can be drunk. Where it belongs there is always a full one: back at home it is a new can.</summary>
    public partial class PropItem
    {
        /// <summary>Null for everything that is not for drinking.</summary>
        public DrinkCan Drink { get; private set; }

        private void FindDrink()
        {
            Drink = GetComponentInChildren<DrinkCan>();
            if (Drink != null)
            {
                Drink.LookChanged += OnDrinkLooksDifferent;
            }
        }

        private void OnDrinkLooksDifferent()
        {
            look = Drink.Look;
            if (Held && transform.parent != homeParent)     // not while somebody puts it back into its place
            {
                transform.localPosition = -transform.InverseTransformPoint(RendererCentre());     // the middle of the smaller can in the same hand
            }
        }
    }
}
