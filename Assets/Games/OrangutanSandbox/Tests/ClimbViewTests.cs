using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>Pictures of the climbing poses, to look at. Set OSB_SHOTS to a folder to get them.</summary>
    public class ClimbViewTests
    {
        private ClimbStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new ClimbStage();
        }

        [TearDown]
        public void CleanUp()
        {
            stage.CleanUp();
        }

        [UnityTest]
        public IEnumerator PoseSheet()
        {
            yield return stage.Load();
            OrangutanController ape = stage.Ape;
            stage.Post("Trunk", new Vector3(10f, 0f, 0f), 8f, 0.35f);
            stage.Post("Lamp", new Vector3(20f, 0f, 0f), 8f, 0.08f);
            stage.Box("House", new Vector3(-10f, 2f, 2f), new Vector3(8f, 4f, 4f));
            stage.Box("Bench", new Vector3(0f, 0.3f, 12f), new Vector3(2f, 0.6f, 0.5f));
            stage.Game.Level.Collect();
            yield return null;

            yield return stage.Stand(new Vector3(10f, 0f, -1.1f), 0f);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => ape.Offer == TraverseOffer.Climb, 1f);
            Assert.AreEqual(TraverseOffer.Climb, ape.Offer);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Climb, 0.5f);
            Assert.AreEqual(ApeState.Climb, ape.State);
            yield return ClimbStage.Wait(0.7f);
            for (int i = 0; i < 4; i++)
            {
                stage.Picture("trunk_" + i + "_behind", new Vector3(0.7f, 0.25f, 3.2f));
                stage.Picture("trunk_" + i + "_side", new Vector3(3.2f, 0.1f, 0.3f));
                yield return ClimbStage.Wait(0.11f);
            }
            ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(0.8f);
            stage.Picture("trunk_rest_behind", new Vector3(0.7f, 0.25f, 3.2f));
            stage.Picture("trunk_rest_side", new Vector3(3.2f, 0.1f, 0.3f));

            yield return stage.Stand(new Vector3(-10f, 0f, -0.8f), 0f);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => ape.Offer == TraverseOffer.Climb, 1f);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Climb && ape.StateTime > 0.6f, 1.5f);
            Assert.AreEqual(ApeState.Climb, ape.State);
            for (int i = 0; i < 4; i++)
            {
                stage.Picture("wall_" + i + "_behind", new Vector3(0.5f, 0.1f, 3.2f));
                stage.Picture("wall_" + i + "_side", new Vector3(3.2f, 0.1f, 0.3f));
                yield return ClimbStage.Wait(0.11f);
            }
            ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Wait(0.8f);
            stage.Picture("wall_rest_behind", new Vector3(0.5f, 0.1f, 3.2f));
            stage.Picture("wall_rest_side", new Vector3(3.2f, 0.1f, 0.3f));
            ape.ExternalMove = Vector3.right;
            yield return ClimbStage.Wait(0.5f);
            for (int i = 0; i < 3; i++)
            {
                Debug.Log("[Across] " + ape.Centre.ToString("F2") + " " + ape.State + " held " + ape.IsHeldBack + " speed " + ape.Velocity.ToString("F2"));
                stage.Picture("wall_across_" + i, new Vector3(0.3f, 0.1f, 3.4f));
                yield return ClimbStage.Wait(0.12f);
            }
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => ape.State == ApeState.Mantle, 3f);
            for (int i = 1; i <= 5; i++)
            {
                float share = i / 6f;
                yield return ClimbStage.Until(() => ape.State != ApeState.Mantle || ape.MoveShare >= share, 1f);
                stage.Picture("top_" + i + "_side", new Vector3(3.2f, 0.4f, 0.6f));
                stage.Picture("top_" + i + "_behind", new Vector3(1.6f, 0.7f, 2.8f));
            }
            Assert.AreNotEqual(ApeState.Climb, ape.State);
            yield return ClimbStage.Wait(0.3f);
            stage.Picture("top_6_side", new Vector3(3.2f, 0.4f, 0.6f));

            yield return stage.Stand(new Vector3(20f, 0f, -1f), 0f);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => ape.Offer == TraverseOffer.Climb, 1f);
            Assert.AreEqual(TraverseOffer.Climb, ape.Offer, "A lamp post can be climbed");
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Climb && ape.StateTime > 0.9f, 1.5f);
            Assert.AreEqual(ApeState.Climb, ape.State);
            for (int i = 0; i < 3; i++)
            {
                stage.Picture("pole_" + i + "_behind", new Vector3(0.7f, 0.1f, 3.2f));
                stage.Picture("pole_" + i + "_side", new Vector3(3.2f, 0.1f, 0.3f));
                yield return ClimbStage.Wait(0.13f);
            }

            yield return stage.Stand(new Vector3(0f, 0f, 4f), 0f);
            ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => ape.Offer == TraverseOffer.Vault, 3f);
            Assert.AreEqual(TraverseOffer.Vault, ape.Offer);
            ape.PressTraverse();
            yield return ClimbStage.Until(() => ape.State == ApeState.Vault, 0.3f);
            for (int i = 1; i <= 5; i++)
            {
                float share = i / 6f;
                yield return ClimbStage.Until(() => ape.State != ApeState.Vault || ape.MoveShare >= share, 1f);
                stage.Picture("vault_" + i + "_side", new Vector3(3.2f, 0.3f, 0f));
                stage.Picture("vault_" + i + "_front", new Vector3(-1.8f, 0.4f, -2.4f));
            }
        }
    }
}
