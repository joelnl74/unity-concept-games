using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// At night most people go home and in the morning they are back, and no player ever sees one of them vanish or appear. The
    /// view is measured here on its own, not with the class the game uses for it.
    /// </summary>
    public class NightPeopleTests
    {
        private static readonly Vector3 Roof = new Vector3(-20f, 9.5f, 14f);

        private readonly List<string> seen = new List<string>();
        private SandboxGame game;
        private OrangutanController ape;
        private TownNight night;
        private bool[] wasAway;
        private StubOrangutan other;

        private List<Townsperson> People => game.Level.People;
        private int Away => People.Count(p => p.IsAway);
        private int Leavers => People.Count - night.Config.StayOut;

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
            night = Object.FindAnyObjectByType<TownNight>();
            Assert.IsNotNull(night, "The scene has no Town Night");
            wasAway = new bool[People.Count];
            seen.Clear();
            yield return new WaitForSeconds(0.3f);
        }

        [TearDown]
        public void Restore()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            other = null;
        }

        /// <summary>Waits, and notes everybody who comes or goes in view of a player.</summary>
        private IEnumerator Watch(System.Func<bool> isDone, float seconds)
        {
            float end = Time.time + seconds;
            while (!isDone() && Time.time < end)
            {
                yield return null;
                for (int i = 0; i < People.Count; i++)
                {
                    if (People[i].IsAway == wasAway[i])
                    {
                        continue;
                    }
                    wasAway[i] = People[i].IsAway;
                    if (IsInPicture(People[i].transform.position) || other != null && IsClear(other.Centre, People[i].transform.position))
                    {
                        seen.Add(People[i].name + (wasAway[i] ? " vanished at " : " appeared at ") + People[i].transform.position + " in view of " + game.Cam.Cam.transform.position);
                    }
                }
            }
        }

        private bool IsInPicture(Vector3 feet)
        {
            Camera camera = game.Cam.Cam;
            for (float height = 0.2f; height < 1.8f; height += 0.5f)
            {
                Vector3 at = camera.WorldToViewportPoint(feet + Vector3.up * height);
                if (at.z > 0f && at.x > 0f && at.x < 1f && at.y > 0f && at.y < 1f && IsClear(camera.transform.position, feet))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsClear(Vector3 eye, Vector3 feet)
        {
            return !Physics.Linecast(eye, feet + Vector3.up * 1f, Layers.World, QueryTriggerInteraction.Ignore) || !Physics.Linecast(eye, feet + Vector3.up * 1.7f, Layers.World, QueryTriggerInteraction.Ignore);
        }

        private string Describe()
        {
            return string.Join("\n", People.Select(p => p.name + " " + p.transform.position + " " + p.Describe()));
        }

        /// <summary>Nothing of theirs is lost, on the ground or in somebody else's hands.</summary>
        private void AssertNothingIsLost(Townsperson who)
        {
            foreach (TownspersonThings.Slot slot in who.Things.Slots)
            {
                Assert.IsTrue(slot.Item.Worn && slot.Item.transform.IsChildOf(who.transform), who.name + " left without their " + slot.Item.Kind);
            }
            Assert.IsNull(who.Carrying, who.name + " took a prop home");
        }

        private void LookAlong(float yaw)
        {
            game.Cam.Yaw = yaw;
            game.Cam.Pitch = 8f;
            game.Cam.Snap();
        }

        [UnityTest]
        public IEnumerator MostGoHomeAndNobodySeesThemVanish()
        {
            yield return Load();
            // in the middle of Main Street, where most of them live, turning round now and then
            ape.Teleport(new Vector3(8f, 0.1f, 0f));
            LookAlong(90f);
            game.Day.SetHour(19.7f);
            game.Day.Release();
            Assert.IsFalse(game.Day.IsNight);
            Assert.AreEqual(0, Away);
            Time.timeScale = 4f;
            for (int turn = 0; turn < 10 && Away < Leavers; turn++)
            {
                LookAlong(90f + turn * 180f);
                yield return Watch(() => Away >= Leavers, 14f);
            }
            Assert.IsTrue(game.Day.IsNight, "Night never fell");
            Assert.IsEmpty(seen, string.Join("\n", seen));
            Assert.AreEqual(Leavers, Away, Describe());
            foreach (Townsperson who in People.Where(p => p.IsAway))
            {
                AssertNothingIsLost(who);
                Assert.IsFalse(who.gameObject.activeInHierarchy);
                Assert.IsFalse(who.Approachable, "Something can still be snatched from somebody indoors");
            }
            yield return Watch(() => false, 20f);
            Assert.AreEqual(Leavers, Away, "They do not stay in");
        }

        [UnityTest]
        public IEnumerator SomebodyWatchedWaitsAtTheDoor()
        {
            yield return Load();
            game.Day.Hold(23f);
            Time.timeScale = 4f;
            // keep the picture from nightfall on one who goes home every night, in front of the Outfitter
            Townsperson who = People.Where(p => !night.NightOwls.Contains(p)).OrderBy(p => (p.transform.position - new Vector3(1.7f, 0f, 8.2f)).sqrMagnitude).First();
            float end = Time.time + 60f;
            while (who.Door == null && Time.time < end)
            {
                StyleCapture.Frame(who.transform.position + new Vector3(0f, 3f, -9f), who.transform.position + Vector3.up, 60f);
                yield return null;
                Assert.IsFalse(who.IsAway, "Vanished while it was being watched");
            }
            Assert.IsNotNull(who.Door, "Does not go home");
            HomeDoor door = who.Door;
            float until = Time.time + 60f;
            while (Time.time < until)
            {
                Vector3 back = -door.Inwards * 9f + Vector3.up * 3f;
                StyleCapture.Frame(who.transform.position + back, who.transform.position + Vector3.up, 60f);
                yield return Watch(() => true, 1f);
                yield return null;
                Assert.IsFalse(who.IsAway, "Vanished while it was being watched");
            }
            Assert.IsTrue(who.IsAtDoor, "Never got to the door: " + who.transform.position + " door " + door.Spot + " " + who.Describe());
            StyleCapture.Shot("night/at_the_door", false);
            Vector3 eye = who.transform.position - door.Inwards * 9f + Vector3.up * 3f;
            StyleCapture.Frame(eye, eye - door.Inwards * 5f, 60f);
            yield return Watch(() => who.IsAway, 6f);
            Assert.IsTrue(who.IsAway, "Stays out although nobody looks any more: " + who.Describe());
        }

        [UnityTest]
        public IEnumerator TheOtherPlayerDoesNotSeeThemVanishEither()
        {
            yield return Load();
            Townsperson who = People.OrderBy(p => Mathf.Abs(p.transform.position.x + 33f) + Mathf.Abs(p.transform.position.z - 6f)).First();
            other = new GameObject("OtherPlayer").AddComponent<StubOrangutan>();
            other.transform.position = who.transform.position + new Vector3(3f, 0.3f, -9f);
            game.Join(other);
            LookAlong(0f);
            game.Day.Hold(23f);
            Time.timeScale = 4f;
            yield return Watch(() => false, 75f);
            Assert.Greater(Away, 0, "Nobody left at all");
            Assert.IsEmpty(seen, string.Join("\n", seen));
            game.Leave(other);
            Object.Destroy(other.gameObject);
        }

        [UnityTest]
        public IEnumerator InTheMorningTheyComeBackUnseenWithEverythingInOrder()
        {
            yield return Load();
            game.Day.Hold(23f);
            Time.timeScale = 5f;
            LookAlong(0f);
            yield return Watch(() => Away >= Leavers, 60f);
            ape.Teleport(new Vector3(8f, 0.1f, 0f));
            yield return Watch(() => Away >= Leavers, 60f);
            Assert.Greater(Away, Leavers / 2, Describe());
            int gone = Away;
            Townsperson[] slept = People.Where(p => p.IsAway).ToArray();
            // one of them went to bed with something used up, and by day would wait long for another
            TownspersonThings.Slot usedUp = slept.SelectMany(p => p.Things.Slots).First(s => s.Has);
            usedUp.Item.Owner.Consumed(usedUp.Item);
            usedUp.NewOneAt = Time.time + 1000f;
            Assert.IsFalse(usedUp.Has);
            game.Day.Hold(9f);
            for (int turn = 0; turn < 10 && Away > 0; turn++)
            {
                LookAlong(90f + turn * 180f);
                yield return Watch(() => Away == 0, 14f);
            }
            Assert.IsEmpty(seen, string.Join("\n", seen));
            Assert.AreEqual(0, Away, gone + " went in, not all came out");
            ape.Teleport(Roof);
            yield return Watch(() => slept.All(p => (p.transform.position - p.Home).magnitude < p.Config.StrollRange + 2f), 60f);
            foreach (Townsperson who in slept)
            {
                Assert.Less((who.transform.position - who.Home).magnitude, who.Config.StrollRange + 2f, who.name + " did not get back to their spot: " + who.Describe());
                Assert.Greater(who.transform.position.y, who.Home.y - 0.4f, who.name + " fell off something");
                AssertNothingIsLost(who);
                Assert.IsTrue(who.Things.Slots.All(s => s.Has), who.name + " came back with something broken");
            }
        }

        [UnityTest]
        public IEnumerator NobodyLeavesWithoutTheirHat()
        {
            yield return Load();
            // somebody who goes home every night, robbed just before it gets dark
            Townsperson who = People.First(p => !night.NightOwls.Contains(p) && p.Things.Slots.Any(s => s.Item.Kind == BelongingKind.Hat));
            Belonging hat = who.Things.Slots.First(s => s.Item.Kind == BelongingKind.Hat).Item;
            who.Things.Snatch(hat, ape.transform);
            hat.Item.PickUp(ape.transform);
            game.Day.Hold(23f);
            LookAlong(0f);
            Time.timeScale = 5f;
            yield return Watch(() => false, 90f);
            Assert.Greater(Away, Leavers / 2, "Hardly anybody went home");
            Assert.IsFalse(who.IsAway, "Went to bed while the orangutan has the hat");
            hat.Item.Release(ape.Centre + Vector3.up, Vector3.zero);
            yield return Watch(() => who.IsAway, 90f);
            Assert.IsTrue(who.IsAway, "Never went home: " + who.Describe());
            AssertNothingIsLost(who);
        }

        [UnityTest]
        public IEnumerator TheirCornerIsTidiedWhileNobodyLooks()
        {
            yield return Load();
            game.Day.Hold(23f);
            LookAlong(0f);
            Time.timeScale = 5f;
            yield return Watch(() => People.Any(p => p.IsAway && game.Level.Props.Any(p.LooksAfter)), 75f);
            Townsperson who = People.First(p => p.IsAway && game.Level.Props.Any(p.LooksAfter));
            PropItem prop = game.Level.Props.Where(who.LooksAfter).OrderBy(p => p.Home.y).First();
            Vector3 to = prop.Home + new Vector3(0f, 0.3f, -1.5f);
            prop.Body.position = prop.transform.position = to;
            yield return Watch(() => prop.Moved, 1f);
            Assert.IsTrue(prop.Moved);
            // as long as somebody looks, it lies there
            StyleCapture.Frame(prop.Home + new Vector3(0f, 3f, -7f), prop.Home, 60f);
            yield return Watch(() => false, 15f);
            Assert.IsTrue(prop.Moved, "It went home in full view");
            StyleCapture.Frame(prop.Home + new Vector3(0f, 3f, -7f), prop.Home + new Vector3(0f, 3f, -20f), 60f);
            yield return Watch(() => !prop.Moved, 15f);
            Assert.IsFalse(prop.Moved, "Their corner stays a mess");
        }

        [UnityTest]
        public IEnumerator WhoStaysOutStillNoticesFilmsAndLosesThings()
        {
            yield return Load();
            game.Day.Hold(23f);
            LookAlong(0f);
            Time.timeScale = 5f;
            yield return Watch(() => Away >= Leavers, 75f);
            // long enough for anybody else who might still want to go
            yield return Watch(() => false, night.Config.LeaveWithin.y + 5f);
            Time.timeScale = 1f;
            Assert.Greater(Away, 0, "Nobody went home");
            Townsperson[] out_ = People.Where(p => !p.IsAway && p.Door == null).ToArray();
            Assert.AreEqual(night.Config.StayOut, out_.Length);
            Townsperson who = out_.First(p => p.Things.Camera != null && p.transform.position.y > 0f && Mathf.Abs(p.transform.position.z) < 8f);
            float side = who.transform.position.x > 50f ? -1f : 1f;
            who.Posted = side > 0f ? 90f : 270f;
            yield return new WaitForSeconds(1f);
            ape.Teleport(who.transform.position + new Vector3(side * 4f, 0.05f, 0.3f));
            yield return Watch(() => who.State == TownState.React, 5f);
            Assert.AreEqual(TownState.React, who.State, "Does not care who walks by: " + who.Describe());
            yield return Watch(() => who.Things.Up != null, 25f);
            Assert.IsNotNull(who.Things.Up, "Takes no picture: " + who.Describe());
            Belonging camera = who.Things.Up.Item;
            yield return new WaitForSeconds(0.4f);
            who.KnockOver(Vector3.right * 3f + Vector3.up * 2f);
            yield return Watch(() => camera.Broken, 4f);
            Assert.IsTrue(camera.Broken, "The camera is still in one piece");
            // Out of sight until they have something worth taking again. They may walk off to tidy up just then, so it gets a few tries.
            for (int tries = 0; tries < 5 && ape.Interaction != Interaction.Snatch; tries++)
            {
                ape.Teleport(Roof);
                Time.timeScale = 4f;
                yield return Watch(() => who.Approachable && who.Things.Loot != null && who.State == TownState.Idle, 60f);
                Time.timeScale = 1f;
                Assert.IsNotNull(who.Things.Loot, "Has nothing left: " + who.Describe());
                ape.Teleport(who.transform.position - who.transform.forward * 0.95f + Vector3.up * 0.02f);
                yield return Watch(() => ape.Interaction == Interaction.Snatch, 3f);
            }
            Assert.AreEqual(Interaction.Snatch, ape.Interaction, who.Describe());
            Townsperson robbed = ape.NearPerson;      // it may be a friend who stands even nearer
            ape.PressInteract();
            Assert.AreEqual(Reaction.Protest, robbed.Reaction);
            Assert.IsNotNull(ape.Carried);
        }

        /// <summary>From every place of their stroll, whichever way they look, and with physics that steps as in the game or finer.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator EverybodyReachesTheirDoorFromAnywhereOnTheirStroll([Values(0.02f, 0.01f)] float step)
        {
            const float LongEnough = 75f;           // s; the longest way home is 60 m
            yield return Load();
            Time.fixedDeltaTime = step;
            HomeDoor[] doors = night.GetComponentsInChildren<HomeDoor>();
            Townsperson[] people = People.ToArray();
            Vector3[][] places = people.Select(PlacesOf).ToArray();
            int[] walk = new int[people.Length];
            float[] began = new float[people.Length], longest = new float[people.Length];
            StringBuilder[] trails = people.Select(p => new StringBuilder()).ToArray();
            float nextStep = 0f;
            var failed = new List<string>();
            for (int i = 0; i < people.Length; i++)
            {
                Assert.Greater(places[i].Length, 4, people[i].name + " can hardly be anywhere");
                SendHome(people[i], places[i][0], doors);
                began[i] = Time.time;
            }
            Time.timeScale = 8f;
            while (Enumerable.Range(0, people.Length).Any(i => walk[i] < places[i].Length))
            {
                yield return null;
                bool isStep = Time.time > nextStep;
                nextStep = isStep ? Time.time + 3f : nextStep;
                for (int i = 0; i < people.Length; i++)
                {
                    if (people[i].State != TownState.Idle)
                    {
                        began[i] = Time.time;       // first they tidy up what they have bumped into
                    }
                    if (isStep)
                    {
                        trails[i].Append(' ').Append(people[i].transform.position.x.ToString("0.0")).Append(',').Append(people[i].transform.position.z.ToString("0.0"));
                    }
                    bool isLate = Time.time - began[i] > LongEnough;
                    if (walk[i] >= places[i].Length || !people[i].IsAtDoor && !isLate)
                    {
                        continue;
                    }
                    if (isLate)
                    {
                        failed.Add(people[i].name + " from " + places[i][walk[i]] + " got to " + people[i].transform.position + " on the way to " + people[i].Door.name + ", " + people[i].Describe() + ", by way of" + trails[i]);
                    }
                    trails[i].Clear();
                    longest[i] = Mathf.Max(longest[i], Time.time - began[i]);
                    people[i].GoInside();           // out of the way of the next one
                    if (++walk[i] < places[i].Length)
                    {
                        SendHome(people[i], places[i][walk[i]], doors);
                        began[i] = Time.time;
                    }
                }
            }
            Debug.Log("[Night] home from " + places.Sum(p => p.Length) + " places, not there " + failed.Count + ", at most: " + string.Join(", ", people.Select((p, i) => p.name + " " + longest[i].ToString("0") + " s")));
            Assert.IsEmpty(failed, string.Join("\n", failed));
        }

        /// <summary>Two metres apart, or half a metre where there is little room, as on a pier.</summary>
        private static Vector3[] PlacesOf(Townsperson who)
        {
            Vector3[] places = MarketTownTests.Places(who, 7, 3).ToArray();
            return places.Length > 8 ? places : MarketTownTests.Places(who, 25, 3).ToArray();
        }

        /// <summary>To the door the game would give them.</summary>
        private static void SendHome(Townsperson who, Vector3 from, HomeDoor[] doors)
        {
            if (who.IsAway)
            {
                who.ComeOut(from);
            }
            who.transform.SetPositionAndRotation(from, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            who.Body.position = from;
            who.Body.linearVelocity = Vector3.zero;
            who.HeadFor(doors.OrderBy(d => (d.Spot - who.Home).sqrMagnitude).First(), 12f);
        }

        [UnityTest]
        public IEnumerator ATownThatStartsAtNightIsAlreadyAsleep()
        {
            void Darken(Scene scene, LoadSceneMode mode)
            {
                SandboxGame.Instance.Day.Hold(23f);
            }
            SceneManager.sceneLoaded += Darken;
            try
            {
                yield return Load();
            }
            finally
            {
                SceneManager.sceneLoaded -= Darken;
            }
            Assert.AreEqual(Leavers, Away, Describe());
            Gull[] gulls = Object.FindObjectsByType<Gull>();
            Assert.AreEqual(Mathf.RoundToInt(gulls.Length * gulls[0].Config.NightSleepers), gulls.Count(g => g.Now == Gull.Mode.Sleep));
        }
    }
}
