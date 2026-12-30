using System;
using ConceptGames;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// What the game asks and gets told when two people share the town. Alone nobody listens and nothing of this runs. Nothing here
    /// knows about a network: the session listens to the events and calls the methods once the host has decided.
    /// </summary>
    public partial class SandboxGame
    {
        /// <summary>The orangutan of this window did the stunt: holds, seconds.</summary>
        public event Action<int, float> StuntDone;
        /// <summary>It dropped from a hold (so many of them) into the cart that the other player drives.</summary>
        public event Action<int> DroppedIn;
        /// <summary>The player wants the cart. True: at the start of the stunt, sitting in it.</summary>
        public event Action<bool> CartCalled;
        /// <summary>The other player's orangutan is about to be removed.</summary>
        public event Action<IOrangutan> Left;

        private void TellStunt(int holds, float seconds) => StuntDone?.Invoke(holds, seconds);

        /// <summary>False when this was no landing beside the other player.</summary>
        private bool TellDropIn(int holds)
        {
            if (!IsShared || Cart.OwnSeat != CartSeat.Passenger)
            {
                return false;
            }
            DroppedIn?.Invoke(holds);
            return true;
        }

        private void AskForCart() => CartCalled?.Invoke(CanRetry);

        /// <summary>The host confirmed a stunt. Both windows show the same words; only the one who did it keeps the best.</summary>
        public void ShowStunt(string result, bool isOwn)
        {
            Celebrate(result);
            if (!isOwn)
            {
                StuntLanded?.Invoke(Cart.transform.position);
                return;
            }
            bool isFirst = !StuntBests.Any;
            StuntBests.Add(LastHolds, LastSeconds, out bool isFaster, out bool hasMoreHolds);
            if (!isFirst && (isFaster || hasMoreHolds))
            {
                Toast(isFaster && hasMoreHolds ? rules.OwnBestBothText : isFaster ? rules.OwnBestTimeText : rules.OwnBestHoldsText, ToastKind.Good, rules.FailedTextTime);
            }
        }

        /// <summary>The host agreed: back to the start of the stunt.</summary>
        public void StartStuntAgain() => Retry();

        /// <summary>The host agreed: the cart comes to the orangutan of this window, or back onto the road with it. This window has to move the cart.</summary>
        public void FetchCart() => BringCart();

        /// <summary>The other player called the cart.</summary>
        public void ShowCartCame(string text)
        {
            Audio.PlayAt("cart_sit", Cart.transform.position, 1f);
            Toast(text, ToastKind.Info, 2f);
        }

        /// <summary>Everybody near a landing that was heard down the street jumps.</summary>
        public void ScareAround(Vector3 at)
        {
            foreach (var p in Level.People)
            {
                if ((p.transform.position - at).magnitude < rules.ScaryLandingRadius)
                {
                    p.Scare(at);
                }
            }
        }

        /// <summary>What the host's window counted. A job that was done before this player came is not celebrated again.</summary>
        public void ShowProgress(int knocked, bool isJobDone, bool isNews)
        {
            if (isNews && Knocked < rules.CouncilAfter && knocked >= rules.CouncilAfter)
            {
                Toast(rules.CouncilText, ToastKind.Warning);
            }
            Knocked = knocked;
            if (!isJobDone || !MissionActive)
            {
                return;
            }
            if (isNews)
            {
                FinishJob();
                return;
            }
            MissionActive = false;
            MissionDone = true;
            Hud.Objective(rules.FreePlayTitle, rules.FreePlayText);
        }
    }
}
