using System.Globalization;
using ConceptGames;
using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// What two players achieve together: the stunt, whose result the host confirms and both read in the same words, the valet job and
    /// the count of people knocked over. Also keeps the guest's waves, clouds and boats in step with the host's.
    /// </summary>
    public sealed class CoopProgress : NetworkBehaviour
    {
        private const float TooFar = 1f;        // s; from here on the clock is set, below it is moved without anybody seeing it
        private const float Pull = 0.1f;        // s per s

        [SerializeField] private CoopConfig config;
        [SerializeField, Tooltip("Knows who sat where when a stunt ended")]
        private CoopCart cart;

        private readonly NetworkVariable<TownFacts> facts = new NetworkVariable<TownFacts>();
        private SandboxGame game;
        private float sinceTime, clockOff;
        private bool isClockSet;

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
            if (!IsSpawned || game == null)
            {
                return;
            }
            if (!IsServer)
            {
                float step = Mathf.MoveTowards(0f, clockOff, Pull * Time.deltaTime);
                clockOff -= step;
                WorldClock.Set(WorldClock.Now + step);
                return;
            }
            facts.Value = new TownFacts { Knocked = (ushort)game.Knocked, IsJobDone = game.MissionDone };
            sinceTime += Time.unscaledDeltaTime;
            if (sinceTime > config.ClockInterval && game.Everyone.Count > 1)
            {
                sinceTime = 0f;
                TimeRpc(WorldClock.Now);        // a window that stuttered has lost a little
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

        // ------------------------------------------------------------------ waves, clouds and boats
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void AskTimeRpc() => TimeRpc(WorldClock.Now);

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void TimeRpc(float now)
        {
            float there = NetworkManager.NetworkConfig.NetworkTransport.GetCurrentRtt(NetworkManager.ServerClientId) * 0.0005f;
            clockOff = now + there - WorldClock.Now;
            if (!isClockSet || Mathf.Abs(clockOff) > TooFar)
            {
                isClockSet = true;
                WorldClock.Set(now + there);
                clockOff = 0f;
            }
        }
    }
}
