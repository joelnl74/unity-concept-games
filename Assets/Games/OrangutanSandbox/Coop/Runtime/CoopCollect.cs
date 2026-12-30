using System;
using System.Collections;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Who may take what lies about to be found and worn. The host decides for both, by the same rules as alone. Each player finds
    /// everything for themselves and has a save of their own, so nothing is gone for the other one.
    /// </summary>
    public sealed class CoopCollect : NetworkBehaviour, ICollectArbiter
    {
        [SerializeField] private CoopConfig config;

        private PlayerCosmetics cosmetics;
        private CollectRequest open;            // guest: the one without an answer
        private Action<CollectRequest, CollectVerdict> answer;
        private byte number;

        public override void OnNetworkSpawn()
        {
            cosmetics = SandboxGame.Instance.Cosmetics;
            if (cosmetics != null)
            {
                cosmetics.Arbiter = this;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (cosmetics != null)
            {
                cosmetics.Arbiter = new SoloCollectArbiter(cosmetics.Config);
            }
            cosmetics = null;
            answer = null;
        }

        public void Ask(CollectRequest request, Action<CollectRequest, CollectVerdict> whenDecided)
        {
            if (IsServer)
            {
                whenDecided(request, CollectRules.Check(request.Player, CosmeticPickup.Find(request.PlacementId), cosmetics.Config));
                return;
            }
            open = request;
            answer = whenDecided;
            AskRpc(++number, new FixedString64Bytes(request.PlacementId));
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void AskRpc(byte request, FixedString64Bytes placement)
        {
            if (cosmetics != null)
            {
                StartCoroutine(Decide(request, placement.ToString()));
            }
        }

        /// <summary>The guest is shown here a moment late and may still be on the way, so a no is only final after a while.</summary>
        private IEnumerator Decide(byte request, string placement)
        {
            var verdict = MayGuestTake(placement);
            for (float left = config.CollectPatience; left > 0f && verdict != CollectVerdict.Granted && verdict != CollectVerdict.UnknownPlacement; left -= Time.unscaledDeltaTime)
            {
                yield return null;
                verdict = MayGuestTake(placement);
            }
            AnswerRpc(request, (byte)verdict);
        }

        /// <summary>Host: whether the other orangutan stands so that it can take this.</summary>
        public CollectVerdict MayGuestTake(string placement)
        {
            var everyone = SandboxGame.Instance.Everyone;
            return CollectRules.Check(everyone.Count > 1 ? everyone[1] : null, CosmeticPickup.Find(placement), cosmetics.Config, cosmetics.Config.HostSlack);
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void AnswerRpc(byte request, byte verdict)
        {
            if (request != number || answer == null)
            {
                return;
            }
            var tell = answer;
            answer = null;
            tell(open, (CollectVerdict)verdict);
        }
    }
}
