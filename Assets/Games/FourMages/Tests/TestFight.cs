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

        public static Battle Create(FloorSettings[] floors, int[] players)
        {
            return Create(Spells(), System.Array.ConvertAll(floors, each => Room()), new Vector2[0], floors, players);
        }

        public static Battle Create(SpellSettings[] spells, RoomSettings[] rooms, params Vector2[] dummies)
        {
            return Create(spells, rooms, dummies, null, new[] { 0 });
        }

        private static Battle Create(SpellSettings[] spells, RoomSettings[] rooms, Vector2[] dummies, FloorSettings[] floors, int[] players)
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
                ChargedPower = 1.5f, ChargedSizeShare = 1f, PowerPerExtraMark = 0.1f, LargestMarkBonus = 0.5f
            };
            var swarm = new SwarmSettings
            {
                Rooms = rooms, Dummies = dummies, RestSeconds = 0.1f, ExitReach = 1.5f, TravelSeconds = 0.2f
            };
            return new Battle(new BattleSettings(mage, enemy, combo, swarm, spells, floors), players, 1);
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
