using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>The same rooms, but other fights in every run.</summary>
    public sealed class SpawnSetTests
    {
        private const int Sets = 3;

        [Test]
        public void Deal_TheSameSeed_GivesTheSameFights()
        {
            CollectionAssert.AreEqual(SetsOf(Create(7)), SetsOf(Create(7)));
        }

        [Test]
        public void Deal_ManySeeds_EveryFightGoesEveryWay()
        {
            int[][] runs = Enumerable.Range(1, 40).Select(seed => SetsOf(Create(seed))).ToArray();
            for (int encounter = 0; encounter < Sets; encounter++)
            {
                Assert.AreEqual(Sets, runs.Select(run => run[encounter]).Distinct().Count());
            }
        }

        [Test]
        public void Deal_OneFloor_ShowsEveryWayBeforeOneComesBack([NUnit.Framework.Range(1, 10)] int seed)
        {
            CollectionAssert.AllItemsAreUnique(SetsOf(Create(seed)).Take(Sets));
        }

        [Test]
        public void Deal_WithoutOthers_IsTheFightItself()
        {
            var settings = new FloorSettings { Encounters = new FloorEncounter[4], Boons = new BoonSettings[0] };
            CollectionAssert.AreEqual(new int[4], SetsOf(new FloorRun(settings, null, new Random(3))));
        }

        [Test]
        public void Begin_AnotherSet_BringsItsEnemies([NUnit.Framework.Range(1, 6)] int seed)
        {
            var run = Create(seed);
            var mage = new Mage(0, true, new HeroSettings(HeroClass.Mage, new MageSettings { Health = 100f }), default);
            mage.Place(new Vector2(1f, 1f));

            Assert.IsTrue(run.TryBegin(new[] { mage }));

            Assert.AreEqual(CountOf(run.SetOf(0)), run.Remaining);
        }

        private static int[] SetsOf(FloorRun run) => Enumerable.Range(0, 4).Select(run.SetOf).ToArray();

        private static int CountOf(int set) => 10 + set;

        private static FloorRun Create(int seed)
        {
            var encounters = new FloorEncounter[4];
            for (int i = 0; i < encounters.Length; i++)
            {
                encounters[i] = new FloorEncounter
                {
                    zone = new Rect(i * 10f, 0f, 2f, 2f),
                    groups = Groups(0),
                    others = new[] { new SpawnSet { groups = Groups(1) }, new SpawnSet { groups = Groups(2) } }
                };
            }
            var settings = new FloorSettings { Encounters = encounters, Boons = new BoonSettings[0], SpawnPerSecond = 5f };
            return new FloorRun(settings, new EnemyCrowd(default, null, null, null), new Random(seed));
        }

        private static SpawnGroup[] Groups(int set)
        {
            return new[] { new SpawnGroup { points = new[] { Vector2.zero }, skeletons = CountOf(set) } };
        }
    }
}
