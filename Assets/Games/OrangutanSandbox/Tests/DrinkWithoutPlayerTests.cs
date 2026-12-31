using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>An orangutan without a player, a town or a prop drinks as well: the one on the first screen does.</summary>
    public class DrinkWithoutPlayerTests
    {
        private const string Folder = "Assets/Games/OrangutanSandbox/Prefabs/";
        private Scene own, before;

        [SetUp]
        public void Open()
        {
            before = SceneManager.GetActiveScene();
            own = SceneManager.CreateScene("DrinkAlone");
            SceneManager.SetActiveScene(own);
            Time.captureFramerate = 60;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            Time.captureFramerate = 0;
            SceneManager.SetActiveScene(before);
            yield return SceneManager.UnloadSceneAsync(own);
        }

        [UnityTest]
        public IEnumerator DrinksACanThatIsNoPropOverAndOver()
        {
            Vector3 far = new Vector3(0f, 500f, 900f);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = far + Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(10f, 1f, 10f);
            GameObject one = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "MenuOrangutan.prefab"), far, Quaternion.identity);
            DrinkCan can = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Props/BeerCanLook.prefab")).GetComponent<DrinkCan>();
            OrangutanPose pose = one.GetComponent<OrangutanPose>();
            one.GetComponent<MenuOrangutan>().enabled = false;      // it would wave and scratch in between
            yield return StyleCapture.Wait(0.5f);
            Assert.IsFalse(pose.Drink(), "It drinks out of an empty hand");
            Transform head = one.GetComponentsInChildren<MeshFilter>().First(m => m.name == "Head").transform;
            // the drawn hand: CarryHand is only where something is held, and with nothing in it breathes on with the body where it was last
            Transform hand = one.GetComponentsInChildren<MeshFilter>().First(m => m.name == "HandR").transform;
            int supports = pose.Supports;
            float height = hand.position.y;
            pose.HoldInHand(can);
            yield return StyleCapture.Wait(0.5f);
            for (int round = 0; round < 2; round++)
            {
                Assert.IsTrue(pose.Drink());
                yield return null;
                yield return null;
                Assert.IsTrue(pose.IsDrinking);
                float nearest = 9f;
                while (pose.IsDrinking)
                {
                    nearest = Mathf.Min(nearest, Vector3.Distance(can.transform.TransformPoint(can.Middle + can.Config.Rim), head.TransformPoint(DrinkContactTests.Lips)));
                    yield return null;
                }
                Assert.Less(nearest, 0.02f, "The can never comes to the mouth");
                Assert.IsTrue(can.IsEmpty);
                Assert.Less(Vector3.Distance(can.transform.TransformPoint(can.Middle), pose.CarryHand.position), 0.01f, "The empty can hangs beside the hand");
                yield return StyleCapture.Wait(1f);
                can.Refill();
            }
            pose.HoldInHand(null);
            Object.Destroy(can.gameObject);
            yield return StyleCapture.Wait(1f);
            Assert.AreEqual(0f, pose.Upright, "It does not go down on all fours again");
            Assert.AreEqual(supports, pose.Supports);
            Assert.AreEqual(height, hand.position.y, 0.01f, "The hand does not come back to where it was");
            Debug.Log("[Drink] without a player: supports " + supports + ", hand " + (height - far.y).ToString("0.000") + " > " + (hand.position.y - far.y).ToString("0.000"));
        }
    }
}
