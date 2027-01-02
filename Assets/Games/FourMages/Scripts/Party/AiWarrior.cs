using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// How the computer plays a warrior. It stands in front: it goes for whoever threatens a friend, draws enemies
    /// away with the shield, and uses the magic of its friends on their marks. It stays near the player, and leaves
    /// fresh marks alone.
    /// </summary>
    public sealed class AiWarrior : IFriendMind
    {
        private const float BodyRadius = 0.5f;
        private const float ThreatRoom = 0.4f;
        private const float StepAheadMetres = 0.6f;
        // More than anything else can be worth, so it always goes first
        private const float PointedOutValue = 1000f;
        // Less than anything close by can be worth
        private const float FarValue = -100f;

        private readonly AiMageSettings common;
        private readonly AiWarriorSettings settings;
        private readonly Mage self;
        private readonly AiMageSteering steering;
        private readonly System.Random random;
        private EnemyId target;
        private WeaponKind first;
        private WeaponKind last;
        private int weaponsToType;
        private bool isAround;
        private bool isReady;
        private bool isCareful;
        private bool isGoingAround;
        private float side = 1f;
        private float waitSeconds;
        private float guardWaitSeconds;

        public AiWarrior(in AiMageSettings common, Mage self, AiMageSteering steering, System.Random random)
        {
            this.common = common;
            settings = common.Warrior;
            this.self = self;
            this.steering = steering;
            this.random = random;
        }

        public void Forget()
        {
            isReady = false;
            target = default;
        }

        public MageCommand Think(Battle battle, MageCommand command, float deltaSeconds)
        {
            waitSeconds -= deltaSeconds;
            guardWaitSeconds -= deltaSeconds;
            // A single enemy is no reason to stay away: with the others fallen, nobody else may go for it
            isCareful = self.HealthShare < settings.carefulHealthShare && CountAround(battle, self.Position, settings.reach) > 1;
            bool isInDanger = IsInDanger(battle, self.Facing, out bool isInFront);
            // A crowd is where a warrior belongs. Only a red area that the shield does not stop, or little health, makes it roll away
            bool isSafe = self.IsGuarding && isInFront;
            command.Dodge &= !isSafe && (isCareful || steering.IsAboutToBeHit(battle));
            if (battle.TeamUp.WantsHelp(self, default, out _))
            {
                command.AimPoint = battle.TeamUp.Place;
                command.CastForward = waitSeconds <= 0f && self.CanCast && !command.Dodge;
                isReady &= !command.CastForward;
                return command;
            }
            if (!TryFindTarget(battle, out target))
            {
                return command;
            }
            ref readonly Enemy enemy = ref battle.Crowd.Enemies[target.Index];
            command.AimPoint = enemy.Position;
            float gap = (enemy.Position - self.Position).magnitude - enemy.Radius;
            if (!command.Dodge && !isInDanger && !steering.IsHelping && !isCareful)
            {
                command.Move = gap > settings.gap
                    ? WalkTo(battle, enemy.Position)
                    : Vector2.zero;
            }
            if (waitSeconds <= 0f)
            {
                Act(battle, enemy, gap, ref command);
            }
            return command;
        }

        private void Act(Battle battle, in Enemy enemy, float gap, ref MageCommand command)
        {
            bool canBlock = IsInDanger(battle, enemy.Position - self.Position, out bool isInFront) && isInFront;
            bool wantsShield = guardWaitSeconds <= 0f && (canBlock || IsAFriendSurrounded(battle));
            // Somebody may have marked the enemy since
            bool isSpoiled = last == WeaponKind.Chain && !MayTakeMark(enemy);
            if (!isReady || isSpoiled || (wantsShield && last != WeaponKind.Shield))
            {
                Plan(battle, enemy, gap, wantsShield);
                return;
            }
            if (weaponsToType > 0)
            {
                command.Rune = (Element)(int)(weaponsToType == 2 ? first : last);
                weaponsToType--;
                waitSeconds = TypingTime();
                return;
            }
            // The next move would take the shield down
            if (self.IsGuarding || !self.CanCast || command.Dodge || !IsInReach(gap))
            {
                return;
            }
            command.CastAround = isAround;
            command.CastForward = !isAround;
            isReady = false;
            waitSeconds = Between(settings.restSecondsMin, settings.restSecondsMax);
            guardWaitSeconds = last == WeaponKind.Shield ? settings.guardWaitSeconds : guardWaitSeconds;
        }

        private bool IsInReach(float gap)
        {
            return last switch
            {
                WeaponKind.Shield => true,
                WeaponKind.Chain => gap < settings.chainReach,
                _ => gap < settings.strike
            };
        }

        /// <summary>The last button is the weapon, the first one changes it.</summary>
        private void Plan(Battle battle, in Enemy enemy, float gap, bool wantsShield)
        {
            bool isLarge = enemy.Kind == EnemyKind.Brute || enemy.Kind == EnemyKind.Boss;
            bool isCrowded = CountAround(battle, self.Position, settings.strike) >= settings.crowd;
            isAround = !wantsShield && isCrowded;
            last = wantsShield ? WeaponKind.Shield
                : isLarge ? WeaponKind.Hammer
                : gap > settings.strike && gap < settings.chainReach && MayTakeMark(enemy) ? WeaponKind.Chain
                : WeaponKind.Sword;
            first = isCrowded && last == WeaponKind.Sword ? WeaponKind.Hammer : last;
            // One shield is quick, two hammers are heavy
            weaponsToType = isLarge && !wantsShield || isAround ? 2 : 1;
            isReady = true;
        }

        /// <summary>The chain brings the mark of an enemy home. A fresh one is there for a player to finish.</summary>
        private bool MayTakeMark(in Enemy enemy) => !enemy.Mark.IsActive || enemy.Mark.RemainingSeconds < common.StepInSeconds;

        private bool TryFindTarget(Battle battle, out EnemyId found)
        {
            Enemy[] enemies = battle.Crowd.Enemies;
            Mage leader = steering.FindLeader(battle);
            bool isHunting = battle.EnemiesLeft <= settings.stragglers;
            int best = -1;
            float bestValue = float.MinValue;
            for (int i = 0; i < enemies.Length; i++)
            {
                ref readonly Enemy enemy = ref enemies[i];
                float distance = (enemy.Position - self.Position).magnitude;
                bool isPointedOut = IsPointedOut(battle, i);
                bool isClose = distance <= settings.reach &&
                    (leader == null || (enemy.Position - leader.Position).magnitude <= settings.leash);
                if (!enemy.IsAlive || !(isClose || isPointedOut || isHunting))
                {
                    continue;
                }
                float value = ValueOf(battle, enemy, i) - distance + (isClose ? 0f : FarValue);
                if (value > bestValue && battle.Arena.CanSee(self.Position, enemy.Position))
                {
                    bestValue = value;
                    best = i;
                }
            }
            found = best >= 0 ? battle.Crowd.IdOf(best) : default;
            return best >= 0;
        }

        private static bool IsPointedOut(Battle battle, int index)
        {
            return battle.PointedOut.Index == index && battle.PointedOut.IsAlive(battle.Crowd.Enemies);
        }

        /// <summary>In metres: how much farther than another one it may be.</summary>
        private float ValueOf(Battle battle, in Enemy enemy, int index)
        {
            Enemy[] enemies = battle.Crowd.Enemies;
            float value = IsPointedOut(battle, index) ? PointedOutValue : 0f;
            value += target.Index == index && target.IsAlive(enemies) ? settings.stickWeight : 0f;
            value += MayFinish(battle, enemy) ? settings.comboWeight : 0f;
            float danger = 0f;
            foreach (Mage friend in battle.Mages)
            {
                if (friend == self || friend.Class == HeroClass.Warrior && !friend.IsDown)
                {
                    continue;
                }
                float near = Mathf.Clamp01(1f - ((enemy.Position - friend.Position).magnitude - enemy.Radius) / settings.protectMetres);
                danger = Mathf.Max(danger, near * (friend.IsDown ? 2f : 1f));
            }
            return value + (enemy.IsDummy ? 0f : settings.protectWeight * danger);
        }

        /// <summary>The magic in the weapon fits the mark, and it is the mark of a player or one that nobody else will finish.</summary>
        private bool MayFinish(Battle battle, in Enemy enemy)
        {
            Element? charge = self.Warrior.Charge;
            return charge.HasValue && enemy.Mark.IsActive && enemy.Mark.OwnerSlot != self.Slot && enemy.Mark.Element != charge &&
                (battle.Mages[enemy.Mark.OwnerSlot].IsHuman || enemy.Mark.RemainingSeconds < common.StepInSeconds);
        }

        /// <summary>Straight to it, or along the side of a pool or a wall that is in between.</summary>
        private Vector2 WalkTo(Battle battle, Vector2 place)
        {
            Vector2 straight = battle.Arena.WalkAround(self.Position, (place - self.Position).normalized, BodyRadius);
            float free = FreeStep(battle, straight);
            if (free > StepAheadMetres * 0.9f)
            {
                isGoingAround = false;
                return straight;
            }
            // At a slant it slides along by itself. Once it has to go around, it keeps to one side
            if (!isGoingAround && free > StepAheadMetres * 0.4f)
            {
                return straight;
            }
            isGoingAround = true;
            Vector2 along = Vector2.Perpendicular(straight) * side;
            if (FreeStep(battle, along) < StepAheadMetres * 0.1f)
            {
                side = -side;
                along = -along;
            }
            return along;
        }

        /// <summary>How far one step this way gets, metres.</summary>
        private float FreeStep(Battle battle, Vector2 direction)
        {
            Vector2 next = battle.Arena.KeepInside(self.Position + direction * StepAheadMetres, BodyRadius, true);
            return (next - self.Position).magnitude;
        }

        /// <param name="isInFront">A shield held that way stops everything that is about to land here.</param>
        private bool IsInDanger(Battle battle, Vector2 facing, out bool isInFront)
        {
            bool isInDanger = false;
            isInFront = true;
            foreach (Threat threat in battle.Threats)
            {
                if (threat.IsActive && !threat.IsHarmless && threat.Covers(self.Position, ThreatRoom))
                {
                    isInDanger = true;
                    isInFront &= Vector2.Angle(threat.Place - self.Position, facing) <= self.Warrior.Guard.angle * 0.5f;
                }
            }
            return isInDanger;
        }

        /// <summary>Close enough for the shield to draw them away.</summary>
        private bool IsAFriendSurrounded(Battle battle)
        {
            foreach (Mage friend in battle.Mages)
            {
                if (friend != self && friend.Class != HeroClass.Warrior &&
                    (friend.Position - self.Position).magnitude < self.Warrior.Guard.tauntReach &&
                    CountAround(battle, friend.Position, settings.guardMetres) >= settings.guardCrowd)
                {
                    return true;
                }
            }
            return false;
        }

        private static int CountAround(Battle battle, Vector2 place, float metres)
        {
            int count = 0;
            foreach (Enemy enemy in battle.Crowd.Enemies)
            {
                count += enemy.IsAlive && !enemy.IsDummy && (enemy.Position - place).magnitude < metres + enemy.Radius ? 1 : 0;
            }
            return count;
        }

        private float TypingTime() => Between(common.TypeSecondsMin, common.TypeSecondsMax);

        private float Between(float least, float most) => least + (float)random.NextDouble() * (most - least);
    }
}
