using System.Globalization;
using ConceptGames;
using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// What two players achieve together: the stunt, whose result the host confirms and both read in the same words, the valet job and
    /// the count of people knocked over. Also sets the guest's waves going in step with the host's.
    /// </summary>
    public sealed class CoopProgress : NetworkBehaviour
    {
        [SerializeField] private CoopConfig config;
        [SerializeField, Tooltip("Knows who sat where when a stunt ended")]
        private CoopCart cart;

        private readonly NetworkVariable<TownFacts> facts = new NetworkVariable<TownFacts>();
        private SandboxGame game;

        /// <summary>Stunts confirmed since this window came in, of both players.</summary>
        public int StuntsShown { get; private set; }
        public string LastResult { get; private set; } = "";

        public override void OnNetworkSpawn()
        {
            game = SandboxGame.Instance;
            game.StuntDone += OnStunt;
            game.DroppedIn += OnDroppedIn;
            if (!IsServer)
            {
                facts.OnValueChanged += OnFacts;
                game.ShowProgress(facts.Value.Knocked, facts.Value.IsJobDone, false);
                AskTimeRpc();
            }
        }

        public override void OnNetworkDespawn()
        {
            facts.OnValueChanged -= OnFacts;
            if (game == null)
            {
                return;
            }
            game.StuntDone -= OnStunt;
            game.DroppedIn -= OnDroppedIn;
            game = null;
        }

        private void Update()
        {
            if (IsSpawned && IsServer && game != null)
            {
                facts.Value = new TownFacts { Knocked = (ushort)game.Knocked, IsJobDone = game.MissionDone };
            }
        }

        private void OnFacts(TownFacts before, TownFacts now) => game.ShowProgress(now.Knocked, now.IsJobDone, true);

        // ------------------------------------------------------------------ the stunt
        private void OnStunt(int holds, float seconds)
        {
            if (IsServer)
            {
                Confirm(SeatClaims.Host, holds, seconds);
            }
            else
            {
                StuntRpc((byte)Mathf.Min(holds, byte.MaxValue), seconds);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void StuntRpc(byte holds, float seconds) => Confirm(SeatClaims.Guest, holds, seconds);

        /// <summary>Host: this player did it. The seat they asked for just before says whether the other one caught them.</summary>
        public void Confirm(byte player, int holds, float seconds)
        {
            var seats = cart.Seats;
            byte driver = seats.Passenger == player ? seats.Driver : SeatClaims.Nobody;
            StuntResultRpc(player, (byte)Mathf.Min(holds, byte.MaxValue), seconds, driver);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void StuntResultRpc(byte player, byte holds, float seconds, byte caughtBy)
        {
            if (game == null)
            {
                return;
            }
            StuntsShown++;
            LastResult = string.Format(CultureInfo.InvariantCulture, config.StuntText, player, holds, seconds) +
                (caughtBy != SeatClaims.Nobody ? string.Format(CultureInfo.InvariantCulture, config.CaughtText, caughtBy) : "");
            game.ShowStunt(LastResult, player == CoopOrangutan.NumberOf(NetworkManager.LocalClientId));
        }

        private void OnDroppedIn(int holds) => DroppedInRpc((byte)CoopOrangutan.NumberOf(NetworkManager.LocalClientId));

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Everyone)]
        private void DroppedInRpc(byte player)
        {
            if (game != null)
            {
                bool isOwn = player == CoopOrangutan.NumberOf(NetworkManager.LocalClientId);
                game.Toast(isOwn ? game.Rules.SmoothLandingText : string.Format(CultureInfo.InvariantCulture, config.DroppedInText, player), ToastKind.Good, 2f);
            }
        }

        // ------------------------------------------------------------------ the waves
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void AskTimeRpc() => TimeRpc(WorldClock.Now);

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void TimeRpc(float now)
        {
            float there = NetworkManager.NetworkConfig.NetworkTransport.GetCurrentRtt(NetworkManager.ServerClientId) * 0.0005f;
            WorldClock.Set(now + there);
        }
    }
}
