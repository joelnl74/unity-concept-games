using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The party goes down together: the open stair waits for every player who stands, but never longer than some seconds.
    /// Who is down gets up on the next floor, and the computer friends come along by themselves.
    /// </summary>
    public sealed class StairGathering
    {
        private float waitedSeconds;
        private float patience;

        /// <summary>Players at the stair.</summary>
        public int Here { get; private set; }

        /// <summary>Players the stair waits for, those at the stair included.</summary>
        public int People { get; private set; }
        public bool IsWaiting => Here > 0 && Here < People;
        public float SecondsLeft => Mathf.Max(0f, patience - waitedSeconds);

        /// <summary>True when the party goes.</summary>
        public bool Tick(Mage[] mages, in FloorSettings floor, float waitSeconds, float deltaSeconds)
        {
            patience = waitSeconds;
            Here = 0;
            People = 0;
            foreach (Mage mage in mages)
            {
                if (!mage.IsHuman || mage.IsDown)
                {
                    continue;
                }
                People++;
                Here += IsAt(mage, floor) ? 1 : 0;
            }
            if (Here == 0)
            {
                waitedSeconds = 0f;
                return false;
            }
            waitedSeconds += deltaSeconds;
            return Here == People || waitedSeconds >= waitSeconds;
        }

        /// <summary>Nobody waits at a stair that is not open.</summary>
        public void Clear()
        {
            Here = 0;
            People = 0;
            waitedSeconds = 0f;
        }

        public static bool IsAt(Mage mage, in FloorSettings floor)
        {
            return (mage.Position - floor.Stair).sqrMagnitude <= floor.StairReach * floor.StairReach;
        }
    }
}
