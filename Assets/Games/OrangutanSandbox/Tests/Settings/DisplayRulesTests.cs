using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace OrangutanSandbox.Tests
{
    /// <summary>The quality levels of the project, the first choice between them, and the sizes a window can have.</summary>
    public class DisplayRulesTests
    {
        private KeptDisplay kept;
        private FakeWindow window;

        [SetUp]
        public void Keep()
        {
            kept = new KeptDisplay();
            ConceptScreen.Window = window = new FakeWindow();
        }

        [TearDown]
        public void PutBack() => kept.Dispose();

        [Test]
        public void EveryLevelHasItsOwnPipelineAndCostsMoreThanTheOneBefore()
        {
            CollectionAssert.AreEqual(new[] { "Low", "Medium", "High" }, QualitySettings.names);
            var levels = Enumerable.Range(0, QualitySettings.count)
                .Select(i => QualitySettings.GetRenderPipelineAssetAt(i) as UniversalRenderPipelineAsset).ToArray();
            CollectionAssert.AllItemsAreNotNull(levels, "A level without a pipeline asset (Project Settings > Quality > Render Pipeline Asset)");
            CollectionAssert.AllItemsAreUnique(levels);
            Assert.Less(levels[0].shadowDistance, levels[1].shadowDistance);
            Assert.Less(levels[0].shadowCascadeCount, levels[1].shadowCascadeCount);
            Assert.Less(levels[0].renderScale, levels[1].renderScale);
            Assert.Less(levels[0].msaaSampleCount, levels[1].msaaSampleCount);
            foreach (var level in levels)
            {
                Assert.AreEqual(levels[2].rendererDataList.Length, level.rendererDataList.Length, level.name + ": the cameras choose a renderer by its number");
            }
            Assert.IsEmpty(levels[0].rendererDataList[1].rendererFeatures, "Low has no ambient occlusion");
            Assert.AreSame(levels[2].rendererDataList[1], levels[1].rendererDataList[1]);
        }

        [TestCase("NVIDIA GeForce RTX 3060", 12115, 16, FirstQuality.High)]
        [TestCase("NVIDIA GeForce GTX 1060 6GB", 6052, 12, FirstQuality.High)]
        [TestCase("AMD Radeon RX 6600", 8138, 12, FirstQuality.High)]
        [TestCase("Intel(R) Arc(TM) A770 Graphics", 16225, 16, FirstQuality.High)]
        [TestCase("NVIDIA GeForce GTX 1650", 3937, 12, FirstQuality.Medium)]
        [TestCase("NVIDIA GeForce RTX 3060", 12115, 4, FirstQuality.Medium)]
        [TestCase("NVIDIA GeForce MX150", 1994, 8, FirstQuality.Low)]
        [TestCase("Intel(R) UHD Graphics 620", 8110, 8, FirstQuality.Low)]
        [TestCase("Intel(R) Arc(TM) Graphics", 18185, 22, FirstQuality.Low)]
        [TestCase("AMD Radeon(TM) Graphics", 8071, 12, FirstQuality.Low)]
        [TestCase("AMD Radeon(TM) RX Vega 10 Graphics", 6000, 8, FirstQuality.Low)]
        [TestCase("AMD Radeon 780M Graphics", 12000, 16, FirstQuality.Low)]
        [TestCase("AMD Custom GPU 0405", 8000, 8, FirstQuality.Low)]
        public void TheFirstChoiceFitsTheComputer(string card, int memory, int threads, int level)
        {
            Assert.AreEqual(level, FirstQuality.Guess(card, memory, threads));
        }

        [Test]
        public void SmallThingsDoNotVanishEarlyAtAnyLevel()
        {
            for (int level = 0; level < QualitySettings.count; level++)
            {
                QualitySettings.SetQualityLevel(level);
                Assert.GreaterOrEqual(QualitySettings.lodBias, 1f, QualitySettings.names[level] + ": DetailLevelTests checks what is seen from where down to 1");
            }
        }

        [Test]
        public void AWindowStaysSmallerThanItsDisplay()
        {
            var sizes = ConceptScreen.Offer(false, window.Modes, window.Display);
            CollectionAssert.AreEqual(new Vector2Int[] { new(1280, 720), new(1280, 800), new(1366, 768), new(1600, 900), new(1680, 1050) }, sizes);
            CollectionAssert.AreEqual(new[] { new Vector2Int(1280, 720) }, ConceptScreen.Offer(false, window.Modes, new Vector2Int(1280, 720)), "Nothing to choose from");
        }

        [Test]
        public void FullscreenOffersWhatTheDisplayCanShowAndTheMenusAreMadeFor()
        {
            var sizes = ConceptScreen.Offer(true, window.Modes, window.Display);
            CollectionAssert.AreEqual(new Vector2Int[] { new(1280, 720), new(1600, 900), new(1920, 1080) }, sizes);
            CollectionAssert.Contains(ConceptScreen.Offer(true, new Vector2Int[0], new Vector2Int(1024, 768)), new Vector2Int(1024, 768), "Not even its own size");
        }

        [Test]
        public void StepsStopAtBothEndsAndFindTheirWayFromAnySize()
        {
            window.Size = new Vector2Int(1431, 822);        // dragged by hand
            Assert.IsTrue(ConceptScreen.StepSize(1));
            Assert.AreEqual(new Vector2Int(1600, 900), window.Size);
            Assert.IsTrue(ConceptScreen.StepSize(1));
            Assert.IsFalse(ConceptScreen.StepSize(1));
            Assert.AreEqual(new Vector2Int(1680, 1050), window.Size);
            for (int i = 0; i < 10; i++)
            {
                ConceptScreen.StepSize(-1);
            }
            Assert.AreEqual(new Vector2Int(1280, 720), window.Size);
            Assert.IsFalse(window.IsFullscreen);
        }

        [Test]
        public void FullscreenIsSharpAndTheWindowComesBackAsItWas()
        {
            window.Size = new Vector2Int(1431, 822);
            ConceptScreen.IsFullscreen = true;
            Assert.AreEqual(window.Display, window.Size, "A stretched window");
            ConceptScreen.IsFullscreen = false;
            Assert.AreEqual(new Vector2Int(1431, 822), window.Size);

            window.Change(window.Display, true);
            window.Display = new Vector2Int(1280, 800);     // a smaller display than last time
            ConceptScreen.IsFullscreen = false;
            Assert.AreEqual(new Vector2Int(1280, 720), window.Size);
        }
    }
}
