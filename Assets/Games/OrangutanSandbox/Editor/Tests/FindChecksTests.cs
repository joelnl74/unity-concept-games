using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OrangutanSandbox.EditorTools.Tests
{
    /// <summary>The finds in the real scene, and the mistakes that are easily made with them. Nothing here is saved.</summary>
    public class FindChecksTests
    {
        private const string Finds = "Game/World/LostAndFound/Finds/";

        [SetUp]
        public void OpenTheTown() => EditorSceneManager.OpenScene(ProjectCheck.ScenePath);

        [TearDown]
        public void DropEveryChange() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        private static List<Finding> Check()
        {
            List<Finding> found = new List<Finding>();
            FindChecks.CheckPlaces(found);
            return found;
        }

        [Test]
        public void EveryFindLiesOnSomethingInPlainSight()
        {
            List<Finding> found = Check();
            Assert.IsEmpty(found, string.Join("\n", found));
        }

        /// <summary>These go into saves: never change one, even when the find moves a little.</summary>
        [Test]
        public void ThePlaceIdsStay()
        {
            string[] places =
            {
                "back_lane.garden_shed.roof", "docks.east.end", "docks.west.end", "golf.cart_shelter.roof", "golf.green.second", "green.bandstand.roof",
                "hill.trail.fallen_log", "main_street.bakery.roof", "main_street.boathouse.hoist", "main_street.books.roof", "main_street.cafe.balcony",
                "main_street.outfitter.pergola", "marina.crane.jib", "square.fountain.bowl", "treehouse.hut.roof", "west_park.fire_pit"
            };
            CollectionAssert.AreEquivalent(places, GameObject.Find(Finds.TrimEnd('/')).transform.Cast<Transform>().Select(t => t.name));
        }

        [TestCase("main_street.bakery.roof", 0.1f, "hangs in the air")]
        [TestCase("main_street.boathouse.hoist", 0.6f, "hangs in the air")]
        [TestCase("marina.crane.jib", 0.6f, "hangs in the air")]
        [TestCase("treehouse.hut.roof", -0.1f, "no foot to stand on")]
        [TestCase("docks.west.end", -0.25f, "inside")]
        public void OneThatFloatsOrIsSunkInIsNoticed(string place, float up, string problem)
        {
            GameObject find = GameObject.Find(Finds + place);
            find.transform.position += Vector3.up * up;
            Finding found = Check().Single();
            Assert.AreEqual(find, found.Where);
            Assert.AreEqual(FindingSeverity.Error, found.Severity);
            StringAssert.Contains(problem, found.Problem);
            StringAssert.Contains(problem, ProjectCheck.CheckOpenScenes().Single(f => f.Severity == FindingSeverity.Error).Problem, "It has to be a part of Check The Scene");
        }

        [Test]
        public void OneWithoutAPlaceOfItsOwnIsNoticed()
        {
            GameObject.Find(Finds + "docks.east.end").name = "docks.west.end";
            List<Finding> found = Check();
            Assert.AreEqual(2, found.Count, string.Join("\n", found));
            Assert.IsTrue(found.All(f => f.Problem.Contains("same place ID")));
        }

        [Test]
        public void OneThatIsMissingIsNoticed()
        {
            Object.DestroyImmediate(GameObject.Find(Finds + "square.fountain.bowl"));
            StringAssert.Contains("0 times", Check().Single().Problem);
        }
    }
}
