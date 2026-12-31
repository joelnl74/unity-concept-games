using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// The game's own code allocates nothing while the player walks, blows leaves, climbs or stands in front of something to
    /// take: garbage collected in the middle of a swing is a visible hitch. Every number goes to the log.
    /// </summary>
    public class GarbageTests
    {
        private const int Frames = 300;
        private const float WarmUp = 2.5f;      // lists that grow and texts that change once

        private CosmeticStage stage;
        private GarbageWatch watch;

        private SandboxGame Game => stage.Game;
        private OrangutanController Ape => stage.Ape;

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new CosmeticStage();
            yield return stage.Open();
            watch = new GarbageWatch();
        }

        [TearDown]
        public void Close()
        {
            watch.Dispose();
            stage.Close();
        }

        private IEnumerator Measure(string what, Action everyFrame)
        {
            for (float end = Time.time + WarmUp; Time.time < end;)
            {
                everyFrame?.Invoke();
                yield return null;
            }
            yield return watch.Run(Frames, everyFrame);
            Debug.Log("[Garbage] " + what + ": " + watch.Describe());
            Assert.Greater(watch.Frames, Frames / 2, "The profiler kept no frames");
        }

        private void NoneOfOurs(string except = null)
        {
            CollectionAssert.IsEmpty(watch.Habits.Where(m => except == null || !m.Contains(except)), watch.Describe());
            Assert.Greater(watch.Seen, 0, "Not one allocation was seen, not even of the test runner: this measures nothing");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Walking()
        {
            Ape.Teleport(new Vector3(-47.5f, 0.05f, -1.2f));
            float start = Time.time;
            yield return Measure("walking", () => Ape.ExternalMove = Quaternion.Euler(0f, (Time.time - start) * 60f, 0f) * Vector3.forward);
            Assert.AreEqual(ApeState.Ground, Ape.State);
            NoneOfOurs();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Blowing()
        {
            PropItem blower = Game.Level.Props.First(p => p.IsBlower);
            Ape.Teleport(blower.transform.position + new Vector3(-0.8f, 0.2f, -0.6f));
            yield return StyleCapture.Wait(0.8f);
            Ape.PressInteract();
            Assert.AreSame(blower, Ape.Carried);
            yield return Measure("blowing", () =>
            {
                Ape.ExternalBlow = true;
                Game.Cam.Yaw += 1f;
            });
            Assert.IsTrue(Ape.Blowing);
            NoneOfOurs();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator InFrontOfSomethingToTake()
        {
            yield return stage.StandAtCrate();
            yield return Measure("in front of a find", null);
            Assert.AreSame(stage.Crate, Game.PickupInReach);
            StringAssert.Contains("Take " + stage.Crate.Item.DisplayName, Game.Hud.PromptShown);
            NoneOfOurs();
        }
    }
}
