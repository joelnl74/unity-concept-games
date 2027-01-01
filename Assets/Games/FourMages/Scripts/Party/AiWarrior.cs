using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Plays a warrior for the computer, for example when its player left. It walks up to the nearest enemy that is
    /// not too far from the others, and picks a weapon that fits what stands there.
    /// </summary>
    public sealed class AiWarrior
    {
        private const float BodyRadius = 0.5f;
        private const float ThreatRoom = 0.4f;

        private readonly AiMageSettings settings;
        private readonly Mage self;
        private readonly System.Random random;
        private int weaponsToType;
        private Element first;
        private Element second;
        private bool isAround;
        private bool isReady;
        private float waitSeconds;

        public AiWarrior(in AiMageSettings settings, Mage self, System.Random random)
        {
            this.settings = settings;
            this.self = self;
            this.random = random;
        }

        /// <param name="command">Already holds where a careful mage would walk. It stays like that without an enemy.</param>
        public MageCommand Think(Battle battle, MageCommand command, float deltaSeconds)
        {
            int near = battle.Crowd.FindNearest(self.Position, settings.WarriorReach);
            waitSeconds -= deltaSeconds;
            if (battle.TeamUp.WantsHelp(self, default, out _))
            {
                command.AimPoint = battle.TeamUp.Place;
                command.CastForward = waitSeconds <= 0f && self.CanCast && !command.Dodge;
                isReady &= !command.CastForward;
                return command;
            }
            if (near < 0)
            {
                return command;
            }
            ref readonly Enemy enemy = ref battle.Crowd.Enemies[near];
            command.AimPoint = enemy.Position;
            float gap = (enemy.Position - self.Position).magnitude - enemy.Radius;
            if (!command.Dodge && !IsInDanger(battle) && !HasFallenFriend(battle) && battle.Arena.CanSee(self.Position, enemy.Position))
            {
                command.Move = gap > settings.WarriorGap
                    ? battle.Arena.WalkAround(self.Position, (enemy.Position - self.Position).normalized, BodyRadius)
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
            if (!isReady)
            {
                Plan(battle, enemy, gap);
                return;
            }
            if (weaponsToType > 0)
            {
                command.Rune = weaponsToType == 2 ? first : second;
                weaponsToType--;
                waitSeconds = Between(settings.TypeSecondsMin, settings.TypeSecondsMax);
                return;
            }
            bool isInReach = gap < settings.WarriorStrike || second == (Element)(int)WeaponKind.Chain;
            if (isInReach && self.CanCast && !command.Dodge)
            {
                command.CastAround = isAround;
                command.CastForward = !isAround;
                isReady = false;
                waitSeconds = Between(settings.TypeSecondsMin, settings.TypeSecondsMax);
            }
        }

        private void Plan(Battle battle, in Enemy enemy, float gap)
        {
            int crowd = CountAround(battle);
            bool isLarge = enemy.Kind == EnemyKind.Brute || enemy.Kind == EnemyKind.Boss;
            WeaponKind last = gap > settings.WarriorStrike && !isLarge ? WeaponKind.Chain : isLarge ? WeaponKind.Hammer : WeaponKind.Sword;
            WeaponKind before = isLarge || crowd < settings.BigSpellCrowd ? last : WeaponKind.Hammer;
            isAround = crowd >= settings.BigSpellCrowd;
            first = (Element)(int)before;
            second = (Element)(int)last;
            weaponsToType = isLarge || isAround ? 2 : 1;
            isReady = true;
        }

        private bool IsInDanger(Battle battle)
        {
            foreach (Threat threat in battle.Threats)
            {
                if (threat.IsActive && !threat.IsHarmless && threat.Covers(self.Position, ThreatRoom))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasFallenFriend(Battle battle)
        {
            foreach (Mage mage in battle.Mages)
            {
                if (mage.IsDown)
                {
                    return true;
                }
            }
            return false;
        }

        private int CountAround(Battle battle)
        {
            int count = 0;
            foreach (Enemy enemy in battle.Crowd.Enemies)
            {
                count += enemy.IsAlive && (enemy.Position - self.Position).magnitude < settings.WarriorStrike + enemy.Radius ? 1 : 0;
            }
            return count;
        }

        private float Between(float least, float most) => least + (float)random.NextDouble() * (most - least);
    }
}
