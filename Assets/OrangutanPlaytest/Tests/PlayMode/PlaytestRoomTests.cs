using System.Collections;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using NUnit.Framework;
using OrangutanSandbox;
using Unity.Netcode;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Orangutan.Playtest.Tests
{
    // One process: the room, the way into solo, and that nothing of the network stays behind.
    public sealed class PlaytestRoomTests
    {
        private PlaytestPanel panel;
        private int port;

        private IEnumerator OpenRoom()
        {
            yield return SceneManager.LoadSceneAsync("OrangutanPlaytest");
            yield return null;
            yield return null;
            panel = Object.FindAnyObjectByType<PlaytestPanel>();
            Assert.IsNotNull(panel);
            port = FreePort.GiveTo(panel);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            foreach (var manager in Object.FindObjectsByType<NetworkManager>(FindObjectsInactive.Include))
            {
                Object.Destroy(manager.gameObject);
            }
            yield return SceneManager.LoadSceneAsync("Hub");
        }

        [UnityTest]
        public IEnumerator TheRoomOpensOfflineAndReady()
        {
            yield return OpenRoom();
            AssertOneOfEach(1);
            Assert.IsTrue(Control("solo").enabledInHierarchy);
            // the public project has no online play; a private one that is set up has it, but does not touch it before somebody asks
            Assert.AreEqual(panel.CloudBlockReason == null, Control("host").enabledInHierarchy);
            Assert.AreEqual(panel.CloudBlockReason == null, Control("openJoin").enabledInHierarchy);
            Assert.IsTrue(panel.IsIdle);
            Assert.AreEqual(ServicesInitializationState.Uninitialized, UnityServices.State);
        }

        [UnityTest]
        public IEnumerator SoloStartsWithoutAnyNetworkObject()
        {
            yield return OpenRoom();
            Click("solo");
            yield return AssertSoloRuns();
        }

        [UnityTest]
        public IEnumerator SoloStartsAfterALocalSession()
        {
            yield return OpenRoom();
            Click("hostLocal");
            yield return WaitFor(() => NetworkManager.Singleton.IsHost);
            Assert.IsFalse(panel.IsPaired);
            Click("leave");
            yield return WaitFor(() => panel.IsIdle);
            Click("solo");
            yield return AssertSoloRuns();
        }

        [UnityTest]
        public IEnumerator TheGameSceneStartsSoloByItself()
        {
            yield return SceneManager.LoadSceneAsync("OrangutanSandbox");
            yield return AssertSoloRuns();
        }

        [UnityTest]
        public IEnumerator TheRoomCanBeEnteredAgainAfterSolo()
        {
            yield return OpenRoom();
            Click("solo");
            yield return AssertSoloRuns();
            yield return OpenRoom();
            AssertOneOfEach(1);
            Assert.AreNotEqual(CursorLockMode.Locked, UnityEngine.Cursor.lockState);
            Click("hostLocal");
            yield return WaitFor(() => NetworkManager.Singleton.IsHost);
        }

        [UnityTest]
        public IEnumerator HostingAgainAfterLeavingWorks()
        {
            yield return OpenRoom();
            for (int round = 0; round < 3; round++)
            {
                Click("hostLocal");
                Assert.IsTrue(NetworkManager.Singleton.IsHost, "round " + round + ": " + panel.StatusText);
                yield return null;
                Click("leave");
                yield return WaitFor(() => panel.IsIdle && Control("hostLocal").enabledInHierarchy);
            }
        }

        [UnityTest]
        public IEnumerator ABusyPortIsNamed()
        {
            yield return OpenRoom();
            LogAssert.ignoreFailingMessages = true;
            using (new UdpClient(new IPEndPoint(IPAddress.Loopback, port)))
            {
                Click("hostLocal");
                StringAssert.Contains("Port " + port + " is already in use", panel.StatusText);
                yield return WaitFor(() => panel.IsIdle);
            }
            Click("hostLocal");
            Assert.IsTrue(NetworkManager.Singleton.IsHost, "the freed port must work: " + panel.StatusText);
        }

        [UnityTest]
        public IEnumerator JoiningNobodyEndsWithAClearMessage()
        {
            yield return OpenRoom();
            LogAssert.ignoreFailingMessages = true;
            Click("joinLocal");
            yield return WaitFor(() => panel.IsIdle, 20f);
            StringAssert.Contains("No local host answered on port " + port, panel.StatusText);
            Assert.IsTrue(Control("solo").enabledInHierarchy);
        }

        private IEnumerator AssertSoloRuns()
        {
            // The first load of the town in a fresh checkout is slow: shaders and meshes are read for the first time.
            yield return WaitFor(() => SandboxGame.Instance != null && SandboxGame.Instance.Ape != null, 90f);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("OrangutanSandbox", SceneManager.GetActiveScene().name);
            AssertOneOfEach(0);
            Assert.AreEqual(ApeState.Ground, SandboxGame.Instance.Ape.State);
            Assert.AreEqual(ServicesInitializationState.Uninitialized, UnityServices.State);
        }

        private static void AssertOneOfEach(int managers)
        {
            Assert.AreEqual(managers, Object.FindObjectsByType<NetworkManager>(FindObjectsInactive.Include).Length, "network managers");
            // The town also holds saved views for comparison pictures and a map camera, all switched off.
            Assert.AreEqual(1, Object.FindObjectsByType<Camera>().Count(c => c.isActiveAndEnabled), "cameras");
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>().Count(l => l.isActiveAndEnabled), "audio listeners");
        }

        private Button Control(string name)
        {
            return panel.GetComponent<UIDocument>().rootVisualElement.Q<Button>(name);
        }

        private void Click(string name)
        {
            var button = Control(name);
            Assert.IsTrue(button.enabledInHierarchy, name + " is disabled: " + panel.StatusText);
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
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
