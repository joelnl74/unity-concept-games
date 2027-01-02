using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Which cells of a dungeon floor can be walked on, by whom, and how much room there is around each.
    /// The middle of the floor is (0, 0).
    /// </summary>
    public sealed class WalkGrid
    {
        public const char Wall = '0';
        public const char Everybody = '1';
        public const char EnemiesOnly = '2';

        /// <summary>Nobody walks here, but spells and arrows go over it.</summary>
        public const char LowThing = '3';

        private const float FarthestRoom = 2f;
        private const float HalfDiagonal = 0.71f;
        private const int PushRounds = 2;
        private const float EdgeMargin = 0.01f;

        /// <summary>A body of this size has to be able to walk out of every place, metres.</summary>
        private const float BodyRadius = 0.4f;
        private const int SearchRings = 10;

        private readonly char[] cells;
        private readonly bool[] kerbs;
        private readonly float[] roomForEnemies;
        private readonly float[] roomForMages;

        /// <param name="rows">The top row first, one sign per cell.</param>
        /// <param name="kerbRows">The same for raised stone: 1 where nothing lies on the floor. Null: nowhere.</param>
        public WalkGrid(string[] rows, float cellSize, string[] kerbRows = null)
        {
            CellSize = cellSize;
            Width = rows[0].Length;
            Height = rows.Length;
            cells = new char[Width * Height];
            kerbs = new bool[cells.Length];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    cells[y * Width + x] = rows[Height - 1 - y][x];
                    kerbs[y * Width + x] = kerbRows != null && kerbRows.Length == Height && kerbRows[Height - 1 - y][x] == Everybody;
                }
            }
            // For mages first: what they cannot leave is closed for everybody
            ClosePockets(true);
            ClosePockets(false);
            roomForEnemies = MeasureRoom(false);
            roomForMages = MeasureRoom(true);
        }

        /// <summary>The same floor with these parts walled up. Corners were closed before, so the smaller part stays a floor.</summary>
        private WalkGrid(WalkGrid other, Rect[] walls)
        {
            CellSize = other.CellSize;
            Width = other.Width;
            Height = other.Height;
            cells = (char[])other.cells.Clone();
            kerbs = other.kerbs;
            roomForEnemies = (float[])other.roomForEnemies.Clone();
            roomForMages = (float[])other.roomForMages.Clone();
            for (int cell = 0; cell < cells.Length; cell++)
            {
                foreach (Rect wall in walls)
                {
                    cells[cell] = wall.Contains(MiddleOf(cell)) ? Wall : cells[cell];
                }
            }
            int reach = Mathf.CeilToInt(FarthestRoom / CellSize);
            foreach (Rect wall in walls)
            {
                var near = new Rect(wall.min - Vector2.one * (FarthestRoom + CellSize), wall.size + Vector2.one * (2f * (FarthestRoom + CellSize)));
                for (int cell = 0; cell < cells.Length; cell++)
                {
                    if (near.Contains(MiddleOf(cell)))
                    {
                        roomForEnemies[cell] = IsOpen(cell, false) ? MeasureRoomAt(cell, reach, false) : 0f;
                        roomForMages[cell] = IsOpen(cell, true) ? MeasureRoomAt(cell, reach, true) : 0f;
                    }
                }
            }
        }

        public int Width { get; }
        public int Height { get; }
        public int Count => cells.Length;
        public float CellSize { get; }
        public Vector2 HalfSize => new Vector2(Width, Height) * (CellSize * 0.5f);

        /// <summary>A new floor. This one does not change.</summary>
        public WalkGrid WithWalls(Rect[] walls) => new WalkGrid(this, walls);

        /// <summary>-1 outside the floor.</summary>
        public int CellAt(Vector2 point)
        {
            Vector2 place = (point + HalfSize) / CellSize;
            int x = Mathf.FloorToInt(place.x);
            int y = Mathf.FloorToInt(place.y);
            return IsInside(x, y) ? y * Width + x : -1;
        }

        public Vector2 MiddleOf(int cell)
        {
            return new Vector2(cell % Width + 0.5f, cell / Width + 0.5f) * CellSize - HalfSize;
        }

        /// <summary>From the middle of this cell to the closest thing that stops a body, metres. It counts to two metres.</summary>
        public float RoomAt(int cell, bool isMage) => cell < 0 ? 0f : (isMage ? roomForMages : roomForEnemies)[cell];

        /// <summary>Whether an arrow or a spell stops here.</summary>
        public bool StopsShots(Vector2 point)
        {
            int cell = CellAt(point);
            return cell < 0 || cells[cell] == Wall;
        }

        /// <summary>The raised stone around a pool. You can walk on it, but puddles stay beside it.</summary>
        public bool IsKerb(int cell) => kerbs[cell];

        /// <summary>The closest place where a body of this size fits.</summary>
        public Vector2 KeepInside(Vector2 position, float radius, bool isMage)
        {
            int cell = CellAt(position);
            if (RoomAt(cell, isMage) >= radius + CellSize * HalfDiagonal)
            {
                return position;
            }
            if (cell < 0 || !IsOpen(cell, isMage))
            {
                int open = FindNearest(position, 0.01f, isMage);
                if (open < 0)
                {
                    return position;
                }
                // Just inside: on the edge itself there is no direction to push in
                position = Vector2.MoveTowards(ClosestIn(open, position), MiddleOf(open), EdgeMargin);
            }
            for (int i = 0; i < PushRounds; i++)
            {
                position = PushOut(position, radius, isMage);
            }
            return position;
        }

        /// <summary>The closest cell with at least this much room, or -1 when there is none near.</summary>
        public int FindNearest(Vector2 from, float room, bool isMage)
        {
            Vector2 place = (from + HalfSize) / CellSize;
            int middleX = Mathf.FloorToInt(place.x);
            int middleY = Mathf.FloorToInt(place.y);
            int found = -1;
            float best = float.MaxValue;
            for (int ring = 0; ring <= SearchRings && found < 0; ring++)
            {
                for (int y = middleY - ring; y <= middleY + ring; y++)
                {
                    // Only the edge of the square is new
                    int step = y == middleY - ring || y == middleY + ring ? 1 : Mathf.Max(1, ring * 2);
                    for (int x = middleX - ring; x <= middleX + ring; x += step)
                    {
                        int cell = IsInside(x, y) ? y * Width + x : -1;
                        if (RoomAt(cell, isMage) < room)
                        {
                            continue;
                        }
                        float distance = (MiddleOf(cell) - from).sqrMagnitude;
                        if (distance < best)
                        {
                            best = distance;
                            found = cell;
                        }
                    }
                }
            }
            return found;
        }

        private bool IsInside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        private bool IsOpen(int cell, bool isMage) => cells[cell] == Everybody || (!isMage && cells[cell] == EnemiesOnly);

        private Vector2 PushOut(Vector2 position, float radius, bool isMage)
        {
            Vector2 low = (position + HalfSize - Vector2.one * radius) / CellSize;
            Vector2 high = (position + HalfSize + Vector2.one * radius) / CellSize;
            for (int y = Mathf.FloorToInt(low.y); y <= Mathf.FloorToInt(high.y); y++)
            {
                for (int x = Mathf.FloorToInt(low.x); x <= Mathf.FloorToInt(high.x); x++)
                {
                    if (IsInside(x, y) && IsOpen(y * Width + x, isMage))
                    {
                        continue;
                    }
                    Vector2 away = position - ClosestIn(x, y, position);
                    float distance = away.magnitude;
                    if (distance > 0.0001f && distance < radius)
                    {
                        position += away * ((radius - distance) / distance);
                    }
                }
            }
            return position;
        }

        private Vector2 ClosestIn(int cell, Vector2 point) => ClosestIn(cell % Width, cell / Width, point);

        private Vector2 ClosestIn(int x, int y, Vector2 point)
        {
            Vector2 low = new Vector2(x, y) * CellSize - HalfSize;
            return new Vector2(Mathf.Clamp(point.x, low.x, low.x + CellSize), Mathf.Clamp(point.y, low.y, low.y + CellSize));
        }

        /// <summary>
        /// A hard push can put somebody in a corner behind things that has no way out. Such corners become things
        /// themselves: you cannot walk there, spells still go over it.
        /// </summary>
        private void ClosePockets(bool isMage)
        {
            float[] room = MeasureRoom(isMage);
            var parts = new int[cells.Length];
            var waiting = new Stack<int>();
            int largest = 0;
            int largestSize = 0;
            int part = 0;
            for (int cell = 0; cell < cells.Length; cell++)
            {
                if (room[cell] < BodyRadius || parts[cell] != 0)
                {
                    continue;
                }
                part++;
                int size = Mark(cell, part, room, parts, waiting);
                if (size > largestSize)
                {
                    largestSize = size;
                    largest = part;
                }
            }
            for (int cell = 0; cell < cells.Length; cell++)
            {
                if (parts[cell] != 0 && parts[cell] != largest)
                {
                    cells[cell] = LowThing;
                }
            }
        }

        private int Mark(int first, int part, float[] room, int[] parts, Stack<int> waiting)
        {
            int size = 0;
            parts[first] = part;
            waiting.Push(first);
            while (waiting.Count > 0)
            {
                int cell = waiting.Pop();
                size++;
                int x = cell % Width;
                int y = cell / Width;
                Reach(x + 1, y, part, room, parts, waiting);
                Reach(x - 1, y, part, room, parts, waiting);
                Reach(x, y + 1, part, room, parts, waiting);
                Reach(x, y - 1, part, room, parts, waiting);
            }
            return size;
        }

        private void Reach(int x, int y, int part, float[] room, int[] parts, Stack<int> waiting)
        {
            int cell = y * Width + x;
            if (IsInside(x, y) && parts[cell] == 0 && room[cell] >= BodyRadius)
            {
                parts[cell] = part;
                waiting.Push(cell);
            }
        }

        private float[] MeasureRoom(bool isMage)
        {
            var room = new float[cells.Length];
            int reach = Mathf.CeilToInt(FarthestRoom / CellSize);
            for (int cell = 0; cell < cells.Length; cell++)
            {
                room[cell] = IsOpen(cell, isMage) ? MeasureRoomAt(cell, reach, isMage) : 0f;
            }
            return room;
        }

        private float MeasureRoomAt(int cell, int reach, bool isMage)
        {
            Vector2 middle = MiddleOf(cell);
            float nearest = FarthestRoom * FarthestRoom;
            int middleX = cell % Width;
            int middleY = cell / Width;
            for (int y = middleY - reach; y <= middleY + reach; y++)
            {
                for (int x = middleX - reach; x <= middleX + reach; x++)
                {
                    if (!IsInside(x, y) || !IsOpen(y * Width + x, isMage))
                    {
                        nearest = Mathf.Min(nearest, (ClosestIn(x, y, middle) - middle).sqrMagnitude);
                    }
                }
            }
            return Mathf.Sqrt(nearest);
        }
    }
}
