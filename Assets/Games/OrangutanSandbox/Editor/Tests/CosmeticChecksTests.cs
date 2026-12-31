using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OrangutanSandbox.EditorTools.Tests
{
    /// <summary>Mistakes with things to find and wear that would only show once somebody has lost an item.</summary>
    public class CosmeticChecksTests
    {
        [Test]
        public void TwoItemsWithOneIdAndOneNotInTheCatalogAreReported()
        {
            CosmeticDefinition first = ScriptableObject.CreateInstance<CosmeticDefinition>();
            CosmeticDefinition second = ScriptableObject.CreateInstance<CosmeticDefinition>();
            CosmeticCatalog catalog = ScriptableObject.CreateInstance<CosmeticCatalog>();
            List<Finding> found = new List<Finding>();
            CosmeticChecks.CheckAssets(new List<ScriptableObject> { first, second, catalog }, found);
            Assert.AreEqual(1, found.Count(f => f.Severity == FindingSeverity.Error && f.Field == "Id"));
            Assert.AreEqual(2, found.Count(f => f.Problem.Contains("nobody can wear it")));
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void EverythingInTheCatalogHasAModelATabAndAPlaceInTheTown()
        {
            CosmeticCatalog catalog = AssetDatabase.LoadAssetAtPath<CosmeticCatalog>("Assets/Games/OrangutanSandbox/Config/Cosmetics/CosmeticCatalog.asset");
            List<Finding> found = new List<Finding>();
            CosmeticChecks.CheckAssets(catalog.Items.Cast<ScriptableObject>().Append(catalog).ToList(), found);
            EditorSceneManager.OpenScene(ProjectCheck.ScenePath);
            CosmeticChecks.CheckPlaces(found);
            Assert.IsEmpty(found.Select(f => f.Problem));
            foreach (CosmeticDefinition item in catalog.Items)
            {
                Assert.IsNotNull(item.Icon, item.name);
                Assert.IsNotEmpty(item.SourceText, item.name);
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void AnItemThatIsNowhereToBeFoundIsReported()
        {
            EditorSceneManager.OpenScene(ProjectCheck.ScenePath);
            Object.DestroyImmediate(Object.FindAnyObjectByType<LapObjective>().gameObject);
            List<Finding> found = new List<Finding>();
            CosmeticChecks.CheckPlaces(found);
            Assert.AreEqual(1, found.Count(f => f.Problem.Contains("cannot be found, earned or bought")));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void TwoPlacesWithOneIdAreReported()
        {
            EditorSceneManager.OpenScene(ProjectCheck.ScenePath);
            List<Finding> found = new List<Finding>();
            CosmeticChecks.CheckPlaces(found);
            Assert.IsEmpty(found);
            Object.Instantiate(Object.FindAnyObjectByType<CosmeticPickup>());
            CosmeticChecks.CheckPlaces(found);
            Assert.AreEqual(1, found.Count);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }
}
