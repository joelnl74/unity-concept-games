using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Holds with room for one hand, such as a hoist hook: whoever goes for it first has it, and the other one's game does not offer
    /// it any more. If both went for it at the same moment the host decides, and the other one flies on with the speed they had.
    /// Bars and edges have room for two and are not looked after.
    /// </summary>
    [DefaultExecutionOrder(41)]
    public sealed class CoopHolds : NetworkBehaviour
    {
        private readonly HoldClaims claims = new HoldClaims();
        private SandboxGame game;
        private Grip own;
        private int guestHold = -1;     // host: what the guest has

        public override void OnNetworkSpawn()
        {
            game = SandboxGame.Instance;
            game.Left += OnLeft;
            if (!IsServer)
            {
                ArrivedRpc();
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void ArrivedRpc()
        {
            if (game != null && own != null)
            {
                HoldToGuestRpc((ushort)game.Level.Grips.IndexOf(own), true);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (game != null)
            {
                game.Left -= OnLeft;
            }
            game = null;
        }

        private void FixedUpdate()
        {
            if (game == null || game.IsWaiting)
            {
                return;
            }
            var hold = game.Ape.Hold != null && !game.Ape.Hold.IsSpan ? game.Ape.Hold : null;
            if (hold == own)
            {
                return;
            }
            Tell(own, false);
            own = hold;
            Tell(own, true);
        }

        private void Tell(Grip grip, bool isTaken)
        {
            if (grip is null)
            {
                return;
            }
            int index = game.Level.Grips.IndexOf(grip);
            if (index < 0)
            {
                return;
            }
            if (!IsServer)
            {
                AskHoldRpc((ushort)index, isTaken);
                return;
            }
            if (!isTaken)
            {
                claims.Release(index, SeatClaims.Host);
            }
            else if (!claims.Claim(index, SeatClaims.Host))
            {
                own = null;
                grip.ShakeOff();        // the guest asked a moment before
                return;
            }
            HoldToGuestRpc((ushort)index, isTaken);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void AskHoldRpc(ushort index, bool isTaken) => Answer(index, isTaken);

        /// <summary>Host: the guest reaches for a hold or let go of it. False when it is the host's already.</summary>
        public bool Answer(int index, bool isTaken)
        {
            if (game == null || index >= game.Level.Grips.Count)
            {
                return false;
            }
            var grip = game.Level.Grips[index];
            if (!isTaken)
            {
                claims.Release(index, SeatClaims.Guest);
                guestHold = guestHold == index ? -1 : guestHold;
                grip.IsTaken = false;
                return true;
            }
            if (!claims.Claim(index, SeatClaims.Guest))
            {
                HoldToGuestRpc((ushort)index, true);
                return false;
            }
            guestHold = index;
            grip.IsTaken = true;
            return true;
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void HoldToGuestRpc(ushort index, bool isTaken)
        {
            if (game == null || index >= game.Level.Grips.Count)
            {
                return;
            }
            var grip = game.Level.Grips[index];
            grip.IsTaken = isTaken;
            if (isTaken && game.Ape.Hold == grip)
            {
                own = null;
                grip.ShakeOff();
            }
        }

        private void OnLeft(IOrangutan other)
        {
            if (IsServer && guestHold >= 0)
            {
                Answer(guestHold, false);
            }
        }
    }
}
