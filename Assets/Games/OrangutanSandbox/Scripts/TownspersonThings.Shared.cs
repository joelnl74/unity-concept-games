using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Belongings in a shared town. The host's townspeople decide about them; the other window hangs each one where the host has it.
    /// A guest who takes something or gives it back does so at once, and the host's person reacts when the message is there.
    /// </summary>
    public partial class TownspersonThings
    {
        /// <summary>Where somebody has a belonging of theirs.</summary>
        public enum Place { Shown, Hidden, Raised, Close }

        public Townsperson Who => who;

        public Place PlaceOf(Belonging b)
        {
            var at = b.transform.parent;
            return at == raised ? Place.Raised : at == close ? Place.Close : b.Visible ? Place.Shown : Place.Hidden;
        }

        /// <summary>The host's person has it there now.</summary>
        public void Show(Belonging b, Place place, bool isBroken)
        {
            var s = SlotOf(b);
            bool wasLoose = !b.Worn;
            if (Up == s && place != Place.Raised)
            {
                photos.End();
            }
            if (wasLoose && !b.Item.Held && place != Place.Close)
            {
                game.Fx.Puff(b.Position, 4, 0.12f);
            }
            switch (place)
            {
                case Place.Raised:
                    photos.Begin(s);
                    break;
                case Place.Close:
                    b.Wear(close, true);
                    Current = s;
                    break;
                default:
                    b.Wear(s.Spot, place == Place.Shown);
                    if (s.With != null)
                    {
                        s.With.SetActive(true);
                    }
                    if (Current == s)
                    {
                        Current = null;
                    }
                    break;
            }
            if (isBroken)
            {
                b.Crack();
            }
            else
            {
                b.Repair();
            }
        }

        /// <summary>It left them in the host's window: taken, or knocked out of their hands.</summary>
        public void ShowLost(Belonging b)
        {
            if (Up == SlotOf(b))
            {
                Up = null;
                photos.Darken();
            }
            b.LeaveOwner();
        }

        /// <summary>The host is gone. What is with them hangs where it belongs, and what they lack or have broken is replaced after the usual time.</summary>
        internal void TakeOver()
        {
            photos.End();
            foreach (var s in slots)
            {
                if (!s.Item.Worn)
                {
                    continue;
                }
                bool isGone = !s.Item.Visible && !s.Pocket;
                if (!isGone)
                {
                    PutOn(s);
                }
                s.NewOneAt = isGone || s.Item.Broken ? Time.time + s.Item.Definition.ReplaceAfter : -1f;
            }
            Current = null;
            Chasing = false;
        }

        /// <summary>How they go about it: after the thief, given up, or with it in their hands already.</summary>
        internal void ShowMood(bool isChasing, bool hasGivenUp, bool hasLifted)
        {
            Chasing = isChasing;
            gaveUpAt = hasGivenUp ? 0f : -1f;
            liftAt = hasLifted ? 0f : -1f;
        }
    }
}
