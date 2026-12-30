using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using NUnit.Framework;
using OrangutanSandbox;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Orangutan.Playtest.Tests
{
    // Two players in one process over the loopback address, each with a network manager and a day clock of its own.
    public sealed class CoopDayTimeTests
    {
        private const float Allowed = 0.05f;
        private const uint PrefabHash = 0x0DA7717E;

        private Player host;
        private Player guest;
        private SlowWire wire;
        private DayNightConfig config;
        private GameObject prefab;

        private sealed class Player
        {
            public NetworkManager Manager;
            public DayClock Clock;
            public CoopDayTime Day;
        }

        [SetUp]
        public void Prepare()
        {
            config = ScriptableObject.CreateInstance<DayNightConfig>();
            prefab = new GameObject("SharedDay");
            prefab.SetActive(false);
            var netObject = prefab.AddComponent<NetworkObject>();
            typeof(NetworkObject).GetField("GlobalObjectIdHash", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(netObject, PrefabHash);
            prefab.AddComponent<CoopDayTime>();
            prefab.SetActive(true);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            foreach (var player in new[] { guest, host })
            {
                if (player != null && player.Manager != null)
                {
                    player.Manager.Shutdown();
                }
            }
            yield return null;
            yield return null;
            foreach (var player in new[] { guest, host })
            {
                if (player == null)
                {
                    continue;
                }
                if (player.Manager != null)
                {
                    Object.Destroy(player.Manager.gameObject);
                }
                Object.Destroy(player.Clock.gameObject);
            }
            host = guest = null;
            wire?.Dispose();
            wire = null;
            Object.Destroy(prefab);
            Object.Destroy(config);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BothSeeTheSameHour()
        {
            yield return HostAt(18.25f);
            yield return GuestJoins();
            AssertSame("after joining");
            yield return Seconds(2f);
            AssertSame("two seconds later");
            Assert.Greater(host.Clock.Hour, 18.25f, "time has to pass");
        }

        [UnityTest]
        public IEnumerator SomebodyWhoJoinsLateIsRightAtOnce()
        {
            yield return HostAt(23.9f);
            Assert.IsTrue(host.Clock.SetSpeed(20f));
            yield return Seconds(3f);
            Assert.Less(host.Clock.Hour, 12f, "the host has to be past midnight for this test");
            Assert.IsTrue(host.Clock.SetSpeed(1f));
            yield return GuestJoins();
            AssertSame("in the first frame of the shared day");
        }

        [UnityTest]
        public IEnumerator TheHostSetsTheClockForBoth()
        {
            yield return HostAt(15f);
            yield return GuestJoins();
            Assert.IsTrue(host.Clock.SetHour(5.5f));
            yield return Seconds(0.5f);
            AssertSame("after a jump");
            Assert.AreEqual(5.5f, guest.Clock.Hour, 0.1f);
            Assert.IsTrue(host.Clock.Hold(20f));
            yield return Seconds(0.5f);
            Assert.IsTrue(guest.Clock.IsHeld);
            Assert.AreEqual(20f, guest.Clock.Hour, 0.001f);
            yield return Seconds(1f);
            Assert.AreEqual(20f, guest.Clock.Hour, 0.001f, "a held clock stands still for both");
            Assert.IsTrue(host.Clock.Release());
            yield return Seconds(1f);
            Assert.Greater(guest.Clock.Hour, 20f);
            AssertSame("after letting go");
        }

        [UnityTest]
        public IEnumerator TheGuestCannotSetIt()
        {
            yield return HostAt(15f);
            yield return GuestJoins();
            Assert.IsFalse(guest.Clock.CanChange);
            Assert.IsFalse(guest.Clock.SetHour(3f));
            Assert.IsFalse(guest.Clock.Hold(3f));
            Assert.IsFalse(guest.Clock.Release());
            yield return Seconds(0.5f);
            AssertSame("after the guest tried");
            Assert.AreEqual(15f, host.Clock.Hour, 0.2f);
        }

        [UnityTest]
        public IEnumerator TwoHundredMillisecondsOnTheWayDoNotMatter()
        {
            yield return HostAt(12f, 0.2f);
            yield return GuestJoins();
            AssertSame("after joining");
            Assert.IsTrue(host.Clock.SetHour(21f));
            yield return Seconds(1f);
            AssertSame("after a jump at night speed");
            yield return Seconds(4f);
            AssertSame("some seconds later");
        }

        [UnityTest]
        public IEnumerator NothingIsSentWhileTimePasses()
        {
            yield return HostAt(12f);
            yield return GuestJoins();
            yield return Seconds(1f);
            int changes = 0;
            var sent = Variable(host.Day);
            Variable(guest.Day).OnValueChanged += (before, after) => changes++;
            for (float end = Time.realtimeSinceStartup + 2f; Time.realtimeSinceStartup < end;)
            {
                Assert.IsFalse(sent.IsDirty(), "the host wants to send the time");
                yield return null;
            }
            Assert.AreEqual(0, changes);
        }

        [UnityTest]
        public IEnumerator WhoeverIsLeftAloneGoesOnFromTheSameHour()
        {
            yield return HostAt(19f);
            yield return GuestJoins();
            yield return Seconds(1f);
            float before = guest.Clock.Hour;
            host.Manager.Shutdown();
            yield return WaitFor(() => guest.Day == null || !guest.Day.IsSpawned);
            yield return Seconds(0.5f);
            Assert.IsTrue(guest.Clock.CanChange, "alone you own the clock again");
            Assert.AreEqual(before, guest.Clock.Hour, Allowed);
            Assert.IsTrue(host.Clock.CanChange);
            Assert.AreEqual(before, host.Clock.Hour, Allowed);
        }

        private static NetworkVariable<SharedDay> Variable(CoopDayTime day)
        {
            return (NetworkVariable<SharedDay>)typeof(CoopDayTime).GetField("day", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(day);
        }

        private void AssertSame(string when)
        {
            float gap = Mathf.Abs(DayCycle.Gap(host.Clock.Hour, guest.Clock.Hour));
            Debug.Log($"[D01] {when}: host {host.Clock.Hour:0.0000} guest {guest.Clock.Hour:0.0000} gap {gap:0.00000} h");
            Assert.Less(gap, Allowed, when);
        }

        private IEnumerator HostAt(float hour, float delay = 0f)
        {
            int port;
            using (var probe = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
            {
                port = ((IPEndPoint)probe.Client.LocalEndPoint).Port;
            }
            host = Create("Host", port);
            Assert.IsTrue(host.Clock.SetHour(hour));
            Assert.IsTrue(host.Manager.StartHost());
            wire = new SlowWire(port, delay);
            yield return null;
            var shared = Object.Instantiate(prefab);
            shared.name = "SharedDay of the host";
            host.Day = shared.GetComponent<CoopDayTime>();
            var netObject = shared.GetComponent<NetworkObject>();
            typeof(NetworkObject).GetField("NetworkManagerOwner", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(netObject, host.Manager);
            host.Day.Connect(host.Clock);
            netObject.Spawn();
            Assert.AreEqual(hour, host.Clock.Hour, 0.02f, "taking over must not move the clock");
        }

        // The guest starts with another hour on purpose.
        private IEnumerator GuestJoins()
        {
            guest = Create("Guest", wire.Port);
            guest.Clock.SetHour(3f);
            Assert.IsTrue(guest.Manager.StartClient());
            yield return WaitFor(() => (guest.Day = Received()) != null);
            guest.Day.Connect(guest.Clock);
        }

        private CoopDayTime Received()
        {
            foreach (var netObject in guest.Manager.SpawnManager == null ? new System.Collections.Generic.HashSet<NetworkObject>() : guest.Manager.SpawnManager.SpawnedObjectsList)
            {
                if (netObject.TryGetComponent(out CoopDayTime day))
                {
                    return day;
                }
            }
            return null;
        }

        private Player Create(string name, int port)
        {
            var player = new Player();
            var managerObject = new GameObject(name + "Network");
            managerObject.SetActive(false);
            player.Manager = managerObject.AddComponent<NetworkManager>();
            var transport = managerObject.AddComponent<UnityTransport>();
            transport.SetConnectionData("127.0.0.1", (ushort)port, "127.0.0.1");
            player.Manager.NetworkConfig = new NetworkConfig { NetworkTransport = transport, EnableSceneManagement = false, ForceSamePrefabs = false };
            player.Manager.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = prefab });
            managerObject.SetActive(true);

            var clockObject = new GameObject(name + "Clock");
            clockObject.SetActive(false);
            player.Clock = clockObject.AddComponent<DayClock>();
            typeof(DayClock).GetField("config", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player.Clock, config);
            clockObject.SetActive(true);
            return player;
        }

        private static IEnumerator Seconds(float seconds)
        {
            for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;)
            {
                yield return null;
            }
        }

        private static IEnumerator WaitFor(System.Func<bool> ready, float seconds = 15f)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!ready())
            {
                Assert.Less(Time.realtimeSinceStartup, end, "timed out");
                yield return null;
            }
        }
    }
}
