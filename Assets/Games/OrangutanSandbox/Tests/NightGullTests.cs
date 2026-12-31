using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>At night most gulls sleep on their roosts, a close scare wakes them, and in the morning they are back where they live. OSB_SHOTS saves pictures.</summary>
    public class NightGullTests
    {
        private static readonly Vector3 Roof = new Vector3(-20f, 9.5f, 14f);

        private SandboxGame game;
        private OrangutanController ape;
        private Gull[] gulls;
        private Vector3[] homes;

        private int Sleepers => Mathf.RoundToInt(gulls.Length * gulls[0].Config.NightSleepers);

        private IEnumerator Load()
        {
            Random.InitState(5);
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            ape = game.Ape;
            ape.ExternalInput = true;
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(Roof);
            gulls = Object.FindObjectsByType<Gull>();
            homes = gulls.Select(g => g.transform.position).ToArray();
            yield return new WaitForSeconds(0.3f);
        }

        [TearDown]
        public void Restore()
        {
            Time.timeScale = 1f;
        }

        private static IEnumerator Until(System.Func<bool> isDone, float seconds)
        {
            float end = Time.time + seconds;
            while (!isDone() && Time.time < end)
            {
                yield return null;
            }
        }

        private IEnumerator Nightfall()
        {
            game.Day.Hold(23f);
            Time.timeScale = 4f;
            yield return Until(() =>
            {
                AssertNobodySharesAPost();
                return gulls.Count(g => g.Now == Gull.Mode.Sleep) >= Sleepers;
            }, 90f);
            yield return new WaitForSeconds(3f);
            AssertNobodySharesAPost();
            Time.timeScale = 1f;
        }

        private string States()
        {
            return string.Join(", ", gulls.Select(g => g.name + " " + g.Now + " " + g.transform.position));
        }

        /// <summary>No two on the same spot, whether they sleep there or live there.</summary>
        private void AssertNobodySharesAPost()
        {
            Gull[] down = gulls.Where(g => g.Now == Gull.Mode.Sit || g.Now == Gull.Mode.Sleep).ToArray();
            for (int i = 0; i < down.Length; i++)
            {
                for (int k = 0; k < i; k++)
                {
                    Assert.Greater((down[i].transform.position - down[k].transform.position).magnitude, 0.6f, down[i].name + " stands in " + down[k].name);
                }
            }
        }

        /// <summary>A spot under open sky near one of them, and one a bit further on for the orangutan.</summary>
        private static bool FindTable(Gull[] asleep, out Vector3 table, out Vector3 watcher)
        {
            table = watcher = Vector3.zero;
            foreach (Gull gull in asleep.Where(g => g.transform.position.y < 2.5f))
            {
                for (int i = 0; i < 16; i++)
                {
                    Vector3 way = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                    Vector3 stand = gull.transform.position + way * 9f;
                    if (asleep.All(g => (g.transform.position - stand).magnitude > g.Config.SleepRunScare + 1f) && IsOpen(gull.transform.position + way * 3f, out table) && IsOpen(stand, out watcher))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool IsOpen(Vector3 near, out Vector3 ground)
        {
            bool isGround = Physics.Raycast(near + Vector3.up, Vector3.down, out RaycastHit hit, 4f, Layers.World, QueryTriggerInteraction.Ignore) && hit.point.y > -0.3f && hit.normal.y > 0.95f;
            ground = hit.point;
            return isGround && !Physics.Raycast(ground + Vector3.up * 0.3f, Vector3.up, 20f, Layers.World, QueryTriggerInteraction.Ignore)
                && !Physics.CheckSphere(ground + Vector3.up * 0.7f, 0.5f, Layers.World, QueryTriggerInteraction.Ignore);
        }

        private static Transform Head(Gull gull)
        {
            return gull.GetComponentsInChildren<Transform>(true).First(t => t.name == "Head");
        }

        private static float Soles(Gull gull)
        {
            return gull.GetComponentsInChildren<Renderer>().Min(r => r.bounds.min.y);
        }

        private void Photograph(string name, Gull gull, Vector3 from)
        {
            StyleCapture.Frame(gull.transform.position + from, gull.transform.position + Vector3.up * 0.15f, 40f);
            StyleCapture.Shot("night/" + name, false);
            StyleCapture.Release();
        }

        [UnityTest]
        public IEnumerator MostSettleOnRoostsAndSleepThroughTheNight()
        {
            yield return Load();
            Assert.IsTrue(gulls.All(g => g.Now != Gull.Mode.Sleep && g.Roost == null), "Asleep in the afternoon");
            Assert.GreaterOrEqual(Object.FindObjectsByType<GullRoost>().Length, Sleepers, "Too few roosts in the scene");
            yield return Nightfall();
            Gull[] asleep = gulls.Where(g => g.Now == Gull.Mode.Sleep).ToArray();
            Assert.AreEqual(Sleepers, asleep.Length, States());
            Assert.Less(asleep.Length, gulls.Length, "Nobody is left to steal anything");
            Assert.AreEqual(asleep.Length, asleep.Select(g => g.Roost).Distinct().Count(), "Two share a roost");
            foreach (Gull gull in asleep)
            {
                Vector3 off = gull.transform.position - gull.Roost.transform.position;
                Assert.Less(new Vector2(off.x, off.z).magnitude, 0.05f, gull.name + " sleeps beside its roost");
                Assert.AreEqual(0f, Soles(gull) - gull.Roost.transform.position.y, 0.12f, gull.name + " floats above its roost or sinks into it");
                Assert.Greater(Vector3.Angle(Head(gull).forward, gull.transform.forward), 100f, gull.name + " does not tuck its head in");
            }
            Photograph("gull_asleep", asleep.OrderBy(g => g.transform.position.y).First(), new Vector3(1.1f, 0.5f, -1.4f));

            // Food in the open next to a sleeper, with the orangutan near enough to make it worth stealing. By day it is gone in seconds.
            PropItem banana = game.Level.Props.First(p => p.Type == "Banana" && !p.IsShopStock && p.Chain == null && p.Belonging == null);
            Assert.IsTrue(FindTable(asleep, out Vector3 table, out Vector3 watcher), "No sleeper with open ground next to it");
            ape.Teleport(watcher + Vector3.up * 0.05f);
            banana.PickUp(ape.transform);
            banana.Release(table + Vector3.up * 0.2f, Vector3.zero);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(game.Life.Flock.StillFood(banana), "No gull would want this");
            Time.timeScale = 4f;
            for (float end = Time.time + 60f; Time.time < end;)
            {
                foreach (Gull gull in asleep)
                {
                    Assert.AreEqual(Gull.Mode.Sleep, gull.Now, gull.name + " does not stay asleep");
                }
                Assert.IsFalse(asleep.Contains(game.Life.Flock.Thief), "A sleeping gull steals");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator AWokenGullFliesUpAndGoesBackToSleep()
        {
            yield return Load();
            yield return Nightfall();
            GullConfig config = gulls[0].Config;
            // One that sleeps where the orangutan can stand next to it, and by day would not let it come so near. Without a
            // gull next to it that is up: that one is shy as by day and takes its neighbours along.
            Gull[] up = gulls.Where(g => g.Now != Gull.Mode.Sleep).ToArray();
            Gull gull = gulls.Where(g => g.Now == Gull.Mode.Sleep && g.transform.position.y < 1.6f && up.All(u => (u.transform.position - g.transform.position).magnitude > config.SleepPanic + 1f)).OrderBy(g => g.transform.position.y).First();
            Vector3 bed = gull.transform.position;
            Vector3 roost = gull.Roost.transform.position;
            Vector3 ground = Vector3.zero;
            bool hasGround = false;
            for (int i = 0; i < 16 && !hasGround; i++)
            {
                Vector3 at = roost + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * (config.SleepScare + 0.6f);
                hasGround = Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 4f, Layers.World, QueryTriggerInteraction.Ignore) && hit.point.y > -0.8f
                    && !Physics.CheckSphere(hit.point + Vector3.up * 0.7f, 0.4f, Layers.World, QueryTriggerInteraction.Ignore);
                ground = hit.point;
            }
            Assert.IsTrue(hasGround, "Nowhere to stand near " + roost);
            ape.Teleport(ground + Vector3.up * 0.05f);
            Assert.Less((ape.transform.position - bed).magnitude, gull.Shyness + 0.3f, "By day this would be far away as well");
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(Gull.Mode.Sleep, gull.Now, "Wakes from somebody who stands still at " + (ape.transform.position - bed).magnitude + " m");

            Vector3 way = roost - ape.transform.position;
            way.y = 0f;
            ape.Teleport(ape.transform.position + way.normalized * 1.7f + Vector3.up * 0.05f);
            yield return Until(() => gull.Now != Gull.Mode.Sleep, 1.5f);
            Assert.AreEqual(Gull.Mode.Burst, gull.Now, "Sleeps on with somebody at " + (ape.transform.position - bed).magnitude + " m");
            yield return new WaitForSeconds(1f);
            Assert.Greater(gull.transform.position.y - roost.y, 2f, "Does not fly up");
            ape.Teleport(Roof);
            Time.timeScale = 3f;
            yield return Until(() => gull.Now == Gull.Mode.Sleep, 45f);
            Assert.AreEqual(Gull.Mode.Sleep, gull.Now, "Did not go back to sleep, at " + gull.transform.position);
            Assert.Less((gull.transform.position - bed).magnitude, 0.05f, "Sleeps somewhere else");
        }

        [UnityTest]
        public IEnumerator AThrownPropWakesOneToo()
        {
            yield return Load();
            yield return Nightfall();
            Gull gull = gulls.First(g => g.Now == Gull.Mode.Sleep);
            PropItem apple = game.Level.Props.First(p => p.Type == "Apple" && !p.IsShopStock && p.Belonging == null);
            apple.PickUp(ape.transform);
            apple.Release(gull.transform.position + new Vector3(-2.4f, 0.9f, 0f), new Vector3(8f, 0.5f, 0f));
            yield return Until(() => gull.Now != Gull.Mode.Sleep, 1.2f);
            Assert.AreEqual(Gull.Mode.Burst, gull.Now);
        }

        [UnityTest]
        public IEnumerator InTheMorningTheyAreBackWhereTheyLive()
        {
            yield return Load();
            yield return Nightfall();
            Assert.Greater(gulls.Count(g => g.Now == Gull.Mode.Sleep), 0, "Nobody slept");
            game.Day.Hold(9f);
            Time.timeScale = 4f;
            yield return Until(() =>
            {
                AssertNobodySharesAPost();
                return gulls.Select((g, i) => g.Perches ? g.Now == Gull.Mode.Sit && (g.transform.position - homes[i]).magnitude < 0.2f : g.Now == Gull.Mode.Round).All(ok => ok);
            }, 90f);
            var wrong = new List<string>();
            for (int i = 0; i < gulls.Length; i++)
            {
                Gull gull = gulls[i];
                bool isHome = gull.Perches ? gull.Now == Gull.Mode.Sit && (gull.transform.position - homes[i]).magnitude < 0.2f : gull.Now == Gull.Mode.Round;
                if (!isHome || gull.Roost != null)
                {
                    wrong.Add(gull.name + " " + gull.Now + " " + gull.transform.position + " lives at " + homes[i]);
                }
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }
    }
}
