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
