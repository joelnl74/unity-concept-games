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
    /// <summary>A climbing orangutan as the other window gets it: packed, sent, unpacked and drawn. No network is needed for that.</summary>
    public sealed class CoopClimbTests
    {
        private const string PrefabPath = "Assets/Games/OrangutanSandbox/Coop/Prefabs/Orangutan_Coop.prefab";
        private static readonly Vector3 Far = new Vector3(600f, 20f, 600f);

        [TearDown]
        public void CleanUp()
        {
            Time.captureFramerate = 0;
        }

        private static OrangutanSnapshot Send(OrangutanSnapshot snapshot, out int bytes)
        {
            using (var writer = new FastBufferWriter(256, Allocator.Temp))
            {
                writer.WriteNetworkSerializable(snapshot);
                bytes = writer.Length;
                using (var reader = new FastBufferReader(writer, Allocator.Temp))
                {
                    reader.ReadNetworkSerializable(out OrangutanSnapshot received);
                    return received;
                }
            }
        }

        private static GameObject Box(string name, Vector3 at, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.position = Far + at;
            box.transform.localScale = size;
            return box;
        }

        [UnityTest]
        public IEnumerator TheOtherWindowSeesItOnTheSamePlaceOfAMovingWall()
        {
            Time.captureFramerate = 60;
            yield return SceneManager.LoadSceneAsync("OrangutanSandbox");
            yield return null;
            SandboxGame game = SandboxGame.Instance;
            OrangutanController ape = game.Ape;
            game.Level.Area.enabled = false;
            ape.ExternalInput = true;
            Box("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f));
            GameObject wall = Box("Wall", new Vector3(0f, 3f, 1.6f), new Vector3(3f, 6f, 1f));
            wall.transform.SetParent(game.Level.transform, true);
            wall.SetActive(false);
            ContactSupport support = wall.AddComponent<ContactSupport>();
            var edit = new SerializedObject(support);
            edit.FindProperty("placementId").stringValue = "coop_test_lift";
            edit.FindProperty("motion").intValue = (int)SupportMotion.Animated;
            edit.ApplyModifiedPropertiesWithoutUndo();
            wall.SetActive(true);
            game.Level.Collect();
            ape.Teleport(Far + Vector3.up * 0.05f);
            yield return new WaitForSeconds(0.4f);
            ape.ExternalMove = Vector3.forward;
            for (float end = Time.time + 2f; ape.Offer != TraverseOffer.Climb && Time.time < end;)
            {
                yield return null;
            }
            ape.PressTraverse();
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(ApeState.Climb, ape.State);

            OrangutanPose pose = ape.GetComponent<OrangutanPose>();
            OrangutanSnapshot got = Send(OrangutanSnapshot.Take(ape, pose, game.Level, 1), out int bytes);
            Debug.Log("[Coop] on a moving wall: " + bytes + " bytes");
            Assert.LessOrEqual(bytes, 34);
            Assert.IsTrue(got.IsValid(game.Level.Grips.Count));
            Assert.AreEqual(ApeState.Climb, got.State);
            Assert.Less(Vector3.Angle(ape.WallNormal, got.WallNormal), 1.5f);
            Assert.AreEqual(OrangutanSnapshot.MoverId(support), got.Mover);
            Assert.Less((ContactSupport.ToWorld(wall.transform, got.OnMoverAt) - ape.transform.position).magnitude, 0.03f);

            // and drawn by the other orangutan, whose wall is not where the first one saw it
            GameObject other = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            RemoteOrangutan remote = other.GetComponent<RemoteOrangutan>();
            remote.Begin(game, 2);
            remote.enabled = true;
            other.GetComponent<OrangutanPose>().enabled = true;
            ape.ExternalMove = Vector3.zero;
            for (int i = 0; i < 60; i++)
            {
                wall.transform.position += Vector3.right * (1.5f * Time.deltaTime);
                ushort clock = (ushort)((ulong)(Time.unscaledTimeAsDouble * 1000.0) & ushort.MaxValue);
                remote.Receive(Send(OrangutanSnapshot.Take(ape, pose, game.Level, clock), out _));
                yield return null;
            }
            Assert.AreEqual(ApeState.Climb, remote.State);
            Assert.Less(Vector3.Angle(ape.WallNormal, remote.WallNormal), 3f);
            Assert.Less((remote.transform.position - ape.transform.position).magnitude, 0.12f, "It hangs beside the wall");
            Assert.IsTrue(other.GetComponent<OrangutanPose>().HoldsWall(Limb.HandL) || other.GetComponent<OrangutanPose>().HoldsWall(Limb.HandR), "Its hands feel the wall in this window");
            Object.Destroy(other);
        }
    }
}
