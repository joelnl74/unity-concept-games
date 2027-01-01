using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Decides when the next enemy comes through which door of the room.</summary>
    public sealed class WaveDirector
    {
        private const float LargestCredit = 3f;

        private readonly float doorSpread;
        private readonly EnemyCrowd crowd;
        private readonly System.Random random;
        private RoomSettings room;
        private SwarmWave left;
        private int toSpawn;
        private int firstDoor;
        private int nextFirstDoor;
        private float spawnCredit;

        public WaveDirector(in RoomSettings room, float doorSpread, EnemyCrowd crowd, System.Random random)
        {
            this.doorSpread = doorSpread;
            this.crowd = crowd;
            this.random = random;
            Enter(room);
        }

        /// <summary>The wave that is on, from 0. Before the first one in a room it is -1.</summary>
        public int Current { get; private set; }
        public int Count => room.waves.Length;
        public int Remaining => toSpawn + crowd.SkeletonCount;
        public bool HasMore => Current + 1 < Count;

        public void Enter(in RoomSettings nextRoom)
        {
            room = nextRoom;
            Current = -1;
            toSpawn = 0;
            nextFirstDoor = PickFirstDoor();
        }

        public void BeginNext()
        {
            Current++;
            left = room.waves[Current];
            toSpawn = left.total;
            firstDoor = nextFirstDoor;
            nextFirstDoor = PickFirstDoor();
            spawnCredit = 1f;
        }

        /// <summary>Plain skeletons on top of the wave.</summary>
        public void Call(int count) => toSpawn += count;

        /// <summary>Nobody else comes in this wave.</summary>
        public void StopWave() => toSpawn = 0;

        /// <summary>Whether enemies of the next wave come through this door.</summary>
        public bool WillUse(int door)
        {
            int count = room.doors.Length;
            return HasMore && (door - nextFirstDoor + count) % count < DoorsOf(room.waves[Current + 1]);
        }

        public void Tick(float deltaSeconds)
        {
            spawnCredit = Mathf.Min(spawnCredit + left.perSecond * deltaSeconds, LargestCredit);
            while (spawnCredit >= 1f && toSpawn > 0 && crowd.SkeletonCount < left.atOnce)
            {
                EnemyKind kind = PickKind();
                if (!crowd.TrySpawn(kind == EnemyKind.Boss ? room.bossPlace : PickPlace(), kind))
                {
                    return;
                }
                spawnCredit -= 1f;
                toSpawn--;
            }
        }

        /// <summary>A boss comes first. The other special ones are spread evenly over what is still to come.</summary>
        private EnemyKind PickKind()
        {
            if (left.bosses > 0)
            {
                left.bosses--;
                return EnemyKind.Boss;
            }
            int pick = random.Next(toSpawn);
            if (IsPicked(ref pick, ref left.brutes))
            {
                return EnemyKind.Brute;
            }
            if (IsPicked(ref pick, ref left.runners))
            {
                return EnemyKind.Runner;
            }
            if (IsPicked(ref pick, ref left.archers))
            {
                return EnemyKind.Archer;
            }
            return IsPicked(ref pick, ref left.bombers) ? EnemyKind.Bomber : EnemyKind.Skeleton;
        }

        private static bool IsPicked(ref int pick, ref int count)
        {
            if (pick >= 0 && pick < count)
            {
                count--;
                pick = -1;
                return true;
            }
            pick -= count;
            return false;
        }

        private Vector2 PickPlace()
        {
            Vector2 door = room.doors[(firstDoor + random.Next(DoorsOf(left))) % room.doors.Length];
            var offset = new Vector2((float)random.NextDouble() * 2f - 1f, (float)random.NextDouble() * 2f - 1f);
            return door + offset * doorSpread;
        }

        private int PickFirstDoor() => random.Next(room.doors.Length);

        private int DoorsOf(in SwarmWave wave) => wave.doors > 0 ? Mathf.Min(wave.doors, room.doors.Length) : room.doors.Length;
    }
}
