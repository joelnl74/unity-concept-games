using System.Collections;
using NUnit.Framework;
using OrangutanSandbox;
using OrangutanSandbox.Coop;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Orangutan.Playtest.Tests
{
    /// <summary>The roll out of a hard landing in the other window. Nothing is sent for it: that it landed hard and how fast it goes is enough.</summary>
    public sealed class CoopLandingTests
    {
        private const string PrefabPath = "Assets/Games/OrangutanSandbox/Coop/Prefabs/Orangutan_Coop.prefab";
        private const float SendEvery = 0.05f;          // s
        private static readonly Vector3 InTown = new Vector3(100f, 120f, 100f);     // above the houses, where places can be sent

        [UnityTest]
        public IEnumerator TheOtherWindowSeesTheRoll([Values(true, false)] bool isRunning)
        {
            // by the real clock, as the snapshots go
            yield return SceneManager.LoadSceneAsync("OrangutanSandbox");
            yield return null;
            SandboxGame game = SandboxGame.Instance;
            OrangutanController ape = game.Ape;
            OrangutanPose pose = ape.GetComponent<OrangutanPose>();
            game.Level.Area.enabled = false;
            ape.ExternalInput = true;
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = InTown + Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(60f, 1f, 60f);

            GameObject other = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            RemoteOrangutan remote = other.GetComponent<RemoteOrangutan>();
            OrangutanPose drawn = other.GetComponent<OrangutanPose>();
            remote.Begin(game, 2);
            remote.PassThrough(ape.GetComponent<Collider>());       // it follows right behind
            remote.enabled = true;
            drawn.enabled = true;

            ape.Teleport(InTown + new Vector3(0f, 3.8f, -10f));
            ape.Body.linearVelocity = Vector3.forward * (isRunning ? 6f : 0f);
            ape.ExternalMove = isRunning ? Vector3.forward : Vector3.zero;
            float own = 0f, seen = 0f, sent = 0f;
            for (float end = Time.time + 2.5f; Time.time < end;)
            {
                if (Time.time - sent >= SendEvery)
                {
                    sent = Time.time;
                    ushort clock = (ushort)((ulong)(Time.unscaledTimeAsDouble * 1000.0) & ushort.MaxValue);
                    remote.Receive(Send(OrangutanSnapshot.Take(ape, pose, game.Level, clock)));
                }
                yield return null;
                own += pose.IsRolling ? Time.deltaTime : 0f;
                seen += drawn.IsRolling ? Time.deltaTime : 0f;
            }
            Debug.Log("[Coop] roll: " + own.ToString("0.00") + " s here, " + seen.ToString("0.00") + " s in the other window");
            Object.Destroy(other);
            Assert.AreEqual(isRunning ? 0.5f : 0f, own, 0.1f, "Here");
            Assert.AreEqual(isRunning ? 0.5f : 0f, seen, 0.1f, "In the other window");
        }

        private static OrangutanSnapshot Send(OrangutanSnapshot snapshot)
        {
            using (var writer = new FastBufferWriter(256, Allocator.Temp))
            {
                writer.WriteNetworkSerializable(snapshot);
                using (var reader = new FastBufferReader(writer, Allocator.Temp))
                {
                    reader.ReadNetworkSerializable(out OrangutanSnapshot received);
                    return received;
                }
            }
        }
    }
}
