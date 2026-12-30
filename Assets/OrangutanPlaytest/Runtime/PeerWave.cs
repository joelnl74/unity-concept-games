using System;
using Unity.Netcode;
using UnityEngine;

namespace Orangutan.Playtest
{
    // Put this on one saved, networked scene object visible to both peers.
    [RequireComponent(typeof(NetworkObject))]
    public sealed class PeerWave : NetworkBehaviour
    {
        public event Action Received;

        public void SendWave()
        {
            if (IsSpawned)
            {
                WaveRpc();
            }
        }

        // The guest does not own this scene object, so everyone must be allowed to call it.
        [Rpc(SendTo.NotMe, InvokePermission = RpcInvokePermission.Everyone)]
        private void WaveRpc()
        {
            Received?.Invoke();
        }
    }
}
