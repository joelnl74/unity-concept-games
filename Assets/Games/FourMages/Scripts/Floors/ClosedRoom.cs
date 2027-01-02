using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A room with its doors shut: the floor as it is then, and what is inside. It never changes.</summary>
    public sealed class ClosedRoom
    {
        private const int PlacesInARow = 4;
        private const int Rows = 3;
        private const float PlaceWidth = 1f;

        /// <summary>Between the door and somebody who is set down behind it, metres.</summary>
        private const float Gap = 0.3f;

        private readonly DoorSettings[] doors;
        private readonly bool[] inside;

        /// <param name="open">The floor with every door open. It stays as it is.</param>
        /// <param name="middle">Any place inside the room.</param>
        public ClosedRoom(WalkGrid open, DoorSettings[] doors, Vector2 middle)
        {
            this.doors = doors;
            Grid = open.WithWalls(System.Array.ConvertAll(doors, door => door.opening));
            inside = new bool[Grid.Count];
            Spread(Grid.FindNearest(middle, Grid.CellSize, false));
        }

        /// <summary>The whole floor, with a wall in every opening of this room.</summary>
        public WalkGrid Grid { get; }

        public IReadOnlyList<DoorSettings> Doors => doors;

        /// <summary>False in a doorway.</summary>
        public bool IsInside(Vector2 place)
        {
            int cell = Grid.CellAt(place);
            return cell >= 0 && inside[cell];
        }

        /// <summary>Just behind the nearest door. Who stands in the doorway goes straight on.</summary>
        /// <param name="number">Different for everybody, so that they do not land on one spot.</param>
        public Vector2 PlaceBehindDoor(Vector2 from, int number, float radius, bool isMage)
        {
            DoorSettings door = NearestDoor(from);
            Rect opening = door.opening;
            Vector2 along = new Vector2(Mathf.Abs(door.inward.y), Mathf.Abs(door.inward.x));
            int row = 0;
            Vector2 start = from;
            if (!opening.Contains(from))
            {
                row = number / PlacesInARow % Rows;
                start = opening.center + along * ((number % PlacesInARow - (PlacesInARow - 1) * 0.5f) * PlaceWidth);
            }
            float halfDepth = Mathf.Abs(Vector2.Dot(opening.size, door.inward)) * 0.5f;
            float passed = Vector2.Dot(start - opening.center, door.inward);
            Vector2 behind = start + door.inward * (halfDepth - passed + radius + Gap + row * PlaceWidth);
            return Grid.KeepInside(behind, radius, isMage);
        }

        private DoorSettings NearestDoor(Vector2 from)
        {
            DoorSettings nearest = doors[0];
            float best = float.MaxValue;
            foreach (DoorSettings door in doors)
            {
                Rect opening = door.opening;
                var closest = new Vector2(Mathf.Clamp(from.x, opening.xMin, opening.xMax), Mathf.Clamp(from.y, opening.yMin, opening.yMax));
                float distance = (closest - from).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = door;
                }
            }
            return nearest;
        }

        private void Spread(int first)
        {
            var waiting = new Stack<int>();
            Reach(first, waiting);
            while (waiting.Count > 0)
            {
                int cell = waiting.Pop();
                int x = cell % Grid.Width;
                Reach(x + 1 < Grid.Width ? cell + 1 : -1, waiting);
                Reach(x > 0 ? cell - 1 : -1, waiting);
                Reach(cell + Grid.Width < Grid.Count ? cell + Grid.Width : -1, waiting);
                Reach(cell - Grid.Width, waiting);
            }
        }

        private void Reach(int cell, Stack<int> waiting)
        {
            if (cell >= 0 && !inside[cell] && Grid.RoomAt(cell, false) > 0f)
            {
                inside[cell] = true;
                waiting.Push(cell);
            }
        }
    }
}
