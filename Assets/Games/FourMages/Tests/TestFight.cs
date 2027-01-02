using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>A fight with round numbers and no waves, for tests of the rules.</summary>
    internal static class TestFight
    {
        public const float Step = 0.02f;
        public const float MarkSeconds = 2f;
        public const float SpellDamage = 10f;
        public const float AlonePower = 0.5f;
        public const int AttackersPerMage = 2;
        public const int TeamUpSteps = 3;
        public const float TeamUpSeconds = 4f;
        public const float TeamUpPower = 3f;
        public const float GatherSeconds = 3f;
        public const float FriendGatherSeconds = 1f;
        public const float SetDownSafeSeconds = 2f;

        public static Battle Create(params Vector2[] dummies) => Create(new SwarmWave[0], dummies);

        public static Battle Create(SwarmWave[] waves, params Vector2[] dummies) => Create(Spells(), waves, dummies);

        public static Battle Create(SpellSettings[] spells, SwarmWave[] waves, params Vector2[] dummies)
        {
            return Create(spells, new[] { Room(waves) }, dummies);
        }

        /// <summary>A large empty room with one door and no exit.</summary>
        public static RoomSettings Room(params SwarmWave[] waves)
        {
            return new RoomSettings
            {
                halfSize = new Vector2(20f, 20f), entrance = new Vector2(0f, -3f), doors = new[] { new Vector2(0f, 8f) }, waves = waves
            };
        }

        public static Battle Create(RoomSettings[] rooms, params Vector2[] dummies) => Create(Spells(), rooms, dummies);

        /// <summary>A dungeon floor without dummies.</summary>
        public static Battle Create(FloorSettings floor, int[] players)
        {
            return Create(new[] { floor }, players);
        }

        /// <summary>A dungeon floor with four mages who are all this far.</summary>
        public static Battle Create(FloorSettings floor, int[] players, HeroProgress progress)
        {
            var mage = new HeroSettings(HeroClass.Mage, Mage(), progress);
            return Create(Spells(), new[] { Room() }, new Vector2[0], new[] { floor }, players, new[] { mage, mage, mage, mage });
        }

        public static Battle Create(FloorSettings[] floors, int[] players)
        {
            return Create(Spells(), System.Array.ConvertAll(floors, each => Room()), new Vector2[0], floors, players);
        }

        /// <summary>The practice yard with other classes than four mages.</summary>
        public static Battle Create(HeroSettings[] party)
        {
            return Create(Spells(), new[] { Room() }, new Vector2[0], null, new[] { 0 }, party);
        }

        /// <summary>The practice yard with a warrior in the first place and three mages.</summary>
        public static Battle CreateWithWarrior(params Vector2[] dummies)
        {
            var warrior = new HeroSettings(HeroClass.Warrior, Mage());
            var mage = new HeroSettings(HeroClass.Mage, Mage());
            return Create(Spells(), new[] { Room() }, dummies, null, new[] { 0 }, new[] { warrior, mage, mage, mage });
        }

        /// <summary>A dungeon floor with a warrior in the first place and three mages.</summary>
        public static Battle CreateWithWarrior(FloorSettings floor, params int[] players)
        {
            var warrior = new HeroSettings(HeroClass.Warrior, Mage());
            var mage = new HeroSettings(HeroClass.Mage, Mage());
            return Create(Spells(), new[] { Room() }, new Vector2[0], new[] { floor }, players, new[] { warrior, mage, mage, mage });
        }

        public static readonly TalentSettings Talents = new TalentSettings
        {
            markSeconds = 2f, ringSeconds = 3f, bondShare = 0.5f, masterHits = 2, lightHits = 2, lightHeal = 0.04f,
            circleHeal = 0.03f, circleSeconds = 4f, circleHammerShare = 0.7f
        };

        /// <summary>The same party, and everybody has learned one thing.</summary>
        public static Battle CreateWithWarrior(Talent talent, params Vector2[] dummies)
        {
            HeroProgress progress = new HeroProgress(2, 0).With(talent);
            var warrior = new HeroSettings(HeroClass.Warrior, Mage(), progress);
            var mage = new HeroSettings(HeroClass.Mage, Mage(), progress);
            return Create(Spells(), new[] { Room() }, dummies, null, new[] { 0 }, new[] { warrior, mage, mage, mage });
        }

        private static MageSettings Mage()
        {
            return new MageSettings
            {
                Health = 100f, Radius = 0.4f, Speed = 5f, CastSeconds = 0.1f, CastSpeedShare = 1f,
                DodgeSpeed = 15f, DodgeSeconds = 0.2f, DodgeWaitSeconds = 1f,
                ReviveSeconds = 3f, ReviveRange = 1.5f, RevivedHealthShare = 0.5f
            };
        }

        public static WarriorSettings Warrior()
        {
            return new WarriorSettings
            {
                Forward = new[]
                {
                    new WeaponMoveSettings { shape = WeaponShape.Arc, damage = 20f, reach = 2.5f, width = 120f, seconds = 0.4f, push = 2f },
                    new WeaponMoveSettings { seconds = 0.3f },
                    new WeaponMoveSettings { shape = WeaponShape.Circle, damage = 30f, reach = 2f, ahead = 1.5f, seconds = 0.8f, push = 8f },
                    new WeaponMoveSettings { shape = WeaponShape.Line, damage = 10f, reach = 6f, width = 0.4f, seconds = 0.5f, pullTo = 1.2f }
                },
                Around = new[]
                {
                    new WeaponMoveSettings { shape = WeaponShape.Circle, damage = 15f, reach = 2.5f, seconds = 0.4f, push = 2f },
                    new WeaponMoveSettings { shape = WeaponShape.Circle, damage = 5f, reach = 1.8f, seconds = 0.3f, push = 5f },
                    new WeaponMoveSettings { shape = WeaponShape.Circle, damage = 20f, reach = 2.8f, seconds = 0.8f, push = 8f },
                    new WeaponMoveSettings { shape = WeaponShape.Circle, damage = 5f, reach = 4f, seconds = 0.5f, pullTo = 1.5f }
                },
                Guard = new GuardSettings
                {
                    angle = 150f, seconds = 1.2f, heavySeconds = 2f, aroundSeconds = 0.6f, damageShare = 0.2f, speedShare = 0.5f,
                    tauntReach = 5f, attackers = 6, arrowDamage = 30f, spellPower = 1.5f, stormParts = 5, stormAngle = 20f, stormPower = 0.5f
                },
                Charge = new ChargeSettings
                {
                    reach = 0.6f, hits = 2, seconds = 8f, power = 1.5f, fireRadius = 1f, fireSeconds = 2f, waterPush = 5f,
                    stormJumps = 2, stormRange = 4f, stormShare = 0.5f, earthPush = 6f, earthSeconds = 2f, earthDamageShare = 0.5f
                },
                Mix = new MixSettings
                {
                    heavyPower = 1.5f, heavySize = 1.2f, heavySeconds = 0.25f, heavyHammerPush = 14f, swordWidth = 1.25f,
                    hammerPush = 6f, chainReach = 3.5f, chainPullTo = 1.5f, chainSeconds = 0.2f
                }
            };
        }

        public static Battle Create(SpellSettings[] spells, RoomSettings[] rooms, params Vector2[] dummies)
        {
            return Create(spells, rooms, dummies, null, new[] { 0 });
        }

        private static Battle Create(SpellSettings[] spells, RoomSettings[] rooms, Vector2[] dummies, FloorSettings[] floors, int[] players,
            HeroSettings[] party = null)
        {
            var mage = new MageSettings
            {
                Health = 100f, Radius = 0.4f, Speed = 5f, CastSeconds = 0.1f, CastSpeedShare = 1f,
                DodgeSpeed = 15f, DodgeSeconds = 0.2f, DodgeWaitSeconds = 1f,
                ReviveSeconds = 3f, ReviveRange = 1.5f, RevivedHealthShare = 0.5f
            };
            var skeleton = new EnemyKindSettings
            {
                health = 1000f, radius = 0.4f, speed = 2f, damage = 1000f, warningSeconds = 0.2f, pushShare = 1f
            };
            var enemy = new EnemySettings
            {
                Skeleton = skeleton, Runner = skeleton, Brute = skeleton,
                Archer = new EnemyKindSettings { health = 10f, radius = 0.4f, speed = 2f, damage = 10f, warningSeconds = 0.5f },
                Bow = new BowSettings
                {
                    aimDistance = 10f, tooClose = 3f, arrowSpeed = 15f, arrowRange = 20f, laneWidth = 0.3f, atOnce = 2, waitSeconds = 2f
                },
                Bomber = new EnemyKindSettings { health = 10f, radius = 0.4f, speed = 4f, damage = 20f, warningSeconds = 0.5f },
                Bomb = new BombSettings { lightDistance = 1.5f, radius = 2.5f, enemyDamage = 5000f, push = 1f },
                Boss = new EnemyKindSettings { health = 300f, radius = 1.2f, speed = 2f, damage = 30f, warningSeconds = 1f },
                BossAttacks = new BossSettings
                {
                    waitSeconds = 1f, slamDistance = 4f, slamReach = 6f, slamAngle = 40f, rainSeconds = 1f, rainRadius = 1.5f,
                    rainDamage = 10f, slamsBeforeRain = 2, calls = 2, called = 4, callSeconds = 1f
                },
                DummyHealth = 1000f, Reach = 0.5f,
                AttackersPerMage = AttackersPerMage, AttackWaitSeconds = 1f, PushFadePerSecond = 6f, StaggerSpeed = 3f
            };
            var combo = new ComboSettings
            {
                MarkSeconds = MarkSeconds, PartyPower = 2f, PartySizeShare = 1f, AlonePower = AlonePower,
                SecretPower = 1f, SecretFriendPower = 1.5f,
                ChargedPower = 1.5f, ChargedSizeShare = 1f, PowerPerExtraMark = 0.1f, LargestMarkBonus = 0.5f,
                TeamUp = new TeamUpSettings
                {
                    Steps = TeamUpSteps, Radius = 3f, Range = 9f, JoinSeconds = TeamUpSeconds, Power = TeamUpPower, SizeShare = 2f,
                    WarriorSizeShare = 1.25f, SlowSeconds = 0.2f, SlowSpeed = 0.5f, AiWaitSeconds = 1f, AiLastSeconds = 1f
                }
            };
            var swarm = new SwarmSettings
            {
                Rooms = rooms, Dummies = dummies, RestSeconds = 0.1f, ExitReach = 1.5f, TravelSeconds = 0.2f, GatherSeconds = GatherSeconds,
                FriendGatherSeconds = FriendGatherSeconds, SetDownSafeSeconds = SetDownSafeSeconds
            };
            return new Battle(new BattleSettings(mage, enemy, combo, swarm, spells, floors, party, Warrior(), Talents), players, 1);
        }

        /// <summary>One mage types the elements and casts them forward at a point. Then the spell gets time to land.</summary>
        public static void Cast(Battle battle, int slot, Vector2 at, params Element[] elements)
        {
            foreach (Element element in elements)
            {
                Tick(battle, slot, new MageCommand { AimPoint = at, Rune = element });
            }
            Tick(battle, slot, new MageCommand { AimPoint = at, CastForward = true });
            Wait(battle, 0.5f);
        }

        public static void Wait(Battle battle, float seconds)
        {
            var commands = new MageCommand[Battle.PartySize];
            for (float waited = 0f; waited < seconds; waited += Step)
            {
                battle.Tick(commands, Step);
            }
        }

        public static void Tick(Battle battle, int slot, in MageCommand command)
        {
            var commands = new MageCommand[Battle.PartySize];
            commands[slot] = command;
            battle.Tick(commands, Step);
        }

        public static SpellSettings[] Spells()
        {
            var spells = new SpellSettings[RecipeRules.SpellCount];
            for (int i = 0; i < spells.Length; i++)
            {
                spells[i] = new SpellSettings
                {
                    Kind = (SpellKind)i, Damage = SpellDamage, Radius = 1f, AroundRadius = 2f, Range = 30f,
                    FlightSpeed = 20f, FliesOver = true, ZoneSpeedShare = 1f
                };
            }
            spells[(int)SpellKind.ChainLightning].ChainJumps = 3;
            spells[(int)SpellKind.ChainLightning].ChainRange = 2f;
            spells[(int)SpellKind.Meteor].FuseSeconds = 1f;
            spells[(int)SpellKind.Steam].Zone = ZoneKind.Steam;
            spells[(int)SpellKind.Steam].ZoneSeconds = 30f;
            return spells;
        }
    }
}
