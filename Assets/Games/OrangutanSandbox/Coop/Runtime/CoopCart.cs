using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// The one cart of a shared town. The window of whoever drove last moves it, so the driver steers without any delay; the other
    /// window takes its cart along. The host decides who gets which seat and whether the cart may be called. The guest sits down
    /// at once and slides over in the rare case that the host was first.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public sealed class CoopCart : NetworkBehaviour
    {
        [SerializeField] private CoopConfig config;

        private readonly SnapshotTrack<CartSnapshot> track = new SnapshotTrack<CartSnapshot>(CoopTime.Partner);
        private readonly SeatClaims seats = new SeatClaims();
        private SandboxGame game;
        private GolfCart cart;
        private CartSnapshot sent;
        private Handover handover;
        private float sinceSent = float.MaxValue;
        private bool isAtRest;
        private byte me, partner, request;

        /// <summary>Who sits where, as far as this window knows.</summary>
        public SeatState Seats => seats.Now;

        public override void OnNetworkSpawn()
        {
            game = SandboxGame.Instance;
            cart = game.Cart;
            me = IsServer ? SeatClaims.Host : SeatClaims.Guest;
            partner = IsServer ? SeatClaims.Guest : SeatClaims.Host;
            cart.OwnSeatChanged += OnOwnSeat;
            cart.Sank += OnSank;
            game.CartCalled += OnCalled;
            game.Left += OnLeft;
            if (!IsServer)
            {
                cart.BeginMirror();
                ArrivedRpc();
            }
            Apply();
        }

        public override void OnNetworkDespawn()
        {
            if (game == null)
            {
                return;
            }
            cart.OwnSeatChanged -= OnOwnSeat;
            cart.Sank -= OnSank;
            game.CartCalled -= OnCalled;
            game.Left -= OnLeft;
            // whoever plays on alone has a cart with one seat, and moves it
            cart.OtherSeat = CartSeat.None;
            cart.EndMirror();
            game = null;
        }

        /// <summary>A player stands in the town now and knows nothing about the cart. What was sent while it loaded may be lost.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void ArrivedRpc()
        {
            if (game != null)
            {
                SeatsToGuestRpc(seats.Now);
                CartRestsRpc(CartSnapshot.Take(cart, CoopTime.Clock, seats.Now.Turn));
            }
        }

        // ------------------------------------------------------------------ who sits where
        private void OnOwnSeat(bool isIn, bool isLeaping)
        {
            bool isAtWheel = cart.OwnSeat == CartSeat.Driver;
            Change(me, isIn, isAtWheel);
            if (IsServer)
            {
                SeatsToGuestRpc(seats.Now);
            }
            else
            {
                AskSeatRpc(++request, isIn, isAtWheel);
            }
            Apply();
        }

        private void Change(byte player, bool isIn, bool wantsWheel)
        {
            if (isIn)
            {
                seats.Sit(player, wantsWheel);
            }
            else
            {
                seats.Leave(player);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void AskSeatRpc(byte number, bool isIn, bool wantsWheel) => Answer(number, isIn, wantsWheel);

        /// <summary>Host: the guest wants a seat, or left theirs. The same request twice changes nothing.</summary>
        public void Answer(byte number, bool isIn, bool wantsWheel)
        {
            if (number != seats.Now.Answered)
            {
                seats.Now.Answered = number;
                Change(SeatClaims.Guest, isIn, wantsWheel);
            }
            Apply();
            SeatsToGuestRpc(seats.Now);
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void SeatsToGuestRpc(SeatState state)
        {
            if (game == null)
            {
                return;
            }
            seats.Now = state;
            if (state.Answered != request)
            {
                // the host has not heard the latest yet and will come to the same result as this
                Change(me, cart.OwnSeat != CartSeat.None, cart.OwnSeat == CartSeat.Driver);
            }
            Apply();
        }

        /// <summary>Makes the cart in this window agree with the table.</summary>
        private void Apply()
        {
            cart.OtherSeat = seats.SeatOf(partner);
            var own = seats.SeatOf(me);
            if (own != CartSeat.None)
            {
                cart.MoveOwnTo(own);
            }
            if (seats.Now.Owner == me && cart.IsMirror)
            {
                cart.EndMirror();
                track.Clear();
                sinceSent = float.MaxValue;
            }
        }

        private void OnLeft(IOrangutan other)
        {
            if (!IsServer)
            {
                return;
            }
            seats.Leave(SeatClaims.Guest);
            seats.Take(SeatClaims.Host);
            seats.Now.Answered = 0;
            Apply();
            track.Clear();
        }

        // ------------------------------------------------------------------ calling it
        private void OnCalled(bool isRetry)
        {
            if (!IsServer)
            {
                AskCartRpc(isRetry);
                return;
            }
            if (MayCall(SeatClaims.Host, isRetry))
            {
                Fetch(isRetry);
            }
            else
            {
                Refuse();
            }
        }

        /// <summary>Host: nobody is pulled out of the cart or away with it. A driver may put it back on the road with both in it.</summary>
        public bool MayCall(byte player, bool isRetry)
        {
            byte other = player == SeatClaims.Host ? SeatClaims.Guest : SeatClaims.Host;
            bool isFree = seats.SeatOf(other) == CartSeat.None || (!isRetry && seats.SeatOf(player) == CartSeat.Driver);
            if (isFree)
            {
                seats.Take(player);
                Apply();
            }
            return isFree;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void AskCartRpc(bool isRetry)
        {
            bool isFree = MayCall(SeatClaims.Guest, isRetry);
            SeatsToGuestRpc(seats.Now);
            CartAnswerRpc(isFree, isRetry);
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void CartAnswerRpc(bool isFree, bool isRetry)
        {
            if (game == null)
            {
                return;
            }
            if (!isFree)
            {
                Refuse();
            }
            else if (seats.Now.Owner == me)
            {
                Fetch(isRetry);
            }
        }

        private void Fetch(bool isRetry)
        {
            bool isAway = cart.OwnSeat == CartSeat.None;
            if (isRetry)
            {
                game.StartStuntAgain();
                return;
            }
            game.FetchCart();
            if (isAway)
            {
                CartCameRpc(me);
            }
        }

        private void Refuse() => game.Toast(string.Format(config.CartInUseText, partner));

        [Rpc(SendTo.NotMe, InvokePermission = RpcInvokePermission.Everyone)]
        private void CartCameRpc(byte player)
        {
            if (game != null)
            {
                game.ShowCartCame(string.Format(config.CartCalledText, player));
            }
        }

        // ------------------------------------------------------------------ into the bay
        private void OnSank()
        {
            ThrowOut();
            SankRpc();
        }

        [Rpc(SendTo.NotMe, InvokePermission = RpcInvokePermission.Everyone)]
        private void SankRpc()
        {
            if (game == null)
            {
                return;
            }
            game.Fx.Splash(cart.transform.position);
            game.Audio.PlayAt("splash", cart.transform.position);
            game.Toast(game.Rules.CartSunkText);
            ThrowOut();
        }

        private void ThrowOut()
        {
            if (game.Ape.State == ApeState.Cart)
            {
                game.Ape.LeaveCart(Vector3.up * 6f, false);
            }
        }

        // ------------------------------------------------------------------ where it is
        private void LateUpdate()
        {
            if (!IsSpawned || game == null || seats.Now.Owner != me)
            {
                return;
            }
            sinceSent += Time.unscaledDeltaTime;
            if (sinceSent < config.SendInterval - Time.unscaledDeltaTime * 0.5f)
            {
                return;
            }
            var now = CartSnapshot.Take(cart, CoopTime.Clock, seats.Now.Turn);
            sinceSent = 0f;
            if (!now.ShowsTheSame(sent))
            {
                sent = now;
                isAtRest = false;
                CartRpc(now);
            }
            else if (!isAtRest)
            {
                // the last one must arrive, because nothing follows until it moves again
                sent = now;
                isAtRest = true;
                CartRestsRpc(now);
            }
        }

        [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Everyone)]
        private void CartRpc(CartSnapshot snapshot) => Receive(snapshot);

        [Rpc(SendTo.NotMe, InvokePermission = RpcInvokePermission.Everyone)]
        private void CartRestsRpc(CartSnapshot snapshot) => Receive(snapshot);

        /// <summary>Only what the one who moves it now says counts.</summary>
        public void Receive(in CartSnapshot snapshot)
        {
            if (seats.Now.Owner == partner && snapshot.Turn == seats.Now.Turn)
            {
                track.Add(snapshot, CoopTime.Heard);
            }
        }

        private void FixedUpdate()
        {
            double now = CoopTime.NextStep;
            if (game == null || seats.Now.Owner == me || !track.Sample(now, config.InterpolationDelay, config.MaxExtrapolation, config.JumpDistance,
                out var from, out var to, out float blend, out var position))
            {
                return;
            }
            var rotation = Quaternion.Slerp(from.Rotation, to.Rotation, blend);
            if (!cart.IsMirror)
            {
                if (!track.HasReport(double.MinValue, track.PlayTime))
                {
                    return;         // rolls on here until there is something to show
                }
                handover.Begin(now, cart.Body.position, cart.Body.rotation, position, rotation, config.HandoverLimit);
                cart.BeginMirror();
            }
            handover.Apply(now, config.HandoverTime, ref position, ref rotation);
            cart.Mirror(position, rotation, Mathf.Lerp(from.Steer, to.Steer, blend), from.IsOccupied, from.IsCruising);
        }
    }
}
