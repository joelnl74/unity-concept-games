using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OrangutanSandbox.EditorTools.Tests
{
    /// <summary>What "Check The Scene" says about holds, tried on mistakes that are easy to make while laying out the town.</summary>
    public class ContactChecksTests
    {
        private const string ScenePath = "Assets/Games/OrangutanSandbox/OrangutanSandbox.unity";

        [SetUp]
        public void EmptyScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static Grip Hold(string name, Vector3 at, Transform parent = null)
        {
            var hold = new GameObject(name).AddComponent<Grip>();
            hold.transform.SetParent(parent, false);
            hold.transform.position = at;
            return hold;
        }

        private static ContactSupport Support(string name, string id)
        {
            var support = new GameObject(name).AddComponent<ContactSupport>();
            var edit = new SerializedObject(support);
            edit.FindProperty("placementId").stringValue = id;
            edit.ApplyModifiedPropertiesWithoutUndo();
            return support;
        }

        private static void Mentions(string part, Object where)
        {
            List<Finding> found = ContactChecks.CheckAll();
            Assert.IsTrue(found.Any(f => f.ToString().Contains(part) && f.Fix != "" && f.Where == where), "Nothing about \"" + part + "\" in:\n" + string.Join("\n", found));
        }

        [Test]
        public void AGoodPairOfHoldsHasNoRemarks()
        {
            Transform beam = Support("Beam", "beam").transform;
            Hold("A", Vector3.up * 4f, beam);
            Hold("B", new Vector3(5f, 4f, 0f), beam);
            Assert.IsEmpty(ContactChecks.CheckAll());
        }

        [Test]
        public void LooseHoldsGetOneRemarkTogether()
        {
            Transform folder = new GameObject("Grips").transform;
            Hold("A", Vector3.up * 4f, folder);
            Hold("B", new Vector3(5f, 4f, 0f), folder);
            Assert.AreEqual(1, ContactChecks.CheckAll().Count);
            Mentions("2 holds or climb surfaces, A first, have no Contact Support", folder.gameObject);
        }

        [Test]
        public void DuplicateAndMissingIdsAreFound()
        {
            ContactSupport beam = Support("Beam", "beam"), copy = Support("Beam (1)", "beam"), blank = Support("Blank", "");
            Hold("Bar", Vector3.up * 4f, beam.transform);
            Grip second = Hold("Bar", new Vector3(5f, 4f, 0f), copy.transform);
            Mentions("Placement Id: \"beam\" is also used by Beam.", copy);
            Mentions("Contact Id: \"beam/Bar\" is also used by Beam/Bar", second);
            Mentions("Placement Id: it is empty", blank);
        }

        [Test]
        public void UnusableSettingsAreFound()
        {
            Grip hold = Hold("Handless", Vector3.up * 4f);
            var edit = new SerializedObject(hold);
            edit.FindProperty("hands").intValue = 0;
            edit.FindProperty("spanMarkers").arraySize = 1;
            edit.ApplyModifiedPropertiesWithoutUndo();
            Mentions("Hands: it is empty", hold);
            Mentions("Span Markers: it has 1 entries", hold);
            var cart = new GameObject("Cart").AddComponent<Rigidbody>();
            Mentions("on the Rigidbody of Cart", Hold("On the cart", new Vector3(3f, 4f, 0f), cart.transform));
        }

        [Test]
        public void DeadEndsAndHoldsInsideWallsAreFound()
        {
            Mentions("no other hold within", Hold("Alone", Vector3.up * 4f));
            Grip inside = Hold("Inside", new Vector3(200f, 4f, 0f));
            GameObject.CreatePrimitive(PrimitiveType.Cube).transform.position = new Vector3(200f, 3.2f, 0f);
            Mentions("inside something solid", inside);
            Grip shutIn = Hold("Shut in", new Vector3(100f, 4f, 0f));
            Hold("Behind the wall", new Vector3(106f, 4f, 0f));
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(103f, 4f, 0f);
            wall.transform.localScale = new Vector3(1f, 20f, 20f);
            Mentions("in the way to all 1 holds", shutIn);
        }

        /// <summary>Broken identities in the real block fail; the rest is a judgement call for whoever lays it out, so it is only listed.</summary>
        [Test]
        public void TheBlockHasNoBrokenHolds()
        {
            EditorSceneManager.OpenScene(ScenePath);
            Grip[] grips = Object.FindObjectsByType<Grip>();
            ClimbSurface[] surfaces = Object.FindObjectsByType<ClimbSurface>();
            ContactSupport[] supports = Object.FindObjectsByType<ContactSupport>();
            Assert.GreaterOrEqual(grips.Length, 35);
            List<Finding> broken = ContactChecks.CheckIdentity(grips, surfaces, supports);
            broken.AddRange(ContactChecks.CheckSetup(grips, surfaces, supports));
            foreach (Finding finding in ContactChecks.CheckReach(grips))
            {
                Debug.Log("[Traversal] " + finding);
            }
            Assert.IsEmpty(broken, string.Join("\n", broken));
        }
    }
}
