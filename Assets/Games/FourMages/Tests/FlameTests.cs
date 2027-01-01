using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>The fires: restless, never dark, and they duck for a spell.</summary>
    public sealed class FlameTests
    {
        private const float Step = 0.02f;

        private FlameConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<FlameConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void Tick_ForAMinute_KeepsMovingButNeverGoesOut()
        {
            var flame = new Flame(config, 3.1f);
            float least = 1f;
            float most = 0f;
            for (float t = 0f; t < 60f; t += Step)
            {
                flame.Tick(Step);
                least = Mathf.Min(least, flame.Strength);
                most = Mathf.Max(most, flame.Strength);
                Assert.LessOrEqual(flame.Sway.magnitude, config.Sway * 1.5f);
            }
            Assert.Greater(least, 0.3f);
            Assert.LessOrEqual(most, 1f);
            Assert.Greater(most - least, 0.25f);
        }

        [Test]
        public void Duck_BesideASpell_SinksAndStandsUpAgain()
        {
            var calm = new Flame(config, 3.1f);
            var blown = new Flame(config, 3.1f);
            blown.Duck(1f);
            calm.Tick(Step);
            blown.Tick(Step);
            Assert.Less(blown.Strength, calm.Strength * 0.5f);
            for (float t = 0f; t < config.DuckSeconds + Step; t += Step)
            {
                calm.Tick(Step);
                blown.Tick(Step);
            }
            Assert.AreEqual(calm.Strength, blown.Strength, 0.001f);
        }
    }
}
