using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>What <see cref="GarbageTests"/> asks, while climbing.</summary>
    public class GarbageOnAWallTests
    {
        private ClimbStage stage;

        [TearDown]
        public void Close() => stage.CleanUp();

        [UnityTest, Timeout(240000)]
        public IEnumerator Climbing()
        {
            stage = new ClimbStage();
            yield return stage.Load();
            stage.Box("Wall", new Vector3(0f, 25f, 3f), new Vector3(20f, 50f, 1f));
            yield return stage.Stand(new Vector3(0f, 0f, 1.6f), 0f);
            stage.Ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => stage.Ape.Offer == TraverseOffer.Climb, 3f);
            stage.Ape.PressTraverse();
            yield return ClimbStage.Until(() => stage.Ape.State == ApeState.Climb, 3f);
            yield return StyleCapture.Wait(1.5f);
            using var watch = new GarbageWatch();
            yield return watch.Run(300);
            Debug.Log("[Garbage] climbing: " + watch.Describe());
            Assert.AreEqual(ApeState.Climb, stage.Ape.State);
            CollectionAssert.IsEmpty(watch.Habits, watch.Describe());
        }
    }
}
