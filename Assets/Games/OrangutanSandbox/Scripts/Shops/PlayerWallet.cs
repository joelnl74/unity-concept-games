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
        private const float RetryEvery = 1f;        // s
        private const float KeepAfter = 1.5f;       // s after the last loose coin: writing for each one would be felt in a jump

        [SerializeField] private SandboxGame game;
        [SerializeField] private CoinRules rules;

        private readonly Dictionary<Townsperson, float> thanked = new Dictionary<Townsperson, float>();
        private int stuntsSeen;
        private int owed;           // to be paid back, and not in the save yet
        private float nextTry;
        private int loose;          // picked up and counted, and not in the save yet
        private readonly List<CoinMark> marks = new List<CoinMark>(64);     // the same for which coins those were
        private float keepAt;
        private bool wasBehind;
        private float nextSave;

        public CoinRules Rules => rules;
        public int Coins => Mathf.Min(PlayerProfile.MostCoins, game.Cosmetics.Store.Current.coins + loose);
        /// <summary>The number of coins is another one now.</summary>
        public event Action Changed;
        /// <summary>Where the last change came from, in words that follow "+30". Null when the player sees that anyway.</summary>
        public string Reason { get; private set; }

        /// <summary>False when it could not be saved; there are then no more coins than before.</summary>
        public bool Add(int amount) => Add(amount, null);

        /// <summary>With where they came from, in words that follow "+30".</summary>
        public bool Add(int amount, string reason)
        {
            if (amount <= 0 || !game.Cosmetics.Store.Commit(profile => profile.AddCoins(amount)))
            {
                return false;
            }
            Tell(reason);
            return true;
        }

        /// <summary>
        /// A loose coin. It counts at once; the save follows when no more come for a moment, before anything is paid, and before a
        /// menu or the game's end. Whoever calls this makes the sound.
        /// </summary>
        public void PickUp(int amount, CoinMark coin, string reason = null)
        {
            loose += Mathf.Max(0, amount);
            Note(coin);
            Reason = reason;
            Changed?.Invoke();
        }

        /// <summary>A loose coin was taken or is back in its place. It is saved like the coins themselves.</summary>
        public void Note(CoinMark coin)
        {
            marks.Add(coin);
            keepAt = Time.unscaledTime + KeepAfter;
        }

        /// <summary>Puts the loose coins into the save now. False when that did not work; they are then tried again.</summary>
        public bool KeepLoose() => KeepLoose(true);

        private bool KeepLoose(bool isPatient)
        {
            if (loose == 0 && marks.Count == 0)
            {
                return true;
            }
            if (!game.Cosmetics.Store.Commit(AddLoose, isPatient))
            {
                keepAt = Time.unscaledTime + RetryEvery;
                return false;
            }
            loose = 0;
            marks.Clear();
            return true;
        }

        private void AddLoose(PlayerProfile profile)
        {
            profile.AddCoins(loose);
            foreach (CoinMark coin in marks)
            {
                profile.MarkCoin(coin.Trail, coin.Coin, coin.IsTaken);
            }
        }

        /// <summary>A lost object and the coins for it, in one step. False when it was found already or could not be saved.</summary>
        public bool AddFind(string id, int amount)
        {
            if (game.Cosmetics.Store.Current.HasFound(id) || !game.Cosmetics.Store.Commit(profile =>
            {
                profile.AddFound(id);
                profile.AddCoins(amount);
            }))
            {
                return false;
            }
            Tell(rules.FindReason);
            return true;
        }

        /// <summary>False when there are not enough, or when it could not be saved.</summary>
        public bool Pay(int amount)
        {
            if (amount < 0 || !KeepLoose() || Coins < amount || !game.Cosmetics.Store.Commit(profile => profile.AddCoins(-amount)))
            {
                return false;
            }
            Tell();
            return true;
        }

        /// <summary>What was paid for nothing comes back. When it cannot be saved now, it is tried again until it is.</summary>
        public void Refund(int amount)
        {
            owed += Mathf.Max(0, amount);
            PayBack();
        }

        /// <summary>For whoever changed the coins together with something else.</summary>
        public void Tell() => Tell(null);

        private void Tell(string reason)
        {
            Reason = reason;
            game.Audio.Play(CoinSound, CoinVolume, 0f);
            Changed?.Invoke();
        }

        private void Update()
        {
            if ((loose > 0 || marks.Count > 0) && Time.unscaledTime >= keepAt)
            {
                KeepLoose(false);
            }
            WatchDisk();
            if (owed > 0 && Time.unscaledTime >= nextTry)
            {
                PayBack();
            }
        }

        /// <summary>The disk failed after something was bought or found: it is tried again until it works, and the player knows.</summary>
        private void WatchDisk()
        {
            bool isBehind = game.Cosmetics.Store.IsBehind;
            if (isBehind && !wasBehind)
            {
                game.Toast(rules.NotSavedText, ToastKind.Warning);
                nextSave = Time.unscaledTime + RetryEvery;
            }
            else if (isBehind && Time.unscaledTime >= nextSave)
            {
                nextSave = Time.unscaledTime + RetryEvery;
                game.Cosmetics.Store.TryAgain();
            }
            wasBehind = isBehind;
        }

        private void PayBack()
        {
            int amount = owed;
            if (amount == 0)
            {
                return;
            }
            if (!game.Cosmetics.Store.Commit(profile => profile.AddCoins(amount)))
            {
                nextTry = Time.unscaledTime + RetryEvery;
                return;
            }
            owed = 0;
            if (this != null)       // the town may be on its way out; the coins are saved all the same
            {
                Tell(rules.RefundReason);
                game.Hud.Toasts.Note(string.Format(rules.RefundText, amount), ToastKind.Info);
            }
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
            KeepLoose();        // the town closes
            game.Cosmetics.Store.Flush();
        }

        /// <summary>Also raised for the stunt of the other player, which is theirs to be paid for.</summary>
        private void OnStunt(Vector3 where)
        {
            if (game.StuntsDone > stuntsSeen)
            {
                stuntsSeen = game.StuntsDone;
                Reward(rules.Stunt, rules.StuntReason, rules.StuntText);
            }
        }

        private void OnJob() => Reward(rules.Job, rules.JobReason, rules.JobText);

        private void OnGaveBack(Townsperson owner)
        {
            if (thanked.TryGetValue(owner, out float at) && Time.time - at < rules.GivingBackPause)
            {
                return;
            }
            thanked[owner] = Time.time;
            Reward(rules.GivingBack, rules.GivingBackReason, rules.GivingBackText);
        }

        /// <summary>The reason is read beside the coins, so a toast would say the same again in another corner.</summary>
        private void Reward(int amount, string reason, string text)
        {
            if (Add(amount, reason))
            {
                game.Hud.Toasts.Note(string.Format(text, amount), ToastKind.Good);
            }
        }
    }
}
