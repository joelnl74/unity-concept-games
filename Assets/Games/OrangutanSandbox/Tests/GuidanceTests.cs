using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>What a new player is told, and when: hints that fit the moment, the last metres of the job, one message at a time.</summary>
    public class GuidanceTests
    {
        private SandboxGame game;
        private VisualElement hud;

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return StyleCapture.Load();
            game = SandboxGame.Instance;
            game.Options.StopSaving();
            game.Options.Reset();
            hud = game.Hud.GetComponent<UIDocument>().rootVisualElement;
        }

        [TearDown]
        public void Restore() => Time.captureFramerate = 0;

        private string Job => UiScreen.IsShown(hud.Q("job")) ? hud.Q<Label>("jobText").text : null;

        private int Said(CosmeticObjective what) => game.Hud.Toasts.History.Count(t => t.Text == what.TaskText);

        private IEnumerator Walk(float seconds)
        {
            game.Ape.ExternalMove = Vector3.right;
            yield return StyleCapture.Wait(seconds);
            game.Ape.ExternalMove = Vector3.zero;
        }

        /// <summary>At the wheel, the cart on the road where the test wants it.</summary>
        private IEnumerator SitAt(Vector3 place)
        {
            game.Cart.Place(place + Vector3.up * 0.4f, Quaternion.identity);
            game.Ape.Teleport(game.Cart.SeatPosition + Vector3.up * 1.2f);
            yield return InputStage.Until(() => game.Ape.State == ApeState.Cart, 3f);
            Assert.AreEqual(ApeState.Cart, game.Ape.State);
            yield return StyleCapture.Wait(0.5f);
        }

        [UnityTest]
        public IEnumerator AtTheWheelTheHintIsAboutDrivingAndTheFirstStepsWait()
        {
            yield return Walk(2.5f);
            Assert.AreEqual("Jump and grab a hold", game.Hud.HintShown);
            yield return SitAt(game.Cart.transform.position);
            Assert.AreEqual("Accelerate", game.Hud.HintShown, "Nobody can jump and grab a hold while learning to drive");
            game.Ape.Teleport(game.Cart.SeatPosition + Vector3.right * 4f);
            yield return StyleCapture.Wait(1f);
            Assert.AreEqual("Jump and grab a hold", game.Hud.HintShown, "The first steps do not go on after the ride");
            yield return SitAt(game.Cart.transform.position);
            Assert.AreEqual("Accelerate", game.Hud.HintShown, "The player never drove, so it is still to learn");
        }

        [UnityTest]
        public IEnumerator SomethingInTheHandQuietensTheHint()
        {
            yield return Walk(2.5f);
            PropItem fruit = game.Level.Props.First(p => p.Type == "Apple" && !p.IsShopStock);
            game.Ape.Teleport(fruit.transform.position + new Vector3(0f, 0.1f, -0.9f));
            yield return StyleCapture.Wait(0.5f);
            game.Ape.PressInteract();
            yield return StyleCapture.Wait(0.4f);
            Assert.IsNotNull(game.Ape.Carried);
            Assert.IsNull(game.Hud.HintShown);
            StringAssert.Contains("Throw", game.Hud.PromptShown);
        }

        [UnityTest]
        public IEnumerator TheJobSaysHowFarToTheParkingSpotAndWhenToStop()
        {
            Vector3 goal = game.GoalPosition;
            yield return StyleCapture.Wait(13f);
            Assert.IsNull(Job, "It goes away when nothing changes");
            yield return SitAt(goal + Vector3.left * (game.Rules.ParkingRadius + 2.5f));
            yield return StyleCapture.Wait(14f);
            Assert.AreEqual(string.Format(game.Rules.ParkThereText, 3), Job, "Next to the spot nothing says what is missing");
            Assert.IsFalse(game.MissionDone);
            game.Cart.Place(goal + Vector3.up * 0.4f, Quaternion.identity);
            game.Cart.Body.linearVelocity = game.Cart.transform.forward * 1.5f;
            yield return null;
            yield return null;
            Assert.AreEqual(game.Rules.StopHereText, Job);
            game.Cart.Drive(0f, 0f, true);
            yield return InputStage.Until(() => game.MissionDone, 5f);
            Assert.IsTrue(game.MissionDone);
            yield return StyleCapture.Wait(0.3f);
            Assert.AreEqual(game.Rules.FreePlayText, Job);
        }

        [UnityTest]
        public IEnumerator SittingDownInTheCartBringsTheJobBack()
        {
            yield return StyleCapture.Wait(13f);
            Assert.IsNull(Job);
            yield return SitAt(game.Cart.transform.position);
            Assert.AreEqual(game.Rules.JobText, Job);
        }

        [UnityTest]
        public IEnumerator ATaskIsNotSaidToSomebodyDrivingPast()
        {
            CosmeticObjective task = CosmeticObjective.Placed.First(o => o is DeliveryObjective && o.transform.position.y < 1f);
            yield return SitAt(game.Cart.transform.position);
            game.Cart.Place(task.transform.position + task.transform.forward * 3f + Vector3.up * 0.4f, Quaternion.identity);
            game.Cart.Body.linearVelocity = game.Cart.transform.forward * 3f;
            for (int i = 0; i < 20; i++)
            {
                game.Cart.Body.linearVelocity = game.Cart.transform.forward * 3f;
                yield return null;
            }
            Assert.AreEqual(0, Said(task), "It covers the road while driving");
            game.Cart.Place(task.transform.position + task.transform.forward * 3f + Vector3.up * 0.4f, Quaternion.identity);
            game.Cart.Drive(0f, 0f, true);
            yield return InputStage.Until(() => Said(task) > 0, 10f);
            Assert.AreEqual(1, Said(task), "Stopping there is asking for it");
        }

        [UnityTest]
        public IEnumerator TwoTasksAreSaidOneAfterTheOther()
        {
            CosmeticObjective[] low = CosmeticObjective.Placed.Where(o => o.transform.position.y < 1f).Take(2).ToArray();
            Assert.AreEqual(2, low.Length);
            game.Ape.Teleport((low[0].transform.position + low[1].transform.position) * 0.5f + Vector3.up * 0.3f);
            yield return StyleCapture.Wait(0.5f);
            foreach (CosmeticObjective task in low)
            {
                int before = game.Hud.Toasts.Count;
                Vector3 front = task.transform.position + task.transform.forward * 2f + Vector3.up * 0.2f;
                game.Ape.Teleport(front);
                yield return StyleCapture.Wait(1f);
                Assert.AreEqual(task == low[0] ? 1 : 0, Said(task), "The first one is still being read");
                Assert.AreEqual(task == low[0] ? before + 1 : before, game.Hud.Toasts.Count);
            }
            yield return InputStage.Until(() => Said(low[1]) > 0, 13f);
            Assert.AreEqual(1, Said(low[1]), "The second one never came");
        }

        [UnityTest]
        public IEnumerator TheMapReachesEverywhereAPlayerCanGo()
        {
            yield return null;
            var map = game.Hud.GetComponentInChildren<Camera>(true);
            float half = map.orthographicSize;
            Vector3 middle = map.transform.position;
            foreach (Collider wall in game.Level.Area.GetComponentsInChildren<Collider>())
            {
                Bounds b = wall.bounds;
                Assert.That(b.min.x >= middle.x - half && b.max.x <= middle.x + half && b.min.z >= middle.z - half && b.max.z <= middle.z + half, Is.True,
                    "The map camera of the HUD does not see as far as the edge of the play area at " + b.center + ". Move it or make its size larger, in Hud.prefab.");
            }
        }
    }
}
