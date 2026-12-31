using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace OrangutanSandbox.EditorTools.Tests
{
    /// <summary>Everything that can be carried has what the backpack shows and what a save would need.</summary>
    public class PropChecksTests
    {
        private static List<PropDefinition> Real => AssetDatabase.FindAssets("t:" + nameof(PropDefinition), new[] { SandboxLevelTools.Root + "Config" })
            .Select(g => AssetDatabase.LoadAssetAtPath<PropDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToList();

        [Test]
        public void EveryPropCanBeShownInTheBackpack()
        {
            List<PropDefinition> props = Real;
            Assert.Greater(props.Count, 20);
            List<Finding> found = new List<Finding>();
            PropChecks.CheckAssets(props.Cast<ScriptableObject>().ToList(), found);
            CollectionAssert.IsEmpty(found.Select(f => f.ToString()));
            foreach (PropDefinition prop in props)
            {
                Assert.IsNotNull(prop.Icon, prop.name + " has no picture");
                StringAssert.StartsWith("prop.", prop.Id);
            }
        }

        [Test]
        public void AnIdThatIsMissingOrUsedTwiceIsFound()
        {
            PropDefinition real = Real[0];
            PropDefinition twin = Object.Instantiate(real), empty = ScriptableObject.CreateInstance<PropDefinition>();
            try
            {
                List<Finding> found = new List<Finding>();
                PropChecks.CheckAssets(new List<ScriptableObject> { real, twin, empty }, found);
                Assert.AreEqual(5, found.Count, string.Join("\n", found));
                Assert.AreEqual(1, found.Count(f => f.ToString().Contains(real.Id)));
            }
            finally
            {
                Object.DestroyImmediate(twin);
                Object.DestroyImmediate(empty);
            }
        }
    }
}
