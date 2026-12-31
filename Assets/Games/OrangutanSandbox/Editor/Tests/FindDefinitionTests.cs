using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace OrangutanSandbox.EditorTools.Tests
{
    /// <summary>The sixteen lost objects are complete: every one has its own ID, texts, looks and place on the shelf.</summary>
    public class FindDefinitionTests
    {
        private const string Finds = SandboxLevelTools.Root + "Config/Finds";
        private const string Shelf = SandboxLevelTools.Root + "Prefabs/Finds/FindsShelf.prefab";

        private static List<FindDefinition> Load()
        {
            return AssetDatabase.FindAssets("t:" + nameof(FindDefinition), new[] { Finds }).Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<FindDefinition>).ToList();
        }

        [Test]
        public void EveryPlaceOnTheShelfHasOneFind()
        {
            List<FindDefinition> finds = Load();
            CollectionAssert.AreEquivalent(Enumerable.Range(0, FindDefinition.ShelfPlaces), finds.Select(f => f.ShelfPlace));
            CollectionAssert.AllItemsAreUnique(finds.Select(f => f.Id));
            CollectionAssert.AllItemsAreUnique(finds.Select(f => f.LocalizationKey));
            CollectionAssert.AllItemsAreUnique(finds.Select(f => f.Prefab));
        }

        [Test]
        public void EveryFindHasTextsAndLooks()
        {
            foreach (FindDefinition find in Load())
            {
                StringAssert.IsMatch("^lost\\.[a-z_]+$", find.Id, find.name);
                StringAssert.IsMatch("^find\\.[a-z_]+$", find.LocalizationKey, find.name);
                Assert.IsNotEmpty(find.DisplayName, find.name);
                Assert.IsNotEmpty(find.Description, find.name);
                Assert.IsNotNull(find.Icon, find.name + " has no picture");
                Assert.IsNotNull(find.Prefab, find.name + " has no prefab");
                Assert.IsNull(find.Prefab.GetComponentInChildren<Collider>(true), find.name + " is only looks, picking it up is not its job");

                MeshRenderer drawn = find.Prefab.GetComponent<MeshRenderer>();
                Assert.IsNotNull(drawn, find.name + " is not drawn");
                CollectionAssert.AllItemsAreNotNull(drawn.sharedMaterials, find.name);
                Bounds size = drawn.GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.That(size.min.y, Is.EqualTo(0f).Within(0.02f), find.name + " does not stand on its origin");
                Assert.That(size.size.y, Is.InRange(0.25f, 0.55f), find.name + " has the wrong size, m");
            }
        }

        [Test]
        public void TheShelfHasSixteenPlacesAndCanBeWalkedInto()
        {
            GameObject shelf = AssetDatabase.LoadAssetAtPath<GameObject>(Shelf);
            Assert.IsNotNull(shelf, Shelf);
            List<string> places = shelf.GetComponentsInChildren<Transform>(true).Select(t => t.name).Where(n => n.StartsWith("PLACE_")).OrderBy(n => n).ToList();
            CollectionAssert.AreEqual(Enumerable.Range(0, FindDefinition.ShelfPlaces).Select(i => "PLACE_" + i.ToString("00")), places);
            Assert.IsNotNull(shelf.GetComponentInChildren<MeshCollider>(true).sharedMesh);
        }
    }
}
