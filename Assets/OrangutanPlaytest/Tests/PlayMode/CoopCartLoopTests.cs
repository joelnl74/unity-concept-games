using System.Collections;
using NUnit.Framework;
using OrangutanSandbox;
using OrangutanSandbox.Coop;
using UnityEngine;
using UnityEngine.TestTools;

namespace Orangutan.Playtest.Tests
{
    // The loop of a location in a shared town, seen from the host: whoever moves the cart chooses, the other window only follows.
    public sealed class CoopCartLoopTests : CoopTownFixture
    {
        private LoopPath golf;

        private IEnumerator OpenTownWithGolfPath()
        {
            yield return OpenTown();
            golf = Town.Level.transform.Find("GolfLine").GetComponentInChildren<LoopPath>();
            Town.Ape.ExternalInput = true;
        }

        [UnityTest]
        public IEnumerator TheOwnerChoosesAndTheOtherFollows([Values(1, -1)] int way)
        {
            yield return OpenTownWithGolfPath();
            var cart = Town.Cart;
            var seats = Object.FindAnyObjectByType<CoopCart>();
            float at = golf.Closest(new Vector3(-149.7f, 0f, 18.8f), out _);
            Vector3 ahead = golf.Direction(at) * way;
            cart.Place(golf.At(at) + Vector3.up * 0.3f, Quaternion.LookRotation(ahead));
            Town.Ape.SitInCart();
            cart.Body.linearVelocity = ahead * 6f;
            yield return new WaitForFixedUpdate();
            Town.Ape.LeaveCart(Vector3.up * 9f, true);
            Assert.AreEqual(1, seats.Seats.Owner);
            Assert.AreSame(golf, cart.CruiseLoop);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(cart.Cruising);
            float went = way * golf.Gap(at, golf.Closest(cart.transform.position, out float off));
            Assert.Greater(went, 2.5f, "It goes on that way round");
            Assert.Less(off, 3f);

            // the guest moves it now, and its window says: it rolls by itself, here
            seats.Answer(1, true, true);
            Assert.AreEqual(2, seats.Seats.Owner);
            cart.Body.linearVelocity = Vector3.zero;
            var said = CartSnapshot.Take(cart, CoopTime.Clock, seats.Seats.Turn);
            Assert.IsTrue(said.IsCruising);
            seats.Receive(said);
            yield return WaitFor(() => cart.IsMirror);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(cart.Cruising, "as the other window says");
            Assert.Less(Vector3.Distance(cart.transform.position, said.Position), 0.3f, "This window does not drive it");
        }

        [UnityTest]
        public IEnumerator TheHostCallsItToTheGolfPath()
        {
            yield return OpenTownWithGolfPath();
            Town.Ape.Teleport(golf.At(golf.Closest(new Vector3(-150f, 0f, 20f), out _)) + Vector3.up * 0.3f);
            yield return new WaitForSeconds(0.3f);
            Town.CallCart();
            yield return WaitFor(() => Vector3.Distance(Town.Cart.transform.position, Town.Ape.transform.position) < 9f, 3f);
            golf.Closest(Town.Cart.transform.position, out float off);
            Assert.Less(off, 0.5f);
        }
    }
}
