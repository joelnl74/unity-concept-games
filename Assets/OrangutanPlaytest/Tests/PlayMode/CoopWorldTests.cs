using System.Collections;
using System.Linq;
using NUnit.Framework;
using OrangutanSandbox;
using OrangutanSandbox.Coop;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace Orangutan.Playtest.Tests
{
    // What both players can touch, seen from the host. The guest is played by calling what its messages call.
    public sealed class CoopWorldTests : CoopTownFixture
    {
        private const float ShownAfter = 0.4f;      // s; everything of the guest is shown a little late

        private CoopCart seats;
        private CoopItems items;
        private RemoteOrangutan guest;

        private IEnumerator OpenTownWithGuest()
        {
            yield return OpenTown();
            seats = Object.FindAnyObjectByType<CoopCart>();
            items = Object.FindAnyObjectByType<CoopItems>();
            var made = Object.Instantiate(OrangutanPrefab(), Town.Level.Starts[1].position, Quaternion.identity);
            guest = made.GetComponent<RemoteOrangutan>();
            made.GetComponent<OrangutanPose>().enabled = guest.enabled = true;
            guest.Begin(Town, 2);
            Town.Join(guest);
            Town.Ape.ExternalInput = true;
            yield return new WaitForSeconds(0.5f);
            Stand();
            yield return null;
        }

        private void Stand() => guest.Receive(OrangutanSnapshot.Take(Town.Ape, Town.Ape.GetComponent<OrangutanPose>(), Town.Level, CoopTime.Clock));

        private void GuestLeaves()
        {
            Town.Leave(guest);
            Object.Destroy(guest.gameObject);
        }

        private static double Now() => CoopTime.Partner.Hear(CoopTime.Clock, CoopTime.Now);

        /// <summary>What the guest's window sends when its orangutan picks this up.</summary>
        private void GuestTakes(SharedItem item, byte turn)
        {
            items.Receive(new ItemEvent(item.Index, turn, ItemEvent.Orangutan, item.Prop.transform.position, item.Prop.transform.rotation, CoopTime.Clock), Now());
        }

        private SharedItem Item(string type) => items.Items.First(i => i.Prop.Type == type && !i.Prop.IsShopStock);

        private static IEnumerator PickUp(PropItem prop)
        {
            Town.Ape.Teleport(prop.transform.position + new Vector3(0f, 0.1f, -0.8f));
            yield return WaitFor(() => Town.Ape.NearProp == prop);
            Town.Ape.PressInteract();
        }

        [UnityTest]
        public IEnumerator BothWantTheWheelAndOneGetsIt()
        {
            yield return OpenTownWithGuest();
            Town.Ape.SitInCart();
            seats.Answer(1, true, true);
            Assert.AreEqual(1, seats.Seats.Driver);
            Assert.AreEqual(2, seats.Seats.Passenger, "the guest slides over");
            Assert.AreEqual(CartSeat.Driver, Town.Cart.OwnSeat);
            Assert.IsFalse(Town.Cart.IsMirror);

            Town.Ape.LeaveCart(Vector3.zero, false);
            seats.Answer(2, false, false);
            seats.Answer(3, true, true);
            Town.Ape.SitInCart();
            Assert.AreEqual(2, seats.Seats.Driver, "now the guest was first");
            Assert.AreEqual(2, seats.Seats.Owner, "and moves the cart");
            Assert.AreEqual(CartSeat.Passenger, Town.Cart.OwnSeat);
            Assert.IsTrue(Town.Ape.RidesAlong);
        }

        /// <summary>The guest drives; the key gets this one in beside it, also from in front of the cart and from behind it.</summary>
        [UnityTest]
        public IEnumerator TheSecondSeatIsReachedFromTheFrontAndTheBack([Values(2.3f, -2.3f)] float along)
        {
            yield return OpenTownWithGuest();
            seats.Answer(1, true, true);
            Assert.AreEqual(2, seats.Seats.Driver);
            yield return new WaitForSeconds(0.3f);
            Town.Ape.Teleport(Town.Cart.transform.TransformPoint(new Vector3(0f, 0.1f, along)));
            yield return WaitFor(() => Town.Ape.NearCart);
            Assert.AreEqual(Interaction.EnterCart, Town.Ape.Interaction);
            Assert.AreEqual(CartSeat.Passenger, Town.Cart.FreeSeat);
            Town.Ape.PressInteract();
            Assert.AreEqual(ApeState.Cart, Town.Ape.State);
            Assert.AreEqual(CartSeat.Passenger, Town.Cart.OwnSeat);
            Assert.AreEqual(1, seats.Seats.Passenger);
        }

        /// <summary>The guest stands in it only where this window shows the guest: nothing about coins is sent.</summary>
        [UnityTest]
        public IEnumerator ACoinTheGuestRunsThroughIsTakenForBoth()
        {
            yield return OpenTownWithGuest();
            var coins = Town.LooseCoins;
            int coin = Enumerable.Range(0, coins.Count).First(i => coins.TrailOf(i).TrailId == "square.fountain" && coins.IsThere(i));
            int before = Town.Wallet.Coins;
            Vector3 home = Town.Ape.transform.position;
            for (float end = Time.time + 1f; Time.time < end && coins.IsThere(coin);)
            {
                Town.Ape.Teleport(coins.PlaceOf(coin) + Vector3.down * 0.55f);
                Stand();
                Town.Ape.Teleport(home);        // before anything looks where it is
                yield return new WaitForSeconds(0.05f);
            }
            Assert.IsFalse(coins.IsThere(coin), "It still hangs where the guest is");
            Assert.Greater(Town.Wallet.Coins, before, "The guest got it alone");
            Assert.AreEqual(Town.Wallet.Rules.FriendReason, Town.Wallet.Reason);
            GuestLeaves();
        }

        [UnityTest]
        public IEnumerator TheSameRequestTwiceChangesNothing()
        {
            yield return OpenTownWithGuest();
            seats.Answer(1, true, true);
            byte turn = seats.Seats.Turn;
            seats.Answer(1, true, true);
            Assert.AreEqual(turn, seats.Seats.Turn);
            Assert.AreEqual(2, seats.Seats.Driver);
            Assert.AreEqual(0, seats.Seats.Passenger);
        }

        [UnityTest]
        public IEnumerator NobodyIsPulledOutOfTheCart()
        {
            yield return OpenTownWithGuest();
            seats.Answer(1, true, true);
            Assert.IsFalse(seats.MayCall(1, false));
            Assert.IsFalse(seats.MayCall(1, true));
            Assert.IsTrue(seats.MayCall(2, false), "the driver may put it back on the road");
            seats.Answer(2, false, false);
            Assert.IsTrue(seats.MayCall(1, false));
            Assert.AreEqual(1, seats.Seats.Owner);
        }

        [UnityTest]
        public IEnumerator BothTakeTheSameThingAndTheHostHasIt()
        {
            yield return OpenTownWithGuest();
            var item = Item("Cone");
            byte before = item.Turn;
            yield return PickUp(item.Prop);
            yield return WaitFor(() => item.Holder == ItemEvent.Orangutan);
            GuestTakes(item, (byte)(before + 1));
            yield return new WaitForSeconds(ShownAfter);
            Assert.AreSame(item.Prop, Town.Ape.Carried);
            Assert.IsNull(guest.Carried);
            Assert.IsTrue(item.IsMine);
        }

        [UnityTest]
        public IEnumerator WhoComesSecondKeepsMovingWithEmptyHands()
        {
            yield return OpenTownWithGuest();
            var item = Item("Cone");
            GuestTakes(item, (byte)(item.Turn + 1));
            // before the host's window shows it in the guest's hand
            var ape = Town.Ape;
            ape.Teleport(item.Prop.transform.position + new Vector3(0f, 0.1f, -0.8f));
            for (float end = Time.time + 1f; Time.time < end && guest.Carried == null;)
            {
                if (ape.NearProp == item.Prop)
                {
                    ape.PressInteract();
                }
                yield return null;
            }
            ape.ExternalMove = Vector3.back;
            yield return new WaitForSeconds(ShownAfter);
            Assert.IsNull(ape.Carried);
            Assert.AreSame(item.Prop, guest.Carried);
            Assert.AreEqual(ApeState.Ground, ape.State);
            Assert.Greater(ape.Velocity.magnitude, 2f, "it walks on");
        }

        [UnityTest]
        public IEnumerator AMessageThatComesTwiceOrLateChangesNothing()
        {
            yield return OpenTownWithGuest();
            var item = Item("Cone");
            byte turn = (byte)(item.Turn + 1);
            var flying = new ItemSnapshot(item.Index, turn, item.Prop.transform.position, Quaternion.identity, Vector3.up * 5f, CoopTime.Clock);
            double early = Now();
            yield return new WaitForSeconds(0.1f);
            var place = item.RestPosition + Vector3.right;
            var rest = new ItemEvent(item.Index, turn, ItemEvent.Nobody, place, Quaternion.identity, CoopTime.Clock);
            double late = Now();
            items.Receive(rest, late);
            yield return new WaitForSeconds(ShownAfter);
            items.Receive(rest, late);
            items.Receive(flying, early);
            yield return new WaitForSeconds(ShownAfter);
            Assert.IsFalse(item.IsActive);
            Assert.IsFalse(item.Prop.IsMirror);
            Assert.IsTrue(item.IsMine, "at rest it is the host's again");
            Assert.Less((item.Prop.transform.position - place).magnitude, 0.05f);
        }

        [UnityTest]
        public IEnumerator TheGuestLeavesWhileCarryingAndDriving()
        {
            yield return OpenTownWithGuest();
            var item = Item("Cone");
            int hold = Town.Level.Grips.FindIndex(g => !g.IsSpan);
            var holds = Object.FindAnyObjectByType<CoopHolds>();
            seats.Answer(1, true, true);
            GuestTakes(item, (byte)(item.Turn + 1));
            Assert.IsTrue(holds.Answer(hold, true));
            Assert.IsTrue(Town.Level.Grips[hold].IsTaken);
            yield return new WaitForSeconds(ShownAfter);
            Assert.AreSame(item.Prop, guest.Carried);

            GuestLeaves();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(CartSeat.None, Town.Cart.OtherSeat);
            Assert.AreEqual(1, seats.Seats.Owner);
            Assert.IsFalse(Town.Cart.IsMirror);
            Assert.IsTrue(item.Prop != null, "it did not go with them");
            Assert.IsFalse(item.Prop.Held);
            Assert.IsFalse(item.Prop.Body.isKinematic);
            Assert.IsTrue(item.IsMine);
            Assert.IsFalse(Town.Level.Grips[hold].IsTaken);
            Town.Ape.SitInCart();
            Assert.AreEqual(CartSeat.Driver, Town.Cart.OwnSeat);
            yield return WaitFor(() => items.ActiveCount == 0, 10f);
        }

        [UnityTest]
        public IEnumerator OnlyOneHangsFromAHook()
        {
            yield return OpenTownWithGuest();
            var holds = Object.FindAnyObjectByType<CoopHolds>();
            int hook = Town.Level.Grips.FindIndex(g => !g.IsSpan), bar = Town.Level.Grips.FindIndex(g => g.IsSpan);
            Town.Ape.HangFrom(Town.Level.Grips[hook]);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(holds.Answer(hook, true), "the host was first");
            Assert.AreEqual(ApeState.Swing, Town.Ape.State);
            Town.Ape.HangFrom(Town.Level.Grips[bar]);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(holds.Answer(hook, true));

            // reached for in the same moment, but the guest's message was there first
            Town.Ape.HangFrom(Town.Level.Grips[hook]);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(ApeState.Air, Town.Ape.State, "the host falls and can grab something else");
            holds.Answer(hook, false);
            Assert.IsFalse(Town.Level.Grips[hook].IsTaken);
        }

        [UnityTest]
        public IEnumerator SomebodyIsKnockedOverOnce()
        {
            yield return OpenTownWithGuest();
            var people = Object.FindAnyObjectByType<CoopPeople>();
            int before = Town.Knocked;
            people.Bowl(0, new Vector3(2f, 3f, 0f));
            people.Bowl(0, new Vector3(2f, 3f, 0f));
            Assert.AreEqual(before + 1, Town.Knocked);
            people.Bowl(200, Vector3.up);
        }

        [UnityTest]
        public IEnumerator TheHostConfirmsTheStuntOfTheGuest()
        {
            yield return OpenTownWithGuest();
            var progress = Object.FindAnyObjectByType<CoopProgress>();
            bool hadBest = StuntBests.Any;
            int best = StuntBests.Holds;
            Town.Ape.SitInCart();
            seats.Answer(1, true, false);
            progress.Confirm(2, 3, 6.24f);
            Assert.AreEqual("Player 2: 3 holds in 6.2 s, caught by Player 1", progress.LastResult);
            Assert.AreEqual(1, progress.StuntsShown);
            Assert.AreEqual(hadBest, StuntBests.Any, "the best of this player is their own");
            Assert.AreEqual(best, StuntBests.Holds);
        }

        [UnityTest]
        public IEnumerator NothingIsToldAboutAQuietTown()
        {
            yield return OpenTownWithGuest();
            foreach (var person in Town.Level.People)
            {
                person.gameObject.SetActive(false);     // they tidy up, and that is worth telling
            }
            yield return WaitFor(() => items.ActiveCount == 0, 15f);
            for (float end = Time.time + 3f; Time.time < end;)
            {
                Assert.AreEqual(0, items.ActiveCount);
                yield return null;
            }
        }

        /// <summary>Somebody with something to take, and that thing.</summary>
        private SharedItem SomebodysThing(out Townsperson owner)
        {
            owner = Town.Level.People.First(p => p.Things.Loot != null && p.Approachable);
            var prop = owner.Things.Loot.Item;
            return items.Items.First(i => i.Prop == prop);
        }

        private void GuestGivesBack(SharedItem item)
        {
            items.Receive(new ItemEvent(item.Index, (byte)(item.Turn + 1), ItemEvent.GivenBack, item.Prop.transform.position, Quaternion.identity, CoopTime.Clock), Now());
        }

        [UnityTest]
        public IEnumerator TheGuestTakesSomethingFromSomebodyAndGivesItBack()
        {
            yield return OpenTownWithGuest();
            var item = SomebodysThing(out var owner);
            Assert.IsTrue(SharedItem.IsWorn(item.Holder), "told as being with its owner");
            guest.transform.position = owner.transform.position + Vector3.right;
            GuestTakes(item, (byte)(item.Turn + 1));
            yield return WaitFor(() => guest.Carried == item.Prop, 3f);
            Assert.IsFalse(item.Prop.Belonging.Worn);
            yield return WaitFor(() => owner.Reaction == Reaction.Protest, 3f);
            GuestGivesBack(item);
            yield return WaitFor(() => item.Prop.Belonging.Worn, 3f);
            yield return null;
            Assert.IsNull(guest.Carried);
            Assert.IsFalse(item.Prop.IsMirror);
            Assert.IsTrue(item.IsMine, "what its owner does with it is up to the host");
            Assert.IsTrue(SharedItem.IsWorn(item.Holder));
            Assert.AreEqual(owner.Things, item.Prop.Belonging.Owner);
        }

        [UnityTest]
        public IEnumerator BothSnatchTheSameThingAndTheHostHasIt()
        {
            yield return OpenTownWithGuest();
            var item = SomebodysThing(out var owner);
            byte turn = (byte)(item.Turn + 1);
            Town.Ape.Teleport(owner.transform.position + new Vector3(-0.8f, 0.1f, 0f));
            yield return WaitFor(() => Town.Ape.NearPerson == owner && Town.Ape.Interaction == Interaction.Snatch, 5f);
            Town.Ape.PressInteract();
            yield return WaitFor(() => item.Holder == ItemEvent.Orangutan, 3f);
            GuestTakes(item, turn);
            yield return new WaitForSeconds(ShownAfter);
            Assert.AreSame(item.Prop, Town.Ape.Carried);
            Assert.IsNull(guest.Carried);
        }

        [UnityTest]
        public IEnumerator TheGuestLeavesWithSomethingOfSomebody()
        {
            yield return OpenTownWithGuest();
            var item = SomebodysThing(out var owner);
            guest.transform.position = owner.transform.position + Vector3.right;
            GuestTakes(item, (byte)(item.Turn + 1));
            yield return WaitFor(() => guest.Carried == item.Prop, 3f);
            GuestLeaves();
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(item.Prop != null);
            Assert.IsFalse(item.Prop.Held && !item.Prop.Belonging.Worn);
            Assert.IsTrue(item.IsMine);
            yield return WaitFor(() => item.Prop.Belonging.Worn, 60f);      // fetched, or a new one turns up
        }

        private static T Sent<T>(T value, int most) where T : INetworkSerializable, new()
        {
            using var writer = new FastBufferWriter(256, Allocator.Temp);
            writer.WriteNetworkSerializable(value);
            Assert.LessOrEqual(writer.Length, most, "bytes");
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadNetworkSerializable(out T read);
            return read;
        }

        [UnityTest]
        public IEnumerator WhatPeopleAndGullsDoSurvivesTheWay()
        {
            yield return OpenTownWithGuest();
            var people = Town.Level.People;
            people[0].KnockOver(new Vector3(3f, 2f, 0f));
            people[1].Things.Snatch(people[1].Things.Loot, Town.Ape.transform);
            for (float end = Time.time + 3f; Time.time < end;)
            {
                for (int i = 0; i < people.Count; i++)
                {
                    var was = people[i].View;
                    var read = Sent(PersonSnapshot.Take(i, people[i], 77), 27);
                    var view = read.View;
                    Assert.AreEqual((was.State, was.Reaction, was.Step, was.Stares, was.IsDown), (view.State, view.Reaction, view.Step, view.Stares, view.IsDown));
                    Assert.AreEqual((was.IsAboutToTidy, was.IsChasing, was.HasGivenUp, was.HasLifted), (view.IsAboutToTidy, view.IsChasing, view.HasGivenUp, view.HasLifted));
                    Assert.Less((read.Position - people[i].transform.position).magnitude, 0.01f);
                }
                yield return null;
            }
            var gulls = Town.Life.Gulls;
            for (int i = 0; i < gulls.Count; i++)
            {
                var read = Sent(new GullReport(i, gulls[i], i % 2 == 0 ? 7 : -1, i % 3 == 0 ? 5 : -1), 14);
                Assert.AreEqual((i, gulls[i].Now, i % 2 == 0 ? 7 : -1, i % 3 == 0 ? 5 : -1), (read.Index, read.Mode, read.Prey, read.Roost));
                Assert.Less((read.Position - gulls[i].transform.position).magnitude, 0.01f);
            }
        }

        [UnityTest]
        public IEnumerator AGullOfTheOtherWindowDoesOnlyWhatItIsTold()
        {
            yield return OpenTownWithGuest();
            var gull = Town.Life.Gulls.First(g => g.Now == Gull.Mode.Sit);
            foreach (var one in Town.Life.Gulls)
            {
                one.BeginMirror();
            }
            Town.Ape.Teleport(gull.transform.position + new Vector3(0.3f, 0.1f, 0f));
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(Gull.Mode.Sit, gull.Now, "the host did not say it flies");
            var from = gull.transform.position;
            gull.Follow(Gull.Mode.Burst, from, Vector3.right * 3f, null, false);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(Gull.Mode.Burst, gull.Now);
            Assert.Greater(gull.transform.position.y - from.y, 1.5f);
            gull.Follow(Gull.Mode.Round, gull.transform.position, gull.Velocity, null, false);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(Gull.Mode.Round, gull.Now);
        }

        [UnityTest]
        public IEnumerator TheHourComesFromTheSharedTown()
        {
            yield return OpenTownWithGuest();
            var shared = Object.FindAnyObjectByType<CoopDayTime>();
            Assert.IsNotNull(shared);
            Assert.AreEqual(seats.NetworkObject, shared.NetworkObject, "one shared object");
            Assert.IsTrue(shared.CanChange);
            Town.Day.Hold(20f);
            Assert.AreEqual(20f, shared.Anchor.Hour, 0.001f);
            Assert.AreEqual(0f, shared.Anchor.Speed);
            Assert.AreEqual(20f, Town.Day.Hour, 0.001f);
        }

        /// <summary>Physics wakes a prop that was moved away from what it touched. In the air it shows at once whether it stays asleep.</summary>
        [UnityTest]
        public IEnumerator WhatComesToRestElsewhereStaysExactlyThere()
        {
            yield return OpenTownWithGuest();
            var prop = Item("Cone").Prop;
            yield return WaitFor(() => prop.Body.IsSleeping(), 5f);
            var place = prop.transform.position + Vector3.up * 1.5f;
            prop.SettleAt(place, prop.transform.rotation);
            yield return new WaitForSeconds(1f);
            Assert.Less((prop.transform.position - place).magnitude, 0.01f);
        }
    }
}
