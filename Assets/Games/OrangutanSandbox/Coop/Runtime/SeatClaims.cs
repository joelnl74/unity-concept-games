namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// The rules for the two seats. The host's copy is the truth; the guest runs the same rules on its copy to go ahead without
    /// waiting, and takes over the host's answer. Whoever drove last moves the cart, also while it rolls on by itself.
    /// </summary>
    public sealed class SeatClaims
    {
        public const byte Nobody = 0, Host = 1, Guest = 2;

        public SeatState Now = new SeatState { Owner = Host };

        public CartSeat SeatOf(byte player) => Now.Driver == player ? CartSeat.Driver : Now.Passenger == player ? CartSeat.Passenger : CartSeat.None;

        /// <summary>The seat this player gets: the wheel when it is wanted and free, else the other one. Asking again changes nothing.</summary>
        public CartSeat Sit(byte player, bool wantsWheel)
        {
            var has = SeatOf(player);
            if (has != CartSeat.None)
            {
                return has;
            }
            bool isWheel = Now.Driver == Nobody && (wantsWheel || Now.Passenger != Nobody);
            if (!isWheel)
            {
                Now.Passenger = player;
                return CartSeat.Passenger;
            }
            Now.Driver = player;
            Take(player);
            return CartSeat.Driver;
        }

        public void Leave(byte player)
        {
            if (Now.Driver == player)
            {
                Now.Driver = Nobody;
            }
            if (Now.Passenger == player)
            {
                Now.Passenger = Nobody;
            }
        }

        /// <summary>This player's window moves the cart from now on.</summary>
        public void Take(byte player)
        {
            if (Now.Owner == player)
            {
                return;
            }
            Now.Owner = player;
            Now.Turn++;
        }
    }
}
