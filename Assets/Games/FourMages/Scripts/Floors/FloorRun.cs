using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>How far the party is on a floor: which fights have begun, who still has to come, and whether the stair is open.</summary>
    public sealed class FloorRun
    {
        public const int ElementCount = 4;

        private readonly FloorSettings settings;
        private readonly EnemyCrowd crowd;
        private readonly System.Random random;
        private readonly bool[] hasBegun;

        /// <summary>Which way each fight goes in this run.</summary>
        private readonly int[] sets;
        private readonly List<Arrival> arrivals = new List<Arrival>(64);
        private float seconds;
        private bool owesBoon;

        /// <summary>The fight somebody ran into while others still chose an upgrade, or -1.</summary>
        private int noticed = -1;

        /// <param name="boons">The upgrades of the whole run. Null: this floor has its own.</param>
        public FloorRun(FloorSettings settings, EnemyCrowd crowd, System.Random random, PartyBoons boons = null)
        {
            this.settings = settings;
            this.crowd = crowd;
            this.random = random;
            hasBegun = new bool[settings.Encounters.Length];
            sets = new int[settings.Encounters.Length];
            DealSets();
            Boons = boons ?? new PartyBoons(settings.Boons, settings.BoonLockSeconds, settings.BoonWaitSeconds, random);
        }

        public PartyBoons Boons { get; }
        public bool IsChestOpen { get; private set; }

        /// <summary>Which way this fight goes in this run. 0 is the first way.</summary>
        public int SetOf(int encounter) => sets[encounter];

        /// <summary>The fight that began last, or -1 before the first.</summary>
        public int Current { get; private set; } = -1;
        public int Begun { get; private set; }

        public int FightsWon { get; private set; }

        /// <summary>How many fights of this floor are won, 0 to 1.</summary>
        public float WonShare => hasBegun.Length == 0 ? 0f : FightsWon / (float)hasBegun.Length;

        /// <summary>How many elements somebody has who plays a mage for the first time.</summary>
        public int OpenElements => Mathf.Min(ElementCount, settings.OpenElements + FightsWon);
        public int Remaining => arrivals.Count + crowd.SkeletonCount;
        public string FightTitle => Current < 0 ? string.Empty : settings.Encounters[Current].title;

        public bool IsStairOpen
        {
            get
            {
                for (int i = 0; i < hasBegun.Length; i++)
                {
                    if (settings.Encounters[i].guardsTheStair && !hasBegun[i])
                    {
                        return false;
                    }
                }
                return Remaining == 0;
            }
        }

        /// <summary>The part of the floor this place is in, or null between two parts.</summary>
        public string AreaAt(Vector2 place)
        {
            foreach (FloorArea area in settings.Areas)
            {
                if (area.rect.Contains(place))
                {
                    return area.title;
                }
            }
            return null;
        }

        /// <summary>
        /// After a fight: some give an upgrade. Who runs on into the next fight gets it when everything is over.
        /// </summary>
        public void Reward(Mage[] mages)
        {
            FightsWon = Begun;
            if (owesBoon)
            {
                owesBoon = false;
                Boons.Open(mages, false);
            }
        }

        /// <summary>True when a player reached the chest for the first time.</summary>
        public bool TryOpenChest(Mage[] mages)
        {
            if (IsChestOpen || settings.ChestReach <= 0f)
            {
                return false;
            }
            foreach (Mage mage in mages)
            {
                if (mage.IsHuman && !mage.IsDown && (mage.Position - settings.Chest).magnitude <= settings.ChestReach)
                {
                    IsChestOpen = true;
                    Boons.Open(mages, true);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// No fight begins while somebody chooses an upgrade. Who runs through one meanwhile gets it right after: otherwise
        /// the party could stand before a closed stair with its guards never met. Of several only one counts, the guards first.
        /// </summary>
        public void NoticeFight(Mage[] mages)
        {
            for (int i = 0; i < hasBegun.Length; i++)
            {
                bool isFirst = noticed < 0 || settings.Encounters[i].guardsTheStair;
                if (isFirst && !hasBegun[i] && IsPlayerIn(mages, settings.Encounters[i].zone))
                {
                    noticed = i;
                }
            }
        }

        /// <summary>True when a player walked into a fight that had not begun.</summary>
        public bool TryBegin(Mage[] mages)
        {
            if (noticed >= 0)
            {
                int early = noticed;
                noticed = -1;
                Begin(early);
                return true;
            }
            for (int i = 0; i < hasBegun.Length; i++)
            {
                if (!hasBegun[i] && IsPlayerIn(mages, settings.Encounters[i].zone))
                {
                    Begin(i);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Plain skeletons on top of the fight that is on. They come through its gates.</summary>
        public void Call(int count)
        {
            SpawnGroup[] groups = settings.Encounters[Current].GroupsOf(sets[Current]);
            for (int i = 0; i < count; i++)
            {
                SpawnGroup group = groups[random.Next(groups.Length)];
                if (group.bosses > 0)
                {
                    group = groups[groups.Length - 1];
                }
                arrivals.Add(new Arrival
                {
                    Kind = EnemyKind.Skeleton,
                    Place = group.points[random.Next(group.points.Length)],
                    At = seconds + i / settings.SpawnPerSecond
                });
            }
        }

        /// <summary>Nobody else comes in this fight.</summary>
        public void StopFight() => arrivals.Clear();

        /// <param name="doors">While they are shut, who would come in outside gets in behind them.</param>
        public void Tick(float deltaSeconds, RoomDoors doors)
        {
            seconds += deltaSeconds;
            for (int i = arrivals.Count - 1; i >= 0; i--)
            {
                // A full crowd waits: the place in the list stays
                if (arrivals[i].At <= seconds && crowd.TrySpawn(doors.EntranceFor(arrivals[i].Place, i), arrivals[i].Kind))
                {
                    arrivals.RemoveAt(i);
                }
            }
        }

        private static bool IsPlayerIn(Mage[] mages, Rect zone)
        {
            foreach (Mage mage in mages)
            {
                if (mage.IsHuman && !mage.IsDown && zone.Contains(mage.Position))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Like cards: a way of fighting comes back on this floor only when every other one has been there.</summary>
        private void DealSets()
        {
            var cards = new List<int>();
            for (int i = 0; i < sets.Length; i++)
            {
                int count = settings.Encounters[i].SetCount;
                cards.RemoveAll(card => card >= count);
                if (cards.Count == 0)
                {
                    for (int card = 0; card < count; card++)
                    {
                        cards.Add(card);
                    }
                }
                int drawn = random.Next(cards.Count);
                sets[i] = cards[drawn];
                cards.RemoveAt(drawn);
            }
        }

        private void Begin(int encounter)
        {
            hasBegun[encounter] = true;
            Current = encounter;
            Begun++;
            owesBoon |= settings.Encounters[encounter].offersBoon;
            foreach (SpawnGroup group in settings.Encounters[encounter].GroupsOf(sets[encounter]))
            {
                int first = arrivals.Count;
                Add(group, EnemyKind.Boss, group.bosses);
                Add(group, EnemyKind.Brute, group.brutes);
                Add(group, EnemyKind.Runner, group.runners);
                Add(group, EnemyKind.Archer, group.archers);
                Add(group, EnemyKind.Bomber, group.bombers);
                Add(group, EnemyKind.Skeleton, group.skeletons);
                Shuffle(first);
                for (int i = first; i < arrivals.Count; i++)
                {
                    Arrival arrival = arrivals[i];
                    arrival.At = seconds + group.delay + (i - first) / settings.SpawnPerSecond;
                    arrivals[i] = arrival;
                }
            }
        }

        private void Add(in SpawnGroup group, EnemyKind kind, int count)
        {
            for (int i = 0; i < count; i++)
            {
                arrivals.Add(new Arrival { Kind = kind, Place = group.points[random.Next(group.points.Length)] });
            }
        }

        private void Shuffle(int first)
        {
            for (int i = arrivals.Count - 1; i > first; i--)
            {
                int other = random.Next(first, i + 1);
                Arrival kept = arrivals[i];
                arrivals[i] = arrivals[other];
                arrivals[other] = kept;
            }
        }

        private struct Arrival
        {
            public EnemyKind Kind;
            public Vector2 Place;
            public float At;
        }
    }
}
