namespace OrangutanSandbox
{
    /// <summary>What the traverse button does right now besides going for a hold, the cart, or jumping.</summary>
    public enum TraverseOffer
    {
        None,
        /// <summary>Take hold of a wall or trunk.</summary>
        Climb,
        /// <summary>Over something low, on the run.</summary>
        Vault,
        /// <summary>Over the lip it hangs from.</summary>
        ClimbUp,
    }
}
