using System.Collections.Generic;

namespace OrangutanSandbox.Coop
{
    /// <summary>Who has which hold, for holds with room for one. First come, first served; the host's copy is the truth.</summary>
    public sealed class HoldClaims
    {
        private readonly Dictionary<int, byte> holders = new Dictionary<int, byte>();

        public byte HolderOf(int hold) => holders.TryGetValue(hold, out byte who) ? who : SeatClaims.Nobody;

        /// <summary>True when it is this player's now, also when it was already.</summary>
        public bool Claim(int hold, byte player)
        {
            byte who = HolderOf(hold);
            if (who != SeatClaims.Nobody && who != player)
            {
                return false;
            }
            holders[hold] = player;
            return true;
        }

        public void Release(int hold, byte player)
        {
            if (HolderOf(hold) == player)
            {
                holders.Remove(hold);
            }
        }
    }
}
