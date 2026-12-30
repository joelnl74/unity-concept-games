#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ConceptGames.Tests
{
    /// <summary>
    /// With the new text generator of Unity 6000.7.1f1, letters came out missing, stretched or too close together in about
    /// one start out of eight. Why is not known: it also happens with its parallel text jobs switched off. The older
    /// generator does not have this.
    /// Once Unity has fixed it, take out this test and "-unity-text-generator: standard" in the three themes.
    /// </summary>
    public class TextDrawingTests
    {
        [UnityTest]
        public IEnumerator EveryPanelUsesTheOlderTextGenerator()
        {
            var panels = AssetDatabase.FindAssets("t:PanelSettings", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).ToList();
            Assert.IsNotEmpty(panels);
            var labels = new List<(string path, Label label)>();
            var screens = new List<GameObject>();
            foreach (string path in panels)
            {
                var screen = new GameObject(path);
                screens.Add(screen);
                var document = screen.AddComponent<UIDocument>();
                document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
                var label = new Label("Aa");
                document.rootVisualElement.Add(label);
                labels.Add((path, label));
            }
            yield return null;
            yield return null;
            var wrong = labels.Where(l => l.label.resolvedStyle.unityTextGenerator != TextGeneratorType.Standard).Select(l => l.path).ToList();
            screens.ForEach(Object.Destroy);
            Assert.IsEmpty(wrong, "These panels use the new text generator:\n" + string.Join("\n", wrong));
        }
    }
}
#endif
