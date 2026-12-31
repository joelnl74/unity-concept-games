using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OrangutanSandbox;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Orangutan.Playtest.Tests
{
    // The harbour behind the first screen: two orangutans that keep themselves busy, and nothing of the town running.
    public sealed class FirstScreenStageTests
    {
        [UnityTest]
        public IEnumerator TwoOrangutansPassTheTimeEachInTheirOwnWay()
        {
            yield return SceneManager.LoadSceneAsync("OrangutanPlaytest");
            var both = Object.FindObjectsByType<MenuOrangutan>(FindObjectsInactive.Exclude).Select(o => o.GetComponent<OrangutanPose>()).ToArray();
            Assert.AreEqual(2, both.Length);
            Assert.IsEmpty(Object.FindObjectsByType<OrangutanController>(FindObjectsInactive.Include), "a player is in the first screen");
            Assert.IsEmpty(Object.FindObjectsByType<Townsperson>(FindObjectsInactive.Include), "the town is in the first screen");
            Assert.IsFalse(Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude).Any(a => a.isPlaying), "the first screen makes a sound");

            var seen = new[] { new List<IdleAct>(), new List<IdleAct>() };
            Time.timeScale = 4f;
            try
            {
                for (float end = Time.time + 24f; Time.time < end;)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        IdleAct act = both[i].Act;
                        if (act != IdleAct.None && (seen[i].Count == 0 || seen[i][^1] != act))
                        {
                            seen[i].Add(act);
                        }
                    }
                    yield return null;
                }
            }
            finally
            {
                Time.timeScale = 1f;
            }
            Assert.GreaterOrEqual(seen[0].Distinct().Count(), 3, "the first one: " + string.Join(", ", seen[0]));
            Assert.GreaterOrEqual(seen[1].Distinct().Count(), 3, "the second one: " + string.Join(", ", seen[1]));
            CollectionAssert.AreNotEqual(seen[0], seen[1], "both do the same");
        }

        [UnityTest]
        public IEnumerator OneLiesInTheBeachChairAndDrinks()
        {
            yield return SceneManager.LoadSceneAsync("OrangutanPlaytest");
            yield return null;
            OrangutanPose[] lying = Object.FindObjectsByType<OrangutanPose>(FindObjectsInactive.Exclude).Where(p => p.IsLounging).ToArray();
            Assert.AreEqual(1, lying.Length, "lying in a chair");
            OrangutanPose pose = lying[0];
            pose.GetComponent<MenuOrangutan>().enabled = false;       // it does nothing by itself now
            var can = pose.CarryHand.GetComponentInChildren<DrinkCan>();
            Assert.IsNotNull(can, "no can in its hand");
            Assert.AreNotEqual(0, Camera.main.cullingMask & 1 << can.Look.gameObject.layer, "the camera does not see the can");
            yield return new WaitForSeconds(0.5f);
            Assert.That(Vector3.Angle(Vector3.up, pose.BodyUp), Is.InRange(35f, 70f), "it does not lie, degrees from upright");
            Vector3 rested = can.transform.position;

            pose.Play(IdleAct.Drink);
            var shape = can.Look.GetComponent<MeshFilter>();
            Vector3[] skin = shape.sharedMesh.vertices;
            float bottom = skin.Min(v => can.transform.InverseTransformPoint(shape.transform.TransformPoint(v)).y), top = skin.Max(v => can.transform.InverseTransformPoint(shape.transform.TransformPoint(v)).y);
            float nearest = float.MaxValue, highest = 0f, atMouth = 0f, touches = 0f;
            for (float end = Time.time + 12f; pose.Act == IdleAct.Drink && Time.time < end;)
            {
                yield return null;
                foreach (Vector3 v in skin)
                {
                    Vector3 at = shape.transform.TransformPoint(v);
                    float far = (at - pose.Mouth).magnitude;
                    if (far < nearest)
                    {
                        nearest = far;
                        touches = Mathf.InverseLerp(bottom, top, can.transform.InverseTransformPoint(at).y);
                    }
                }
                highest = Mathf.Max(highest, can.transform.position.y - rested.y);
                atMouth += pose.Sipping > 0.99f ? Time.deltaTime : 0f;
                Assert.IsFalse(Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude).Any(a => a.isPlaying), "the first screen makes a sound");
            }
            Assert.AreEqual(IdleAct.None, pose.Act, "it never stops drinking");
            Debug.Log("[Chair] lips to can " + (nearest * 1000f).ToString("0") + " mm, at " + touches.ToString("0.00") + " of its height");
            Assert.Less(nearest, 0.02f, "the can does not reach the mouth, m");
            Assert.Greater(touches, 0.8f, "it is not the rim that touches the lips, share of the height of the can");
            Assert.Greater(atMouth, 1f, "too short for a gulp, s");
            Assert.Greater(highest, 0.25f, "the can is not lifted, m");
            yield return new WaitForSeconds(0.5f);
            Assert.Less((can.transform.position - rested).magnitude, 0.03f, "the can does not come back to the arm of the chair, m");
            Assert.IsFalse(can.IsEmpty, "there is nothing left for the next gulp");
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            foreach (var manager in Object.FindObjectsByType<Unity.Netcode.NetworkManager>(FindObjectsInactive.Include))
            {
                Object.Destroy(manager.gameObject);
            }
            yield return SceneManager.LoadSceneAsync("Hub");
        }
    }
}
