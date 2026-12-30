using System;
using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Connects one player's orangutan to the session. Its owner moves it with the ordinary controller and reports where it is;
    /// in the other window RemoteOrangutan shows it. The host spawns it, so nobody can add one by themselves.
    /// </summary>
    [DefaultExecutionOrder(40)]         // after controller and pose
    public sealed class CoopOrangutan : NetworkBehaviour
    {
        [SerializeField] private CoopConfig config;
        [SerializeField] private OrangutanController controller;
        [SerializeField] private OrangutanPose pose;
        [SerializeField] private RemoteOrangutan remote;
        [SerializeField, Tooltip("Worn by Player 2 only, so that the two can be told apart by shape as well")]
        private GameObject secondPlayerMark;

        private SandboxGame game;
        private OrangutanSnapshot sent;
        private float sinceSent;

        /// <summary>1 is the host, 2 the guest.</summary>
        public int Number => NumberOf(OwnerClientId);
        public static int NumberOf(ulong client) => client == NetworkManager.ServerClientId ? 1 : 2;

        public override void OnNetworkSpawn()
        {
            game = SandboxGame.Instance;
            secondPlayerMark.SetActive(Number == 2);
            name = "Orangutan of Player " + Number;
            controller.Input.enabled = IsOwner;         // or one keyboard would move both
            if (IsOwner)
            {
                remote.enabled = false;
                controller.enabled = true;
                pose.enabled = true;
                var start = transform.position;
                game.PlayAs(controller);
                controller.Body.isKinematic = false;
                // The body still knows only the place it was created at, and would put the orangutan back there.
                transform.position = controller.Body.position = start;
                game.Feedback.Reported += Report;
                sinceSent = float.MaxValue;
                return;
            }
            remote.Begin(game, Number);
            remote.enabled = true;
            pose.enabled = true;
            game.Join(remote);
        }

        public override void OnNetworkDespawn()
        {
            if (game == null)
            {
                return;             // the town went first
            }
            if (IsOwner)
            {
                game.Feedback.Reported -= Report;
                var carried = controller.Carried;
                if (carried != null)
                {
                    controller.Forget(carried);     // it belongs to the town and does not go with the orangutan
                }
                if (game.Ape == controller)
                {
                    game.StopPlaying();
                }
            }
            else
            {
                game.Leave(remote);
                CoopTime.Partner.Forget();
            }
            game = null;
        }

        private void LateUpdate()
        {
            if (!IsSpawned || !IsOwner || game == null)
            {
                return;
            }
            sinceSent += Time.unscaledDeltaTime;
            // half a frame early is closer to the wanted rate than nearly a frame late
            if (sinceSent < config.SendInterval - Time.unscaledDeltaTime * 0.5f)
            {
                return;
            }
            var now = OrangutanSnapshot.Take(controller, pose, game.Level, CoopTime.Clock);
            if (now.ShowsTheSame(sent) && sinceSent < config.RestInterval)
            {
                return;
            }
            sent = now;
            sinceSent = 0f;
            if (IsServer)
            {
                SnapshotToGuestRpc(now);
            }
            else
            {
                SnapshotToHostRpc(now);
            }
        }

        private void Report(SandboxFeedback.Report moment)
        {
            var report = new MomentReport(moment, CoopTime.Clock);
            if (IsServer)
            {
                MomentToGuestRpc(report);
            }
            else
            {
                MomentToHostRpc(report);
            }
        }

        [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Server)]
        private void SnapshotToGuestRpc(OrangutanSnapshot snapshot) => Show(snapshot);

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Owner)]
        private void SnapshotToHostRpc(OrangutanSnapshot snapshot) => Show(snapshot);

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void MomentToGuestRpc(MomentReport moment) => Show(moment);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void MomentToHostRpc(MomentReport moment) => Show(moment);

        private void Show(in OrangutanSnapshot snapshot)
        {
            if (!IsOwner && game != null)
            {
                remote.Receive(snapshot);
            }
        }

        private void Show(in MomentReport moment)
        {
            if (!IsOwner && game != null)
            {
                remote.Receive(moment);
            }
        }
    }
}
