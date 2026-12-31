using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Looks for a way on foot round furniture, walls and quays, for somebody who got stuck on the straight one. There is one for
    /// the whole town: it feels its way over a grid, a few places at a time so that no frame gets long, for one person after the other.
    /// </summary>
    public sealed class WayFinder
    {
        private const int Side = 160;                   // cells; with their size this is how far apart start and goal may be
        private const float Cell = 0.4f;                // m
        private const int ChecksPerStep = 100;          // places felt with physics, at most a few more
        private const float Forgotten = 0.5f;           // s; whoever has not asked for so long has given up
        private const float StepHeight = 0.3f, HeadHeight = 1.5f, Room = 0.3f, AnkleHeight = 0.24f, AnkleRoom = 0.18f;
        private const float EdgeCost = 1.5f;            // m; what they would walk not to stumble over the foot of a post

        private static readonly int Obstacles = Layers.World | (1 << Layers.Prop) | (1 << Layers.Cart) | (1 << Layers.Ape);

        private readonly List<int> open = new List<int>();
        private float[] cost, total, height;
        private int[] cameFrom, round;
        private bool[] isDone;

        private object asker;
        private Vector3 corner, goal;
        private float reach, askedAt;
        private int search, first, checks;

        public enum Answer
        {
            Searching,
            Found,
            None
        }

        /// <summary>Asked again every physics step until there is an answer. The way ends within reach of the goal.</summary>
        public Answer Find(object who, Vector3 from, Vector3 to, float within, List<Vector3> way)
        {
            if (asker != who)
            {
                if (asker != null && Time.time - askedAt < Forgotten)
                {
                    return Answer.Searching;            // somebody else's turn
                }
                Begin(who, from, to, within);
            }
            askedAt = Time.time;
            for (checks = 0; checks < ChecksPerStep;)
            {
                if (open.Count == 0)
                {
                    asker = null;
                    return Answer.None;
                }
                int at = TakeBest();
                if (IsGoal(at))
                {
                    Trace(at, way);
                    asker = null;
                    return Answer.Found;
                }
                Spread(at);
            }
            return Answer.Searching;
        }

        private void Begin(object who, Vector3 from, Vector3 to, float within)
        {
            if (cost == null)
            {
                cost = new float[Side * Side];
                total = new float[Side * Side];
                height = new float[Side * Side];
                cameFrom = new int[Side * Side];
                round = new int[Side * Side];
                isDone = new bool[Side * Side];
            }
            asker = who;
            goal = to;
            reach = within;
            search++;
            open.Clear();
            Vector3 middle = (from + to) * 0.5f;
            // the grid lies so that the start is exactly on one of its places
            int x = Mathf.RoundToInt((from.x - middle.x) / Cell) + Side / 2, z = Mathf.RoundToInt((from.z - middle.z) / Cell) + Side / 2;
            corner = new Vector3(from.x - x * Cell, 0f, from.z - z * Cell);
            if (x < 0 || z < 0 || x >= Side || z >= Side)
            {
                return;
            }
            first = z * Side + x;
            Reach(first, -1, 0f, from.y);
        }

        private Vector3 PlaceOf(int at)
        {
            return new Vector3(corner.x + at % Side * Cell, height[at], corner.z + at / Side * Cell);
        }

        private bool IsGoal(int at)
        {
            Vector3 place = PlaceOf(at);
            float x = place.x - goal.x, z = place.z - goal.z;
            return x * x + z * z < reach * reach && Mathf.Abs(place.y - goal.y) < 1f;
        }

        private void Reach(int at, int from, float newCost, float ground)
        {
            round[at] = search;
            isDone[at] = false;
            cameFrom[at] = from;
            cost[at] = newCost;
            height[at] = ground;
            Vector3 place = PlaceOf(at);
            total[at] = newCost + new Vector2(place.x - goal.x, place.z - goal.z).magnitude;
            open.Add(at);
            for (int i = open.Count - 1; i > 0;)
            {
                int up = (i - 1) / 2;
                if (total[open[up]] <= total[open[i]])
                {
                    break;
                }
                (open[up], open[i]) = (open[i], open[up]);
                i = up;
            }
        }

        private int TakeBest()
        {
            int best = open[0], last = open.Count - 1;
            open[0] = open[last];
            open.RemoveAt(last);
            for (int i = 0; ;)
            {
                int low = i * 2 + 1;
                if (low >= last)
                {
                    return best;
                }
                if (low + 1 < last && total[open[low + 1]] < total[open[low]])
                {
                    low++;
                }
                if (total[open[i]] <= total[open[low]])
                {
                    return best;
                }
                (open[low], open[i]) = (open[i], open[low]);
                i = low;
            }
        }

        private void Spread(int at)
        {
            if (isDone[at])
            {
                return;
            }
            isDone[at] = true;
            int x = at % Side, z = at / Side;
            for (int k = -1; k <= 1; k++)
            {
                for (int i = -1; i <= 1; i++)
                {
                    int next = at + k * Side + i;
                    if (i == 0 && k == 0 || x + i < 0 || x + i >= Side || z + k < 0 || z + k >= Side)
                    {
                        continue;
                    }
                    bool isKnown = round[next] == search;
                    float further = cost[at] + (i != 0 && k != 0 ? Cell * 1.414f : Cell);
                    if (isKnown && (isDone[next] || cost[next] <= further) || !CanStand(next, height[at], out float ground, out bool isEdge))
                    {
                        continue;
                    }
                    further += isEdge ? EdgeCost : 0f;
                    if (!isKnown || further < cost[next])
                    {
                        Reach(next, at, further, ground);
                    }
                }
            }
        }

        private bool CanStand(int at, float before, out float ground, out bool isEdge)
        {
            Vector3 place = new Vector3(corner.x + at % Side * Cell, before, corner.z + at / Side * Cell);
            ground = before;
            isEdge = false;
            checks++;
            if (!Physics.Raycast(place + Vector3.up, Vector3.down, out RaycastHit hit, 1f + StepHeight, Layers.World, QueryTriggerInteraction.Ignore) || hit.point.y > before + StepHeight)
            {
                return false;
            }
            ground = hit.point.y;
            place.y = ground;
            if (Physics.CheckCapsule(place + Vector3.up * (StepHeight + Room), place + Vector3.up * (HeadHeight - Room), Room, Obstacles, QueryTriggerInteraction.Ignore)
                || Physics.CheckSphere(place + Vector3.up * AnkleHeight, AnkleRoom, 1 << Layers.Prop, QueryTriggerInteraction.Ignore))
            {
                round[at] = search;         // nobody needs to feel there again
                isDone[at] = true;
                return false;
            }
            isEdge = Physics.CheckSphere(place + Vector3.up * (Room + 0.05f), Room, Layers.World, QueryTriggerInteraction.Ignore);
            return true;
        }

        private void Trace(int at, List<Vector3> way)
        {
            way.Clear();
            for (; at != first; at = cameFrom[at])
            {
                way.Add(PlaceOf(at));
            }
            way.Reverse();
        }
    }
}
