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
    // The host's side of a shared town in one process. The two windows together are tested with two builds, because the game
    // and the scene loading of Netcode both allow only one town per process.
    public sealed class CoopTownTests : CoopTownFixture
    {
        private const float Near = 0.25f;

        [UnityTest]
        public IEnumerator TheHostStandsAtItsStartAndTheSoloOrangutanIsGone()
        {
            yield return OpenTown();
            yield return new WaitForSeconds(0.5f);
            var start = Town.Level.Starts[0];
            Assert.Less(Flat(Town.Ape.transform.position - start.position), Near);
            Assert.AreEqual(start.eulerAngles.y, Town.Ape.Facing, 1f);
            Assert.AreEqual(1, Town.Everyone.Count);
            Assert.AreEqual(1, Enabled<OrangutanController>(), "one motor in this window");
            Assert.AreEqual(1, Enabled<AudioListener>());
            Assert.AreEqual(1, Enabled<Camera>());
        }

        // What Netcode does in the guest's window: the object is made at the origin and only then put in its place.
        [UnityTest]
        public IEnumerator AnOrangutanMadeElsewhereAppearsAtTheStartOfPlayer2()
        {
            yield return OpenTown();
            var own = NetworkManager.Singleton.LocalClient.PlayerObject;
            var start = Town.Level.Starts[1];
            var made = Object.Instantiate(OrangutanPrefab());
            made.transform.SetPositionAndRotation(start.position, start.rotation);
            own.Despawn();
            Assert.IsTrue(Town.IsWaiting);
            made.SpawnAsPlayerObject(NetworkManager.ServerClientId, true);
            for (int i = 0; i < 25; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.Less(Flat(Town.Ape.transform.position - start.position), Near, "physics step " + i);
            }
            Assert.AreEqual(start.eulerAngles.y, Town.Ape.Facing, 1f);
        }

        [UnityTest]
        public IEnumerator TheOtherOrangutanKeepsItsStartDirectionUntilTheSpawnIsSent()
        {
            yield return OpenTown();
            var start = Town.Level.Starts[1];
            var made = Object.Instantiate(OrangutanPrefab(), start.position, start.rotation);
            var other = made.GetComponent<RemoteOrangutan>();
            other.Begin(Town, 2);
            Assert.AreEqual(start.eulerAngles.y, other.transform.eulerAngles.y, 0.1f);
            Assert.AreEqual(start.eulerAngles.y, other.Facing, 0.1f);
            Object.Destroy(made.gameObject);
        }

        [UnityTest]
        public IEnumerator TheTwoNeverStandInEachOther()
        {
            yield return OpenTown();
            var own = Town.Ape;
            var place = Town.Level.Starts[1].position;
            var made = Object.Instantiate(OrangutanPrefab(), place, Quaternion.identity);
            var other = made.GetComponent<RemoteOrangutan>();
            made.GetComponent<OrangutanPose>().enabled = other.enabled = true;
            other.Begin(Town, 2);
            Town.Join(other);
            own.Teleport(place);
            yield return null;
            other.Receive(OrangutanSnapshot.Take(own, own.GetComponent<OrangutanPose>(), Town.Level, 1000));

            foreach (var from in new[] { place + Vector3.left * 2.5f, place + Vector3.up * 1.6f })
            {
                own.Teleport(from);
                bool above = from.y > place.y + 1f;
                float closest = float.MaxValue;
                own.ExternalInput = true;
                for (float end = Time.time + 1.5f; Time.time < end;)
                {
                    own.ExternalMove = above ? Vector3.zero : Vector3.right;
                    yield return new WaitForFixedUpdate();
                    if (!above || Time.time > end - 0.3f)
                    {
                        closest = Mathf.Min(closest, Flat(own.transform.position - other.transform.position));
                    }
                }
                own.ExternalMove = Vector3.zero;
                own.ExternalInput = false;
                Assert.Greater(closest, 0.7f, above ? "after landing on the other one" : "walking into the other one");
                Assert.Less(closest, 1.2f, "they can still meet");
            }
            Town.Leave(other);
            Object.Destroy(made.gameObject);
        }

        [UnityTest]
        public IEnumerator TheStartsAreFreeAndApart()
        {
            yield return SceneManager.LoadSceneAsync("OrangutanSandbox");
            yield return new WaitForFixedUpdate();
            var starts = Town.Level.Starts;
            Assert.AreEqual(2, starts.Count);
            Assert.Greater((starts[0].position - starts[1].position).magnitude, 1.5f);
            Assert.Less((starts[0].position - starts[1].position).magnitude, 4f, "they see each other at once");
            foreach (var start in starts)
            {
                Assert.Greater((Town.Cart.transform.position - start.position).magnitude, 4f, start.name + " is clear of the cart");
                Assert.IsTrue(Physics.Raycast(start.position + Vector3.up * 0.5f, Vector3.down, 0.8f), start.name + " stands on the ground");
                Assert.IsFalse(Physics.CheckCapsule(start.position + Vector3.up * 0.55f, start.position + Vector3.up * 0.9f, 0.45f, ~0, QueryTriggerInteraction.Ignore), start.name + " is free");
            }
        }

        [UnityTest]
        public IEnumerator PausingDoesNotStopTheOtherPlayer()
        {
            yield return OpenTown();
            ConceptRuntime.SetPaused(true);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(AudioListener.pause);
            Assert.IsTrue(Town.InputBlocked, "but this player no longer moves");
            ConceptRuntime.SetPaused(false);
            Assert.IsFalse(Town.InputBlocked);
        }

        [UnityTest]
        public IEnumerator TheMenuLeadsBackToACleanRoomAndSoloIsOffline()
        {
            yield return OpenTown();
            ConceptRuntime.BackToHub();
            yield return WaitFor(() => Object.FindAnyObjectByType<PlaytestPanel>() != null && Object.FindAnyObjectByType<PlaytestPanel>().StatusText.Length > 0);
            panel = Object.FindAnyObjectByType<PlaytestPanel>();
            StringAssert.Contains("left", panel.StatusText);
            Assert.AreEqual(1, Object.FindObjectsByType<NetworkManager>(FindObjectsInactive.Include).Length);
            Assert.IsFalse(NetworkManager.Singleton.IsListening);
            Click("solo");
            yield return WaitFor(() => Town != null);
            yield return null;
            Assert.IsFalse(Town.IsShared);
            Assert.IsFalse(Town.IsWaiting);
            Assert.IsNull(NetworkManager.Singleton);
            Assert.AreEqual(0, Object.FindObjectsByType<NetworkManager>(FindObjectsInactive.Include).Length);
            Assert.AreEqual(0, Object.FindObjectsByType<NetworkObject>(FindObjectsInactive.Include).Length);
            Assert.AreEqual(0, Object.FindObjectsByType<PartnerMarker>(FindObjectsInactive.Include).Length);
        }
    }
}
