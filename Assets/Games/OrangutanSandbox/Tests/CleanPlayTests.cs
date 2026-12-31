using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The places to swing from that stand apart from the roofs, and the doorways of the shops.</summary>
    public class CleanPlayTests
    {

        [TearDown]
        public void Restore() => Time.captureFramerate = 0;

        static readonly object[] Places =
        {
            new object[] { "swing_set", new Vector3(56.8f, .3f, 27.2f), Vector3.forward },
            new object[] { "clothes_line", new Vector3(-48.3f, 5.3f, 38.4f), new Vector3(1f, 0f, -.5f) },
            new object[] { "yard_scaffold", new Vector3(103.4f, 4.4f, 18.9f), Vector3.left },
            new object[] { "yard_scaffold", new Vector3(104.6f, 7.2f, 18.9f), Vector3.left }
        };

        [UnityTest]
        public IEnumerator CanBeSwungFrom([ValueSource(nameof(Places))] object place)
        {
            var (name, from, dir) = ((string)((object[])place)[0], (Vector3)((object[])place)[1], (Vector3)((object[])place)[2]);
            yield return StyleCapture.Load();
            var game = SandboxGame.Instance;
            var ape = game.Ape;
            ape.Teleport(from);
            game.Cam.Yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            yield return StyleCapture.Wait(.5f);
            ape.ExternalMove = dir.normalized * .6f;
            float end = Time.time + 1.2f;
            while (Time.time < end && (ape.Target == null || ape.Target.Name != name)) yield return null;
            Assert.IsTrue(ape.Target != null && ape.Target.Name == name, name + " is not offered at " + ape.transform.position + ", but " + (ape.Target != null ? ape.Target.Name : "nothing"));
            ape.PressTraverse();
            end = Time.time + 2f;
            while (Time.time < end && ape.State != ApeState.Swing) yield return null;
            Assert.AreEqual(ApeState.Swing, ape.State, name + ": did not get hold of it");
            ape.ExternalMove = dir.normalized;
            float fastest = 0f;
            end = Time.time + 3f;
            while (Time.time < end) { fastest = Mathf.Max(fastest, ape.Velocity.magnitude); yield return null; }
            StyleCapture.Shot("play_" + name + (from.y > 7f ? "_roof" : ""), 1280, 720, false);
            Assert.AreEqual(ApeState.Swing, ape.State, name + ": lost it while swinging");
            Assert.Greater(fastest, 2.5f, name + ": no room to swing");
            Debug.Log("[Clean] " + name + " swings at " + fastest.ToString("0.0") + " m/s");
        }

        [UnityTest]
        public IEnumerator TheShopDoorsOpenAndNothingStandsInTheWay()
        {
            yield return StyleCapture.Load();
            var ape = SandboxGame.Instance.Ape;
            foreach (var (shop, x, front) in new[] { ("Books", -18.65f, 9.6f), ("Outfitter", 1.7f, 9f), ("Bakery", 20.85f, 9.8f), ("Boathouse", 36.9f, 9f) })
            {
                ape.Teleport(new Vector3(x, .3f, front - 1.6f));
                yield return StyleCapture.Wait(.4f);
                ape.ExternalMove = Vector3.forward * .5f;
                float deepest = -9f;
                for (float end = Time.time + 1.6f; Time.time < end;) { deepest = Mathf.Max(deepest, ape.transform.position.z - front); yield return null; }
                ape.ExternalMove = Vector3.zero;
                Debug.Log("[Clean] door " + shop + ": " + deepest.ToString("0.00") + " m into the doorway");
                Assert.Greater(deepest, 1.5f, shop + ": something stands in the doorway");
            }
        }
    }
}
