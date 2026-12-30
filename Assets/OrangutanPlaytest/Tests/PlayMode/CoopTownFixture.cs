using System.Collections;
using ConceptGames;
using NUnit.Framework;
using OrangutanSandbox;
using OrangutanSandbox.Coop;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Orangutan.Playtest.Tests
{
    /// <summary>A shared town with only its host in it, for tests in one process.</summary>
    public abstract class CoopTownFixture
    {
        protected PlaytestPanel panel;

        protected static SandboxGame Town => SandboxGame.Instance;

        protected IEnumerator OpenTown()
        {
            CoopTime.Partner.Forget();      // the guest of the test before had its own clock
            yield return SceneManager.LoadSceneAsync("OrangutanPlaytest");
            yield return null;
            yield return null;
            panel = Object.FindAnyObjectByType<PlaytestPanel>();
            Click("hostLocal");
            yield return WaitFor(() => NetworkManager.Singleton.IsHost);
            Assert.IsFalse(Control("start").enabledInHierarchy, "nobody goes into the town alone");
            Assert.IsTrue(NetworkManager.Singleton.GetComponent<CoopSession>().StartTown());
            yield return WaitFor(() => Town != null && !Town.IsWaiting);
        }

        // The first time the town is loaded, one frame can take longer than the whole wait on a busy machine.
        private const int LeastFrames = 300;

        protected static IEnumerator WaitFor(System.Func<bool> done, float seconds = 20f)
        {
            float end = Time.realtimeSinceStartup + seconds;
            for (int frame = 0; !done() && (Time.realtimeSinceStartup < end || frame < LeastFrames); frame++)
            {
                yield return null;
            }
            Assert.IsTrue(done(), "waited too long");
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            ConceptRuntime.SetPaused(false);
            foreach (var manager in Object.FindObjectsByType<NetworkManager>(FindObjectsInactive.Include))
            {
                manager.Shutdown();
                Object.Destroy(manager.gameObject);
            }
            yield return null;
            yield return SceneManager.LoadSceneAsync("Hub");
            Assert.IsTrue(ConceptRuntime.PauseStopsTime, "the pause of the solo game came back");
            Assert.IsNull(ConceptRuntime.SceneRequest);
        }

        /// <summary>In any page: the shared menus of the hub have one of their own, and it stays.</summary>
        protected static Button Control(string name)
        {
            foreach (var page in Object.FindObjectsByType<UIDocument>())
            {
                if (page.rootVisualElement?.Q<Button>(name) is { } button)
                {
                    return button;
                }
            }
            return null;
        }

        protected static void Click(string name)
        {
            var button = Control(name);
            Assert.IsTrue(button.enabledInHierarchy, name);
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        protected static int Enabled<T>() where T : Behaviour
        {
            int n = 0;
            foreach (var part in Object.FindObjectsByType<T>())
            {
                n += part.isActiveAndEnabled ? 1 : 0;
            }
            return n;
        }

        protected static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        protected static NetworkObject OrangutanPrefab()
        {
            foreach (var entry in NetworkManager.Singleton.NetworkConfig.Prefabs.Prefabs)
            {
                if (entry.Prefab.TryGetComponent(out CoopOrangutan _))
                {
                    return entry.Prefab.GetComponent<NetworkObject>();
                }
            }
            Assert.Fail("no orangutan in the network prefabs");
            return null;
        }
    }
}
