using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The floor of the room the fight is in: who can stand where, and how to walk around things.</summary>
    public sealed class Arena
    {
        private const float LookAheadMetres = 1.5f;

        private RoomObstacle[] obstacles;

        public Arena(in RoomSettings room) => Enter(room);

        public Vector2 HalfSize { get; private set; }

        public void Enter(in RoomSettings room)
        {
            HalfSize = room.halfSize;
            obstacles = room.obstacles ?? new RoomObstacle[0];
        }

        /// <summary>The closest place on the floor where a body of this size fits.</summary>
        public Vector2 KeepInside(Vector2 position, float radius)
        {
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

        /// <summary>True outside the floor and inside something that stands on it.</summary>
        public bool IsBlocked(Vector2 point) => KeepInside(point, 0f) != point;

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
