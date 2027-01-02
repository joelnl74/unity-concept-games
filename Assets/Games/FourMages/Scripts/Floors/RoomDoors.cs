using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The doors of the room a fight is in. They wait for the party, as the stairs do, but never longer than some
    /// seconds: then everybody who is still outside is set down inside. They open when the fight is over.
    /// </summary>
    public sealed class RoomDoors
    {
        private readonly Arena arena;
        private readonly EnemyCrowd crowd;
        private readonly Mage[] mages;
        private WalkGrid open;
        private float waitedSeconds;
        private float patience;

        public RoomDoors(Arena arena, EnemyCrowd crowd, Mage[] mages)
        {
            this.arena = arena;
            this.crowd = crowd;
            this.mages = mages;
        }

        /// <summary>The room of this fight. Null when it has no doors.</summary>
        public ClosedRoom Room { get; private set; }
        public bool AreShut { get; private set; }

        /// <summary>Players inside.</summary>
        public int Here { get; private set; }

        /// <summary>Players the doors wait for, those inside included.</summary>
        public int People { get; private set; }

        /// <summary>A player is still outside.</summary>
        public bool IsWaiting => Room != null && !AreShut && Here < People;
        public float SecondsLeft => Mathf.Max(0f, patience - waitedSeconds);

        /// <summary>A fight in this room has begun.</summary>
        public void Begin(ClosedRoom room)
        {
            Room = room;
            open = arena.Grid;
            waitedSeconds = 0f;
            CountPeople();
            // It would take the fight along to another room
            arena.KeepBossIn(room.Grid);
        }

        /// <summary>True when the doors shut in this step.</summary>
        /// <param name="waitSeconds">The longest wait, for players and for enemies of another fight.</param>
        /// <param name="friendSeconds">The same for the friends of the computer.</param>
        /// <param name="safeSeconds">Who is set down inside cannot be hurt for so long.</param>
        public bool Tick(float waitSeconds, float friendSeconds, float safeSeconds, float deltaSeconds)
        {
            if (Room == null || AreShut)
            {
                return false;
            }
            patience = waitSeconds;
            waitedSeconds += deltaSeconds;
            CountPeople();
            bool areOthersIn = !IsAnEnemyOutside() && (waitedSeconds >= friendSeconds || !IsAFriendOutside());
            if (waitedSeconds < waitSeconds && (Here < People || !areOthersIn))
            {
                return false;
            }
            Shut(safeSeconds);
            return true;
        }

        /// <summary>True when they were shut.</summary>
        public bool Open()
        {
            bool wereShut = AreShut;
            if (Room != null)
            {
                arena.Use(open);
            }
            Clear();
            return wereShut;
        }

        /// <summary>The party is on another floor.</summary>
        public void Clear()
        {
            Room = null;
            open = null;
            AreShut = false;
            Here = 0;
            People = 0;
            waitedSeconds = 0f;
        }

        /// <summary>Where somebody who would come in outside gets in while the doors are shut.</summary>
        public Vector2 EntranceFor(Vector2 place, int number)
        {
            return AreShut && !Room.IsInside(place) ? Room.PlaceBehindDoor(place, number, 0f, false) : place;
        }

        private void Shut(float safeSeconds)
        {
            AreShut = true;
            arena.Use(Room.Grid);
            foreach (Mage mage in mages)
            {
                if (!Room.IsInside(mage.Position))
                {
                    mage.Place(Room.PlaceBehindDoor(mage.Position, mage.Slot, mage.Radius, true));
                    mage.KeepSafe(safeSeconds);
                }
            }
            for (int i = 0; i < EnemyCrowd.Capacity; i++)
            {
                if (IsOutside(crowd.Enemies[i]))
                {
                    crowd.Place(i, Room.PlaceBehindDoor(crowd.Enemies[i].Position, i, crowd.Enemies[i].Radius, false));
                }
            }
        }

        private void CountPeople()
        {
            Here = 0;
            People = 0;
            foreach (Mage mage in mages)
            {
                if (mage.IsHuman && !mage.IsDown)
                {
                    People++;
                    Here += Room.IsInside(mage.Position) ? 1 : 0;
                }
            }
        }

        private bool IsAFriendOutside()
        {
            foreach (Mage mage in mages)
            {
                if (!mage.IsHuman && !mage.IsDown && !Room.IsInside(mage.Position))
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsAnEnemyOutside()
        {
            foreach (Enemy enemy in crowd.Enemies)
            {
                if (IsOutside(enemy))
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsOutside(in Enemy enemy) => enemy.IsAlive && !Room.IsInside(enemy.Position);
    }
}
