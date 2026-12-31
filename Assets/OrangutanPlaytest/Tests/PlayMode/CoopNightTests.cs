using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OrangutanSandbox;
using OrangutanSandbox.Coop;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace Orangutan.Playtest.Tests
{
    // The night of a shared town, in one process. The other window is played by calling what its messages call.
    public sealed class CoopNightTests : CoopTownFixture
    {
        private const float Night = 23f, Morning = 9f;
        private static readonly Vector3 Sky = new Vector3(0f, 120f, 0f);

        private TownNight night;
        private RemoteOrangutan guest;

        private static List<Townsperson> People => Town.Level.People;
        private static IReadOnlyList<Gull> Gulls => Town.Life.Gulls;

        private IEnumerator OpenNightTown()
        {
            yield return OpenTown();
            night = Town.Level.GetComponentInChildren<TownNight>();
            Town.Ape.ExternalInput = true;
            Town.Cam.enabled = false;
            Look(Sky, Vector3.up);
        }

        [TearDown]
        public void NormalSpeed() => Time.timeScale = 1f;

        private static void Look(Vector3 from, Vector3 way) => Town.Cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(way));

        /// <summary>From the street side of them, a few metres off.</summary>
        private static void LookAt(Townsperson who)
        {
            Vector3 eye = who.transform.position + new Vector3(0.5f, 1.6f, who.transform.position.z < 0f ? 4f : -4f);
            Look(eye, who.transform.position + Vector3.up - eye);
        }

        private void AddGuest(Vector3 at)
        {
            NetworkObject made = Object.Instantiate(OrangutanPrefab(), at, Quaternion.identity);
            guest = made.GetComponent<RemoteOrangutan>();
            made.GetComponent<OrangutanPose>().enabled = guest.enabled = true;
            guest.Begin(Town, 2);
            Town.Join(guest);
        }

        /// <summary>What the guest's window reports, again and again.</summary>
        private IEnumerator WhileGuestLooks(System.Func<PlayerView> view, System.Func<bool> until, float seconds)
        {
            for (float end = Time.time + seconds; Time.time < end && !until();)
            {
                night.Sight.TellOther(Sent(new CameraReport(view()), 12).View);
                yield return null;
            }
        }

        /// <summary>Somewhere this far away, from where nothing is in front of them, neither for a camera there nor for an orangutan standing there.</summary>
        private static Vector3 ClearSpot(Townsperson who, float distance)
        {
            for (int i = 0; i < 96; i++)
            {
                Vector3 spot = who.transform.position + Quaternion.Euler(-10f - i / 24 * 20f, i * 15f, 0f) * Vector3.forward * distance;
                if (!Physics.Linecast(spot, who.transform.position + Vector3.up, Layers.World) && !Physics.Linecast(spot, who.transform.position + Vector3.up * 1.6f, Layers.World)
                    && !Physics.Linecast(spot + Vector3.up, who.transform.position + Vector3.up * 1.6f, Layers.World))
                {
                    return spot;
                }
            }
            Assert.Fail("nobody can look at " + who.name + " at " + who.transform.position);
            return Vector3.zero;
        }

        private bool HasClearLine(Townsperson who) => !Physics.Linecast(guest.Centre, who.transform.position + Vector3.up * 1.6f, Layers.World);

        private static T Sent<T>(T value, int most) where T : INetworkSerializable, new()
        {
            using var writer = new FastBufferWriter(256, Allocator.Temp);
            writer.WriteNetworkSerializable(value);
            Assert.LessOrEqual(writer.Length, most, "bytes");
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadNetworkSerializable(out T read);
            return read;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator NobodyGoesHomeInThePictureOfTheGuest()
        {
            yield return OpenNightTown();
            Vector3 own = Town.Level.Starts[0].position;
            Town.Ape.Teleport(own);
            // far enough from the own orangutan to leave it alone
            Townsperson who = People.First(p => !night.NightOwls.Contains(p) && Mathf.Abs(p.transform.position.z) < 9f && p.transform.position.y < 1f && (p.transform.position - own).magnitude > 45f);
            AddGuest(who.transform.position + new Vector3(0f, 0.1f, 60f));
            PlayerView Watching()
            {
                Vector3 eye = ClearSpot(who, 9f);
                return new PlayerView(eye, Quaternion.LookRotation(who.transform.position + Vector3.up - eye), 60f, 1.78f);
            }
            Town.Day.Hold(Night);
            Time.timeScale = 5f;
            // nobody else but the guest sees them, and only through the camera
            yield return WhileGuestLooks(Watching, () => who.IsAway, night.Config.LeaveWithin.y + 60f);
            Assert.IsFalse(who.IsAway, "went home while the guest was looking");
            Assert.IsTrue(who.IsAtDoor || who.Door != null, "wants to go home: " + who.Describe());

            // The orangutan of the guest has a clear line to them from further than they look, but its player looks the other way.
            guest.enabled = false;
            Vector3 above = guest.transform.position = ClearSpot(who, 16f);
            Assert.IsTrue(HasClearLine(who), "a clear line is what this test is about");
            Vector3 away = above - who.transform.position;
            away.y = 0f;
            yield return WhileGuestLooks(() => new PlayerView(above, Quaternion.LookRotation(away), 60f, 1.78f), () => who.IsAway, 60f);
            Assert.IsTrue(who.IsAway, "stays out although nobody is looking: " + who.Describe());
            Assert.IsTrue(HasClearLine(who), "went in where the guest could not have looked");
        }

        [UnityTest]
        public IEnumerator WhoIsInThePictureStaysInItUntilTheGuestLooksAway()
        {
            yield return OpenNightTown();
            var rule = new CoopNight(night.Sight);
            Townsperson who = People.First(p => p.transform.position.y < 1f && Mathf.Abs(p.transform.position.z) < 9f);
            who.BeginMirror();
            Vector3 home = who.transform.position;
            LookAt(who);
            Assert.IsTrue(rule.Follows(who, true, home, false), "vanished in the picture");
            Assert.IsTrue(who.gameObject.activeSelf);
            yield return null;
            Look(Sky, Vector3.up);
            Assert.IsFalse(rule.Follows(who, true, home, false));
            Assert.IsTrue(who.IsAway);
            Assert.IsFalse(who.gameObject.activeSelf);

            who.transform.position = home;
            LookAt(who);
            Assert.IsFalse(rule.Follows(who, false, home, false), "turned up in the picture");
            Assert.IsFalse(who.gameObject.activeSelf);
            Look(Sky, Vector3.up);
            Vector3 door = home + Vector3.right * 2f;
            Assert.IsTrue(rule.Follows(who, false, door, false));
            Assert.IsTrue(who.gameObject.activeSelf && !who.IsAway);
            Assert.Less((who.transform.position - door).magnitude, 0.01f);

            // somebody who has only just arrived in the town is told how it is
            LookAt(who);
            Assert.IsFalse(rule.Follows(who, true, home, true));
            Assert.IsTrue(who.IsAway);
        }

        // The two-window test relies on it: "nobody was seen going" is worth nothing when it would not notice.
        [UnityTest]
        public IEnumerator TheWatchOfTheTwoWindowTestNoticesSomebodyVanishing()
        {
            yield return OpenNightTown();
            Townsperson[] three = People.Where(p => p.transform.position.y < 1f && Mathf.Abs(p.transform.position.z) < 9f).Take(3).ToArray();
            var watch = new GameObject("Watch").AddComponent<CoopNightWatch>();
            yield return null;
            yield return null;
            three[0].GoInside();
            yield return null;
            yield return null;
            Assert.AreEqual("went in 1, came out 0, in the picture 0", watch.Result);
            LookAt(three[1]);
            yield return null;
            yield return null;
            three[1].GoInside();
            yield return null;
            yield return null;
            Assert.AreEqual("went in 2, came out 0, in the picture 1", watch.Result);
            LookAt(three[2]);
            Vector3 at = three[2].transform.position;
            three[0].ComeOut(at + Vector3.right * 0.8f);
            yield return null;
            yield return null;
            Assert.AreEqual("went in 2, came out 1, in the picture 2", watch.Result);
        }

        [UnityTest]
        public IEnumerator WhoIsIndoorsAndWhereTheGullsSleepSurvivesTheWay()
        {
            yield return OpenNightTown();
            for (int i = 0; i < People.Count; i += 2)
            {
                People[i].GoInside();
            }
            for (int i = 0; i < People.Count; i++)
            {
                PersonSnapshot now = PersonSnapshot.Take(i, People[i], 5), read = Sent(now, 27);
                Assert.AreEqual((i, i % 2 == 0), (read.Index, read.IsAway));
                Assert.AreEqual(People[i].IsAway, !People[i].gameObject.activeSelf);
                if (read.IsAway)
                {
                    Assert.IsTrue(PersonSnapshot.Take(i, People[i], 6).ShowsTheSame(now), "nothing to send about somebody indoors");
                }
            }

            // a late "the guest ran into them" finds nobody
            People[0].KnockOver(Vector3.right * 3f);
            Assert.AreEqual(TownState.Idle, People[0].State, "bowled over in bed");

            GullFlock flock = Town.Life.Flock;
            Gull gull = Gulls.First(g => !g.Perches);
            GullRoost roost = flock.Roosts.First(r => Gulls.All(g => (g.transform.position - r.transform.position).magnitude > 1f));
            gull.WakeUpOn(roost);
            Vector3 bed = gull.transform.position;
            var report = Sent(new GullReport(3, gull, -1, flock.NumberOf(gull.Roost)), 14);
            Assert.AreEqual((3, Gull.Mode.Sleep), (report.Index, report.Mode));
            Assert.AreSame(roost, flock.RoostAt(report.Roost));
            Assert.IsNull(flock.RoostAt(-1));

            // the same gull as the window of the guest has it: still in the air, and with no idea of a roost
            foreach (Gull one in Gulls)
            {
                one.BeginMirror();
            }
            gull.ShowRoost(null);
            gull.Follow(Gull.Mode.Round, bed + Vector3.up * 3f, Vector3.forward, null, false);
            yield return null;
            gull.ShowRoost(flock.RoostAt(report.Roost));
            gull.Follow(Gull.Mode.Land, bed + Vector3.up * 3f, Vector3.down, null, false);
            yield return WaitFor(() => gull.Now == Gull.Mode.Sit, 15f);
            Assert.Less((gull.transform.position - bed).magnitude, 0.6f, "landed somewhere else");
            gull.Follow(report.Mode, report.Position, report.Velocity, null, report.IsStruck);
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(gull.IsAsleep);
            Assert.Less((gull.transform.position - bed).magnitude, 0.05f);
        }

        // The host goes in the middle of the night. The town of the guest goes on from there: nobody jumps into bed.
        [UnityTest, Timeout(300000)]
        public IEnumerator WhoPlaysOnAloneKeepsTheNight()
        {
            yield return OpenNightTown();
            OrangutanController own = Town.Ape;
            Town.Share(false);
            Town.PlayAs(own);
            GullFlock flock = Town.Life.Flock;
            foreach (Townsperson person in People)
            {
                person.BeginMirror();
            }
            foreach (Gull gull in Gulls)
            {
                gull.BeginMirror();
            }
            Town.Day.Hold(Night);
            // what the host had told: three are indoors, five gulls sleep
            for (int i = 0; i < 3; i++)
            {
                People.Where(p => !night.NightOwls.Contains(p)).ElementAt(i).ShowAway(true, Vector3.zero);
            }
            for (int i = 0; i < 5; i++)
            {
                Gulls[i].ShowRoost(flock.RoostAt(i));
                Gulls[i].Follow(Gull.Mode.Sleep, flock.RoostAt(i).transform.position + Vector3.up * 0.3f, Vector3.zero, null, false);
            }
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(3, People.Count(p => p.IsAway), "a window that follows sends nobody home");
            Assert.AreEqual(5, Gulls.Count(g => g.IsAsleep));

            foreach (Townsperson person in People)
            {
                person.EndMirror();
            }
            foreach (Gull gull in Gulls)
            {
                gull.EndMirror();
            }
            NetworkManager.Singleton.LocalClient.PlayerObject.Despawn();
            Town.GoOnAlone();
            Town.Ape.ExternalInput = true;
            Vector3[] was = Gulls.Select(g => g.transform.position).ToArray();
            for (int frame = 0; frame < 20; frame++)
            {
                yield return null;
                for (int i = 0; i < was.Length; i++)
                {
                    Assert.Less((Gulls[i].transform.position - was[i]).magnitude, 1f + 25f * Time.deltaTime, Gulls[i].name + " jumped");
                    was[i] = Gulls[i].transform.position;
                }
            }
            Assert.AreEqual(3, People.Count(p => p.IsAway), "went to bed in one jump");
            Assert.IsTrue(Gulls.Take(5).All(g => g.IsAsleep), "woke up when the host left");

            Time.timeScale = 5f;
            int stayUp = Gulls.Count - Mathf.RoundToInt(Gulls.Count * Gulls[0].Config.NightSleepers);
            yield return WaitFor(() => Gulls.Count(g => !g.IsAsleep) <= stayUp + 1 && People.Count(p => p.IsAway) > 6, 150f);
            Assert.AreEqual(Gulls.Count(g => g.Roost != null), Gulls.Where(g => g.Roost != null).Select(g => g.Roost).Distinct().Count(), "two on one roost");
            Town.Day.Hold(Morning);
            yield return WaitFor(() => People.All(p => !p.IsAway) && Gulls.All(g => !g.IsAsleep), 150f);
        }
    }
}
