using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Decides when the next skeleton comes through which door.</summary>
    public sealed class WaveDirector
    {
        private readonly SwarmSettings settings;
        private readonly EnemyCrowd crowd;
        private readonly System.Random random;
        private int toSpawn;
        private int runners;
        private int brutes;
        private int firstDoor;
        private int nextFirstDoor;
        private float spawnCredit;

        public WaveDirector(in SwarmSettings settings, EnemyCrowd crowd, System.Random random)
        {
            this.settings = settings;
            this.crowd = crowd;
            this.random = random;
            nextFirstDoor = random.Next(settings.Doors.Length);
        }

        /// <summary>The wave that is on, from 0. Before the first one it is -1.</summary>
        public int Current { get; private set; } = -1;
        public int Count => settings.Waves.Length;
        public int Remaining => toSpawn + crowd.SkeletonCount;
        public bool HasMore => Current + 1 < Count;

        public void BeginNext()
        {
            Current++;
            toSpawn = settings.Waves[Current].total;
            runners = settings.Waves[Current].runners;
            brutes = settings.Waves[Current].brutes;
            firstDoor = nextFirstDoor;
            nextFirstDoor = random.Next(settings.Doors.Length);
            spawnCredit = 1f;
        }

        /// <summary>Whether enemies of the next wave come through this door.</summary>
        public bool WillUse(int door)
        {
            int count = settings.Doors.Length;
            return HasMore && (door - nextFirstDoor + count) % count < DoorsOf(settings.Waves[Current + 1]);
        }

        public void Tick(float deltaSeconds)
        {
            SwarmWave wave = settings.Waves[Current];
            spawnCredit = Mathf.Min(spawnCredit + wave.perSecond * deltaSeconds, 3f);
            while (spawnCredit >= 1f && toSpawn > 0 && crowd.SkeletonCount < wave.atOnce)
            {
                if (!crowd.TrySpawn(PickPlace(wave), PickKind()))
                {
                    return;
                }
                spawnCredit -= 1f;
                toSpawn--;
            }
        }

        /// <summary>Spreads the special ones evenly over what is still to come.</summary>
        private EnemyKind PickKind()
        {
            int pick = random.Next(toSpawn);
            if (pick < brutes)
            {
                brutes--;
                return EnemyKind.Brute;
            }
            if (pick < brutes + runners)
            {
                runners--;
                return EnemyKind.Runner;
            }
            return EnemyKind.Skeleton;
        }

        private Vector2 PickPlace(in SwarmWave wave)
        {
            Vector2 door = settings.Doors[(firstDoor + random.Next(DoorsOf(wave))) % settings.Doors.Length];
            var offset = new Vector2((float)random.NextDouble() * 2f - 1f, (float)random.NextDouble() * 2f - 1f);
            return door + offset * settings.DoorSpread;
        }

        private int DoorsOf(in SwarmWave wave)
        {
            return wave.doors > 0 ? Mathf.Min(wave.doors, settings.Doors.Length) : settings.Doors.Length;
        }
    }
}
