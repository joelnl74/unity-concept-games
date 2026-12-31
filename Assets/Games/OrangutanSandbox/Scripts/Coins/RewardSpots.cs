using System;
using System.Collections.Generic;
using ConceptGames;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Follows what the orangutan of this window lets go of, and pays when it ends up in a bin or a hole. Each can pays once in a
    /// while and so does each hole, or one can would be a mint.
    /// </summary>
    [DefaultExecutionOrder(50)]         // after the orangutan has let go
    public sealed class RewardSpots : MonoBehaviour
    {
        private const int Followed = 4;

        [SerializeField] private SandboxGame game;

        private struct Throw
        {
            public PropItem Prop;
            public Vector3 From;
            public float At;
        }

        private readonly Throw[] throws = new Throw[Followed];
        private readonly Dictionary<PropItem, float> paidFor = new Dictionary<PropItem, float>();
        private readonly Dictionary<RewardSpot, float> paidAt = new Dictionary<RewardSpot, float>();
        private PropItem inHand;
        private int next;
        private bool wasTold;

        /// <summary>The player of this window got so many coins at this place.</summary>
        public event Action<RewardSpot, int> Paid;

        private void Update()
        {
            if (game.IsWaiting || !game.HasShops)
            {
                return;
            }
            PropItem now = game.Ape.Carried;
            if (now != inHand)
            {
                if (inHand != null && !inHand.Held)
                {
                    throws[next] = new Throw { Prop = inHand, From = game.Ape.Centre, At = Time.time };
                    next = (next + 1) % Followed;
                }
                inHand = now;
            }
            TellAboutBins();
            for (int i = 0; i < Followed; i++)
            {
                if (throws[i].Prop != null)
                {
                    Follow(ref throws[i]);
                }
            }
        }

        /// <summary>Once in a game, when the first can is empty.</summary>
        private void TellAboutBins()
        {
            if (!wasTold && inHand != null && inHand.Drink != null && inHand.Drink.IsEmpty)
            {
                wasTold = true;
                game.Toast(game.Wallet.Rules.DepositHint, ToastKind.Info);
            }
        }

        private void Follow(ref Throw thrown)
        {
            PropItem prop = thrown.Prop;
            if (prop.Held || prop.IsMirror || Time.time - thrown.At > game.Wallet.Rules.ThrowTime)
            {
                thrown.Prop = null;     // somebody else has it now, or it lies somewhere
                return;
            }
            IReadOnlyList<RewardSpot> spots = RewardSpot.Placed;
            for (int i = 0; i < spots.Count; i++)
            {
                if (spots[i].gameObject != prop.gameObject && spots[i].Holds(prop.Centre) && spots[i].Takes(prop))
                {
                    if (Pay(spots[i], prop, thrown.From))
                    {
                        thrown.Prop = null;
                    }
                    return;
                }
            }
        }

        /// <summary>False when it does not count and may still roll on.</summary>
        private bool Pay(RewardSpot spot, PropItem prop, Vector3 from)
        {
            CoinRules rules = game.Wallet.Rules;
            if (spot.Kind == RewardKind.Deposit)
            {
                bool isDue = !paidFor.TryGetValue(prop, out float last) || Time.time - last >= rules.DepositPause;
                prop.SendHome();        // the bin keeps it, and a new one stands where it came from
                if (isDue && game.Wallet.Add(rules.Deposit, rules.DepositReason))
                {
                    paidFor[prop] = Time.time;
                    Paid?.Invoke(spot, rules.Deposit);
                }
                return true;
            }
            if ((from - spot.Opening).sqrMagnitude < rules.HoleDistance * rules.HoleDistance || paidAt.TryGetValue(spot, out float before) && Time.time - before < rules.HolePause)
            {
                return false;
            }
            if (game.Wallet.Add(rules.Hole, rules.HoleReason))
            {
                paidAt[spot] = Time.time;
                game.Feedback.Reward(spot.Opening);
                game.Hud.Toasts.Note(string.Format(rules.HoleText, rules.Hole), ToastKind.Good);
                Paid?.Invoke(spot, rules.Hole);
            }
            return true;
        }
    }
}
