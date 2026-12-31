using System;
using System.Collections;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>The Display page with each device alone, and what its rows do to the picture of the town.</summary>
    public class SettingsDisplayTests
    {
        private const int DisplayPage = 1;

        private SettingsStage stage;
        private KeptDisplay kept;
        private FakeWindow window;

        private UniversalRenderPipelineAsset Pipeline => (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;

        private IEnumerator Open(bool keyboard, bool mouse, bool pad)
        {
            kept = new KeptDisplay();
            ConceptScreen.Window = window = new FakeWindow();
            ConceptSettings.VSync = true;
            ConceptSettings.FrameLimit = 0;
            stage = new SettingsStage();
            yield return stage.Open(keyboard, mouse, pad);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            yield return stage.Close();
            kept.Dispose();
        }

        private OptionRow Row(string name) => stage.Menus.Q<OptionRow>(name);

        private IEnumerator WalkTo(string row, Func<IEnumerator> down)
        {
            for (int i = 0; i < 12 && stage.Focused?.name != row; i++)
            {
                yield return down();
            }
            Assert.AreEqual(row, stage.Focused?.name);
        }

        /// <summary>From the open Display page through all rows about the picture.</summary>
        private IEnumerator UseEveryRow(Func<IEnumerator> down, Func<IEnumerator> left, Func<IEnumerator> right, Func<IEnumerator> select)
        {
            yield return WalkTo("quality", down);
            ConceptSettings.Quality = FirstQuality.High;
            yield return left();
            Assert.AreEqual("Medium", Row("quality").Value);
            yield return left();
            Assert.AreEqual("Low", Row("quality").Value);
            Assert.AreEqual(FirstQuality.Low, QualitySettings.GetQualityLevel());
            Assert.AreEqual(FirstQuality.Low, PlayerPrefs.GetInt("concept.graphics", -1), "Not saved");

            yield return WalkTo("vsync", down);
            StringAssert.Contains("vertical sync", Row("frameLimit").Value, "It does not say why the limit does nothing");
            yield return right();
            Assert.AreEqual("Off", Row("vsync").Value);
            Assert.AreEqual("Off", Row("frameLimit").Value);
            Assert.AreEqual(0, QualitySettings.vSyncCount);
            yield return WalkTo("frameLimit", down);
            yield return right();
            yield return right();
            Assert.AreEqual("60 per second", Row("frameLimit").Value);
            Assert.AreEqual(60, Application.targetFrameRate);
            Assert.AreEqual(60, PlayerPrefs.GetInt("concept.fps"));

            yield return WalkTo("fullscreen", down);
            yield return select();
            Assert.IsTrue(window.IsFullscreen);
            Assert.AreEqual("1920 x 1080", Row("resolution").Value);
            yield return WalkTo("resolution", down);
            yield return left();
            Assert.AreEqual("1600 x 900", Row("resolution").Value);
            Assert.AreEqual(new Vector2Int(1600, 900), window.Size);
            yield return right();
            yield return right();
            Assert.AreEqual("1920 x 1080", Row("resolution").Value, "Past the largest one");
            Assert.IsTrue(window.IsFullscreen);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator WithTheKeyboardOnly()
        {
            yield return Open(true, false, false);
            yield return stage.Key(Key.Escape, Key.DownArrow, Key.Enter, Key.Tab);
            Assert.AreEqual(DisplayPage, stage.Game.Menus.Settings.Page);
            yield return UseEveryRow(() => stage.Key(Key.DownArrow), () => stage.Key(Key.LeftArrow), () => stage.Key(Key.RightArrow), () => stage.Key(Key.Enter));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator WithAControllerOnly()
        {
            yield return Open(false, false, true);
            yield return stage.Press(GamepadButton.Start, GamepadButton.DpadDown, GamepadButton.South, GamepadButton.RightShoulder);
            Assert.AreEqual(DisplayPage, stage.Game.Menus.Settings.Page);
            yield return UseEveryRow(() => stage.Press(GamepadButton.DpadDown), () => stage.Press(GamepadButton.DpadLeft),
                () => stage.Press(GamepadButton.DpadRight), () => stage.Press(GamepadButton.South));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator WithTheMouseOnly()
        {
            yield return Open(false, true, false);
            stage.Game.ToggleMenu();
            yield return SettingsStage.Frames(3);
            yield return stage.Click(stage.Menus.Q("openSettings"));
            yield return stage.Click(stage.Menus.Q("displayTab"));
            Assert.AreEqual(DisplayPage, stage.Game.Menus.Settings.Page);
            ConceptSettings.Quality = FirstQuality.High;
            var arrows = Row("quality").Query<Label>(className: "option__arrow").ToList();
            yield return stage.Click(arrows[0]);
            Assert.AreEqual("Medium", Row("quality").Value);
            yield return stage.Click(arrows[1]);
            Assert.AreEqual("High", Row("quality").Value);
            yield return stage.Click(Row("vsync"));
            Assert.IsFalse(ConceptSettings.VSync);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator AnotherLevelKeepsTheFrameRateThePlayerChose()
        {
            yield return Open(true, false, false);
            ConceptSettings.VSync = false;
            ConceptSettings.FrameLimit = 90;
            foreach (int level in new[] { FirstQuality.Low, FirstQuality.Medium, FirstQuality.High })
            {
                ConceptSettings.Quality = level;
                Assert.AreEqual(0, QualitySettings.vSyncCount, "The level switched vertical sync on again");
                Assert.AreEqual(90, Application.targetFrameRate);
            }
            ConceptSettings.VSync = true;
            Assert.AreEqual(1, QualitySettings.vSyncCount);
        }

        /// <summary>High is the shared asset, sharpened by the scene. The others are their own assets, and nothing writes to those.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator EveryLevelShowsItsOwnShadowsAndLeavesNoTrace()
        {
            var shared = (UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline;
            string before = JsonUtility.ToJson(shared);
            yield return Open(true, false, false);
            ConceptSettings.Quality = FirstQuality.High;
            Assert.AreSame(shared, Pipeline);
            Assert.AreEqual((80f, 4, 4096, 4), Numbers(), "High no longer looks as it did");
            foreach (int level in new[] { FirstQuality.Medium, FirstQuality.Low })
            {
                string own = JsonUtility.ToJson(QualitySettings.GetRenderPipelineAssetAt(level));
                ConceptSettings.Quality = level;
                yield return null;
                Assert.AreSame(QualitySettings.GetRenderPipelineAssetAt(level), Pipeline);
                Assert.AreEqual(own, JsonUtility.ToJson(Pipeline), "The scene changed the asset of " + QualitySettings.names[level]);
                Assert.AreEqual(before, JsonUtility.ToJson(shared), "The shared asset did not get its own numbers back");
            }
            ConceptSettings.Quality = FirstQuality.High;
            Assert.AreEqual((80f, 4, 4096, 4), Numbers());
            yield return stage.Close();
            Assert.AreEqual(before, JsonUtility.ToJson(shared));
            yield return stage.Open(true, false, false);
        }

        private (float, int, int, int) Numbers() =>
            (Pipeline.shadowDistance, Pipeline.shadowCascadeCount, Pipeline.mainLightShadowmapResolution, Pipeline.msaaSampleCount);
    }
}
