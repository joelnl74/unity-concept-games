using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The three bookmarks for comparing the game with the Style A targets 01_Main_Street, 02_Awning_Swing and
    /// 03_Rooftop_Run: taken from the cameras under Game > Views, same clock, same seed every run. With OSB_SHOTS set each view is saved with and without
    /// HUD, and its cost is added to cost.txt.
    /// </summary>
    public class StyleViewTests
    {
        [TearDown]
        public void Restore() => Time.captureFramerate = 0;

        static void Save(string name)
        {
            StyleCapture.Shot(name);
            StyleCapture.Shot(name + "_nohud", false);
            StyleCapture.Cost(name);
        }

        [UnityTest]
        public IEnumerator Street()
        {
            yield return StyleCapture.Load();
            var game = SandboxGame.Instance;
            game.Ape.Teleport(new Vector3(-57.2f, 0.1f, -0.3f));
            game.Cart.Place(new Vector3(-53.2f, 0.05f, -1.9f), Quaternion.Euler(0f, 96f, 0f));
            Face(game.Ape, 285f);
            for (float end = Time.time + 5.9f; Time.time < end;) { Face(game.Ape, 285f); yield return null; }      // into the idle scratch
            Assert.IsTrue(game.Ape.OnFeet);
            StyleCapture.Frame("View_Street");
            Save("street");
        }

        [UnityTest]
        public IEnumerator Awning()
        {
            yield return StyleCapture.Load();
            var game = SandboxGame.Instance;
            var ape = game.Ape;
            var hold = game.Level.Grips.First(g => g.Name == "cafe_awning_bar");
            Hand(ape, -1);
            ape.HangFrom(hold, hold.Closest(new Vector3(-31.5f, 3f, 5.82f)));
            for (float end = Time.time + 2f; Time.time < end;)
            {
                Face(ape, 80f);
                Hand(ape, -1);
                game.Cart.Place(new Vector3(-24.3f, 0.05f, 0.2f), Quaternion.Euler(0f, 84f, 0f));
                yield return null;
            }
            Assert.AreEqual(ApeState.Swing, ape.State);
            StyleCapture.Frame("View_Awning");
            Save("awning");
        }

        [UnityTest]
        public IEnumerator Rooftop()
        {
            yield return StyleCapture.Load();
            var game = SandboxGame.Instance;
            var ape = game.Ape;
            ape.Teleport(new Vector3(-24.5f, 8.95f, 11.6f));
            game.Cart.Place(new Vector3(-9f, 0.05f, 0.6f), Quaternion.Euler(0f, 90f, 0f));
            game.Cam.Yaw = 90f;
            yield return StyleCapture.Wait(0.4f);
            ape.ExternalMove = Vector3.right;
            while (ape.transform.position.x < -18.2f) yield return null;
            Assert.IsTrue(ape.OnFeet);
            StyleCapture.Frame("View_Rooftop");
            Save("rooftop");
            ape.ExternalMove = Vector3.zero;
        }

        static readonly System.Reflection.MethodInfo facing = typeof(OrangutanController).GetProperty("Facing").GetSetMethod(true),
            hand = typeof(OrangutanController).GetProperty("HandSide").GetSetMethod(true);
        static void Face(OrangutanController ape, float yaw) => facing.Invoke(ape, new object[] { yaw });
        static void Hand(OrangutanController ape, int side) => hand.Invoke(ape, new object[] { side });
    }
}
