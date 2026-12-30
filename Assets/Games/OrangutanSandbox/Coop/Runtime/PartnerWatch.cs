using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Notices that the other window has gone without a word: it crashed, was killed, or the network broke. Both windows say about
    /// twice a second that they are there and how far they have come. As long as both are at the same place and neither loads, a short
    /// silence is enough; a window that loads may be silent for long. Plain C#, tested without a network.
    /// </summary>
    public sealed class PartnerWatch
    {
        private const float LongestStep = 0.25f;    // s; when this window itself stood still for longer, that is not the other one's silence

        private readonly float lateAfter, goneAfter, loadingLimit;

        public PartnerWatch(float lateAfter, float goneAfter, float loadingLimit)
        {
            this.lateAfter = lateAfter;
            this.goneAfter = goneAfter;
            this.loadingLimit = loadingLimit;
        }

        /// <summary>There is somebody to watch.</summary>
        public bool IsOn { get; private set; }
        /// <summary>Where the other window was when it was last heard of.</summary>
        public PlayerPhase Phase { get; private set; }
        /// <summary>Since it was last heard of, s.</summary>
        public float Silence { get; private set; }
        /// <summary>Long enough for the player to wonder why the other one stands still.</summary>
        public bool IsLate { get; private set; }
        /// <summary>It will not come back.</summary>
        public bool IsGone { get; private set; }
        /// <summary>Somebody else knocks. Whoever is silent for this long has most likely been closed, and it is the same player again.</summary>
        public bool MayBeReplaced => IsOn && Silence > (Phase == PlayerPhase.Loading ? goneAfter : lateAfter);

        /// <summary>The other window is let in, or this one is. It has to load first.</summary>
        public void Begin()
        {
            IsOn = true;
            Phase = PlayerPhase.Loading;
            Silence = 0f;
            IsLate = IsGone = false;
        }

        public void End() => IsOn = IsLate = IsGone = false;

        public void Hear(PlayerPhase phase)
        {
            Phase = phase;
            Silence = 0f;
            IsLate = false;
        }

        /// <summary>Call once a frame, after the messages of that frame were read.</summary>
        public void Tick(float seconds, PlayerPhase own)
        {
            if (!IsOn)
            {
                return;
            }
            Silence += Mathf.Min(seconds, LongestStep);
            bool canAnswer = own == Phase && own != PlayerPhase.Loading;
            IsLate = canAnswer && Silence > lateAfter;
            IsGone = Silence > (canAnswer ? goneAfter : loadingLimit);
        }
    }
}
