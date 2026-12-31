using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>Gulls scatter together, land again where they sat, and steal food that is left lying about. OSB_SHOTS saves pictures.</summary>
    public class GullTests
    {
        SandboxGame game;
        OrangutanController ape;
        CameraProbe probe;
        Gull[] street;

        IEnumerator Load()
        {
            Random.InitState(5);
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            ape = game.Ape;
            ape.ExternalInput = true;
            ape.ExternalMove = Vector3.zero;
            street = Object.FindObjectsByType<Gull>().Where(g => g.name.StartsWith("StreetGull") && g.transform.position.x < 0f).ToArray();
            Assert.GreaterOrEqual(street.Length, 3);
            probe = new GameObject("Probe").AddComponent<CameraProbe>();
            probe.Game = game;
            probe.Folder = System.Environment.GetEnvironmentVariable("OSB_SHOTS");
            yield return new WaitForSeconds(0.5f);
        }

        [TearDown]
        public void Restore() => Time.timeScale = 1f;

        static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (!done() && Time.time < end) yield return null;
        }

        void Look(Vector3 at, float pitch = 8f)
        {
            var to = at - ape.Centre;
            game.Cam.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            game.Cam.Pitch = pitch;
            game.Cam.Snap();
        }

        PropItem Banana => game.Level.Props.Where(p => p.Type == "Banana" && !p.IsShopStock && p.Chain == null).OrderBy(p => (p.Home - new Vector3(-20f, 0f, -8f)).sqrMagnitude).First();

        /// <summary>Picks up a banana at its table and leaves it on the promenade in the open.</summary>
        IEnumerator LeaveABanana(PropItem banana, Vector3 at)
        {
            ape.Teleport(at + Vector3.up * 0.02f);
            banana.Body.position = at + new Vector3(0.6f, 0.2f, 0f);
            banana.transform.position = banana.Body.position;
            yield return Until(() => ape.NearProp == banana && ape.State == ApeState.Ground, 1.5f);
            ape.PressInteract();
            Assert.AreEqual(banana, ape.Carried);
            yield return new WaitForSeconds(0.2f);
            ape.PressInteract();
            Assert.IsNull(ape.Carried);
        }

        [UnityTest]
        public IEnumerator ScatterTogetherAndLandWhereTheySat()
        {
            yield return Load();
            var spots = street.Select(g => g.transform.position).ToArray();
            var middle = spots.Aggregate((a, b) => a + b) / spots.Length;
            ape.Teleport(middle + new Vector3(-9f, 0.05f, 0.3f));
            Look(middle);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(street.All(g => g.Now == Gull.Mode.Sit), "Frightened by somebody who stands far away");
            probe.Shot("gulls_sit");
            ape.ExternalMove = Vector3.right;
            yield return Until(() => street.All(g => g.Now == Gull.Mode.Burst), 3f);
            Assert.IsTrue(street.All(g => g.Now != Gull.Mode.Sit), "Some stayed: " + string.Join(", ", street.Select(g => g.Now)));
            yield return new WaitForSeconds(0.15f);
            probe.Shot("gulls_burst");
            ape.ExternalMove = Vector3.zero;
            yield return new WaitForSeconds(1f);
            for (int i = 0; i < street.Length; i++) Assert.Greater(street[i].transform.position.y - spots[i].y, 2f, "Did not fly up");
            ape.Teleport(new Vector3(-20f, 9.5f, 14f));
            Time.timeScale = 4f;
            yield return Until(() => street.All(g => g.Now == Gull.Mode.Sit), 70f);
            Time.timeScale = 1f;
            Assert.IsTrue(street.All(g => g.Now == Gull.Mode.Sit), "Not all came back: " + string.Join(", ", street.Select(g => g.Now + " " + g.transform.position)));
            for (int i = 0; i < street.Length; i++) Assert.Less((street[i].transform.position - spots[i]).magnitude, 0.2f, "Landed somewhere else");
        }

        [UnityTest]
        public IEnumerator AThrownPropScattersThem()
        {
            yield return Load();
            var at = street[0].transform.position;
            ape.Teleport(at + new Vector3(-20f, 0.1f, 0f));
            var p = game.Level.Props.First(x => x.Type == "Apple" && !x.IsShopStock);
            p.Body.position = at + new Vector3(-2.5f, 1.2f, 0f);
            p.Body.linearVelocity = new Vector3(7f, 2f, 0f);
            yield return Until(() => street.All(g => g.Now != Gull.Mode.Sit), 1f);
            Assert.IsTrue(street.All(g => g.Now != Gull.Mode.Sit), string.Join(", ", street.Select(g => g.Now)));
        }

        [UnityTest]
        public IEnumerator StealABananaAndTheTownGetsItBack()
        {
            yield return Load();
            var banana = Banana;
            var home = banana.Home;
            var at = new Vector3(-22f, 0.17f, -9f);
            yield return LeaveABanana(banana, at);
            ape.Teleport(at + new Vector3(-6f, 0.05f, 0f));
            Look(at);
            yield return Until(() => game.Life.Flock.Thief != null && game.Life.Flock.Thief.Loot == banana, 25f);
            var thief = game.Life.Flock.Thief;
            Assert.IsNotNull(thief, "Nobody wants it, at " + banana.transform.position);
            Assert.AreEqual(banana, thief.Loot, "Never got it: " + thief.Now);
            Assert.IsTrue(banana.Held);
            yield return new WaitForSeconds(0.25f);
            Look(thief.transform.position + game.Cam.transform.right * 2.5f, 2f);
            yield return null;
            probe.Shot("gull_banana");
            Time.timeScale = 3f;
            yield return Until(() => !banana.Held && (banana.transform.position - home).magnitude < 0.3f, 50f);
            Assert.IsFalse(banana.Held, "Never let go of it: " + thief.Now);
            Assert.Less((banana.transform.position - home).magnitude, 0.3f, "The banana is not back where it belongs");
        }

        [UnityTest]
        public IEnumerator AHitMakesItDropTheLoot()
        {
            yield return Load();
            var banana = Banana;
            var at = new Vector3(-22f, 0.17f, -9f);
            yield return LeaveABanana(banana, at);
            ape.Teleport(at + new Vector3(-6f, 0.05f, 0f));
            yield return Until(() => game.Life.Flock.Thief != null && game.Life.Flock.Thief.Loot == banana, 25f);
            var thief = game.Life.Flock.Thief;
            Assert.IsNotNull(thief);
            Assert.AreEqual(banana, thief.Loot);
            yield return new WaitForSeconds(0.8f);
            var apple = game.Level.Props.First(x => x.Type == "Apple" && !x.IsShopStock);
            for (int i = 0; i < 12 && thief.Loot != null; i++)
            {
                apple.Body.position = thief.transform.position + Vector3.up * 0.25f - thief.Velocity.normalized * 0.2f;
                apple.Body.linearVelocity = thief.Velocity + Vector3.up * 5f;
                yield return new WaitForFixedUpdate();
                yield return null;
            }
            Assert.IsNull(thief.Loot, "Holds on to it");
            Assert.IsFalse(banana.Held);
            yield return new WaitForSeconds(2f);
            Assert.Less(banana.transform.position.y, 1f, "It hangs in the air");
        }

        [UnityTest]
        public IEnumerator TakeASnackOutOfSomebodysHand()
        {
            yield return Load();
            var who = game.Level.People.First(p => p.name == "PersonF_001");
            who.Posted = 180f;
            var snack = who.Things.Snack;
            Assert.IsNotNull(snack);
            ape.Teleport(who.transform.position + new Vector3(-9f, 0.05f, 7f));
            Look(who.transform.position);
            typeof(GullFlock).GetField("snackAt", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(game.Life.Flock, Time.time);      // now, not in a minute
            yield return Until(() => !snack.Worn, 14f);
            Assert.IsFalse(snack.Worn, "Left it alone: " + who.Describe());
            Assert.AreEqual(Reaction.Protest, who.Reaction, "The person does not mind");
            yield return new WaitForSeconds(0.3f);
            Look(who.transform.position + game.Cam.transform.right * 3f, 6f);
            yield return null;
            probe.Shot("gull_snack");
            Time.timeScale = 4f;
            yield return Until(() => who.Things.Snack == snack && snack.Visible, 70f);
            Assert.AreEqual(snack, who.Things.Snack, "No new snack");
            Assert.IsTrue(snack.Visible);
        }

        [UnityTest]
        public IEnumerator LeaveTheTablesAlone()
        {
            yield return Load();
            var food = game.Level.Props.Where(p => p.Definition.Food && p.Belonging == null).ToArray();
            Assert.IsNotEmpty(food);
            ape.Teleport(new Vector3(-33f, 0.2f, 2f));
            Time.timeScale = 4f;
            for (float end = Time.time + 40f; Time.time < end;)
            {
                foreach (var p in food) Assert.IsFalse(p.Held, "Stole a " + p.Type + " nobody had touched, from " + p.Home);
                yield return null;
            }
        }
    }
}
