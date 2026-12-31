using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// What it does while it stands and waits, one round after the other: a while on all fours, up on two feet to look round, a scratch
    /// somewhere, down again. How long, where and with which hand looks like chance, but comes from nothing but the number it began with,
    /// the number of the round and what it wears, so every window that sees it standing for as long shows the same without being told.
    /// </summary>
    public sealed class IdleRounds
    {
        private const int Pause = 1, Which = 2, WithHand = 3;       // three different chances per round

        private int seed, number;
        private float from, standsAt, momentAt, until;
        private ActClip last;

        /// <summary>The scratch at the end of this round, null for none.</summary>
        public ActClip Moment { get; private set; }
        public bool IsOtherHand { get; private set; }

        /// <summary>It has just begun to wait. The same number gives the same rounds.</summary>
        public void Begin(int with, OrangutanClips clips, BodyCover covered)
        {
            seed = with;
            number = 0;
            until = 0f;
            last = Moment = null;
            Next(clips, covered);
        }

        /// <summary>What it does after so many seconds of waiting. Null while it is on all fours.</summary>
        public ActClip At(float seconds, OrangutanClips clips, BodyCover covered, out float age, out bool isMirrored)
        {
            while (seconds >= until)
            {
                last = Moment;
                number++;
                Next(clips, covered);
            }
            age = 0f;
            isMirrored = false;
            if (seconds < standsAt)
            {
                return null;
            }
            if (Moment != null && seconds >= momentAt)
            {
                age = seconds - momentAt;
                isMirrored = IsOtherHand;
                return Moment;
            }
            // looks round so that it is through just when the scratch begins: that starts where this one ends
            age = Mathf.Repeat(clips.Idle.Seconds - (momentAt - seconds), clips.Idle.Seconds);
            return clips.Idle;
        }

        /// <summary>For pictures and tests: from now on it stands for so long, then does this. Afterwards the rounds go on as ever.</summary>
        public void Put(ActClip moment, bool isOtherHand, float now, float standing)
        {
            Moment = moment;
            IsOtherHand = isOtherHand;
            from = standsAt = now;
            momentAt = now + standing;
            until = momentAt + (moment != null ? moment.Seconds : 0f);
        }

        private void Next(OrangutanClips clips, BodyCover covered)
        {
            from = until;
            // the first one comes soon, so that it is seen at all
            float pause = number == 0 ? clips.EverySeconds.x : Mathf.Lerp(clips.EverySeconds.x, clips.EverySeconds.y, Chance(Pause));
            standsAt = from + pause * (1f - clips.StandingShare);
            momentAt = from + pause;
            Moment = Choose(clips, covered);
            IsOtherHand = Moment != null && Chance(WithHand) < clips.OtherHandShare;
            until = momentAt + (Moment != null ? Moment.Seconds : 0f);
        }

        /// <summary>One of those it can do in what it wears, never the same twice in a row.</summary>
        private ActClip Choose(OrangutanClips clips, BodyCover covered)
        {
            int count = 0;
            for (int i = 0; i < clips.IdleMoments.Count; i++)
            {
                count += IsPossible(clips.IdleMoments[i], covered) ? 1 : 0;
            }
            int left = Mathf.Min(Mathf.FloorToInt(Chance(Which) * count), count - 1);
            for (int i = 0; i < clips.IdleMoments.Count; i++)
            {
                if (IsPossible(clips.IdleMoments[i], covered) && left-- == 0)
                {
                    return clips.IdleMoments[i];
                }
            }
            return null;
        }

        private bool IsPossible(ActClip one, BodyCover covered) => one != last && (one.NotWhenCovered & covered) == 0;

        /// <summary>0 to 1, always the same for the same round.</summary>
        private float Chance(int what)
        {
            unchecked
            {
                uint mixed = (uint)seed * 0x9E3779B1u + (uint)number * 0x85EBCA77u + (uint)what * 0xC2B2AE3Du;
                mixed = (mixed ^ (mixed >> 15)) * 0x2C1B3C6Du;
                mixed = (mixed ^ (mixed >> 12)) * 0x297A2D39u;
                return (mixed ^ (mixed >> 15)) / 4294967296f;
            }
        }
    }
}
