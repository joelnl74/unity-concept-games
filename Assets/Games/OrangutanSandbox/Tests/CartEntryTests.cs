using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>Getting into the parked cart from where the player happens to stand: the prompt and the key, at every side and for both seats.</summary>
    public sealed class CartEntryTests
    {
        private const float HalfLength = 1.18f, HalfWidth = 0.54f;      // m, of the body of the cart
        private SandboxGame game;

        [UnityTest]
        public IEnumerator FromEverySide([Values("front", "back", "left", "right")] string side, [Values(CartSeat.None, CartSeat.Driver)] CartSeat taken)
        {
            yield return StandBeside(side, 1.1f, taken);
            Assert.IsTrue(game.Ape.NearCart, Where());
            Assert.AreEqual(Interaction.EnterCart, game.Ape.Interaction, Where());
            Assert.AreEqual(taken == CartSeat.Driver ? "E Ride along" : "E Drive", game.Hud.PromptShown, Where());
            game.Ape.PressInteract();
            Assert.AreEqual(ApeState.Cart, game.Ape.State, Where());
            Assert.AreEqual(taken == CartSeat.Driver ? CartSeat.Passenger : CartSeat.Driver, game.Cart.OwnSeat);
        }

        [UnityTest]
        public IEnumerator NotFromAFewStepsAway([Values("front", "back", "left", "right")] string side)
        {
            yield return StandBeside(side, 2.2f, CartSeat.None);
            Assert.IsFalse(game.Ape.NearCart, Where());
            game.Ape.PressInteract();
            Assert.AreNotEqual(ApeState.Cart, game.Ape.State, Where());
        }

        /// <summary>A loose box next to the parked cart: the key gets out. From a rolling cart it still picks the box up.</summary>
        [UnityTest]
        public IEnumerator ABoxBesideItDoesNotKeepAnybodyInTheParkedCart()
        {
            yield return StandBeside("left", 1.1f, CartSeat.None);
            OrangutanController ape = game.Ape;
            ape.PressInteract();
            Assert.AreEqual(ApeState.Cart, ape.State, Where());
            PropItem box = game.Level.Props.First(p => !p.IsBlower && p.Belonging == null && p.Body.mass < 5f);
            yield return PutBeside(box);
            Assert.Less(Mathf.Abs(game.Cart.Speed), 1f, "Parked");
            Assert.AreEqual(Interaction.LeaveCart, ape.Interaction, Where());
            Assert.AreNotEqual("E Pick up", game.Hud.PromptShown);
            ape.PressInteract();
            Assert.AreNotEqual(ApeState.Cart, ape.State, Where());
            Assert.IsNull(ape.Carried, "It took the box instead");

            yield return StandBeside("left", 1.1f, CartSeat.None);
            ape = game.Ape;
            ape.PressInteract();
            box = game.Level.Props.First(p => !p.IsBlower && p.Belonging == null && p.Body.mass < 5f);
            game.Cart.Body.linearVelocity = game.Cart.transform.forward * 4f;
            yield return PutBeside(box);
            Assert.Greater(Mathf.Abs(game.Cart.Speed), 1f, "Rolling");
            Assert.AreEqual(Interaction.PickUp, ape.Interaction, Where());
            ape.PressInteract();
            Assert.AreEqual(ApeState.Cart, ape.State, Where());
            Assert.AreSame(box, ape.Carried);
        }

        private IEnumerator PutBeside(PropItem box)
        {
            box.Body.position = box.transform.position = game.Cart.transform.TransformPoint(new Vector3(-1.2f, 0.4f, 0.6f));
            box.Body.linearVelocity = Vector3.zero;
            for (float end = Time.time + 1f; game.Ape.NearProp != box && Time.time < end;)
            {
                yield return null;
            }
            Assert.AreSame(box, game.Ape.NearProp, "The box is not in reach");
            yield return null;
        }

        private string Where()
        {
            Vector3 at = game.Cart.transform.InverseTransformPoint(game.Ape.Centre);
            return game.Ape.State + " at " + at.ToString("F2") + " of the cart, prompt " + game.Hud.PromptShown;
        }

        private IEnumerator StandBeside(string side, float away, CartSeat taken)
        {
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            game.Ape.ExternalInput = true;
            // on the open road, where nothing stands next to it
            game.Cart.ResetNear(new Vector3(-20f, 0f, 1f));
            yield return new WaitForSeconds(0.8f);
            game.Cart.OtherSeat = taken;
            Vector3 way = side == "front" ? Vector3.forward : side == "back" ? Vector3.back : side == "left" ? Vector3.left : Vector3.right;
            float half = way.z != 0f ? HalfLength : HalfWidth;
            game.Ape.Teleport(game.Cart.transform.TransformPoint(way * (half + away)) + Vector3.up * 0.1f);
            for (float end = Time.time + 2f; game.Ape.State != ApeState.Ground && Time.time < end;)
            {
                yield return null;
            }
            yield return new WaitForSeconds(0.3f);
        }
    }
}
