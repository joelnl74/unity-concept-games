using OrangutanSandbox;
using Unity.Netcode;
using UnityEngine;

namespace Orangutan.Playtest
{
    // The same hour for both players. The host says once which hour it was at which moment of the network time; from that each
    // side works out the hour itself, so somebody who joins late is right at once and nothing has to be sent as time goes by.
    // Put it on a network object that the host spawns when the town is there. Alone nobody spawns it and the day clock uses game time.
    [DisallowMultipleComponent]
    public sealed class CoopDayTime : NetworkBehaviour, IDayTimeSource
    {
        private readonly NetworkVariable<SharedDay> day = new NetworkVariable<SharedDay>(
            default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private DayClock clock;
        private bool isConnected;

        // A guest knows two times: one as far behind the host as the messages from it take, one as far ahead as its own messages
        // take. The host's present is in the middle. On the host both are the same.
        public double Now => NetworkManager == null ? 0.0 : (NetworkManager.LocalTime.Time + NetworkManager.ServerTime.Time) * 0.5;
        public DayAnchor Anchor => day.Value.Anchor;
        public bool CanChange => IsSpawned && IsServer;

        public void Change(DayAnchor anchor)
        {
            day.Value = new SharedDay(anchor);
        }

        // Only needed when the clock is not the one of SandboxGame.Instance, or when the town comes after this object.
        public void Connect(DayClock town)
        {
            Disconnect();
            clock = town;
            if (IsSpawned)
            {
                TakeOver();
            }
        }

        public override void OnNetworkSpawn()
        {
            if (clock == null && SandboxGame.Instance != null)
            {
                clock = SandboxGame.Instance.Day;
            }
            if (clock != null)
            {
                TakeOver();
            }
        }

        // Before the network time is gone: whoever plays on alone goes on at the same hour.
        public override void OnNetworkPreDespawn()
        {
            Disconnect();
        }

        public override void OnDestroy()
        {
            Disconnect();
            base.OnDestroy();
        }

        private void TakeOver()
        {
            if (IsServer)
            {
                Change(new DayAnchor(clock.Hour, Now, clock.Speed));
            }
            clock.UseSource(this);
            isConnected = true;
        }

        private void Disconnect()
        {
            if (isConnected && clock != null)
            {
                clock.UseOwnTime();
            }
            isConnected = false;
        }
    }
}
