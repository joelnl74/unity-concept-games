using System;
using System.Collections.Generic;
using ConceptGames;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The coins of the player at this machine. They are in the same save as what is owned, so paying and getting something is
    /// one step: either both happened or neither. In co-op everybody has their own.
    /// </summary>
    public sealed class PlayerWallet : MonoBehaviour
    {
        private const string CoinSound = "pickup";
        private const float CoinVolume = 0.5f;

        [SerializeField] private SandboxGame game;
        [SerializeField] private CoinRules rules;

        private readonly Dictionary<Townsperson, float> thanked = new Dictionary<Townsperson, float>();
        private int stuntsSeen;

        public CoinRules Rules => rules;
        public int Coins => game.Cosmetics.Store.Current.coins;
        /// <summary>The number of coins is another one now.</summary>
        public event Action Changed;

        /// <summary>False when it could not be saved; there are then no more coins than before.</summary>
        public bool Add(int amount)
        {
            if (amount <= 0 || !game.Cosmetics.Store.Commit(profile => profile.AddCoins(amount)))
            {
                return false;
            }
            Tell();
            return true;
        }

        /// <summary>False when there are not enough, or when it could not be saved.</summary>
        public bool Pay(int amount)
        {
            if (amount < 0 || Coins < amount || !game.Cosmetics.Store.Commit(profile => profile.AddCoins(-amount)))
            {
                return false;
            }
            Tell();
            return true;
        }

        /// <summary>For whoever changed the coins together with something else.</summary>
        public void Tell()
        {
            game.Audio.Play(CoinSound, CoinVolume, 0f);
            Changed?.Invoke();
        }

        private void OnEnable()
        {
            game.StuntLanded += OnStunt;
            game.JobFinished += OnJob;
            game.GaveBack += OnGaveBack;
        }

        private void OnDisable()
        {
            game.StuntLanded -= OnStunt;
            game.JobFinished -= OnJob;
            game.GaveBack -= OnGaveBack;
        }

        /// <summary>Also raised for the stunt of the other player, which is theirs to be paid for.</summary>
        private void OnStunt(Vector3 where)
        {
            if (game.StuntsDone > stuntsSeen)
            {
                stuntsSeen = game.StuntsDone;
                Reward(rules.Stunt, rules.StuntText);
            }
        }

        private void OnJob() => Reward(rules.Job, rules.JobText);

        private void OnGaveBack(Townsperson owner)
        {
            if (thanked.TryGetValue(owner, out float at) && Time.time - at < rules.GivingBackPause)
            {
                return;
            }
            thanked[owner] = Time.time;
            Reward(rules.GivingBack, rules.GivingBackText);
        }

        private void Reward(int amount, string text)
        {
            if (Add(amount))
            {
                game.Toast(string.Format(text, amount), ToastKind.Good);
            }
        }
    }
}
