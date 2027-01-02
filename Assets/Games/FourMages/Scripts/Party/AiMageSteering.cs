using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Where an AI mage walks. It looks at sixteen directions and at standing still, and takes the best place:
    /// out of a red area, away from skeletons and walls, not on top of a friend, not in the way of the player's aim, and not too
    /// far from the player. A fallen friend goes before all of that.
    /// </summary>
    public sealed class AiMageSteering
    {
        private const int DirectionCount = 16;
        private const float CloseEnough = 1f;
        private const float TurnCost = 0.08f;
        private const float SmallestGain = 0.05f;
        private const float BodyRadius = 0.5f;
        private const float LastMomentSeconds = 0.3f;
        private const float InTheWallCost = 10f;
        private const float StrayShare = 2f;
        private const float SmallStep = 0.6f;

        private readonly AiMageSettings settings;
        private readonly Mage self;
        private Vector2 direction;
        private float waitSeconds;

        public AiMageSteering(in AiMageSettings settings, Mage self)
        {
            this.settings = settings;
            this.self = self;
        }

        /// <summary>A red area lands on it at any moment, or too many enemies stand beside it.</summary>
        public bool WantsToDodge { get; private set; }

        /// <summary>It is on its way to a fallen friend, or beside one.</summary>
        public bool IsHelping { get; private set; }

        public Vector2 Steer(Battle battle, float deltaSeconds)
        {
            WantsToDodge = self.CanDodge && (CountBeside(battle) >= settings.DodgeCrowd || IsAboutToBeHit(battle));
            Mage fallen = FindFallenToHelp(battle);
            IsHelping = fallen != null;
            if (IsHelping)
            {
                return Help(battle, fallen, deltaSeconds);
            }
            Mage leader = battle.Paths == null ? null : FindLeader(battle);
            if (leader != null && HasLost(battle, leader))
            {
                waitSeconds = 0f;
                return WalkTo(battle, leader);
            }
            return WalkToBestPlace(battle, null, deltaSeconds);
        }

        /// <summary>Close enough to help, and there on the side with the fewest enemies and out of every red area.</summary>
        private Vector2 Help(Battle battle, Mage fallen, float deltaSeconds)
        {
            if ((fallen.Position - self.Position).magnitude > settings.ReviveReach + SmallStep)
            {
                waitSeconds = 0f;
                return WalkTo(battle, fallen);
            }
            // A roll away from a crowd would end the help, one out of a red area saves both
            WantsToDodge &= IsAboutToBeHit(battle);
            return WalkToBestPlace(battle, fallen, deltaSeconds);
        }

        /// <param name="helped">The friend to stay beside. Null: nobody.</param>
        private Vector2 WalkToBestPlace(Battle battle, Mage helped, float deltaSeconds)
        {
            waitSeconds -= deltaSeconds;
            if (waitSeconds <= 0f)
            {
                waitSeconds = settings.DecideSeconds;
                direction = PickDirection(battle, helped);
            }
            return WalkAround(battle, direction);
        }

        private Vector2 WalkAround(Battle battle, Vector2 wanted) => battle.Arena.WalkAround(self.Position, wanted, BodyRadius);

        private Vector2 WalkTo(Battle battle, Mage other)
        {
            return battle.Paths == null
                ? WalkAround(battle, (other.Position - self.Position).normalized)
                : battle.Paths.DirectionTo(other.Slot, self.Position, BodyRadius, true);
        }

        /// <summary>Around a corner, or too far behind.</summary>
        private bool HasLost(Battle battle, Mage leader)
        {
            float far = settings.FormationDistance * StrayShare;
            return (leader.Position - self.Position).sqrMagnitude > far * far || !battle.Arena.CanSee(self.Position, leader.Position);
        }

        private Vector2 PickDirection(Battle battle, Mage helped)
        {
            Mage leader = FindLeader(battle);
            float step = helped == null ? settings.LookAheadMetres : SmallStep;
            Vector2 best = Vector2.zero;
            float bestCost = CostOf(battle, leader, self.Position) + LeavingCost(helped, self.Position) - SmallestGain;
            for (int i = 0; i < DirectionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / DirectionCount;
                var tried = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                // Turning back costs a little, or a mage between two equal places trembles
                Vector2 place = self.Position + tried * step;
                float cost = CostOf(battle, leader, place) + LeavingCost(helped, place) - TurnCost * Vector2.Dot(tried, direction);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = tried;
                }
            }
            return best;
        }

        private float LeavingCost(Mage helped, Vector2 place)
        {
            return helped == null ? 0f : settings.ReviveWeight * Mathf.Max(0f, (helped.Position - place).magnitude - settings.ReviveReach);
        }

        private float CostOf(Battle battle, Mage leader, Vector2 place)
        {
            float cost = settings.DangerWeight * DangerAt(battle, place) + settings.WallWeight * WallAt(battle.Arena, place) +
                settings.ThreatWeight * ThreatAt(battle, place) + settings.BehindBossWeight * BehindBossAt(battle, place);
            foreach (Mage other in battle.Mages)
            {
                if (other == self || other.IsDown)
                {
                    continue;
                }
                float room = other.IsHuman ? settings.PlayerRoom : settings.FriendRoom;
                cost += settings.RoomWeight * Closeness((other.Position - place).magnitude, room);
            }
            if (leader == null)
            {
                return cost + settings.PlaceWeight * place.magnitude;
            }
            cost += leader.IsDown ? 0f : settings.AimLineWeight * InAimLine(leader, place);
            return cost + settings.PlaceWeight * Mathf.Max(0f, (PlaceBeside(leader) - place).magnitude - CloseEnough);
        }

        /// <summary>1 when it is right there, 0 from the given distance on.</summary>
        private static float Closeness(float distance, float room)
        {
            float near = Mathf.Clamp01(1f - distance / room);
            return near * near;
        }

        private float DangerAt(Battle battle, Vector2 place)
        {
            float danger = 0f;
            Enemy[] enemies = battle.Crowd.Enemies;
            for (int i = 0; i < enemies.Length; i++)
            {
                ref readonly Enemy enemy = ref enemies[i];
                if (enemy.IsAlive && !enemy.IsDummy)
                {
                    danger += Closeness((enemy.Position - place).magnitude - enemy.Radius, settings.FleeDistance);
                }
            }
            return danger;
        }

        /// <summary>1 in the middle behind the boss, 0 where its picture no longer covers the floor.</summary>
        private float BehindBossAt(Battle battle, Vector2 place)
        {
            int index = battle.Crowd.FindBoss();
            if (index < 0)
            {
                return 0f;
            }
            Vector2 fromFeet = place - battle.Crowd.Enemies[index].Position;
            bool isHidden = fromFeet.y > 0f && fromFeet.y < settings.BehindBossRoom.y;
            return isHidden ? Mathf.Clamp01(1f - Mathf.Abs(fromFeet.x) / settings.BehindBossRoom.x) : 0f;
        }

        /// <summary>0 outside every red area, more the longer the way out of it is.</summary>
        private float ThreatAt(Battle battle, Vector2 place)
        {
            float worst = 0f;
            Threat[] threats = battle.Threats;
            for (int i = 0; i < threats.Length; i++)
            {
                ref readonly Threat threat = ref threats[i];
                bool isSeen = threat.IsActive && !threat.IsHarmless &&
                    threat.TotalSeconds - threat.RemainingSeconds >= settings.ThreatNoticeSeconds;
                if (isSeen)
                {
                    float depth = threat.DepthAt(place, settings.ThreatRoom);
                    worst = Mathf.Max(worst, depth > 0f ? 0.5f + depth : 0f);
                }
            }
            return worst;
        }

        /// <summary>A red area lands on it at any moment.</summary>
        public bool IsAboutToBeHit(Battle battle)
        {
            foreach (Threat threat in battle.Threats)
            {
                if (threat.IsActive && !threat.IsHarmless && threat.RemainingSeconds < LastMomentSeconds && threat.Covers(self.Position, 0f))
                {
                    return true;
                }
            }
            return false;
        }

        private float WallAt(Arena arena, Vector2 place)
        {
            if (arena.Grid != null)
            {
                float room = arena.Grid.RoomAt(arena.Grid.CellAt(place), true);
                return room <= 0f ? InTheWallCost : Closeness(room, settings.WallRoom);
            }
            Vector2 arenaHalfSize = arena.HalfSize;
            float side = Closeness(Mathf.Max(0f, arenaHalfSize.x - Mathf.Abs(place.x)), settings.WallRoom);
            float end = Closeness(Mathf.Max(0f, arenaHalfSize.y - Mathf.Abs(place.y)), settings.WallRoom);
            return side + end;
        }

        private float InAimLine(Mage leader, Vector2 place)
        {
            Vector2 toAim = leader.AimPoint - leader.Position;
            float length = toAim.magnitude;
            if (length < 0.1f)
            {
                return 0f;
            }
            Vector2 along = toAim / length;
            Vector2 toPlace = place - leader.Position;
            float ahead = Vector2.Dot(toPlace, along);
            if (ahead < 0f || ahead > length)
            {
                return 0f;
            }
            return Closeness((toPlace - along * ahead).magnitude, settings.AimLineRoom * 2f);
        }

        /// <summary>Every mage has its own side of the player, so they surround you at a distance instead of crowding you.</summary>
        private Vector2 PlaceBeside(Mage leader)
        {
            float angle = (self.Slot - leader.Slot) * Mathf.PI * 2f / (Battle.PartySize - 1);
            return leader.Position + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * settings.FormationDistance;
        }

        private int CountBeside(Battle battle)
        {
            int count = 0;
            foreach (Enemy enemy in battle.Crowd.Enemies)
            {
                bool isBeside = enemy.IsAlive && !enemy.IsDummy &&
                    (enemy.Position - self.Position).magnitude - enemy.Radius < settings.DodgeReach;
                count += isBeside ? 1 : 0;
            }
            return count;
        }

        /// <summary>Only the closest standing AI mage goes, so the others keep fighting.</summary>
        private Mage FindFallenToHelp(Battle battle)
        {
            Mage chosen = null;
            foreach (Mage fallen in battle.Mages)
            {
                if (fallen.IsDown && IsClosestHelper(battle, fallen) && (chosen == null || fallen.IsHuman))
                {
                    chosen = fallen;
                }
            }
            return chosen;
        }

        private bool IsClosestHelper(Battle battle, Mage fallen)
        {
            float own = (self.Position - fallen.Position).sqrMagnitude;
            foreach (Mage mage in battle.Mages)
            {
                bool canHelp = mage != self && !mage.IsDown && !mage.IsHuman;
                if (canHelp && (mage.Position - fallen.Position).sqrMagnitude < own)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// The player to stay with. In the dungeon that is also a fallen one, when no other player stands: somebody has to
        /// keep the skeletons away while a friend helps.
        /// </summary>
        public Mage FindLeader(Battle battle)
        {
            Mage fallen = null;
            foreach (Mage mage in battle.Mages)
            {
                if (!mage.IsHuman || mage == self)
                {
                    continue;
                }
                if (!mage.IsDown)
                {
                    return mage;
                }
                fallen ??= mage;
            }
            return battle.Paths == null ? null : fallen;
        }
    }
}
