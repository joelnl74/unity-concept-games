using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The way to one place from everywhere on the floor, for bodies up to one size. Made once, a whole pack can
    /// follow it.
    /// </summary>
    public sealed class PathField
    {
        private const int Straight = 5;
        private const int Diagonal = 7;
        private const int LookAheadCells = 10;
        private const float LongestLook = 14f;
        private const float LookStep = 0.4f;

        /// <summary>A body that slides along a wall still counts as having a clear way.</summary>
        private const float SlideShare = 0.9f;

        private static readonly int[] StepX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] StepY = { 0, 0, 1, -1, 1, -1, 1, -1 };

        private WalkGrid grid;
        private readonly float radius;
        private readonly int[] costs;

        /// <summary>Cells to look at next, one list per cost. The dearest step is 7, so eight lists go round.</summary>
        private readonly List<int>[] open = new List<int>[Diagonal + 1];
        private int goalCell = -1;
        private bool isStale;
        private Vector2 goal;

        public PathField(WalkGrid grid, float radius)
        {
            this.grid = grid;
            this.radius = radius;
            costs = new int[grid.Count];
            for (int i = 0; i < open.Length; i++)
            {
                open[i] = new List<int>(256);
            }
        }

        /// <summary>A door opened or shut. The old ways stay until the next time it aims.</summary>
        public void Use(WalkGrid changed)
        {
            grid = changed;
            isStale = true;
        }

        /// <summary>Cheap while the place stays in the same cell.</summary>
        public void Aim(Vector2 place)
        {
            goal = place;
            int cell = grid.FindNearest(place, radius, false);
            if ((cell == goalCell && !isStale) || cell < 0)
            {
                return;
            }
            isStale = false;
            goalCell = cell;
            Fill();
        }

        /// <summary>False when there is no way at all.</summary>
        public bool CanReach(Vector2 from)
        {
            int cell = grid.FindNearest(from, radius, false);
            return cell >= 0 && goalCell >= 0 && costs[cell] < int.MaxValue;
        }

        /// <summary>Which way to walk now. Zero when there is no way, or when it is there.</summary>
        public Vector2 DirectionFrom(Vector2 from, bool isMage)
        {
            if ((goal - from).sqrMagnitude <= LongestLook * LongestLook && HasClearWay(from, goal, isMage))
            {
                return (goal - from).normalized;
            }
            int cell = grid.FindNearest(from, radius, false);
            if (cell < 0 || goalCell < 0 || costs[cell] == int.MaxValue)
            {
                return Vector2.zero;
            }
            // As far along the way as it can walk in a straight line, so nobody walks in steps
            Vector2 next = grid.MiddleOf(cell);
            for (int i = 0; i < LookAheadCells && cell != goalCell; i++)
            {
                cell = NextOf(cell);
                Vector2 place = grid.MiddleOf(cell);
                if (i > 0 && !HasClearWay(from, place, isMage))
                {
                    break;
                }
                next = place;
            }
            return (next - from).normalized;
        }

        private bool HasClearWay(Vector2 from, Vector2 to, bool isMage)
        {
            Vector2 way = to - from;
            float length = way.magnitude;
            float body = radius * SlideShare;
            for (float done = LookStep; done < length; done += LookStep)
            {
                Vector2 place = from + way * (done / length);
                if ((grid.KeepInside(place, body, isMage) - place).sqrMagnitude > 0.0001f)
                {
                    return false;
                }
            }
            return true;
        }

        private int NextOf(int cell)
        {
            int best = cell;
            for (int i = 0; i < StepX.Length; i++)
            {
                int other = Neighbour(cell, i);
                if (other >= 0 && costs[other] < costs[best])
                {
                    best = other;
                }
            }
            return best;
        }

        private void Fill()
        {
            for (int i = 0; i < costs.Length; i++)
            {
                costs[i] = int.MaxValue;
            }
            costs[goalCell] = 0;
            open[0].Add(goalCell);
            int waiting = 1;
            for (int cost = 0; waiting > 0; cost++)
            {
                List<int> now = open[cost % open.Length];
                foreach (int cell in now)
                {
                    if (costs[cell] == cost)
                    {
                        waiting += Spread(cell, cost);
                    }
                }
                waiting -= now.Count;
                now.Clear();
            }
        }

        private int Spread(int cell, int cost)
        {
            int added = 0;
            for (int i = 0; i < StepX.Length; i++)
            {
                int other = Neighbour(cell, i);
                int next = cost + (i < 4 ? Straight : Diagonal);
                if (other >= 0 && next < costs[other])
                {
                    costs[other] = next;
                    open[next % open.Length].Add(other);
                    added++;
                }
            }
            return added;
        }

        /// <summary>-1 when a body does not fit there, or would cut a corner.</summary>
        private int Neighbour(int cell, int step)
        {
            int x = cell % grid.Width;
            int y = cell / grid.Width;
            bool isFree = step < 4 || (Fits(x + StepX[step], y) && Fits(x, y + StepY[step]));
            return isFree && Fits(x + StepX[step], y + StepY[step])
                ? (y + StepY[step]) * grid.Width + x + StepX[step]
                : -1;
        }

        private bool Fits(int x, int y)
        {
            return x >= 0 && y >= 0 && x < grid.Width && y < grid.Height && grid.RoomAt(y * grid.Width + x, false) >= radius;
        }
    }
}
