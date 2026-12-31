using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The edge of the play area, the moving water and the things that live on it.</summary>
    public class WorldTests
    {
        SandboxGame game;

        IEnumerator Load()
        {
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            game.Ape.ExternalInput = true;
            yield return new WaitForSeconds(0.3f);
        }

        [TearDown]
        public void Restore() => Time.timeScale = 1f;

        [UnityTest]
        public IEnumerator EverythingToPlayWithIsInsideTheEdge()
        {
            yield return Load();
            var area = game.Level.Area;
            foreach (var g in game.Level.Grips) Assert.IsTrue(area.Contains(g.Position), g.Name + " is outside");
            foreach (var p in game.Level.Props) Assert.IsTrue(area.Contains(p.Home), p.Type + " is outside at " + p.Home);
            foreach (var p in game.Level.People) Assert.IsTrue(area.Contains(p.transform.position), p.name + " is outside at " + p.transform.position);
            for (float s = 0f; s < game.Level.Loop.Length; s += 4f) Assert.IsTrue(area.Contains(game.Level.Loop.At(s)), "The road leaves the play area at " + game.Level.Loop.At(s));
            foreach (var t in game.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("TRAIL_"))) Assert.IsTrue(area.Contains(t.position), t.name + " is outside");
        }

        [UnityTest]
        public IEnumerator NobodyGetsPastTheEdge()
        {
            yield return Load();
            var ape = game.Ape;
            Time.timeScale = 3f;
            // running, jumping and thrown, at each stretch of fence, from the ground and from high up
            var tries = new (Vector3 from, Vector3 dir)[]
            {
                (new Vector3(-90f, 1f, 5f), Vector3.left), (new Vector3(-90f, 1f, 40f), Vector3.left), (new Vector3(-90f, 6f, 72f), Vector3.left), (new Vector3(-84f, 12f, 88f), new Vector3(-0.5f, 0f, 1f)),
                (new Vector3(-36f, 14f, 112f), Vector3.forward), (new Vector3(-20f, 14f, 100f), Vector3.right), (new Vector3(20f, 2f, 74f), Vector3.forward), (new Vector3(60f, 2f, 74f), Vector3.forward),
                (new Vector3(93f, 1f, 56f), Vector3.right), (new Vector3(108f, 1f, 37f), Vector3.forward), (new Vector3(118f, 1f, 20f), Vector3.right), (new Vector3(-34f, 30f, 108f), Vector3.forward), (new Vector3(20f, 26f, 68f), Vector3.forward)
            };
            foreach (var (from, dir) in tries)
            {
                ape.Teleport(from);
                yield return new WaitForFixedUpdate();
                ape.Body.linearVelocity = dir.normalized * 18f + Vector3.up * 7f;
                float end = Time.time + 3.5f, jump = 0f;
                while (Time.time < end)
                {
                    ape.ExternalMove = dir.normalized;
                    if (Time.time > jump && ape.State == ApeState.Ground) { ape.PressTraverse(); jump = Time.time + 0.4f; }
                    var p = ape.transform.position;
                    Assert.IsTrue(game.Level.Area.Contains(p), "Got out at " + p + " starting from " + from);
                    yield return null;
                }
            }
            ape.ExternalMove = Vector3.zero;
        }

        [UnityTest]
        public IEnumerator TheCartCannotDriveOffTheMap()
        {
            yield return Load();
            var cart = game.Cart;
            var ape = game.Ape;
            ape.Teleport(cart.SeatPosition + Vector3.up * 1.2f);
            float wait = Time.time + 3f;
            while (ape.State != ApeState.Cart && Time.time < wait) yield return null;
            Time.timeScale = 2f;
            foreach (var (from, dir) in new[] { (new Vector3(-80f, 0.5f, 6f), Vector3.left), (new Vector3(108f, 0.4f, 36f), Vector3.forward), (new Vector3(100f, 0.4f, 27f), Vector3.right) })
            {
                cart.Place(from, Quaternion.LookRotation(dir));
                float end = Time.time + 4f;
                while (Time.time < end)
                {
                    cart.Drive(1f, 0f, false);
                    Assert.IsTrue(game.Level.Area.Contains(cart.transform.position), "The cart got out at " + cart.transform.position);
                    yield return null;
                }
            }
        }

        [UnityTest]
        public IEnumerator SomebodyOutsideIsBroughtBack()
        {
            yield return Load();
            game.Ape.Teleport(new Vector3(-140f, 25f, 90f));
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(game.Level.Area.Contains(game.Ape.transform.position), "Left outside at " + game.Ape.transform.position);
        }

        [UnityTest]
        public IEnumerator WaterMovesAndBoatsRideIt()
        {
            yield return Load();
            var water = game.Level.Water;
            var ts = game.GetComponentsInChildren<Transform>();
            var moored = ts.Where(t => t.name.StartsWith("NC_Boat_") || t.name.StartsWith("NC_Float_")).ToArray();
            var sailing = ts.Where(t => t.name.StartsWith("NC_Craft_")).ToArray();
            Assert.Greater(moored.Length, 25);
            Assert.AreEqual(4, sailing.Length);
            var at = sailing.Select(t => t.position).ToArray();
            float lo = 9f, hi = -9f, boatLo = 9f, boatHi = -9f, end = Time.time + 6f;
            while (Time.time < end)
            {
                float h = water.Height(moored[0].position.x, moored[0].position.z), b = moored[0].position.y;
                lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); boatLo = Mathf.Min(boatLo, b); boatHi = Mathf.Max(boatHi, b);
                yield return null;
            }
            Assert.Greater(hi - lo, 0.10f, "The water is still");
            Assert.Less(hi, -1.25f, "The waves reach the promenade");
            Assert.Greater(boatHi - boatLo, 0.05f, "The boats do not ride the waves");
            for (int i = 0; i < sailing.Length; i++) Assert.Greater((sailing[i].position - at[i]).magnitude, 8f, sailing[i].name + " is not going anywhere");
        }

        [UnityTest]
        public IEnumerator PropsFloatAndAreFishedOut()
        {
            yield return Load();
            game.Ape.Teleport(new Vector3(60f, 1f, 30f));
            Time.timeScale = 2f;
            foreach (var type in new[] { "Box", "Banana", "Chair", "Bin" })
            {
                var prop = game.Level.Props.First(p => p.Type == type && !p.IsShopStock && p.Chain == null);
                prop.Body.position = new Vector3(-20f, 0.5f, -22f);
                prop.Body.WakeUp();
                yield return new WaitForSeconds(4f);
                float off = prop.Centre.y - game.Level.Water.Height(prop.Centre.x, prop.Centre.z);
                Assert.IsTrue(prop.Afloat, type + " does not float, it is at " + prop.Centre);
                Assert.Less(Mathf.Abs(off), 0.5f, type + " is not at the surface");
                yield return new WaitForSeconds(10f);
                Assert.Less((prop.transform.position - prop.Home).magnitude, 1f, type + " was not brought back");
            }
        }
    }
}
