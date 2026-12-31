using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The two seats. Alone there is only the driver's. In a shared town OtherSeat says where the other player sits, and the orangutan
    /// of this window takes the seat that is left: the wheel when it is free, otherwise beside the driver. Nothing here knows about a network.
    /// </summary>
    public partial class GolfCart
    {
        private const float LandingPush = 700f;         // N s

        [Tooltip("Beside the driver, for the second player.")]
        [SerializeField] private Transform passengerSeat;

        /// <summary>Where the orangutan of this window sits.</summary>
        public CartSeat OwnSeat { get; private set; }
        /// <summary>Where the other player sits. Always None when playing alone.</summary>
        public CartSeat OtherSeat { get; set; }
        /// <summary>The seat of the orangutan of this window: the one it is in, or else the one it would get.</summary>
        public Vector3 SeatPosition => SeatAt(OwnSeat != CartSeat.None ? OwnSeat : FreeSeat).position;
        public CartSeat FreeSeat => OtherSeat == CartSeat.Driver ? CartSeat.Passenger : CartSeat.Driver;

        /// <summary>The orangutan of this window got in (true) or out. The second value: it leapt, and the cart may roll on by itself.</summary>
        public event Action<bool, bool> OwnSeatChanged;
        /// <summary>It fell into the bay and was put back on the road.</summary>
        public event Action Sank;

        public Transform SeatAt(CartSeat which) => which == CartSeat.Passenger ? passengerSeat : seat;

        /// <summary>
        /// Close enough to get in, from any side: measured from the outside of the cart and not from the seat, which is over a
        /// metre further away for somebody who stands in front of it.
        /// </summary>
        public bool IsWithinReach(Vector3 from)
        {
            float reach = config.EnterReach * config.EnterReach;
            foreach (BoxCollider part in shape)
            {
                if ((part.ClosestPoint(from) - from).sqrMagnitude < reach)
                {
                    return true;
                }
            }
            return false;
        }

        public void SetOccupied(bool on, bool keepRolling)
        {
            var before = OwnSeat;
            OwnSeat = on ? before != CartSeat.None ? before : FreeSeat : CartSeat.None;
            if ((on ? OwnSeat : before) != CartSeat.Passenger)
            {
                TakeWheel(on, keepRolling);
            }
            OwnSeatChanged?.Invoke(on, keepRolling);
        }

        /// <summary>Both went for the wheel at the same moment and the other one was first: slide over.</summary>
        public void MoveOwnTo(CartSeat which)
        {
            if (OwnSeat == CartSeat.None || OwnSeat == which)
            {
                return;
            }
            if (OwnSeat == CartSeat.Driver)
            {
                TakeWheel(false, false);
            }
            OwnSeat = which;
        }

        /// <summary>Where somebody appears who gets out: above the roof when leaping, otherwise beside their own seat.</summary>
        public Vector3 WayOut(bool leaps)
        {
            float side = OwnSeat == CartSeat.Passenger ? 1f : -1f;
            return transform.TransformPoint(leaps ? new Vector3(0.24f * side, 1.72f, 0f) : new Vector3(1.15f * side, 0.25f, 0f));
        }

        /// <summary>Somebody dropped into it. Only the window that moves the cart lets the springs feel that.</summary>
        public void Press(CartSeat which)
        {
            if (!IsMirror)
            {
                Body.AddForceAtPosition(Vector3.down * LandingPush, SeatAt(which).position, ForceMode.Impulse);
            }
        }
    }
}
