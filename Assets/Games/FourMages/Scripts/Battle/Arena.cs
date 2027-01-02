using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The floor of the room the fight is in: who can stand where, and how to walk around things.</summary>
    public sealed class Arena
    {
        private const float LookAheadMetres = 1.5f;

        /// <summary>Shorter than the thinnest wall, so nobody is pushed past one.</summary>
        private const float PushStep = 0.25f;

        private RoomObstacle[] obstacles;

        /// <summary>The floor as it is for a boss. Null: the same as for everybody.</summary>
        private WalkGrid bossGrid;

        /// <param name="grid">Only on a dungeon floor: its walls. A room has straight sides and round things.</param>
        public Arena(in RoomSettings room, WalkGrid grid = null)
        {
            Enter(room, grid);
        }

        /// <summary>Null in a room.</summary>
        public WalkGrid Grid { get; private set; }

        public Vector2 HalfSize { get; private set; }

        public void Enter(in RoomSettings room, WalkGrid grid = null)
        {
            Use(grid);
            HalfSize = room.halfSize;
            obstacles = room.obstacles ?? new RoomObstacle[0];
        }

        /// <summary>A door opened or shut.</summary>
        public void Use(WalkGrid grid)
        {
            Grid = grid;
            bossGrid = null;
        }

        /// <summary>For a boss the doors are shut before they are for everybody else.</summary>
        public void KeepBossIn(WalkGrid grid) => bossGrid = grid;

        /// <summary>The closest place on the floor where a body of this size fits.</summary>
        public Vector2 KeepInside(Vector2 position, float radius, bool isMage = false)
        {
            if (Grid != null)
            {
                return Grid.KeepInside(position, radius, isMage);
            }
            foreach (RoomObstacle obstacle in obstacles)
            {
                float apart = obstacle.radius + radius;
                Vector2 away = position - obstacle.place;
                if (away.sqrMagnitude < apart * apart)
                {
                    Vector2 direction = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.down;
                    position = obstacle.place + direction * apart;
                }
            }
            return new Vector2(
                Mathf.Clamp(position.x, radius - HalfSize.x, HalfSize.x - radius),
                Mathf.Clamp(position.y, radius - HalfSize.y, HalfSize.y - radius));
        }

        /// <summary>
        /// Moves a body to the goal in small steps, and no further than the first wall. The closest free place to a
        /// goal inside a wall can be on the far side of it, so never use KeepInside for a push.
        /// </summary>
        public Vector2 Push(Vector2 from, Vector2 goal, float radius, bool isMage = false, bool isBoss = false)
        {
            Vector2 way = goal - from;
            int steps = Mathf.Max(1, Mathf.CeilToInt(way.magnitude / PushStep));
            for (int i = 0; i < steps; i++)
            {
                Vector2 wanted = from + way / steps;
                Vector2 next = isBoss && bossGrid != null ? bossGrid.KeepInside(wanted, radius, isMage) : KeepInside(wanted, radius, isMage);
                if ((next - from).magnitude > PushStep + radius)
                {
                    return from;
                }
                from = next;
            }
            return from;
        }

        /// <summary>True outside the floor and inside something that stands on it.</summary>
        public bool IsBlocked(Vector2 point) => Grid != null ? Grid.StopsShots(point) : KeepInside(point, 0f) != point;

        /// <summary>No wall of a dungeon floor is between them. In a room there are none.</summary>
        public bool CanSee(Vector2 from, Vector2 to)
        {
            Vector2 way = to - from;
            float distance = way.magnitude;
            return Grid == null || distance < 0.01f || ReachOf(from, way / distance, distance) >= distance;
        }

        /// <summary>How far a spell gets. Only the walls of a dungeon floor stop it.</summary>
        public float SpellReachOf(Vector2 from, Vector2 direction, float longest)
        {
            return Grid == null ? longest : ReachOf(from, direction, longest);
        }

        /// <summary>The same way, or along the side of something that stands in it.</summary>
        public Vector2 WalkAround(Vector2 from, Vector2 direction, float radius)
        {
            foreach (RoomObstacle obstacle in obstacles)
            {
                Vector2 toMiddle = obstacle.place - from;
                float apart = obstacle.radius + radius;
                float ahead = Vector2.Dot(toMiddle, direction);
                float aside = direction.x * toMiddle.y - direction.y * toMiddle.x;
                if (ahead > 0f && ahead < apart + LookAheadMetres && Mathf.Abs(aside) < apart)
                {
                    Vector2 along = Vector2.Perpendicular(toMiddle).normalized;
                    return aside > 0f ? -along : along;
                }
            }
            return direction;
        }

        /// <summary>How far a straight line gets before something stops it.</summary>
        public float ReachOf(Vector2 from, Vector2 direction, float longest)
        {
            const float Step = 0.25f;
            for (float reach = Step; reach < longest; reach += Step)
            {
                if (IsBlocked(from + direction * reach))
                {
                    return reach;
                }
            }
            return longest;
        }
    }
}
