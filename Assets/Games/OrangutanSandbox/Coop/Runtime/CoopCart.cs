using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// The one cart of a shared town. It is simulated by the host only; the cart in the guest's window repeats it. N02 adds the
    /// seats, and whatever else both players can touch belongs on this object as well.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public sealed class CoopCart : NetworkBehaviour
    {
        [SerializeField] private CoopConfig config;

        private readonly SnapshotTrack<CartSnapshot> track = new SnapshotTrack<CartSnapshot>();
        private SandboxGame game;
        private CartSnapshot sent;
        private float sinceSent = float.MaxValue;

        public override void OnNetworkSpawn()
        {
            game = SandboxGame.Instance;
            if (!IsServer)
            {
                game.Cart.BeginMirror();
            }
        }

        public override void OnNetworkDespawn() => game = null;

        private void LateUpdate()
        {
            if (!IsSpawned || !IsServer || game == null)
            {
                return;
            }
            sinceSent += Time.unscaledDeltaTime;
            if (sinceSent < config.SendInterval - Time.unscaledDeltaTime * 0.5f)
            {
                return;
            }
            var now = CartSnapshot.Take(game.Cart, (ushort)((ulong)(Time.unscaledTimeAsDouble * 1000.0) & ushort.MaxValue));
            if (now.ShowsTheSame(sent) && sinceSent < config.RestInterval)
            {
                return;
            }
            sent = now;
            sinceSent = 0f;
            CartToGuestRpc(now);
        }

        [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Server)]
        private void CartToGuestRpc(CartSnapshot snapshot) => track.Add(snapshot, Time.unscaledTimeAsDouble);

        private void FixedUpdate()
        {
            if (game == null || IsServer || !track.Sample(Time.unscaledTimeAsDouble, config.InterpolationDelay, config.MaxExtrapolation, config.JumpDistance,
                out var from, out var to, out float blend, out var position))
            {
                return;
            }
            game.Cart.Mirror(position, Quaternion.Slerp(from.Rotation, to.Rotation, blend), from.Steer, from.IsOccupied, from.IsCruising);
        }
    }
}
