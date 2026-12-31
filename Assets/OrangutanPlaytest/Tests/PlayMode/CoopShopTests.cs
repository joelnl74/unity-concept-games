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
    /// <summary>
    /// Shops in a shared town. One process holds one town, so every case is played twice: once with the rules of the host's window and
    /// once with those of the guest's. The other player is played by calling what their messages call.
    /// </summary>
    public sealed class CoopShopTests : CoopTownFixture
    {
        private const float ShownAfter = 0.4f;      // s; everything of the other player is shown a little late
        private const float Hurry = 20f;            // times as fast, so that nobody waits a minute for the shop
        private const int Purse = 100;

        private CoopItems items;
        private RemoteOrangutan partner;
        private ShopCounter counter;
        private SharedItem book;
        private int price, before;      // coins; what was in the save of the test before

        private static int Coins => Town.Wallet.Coins;

        private static double Now() => CoopTime.Partner.Hear(CoopTime.Clock, CoopTime.Now);

        private BaseRpcTarget usualTarget;

        [TearDown]
        public void AsBefore()
        {
            Time.timeScale = 1f;
            if (usualTarget != null && NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.RpcTarget.NotMe = usualTarget;
                usualTarget = null;
            }
        }

        /// <summary>Books has two of them. The other one is gone already, so this is the last.</summary>
        private IEnumerator Open(bool isHost)
        {
            yield return OpenTown();
            items = Object.FindAnyObjectByType<CoopItems>();
            NetworkObject made = Object.Instantiate(OrangutanPrefab(), Town.Level.Starts[1].position, Quaternion.identity);
            partner = made.GetComponent<RemoteOrangutan>();
            made.GetComponent<OrangutanPose>().enabled = partner.enabled = true;
            partner.Begin(Town, isHost ? 2 : 1);
            Town.Join(partner);
            Town.Ape.ExternalInput = true;
            yield return WaitFor(() => Town.Ape.State == ApeState.Ground);
            partner.Receive(OrangutanSnapshot.Take(Town.Ape, Town.Ape.GetComponent<OrangutanPose>(), Town.Level, CoopTime.Clock));
            counter = ShopCounter.Placed.First(c => c.Shop.name == "Books");
            ShopGood good = counter.Shop.Goods[0];
            price = good.Price;
            SharedItem[] all = items.Items.Where(i => i.Prop.IsShopStock && i.Prop.Definition == good.Prop).ToArray();
            Assert.AreEqual(2, all.Length);
            all[1].Prop.ShowHandled(true);
            all[1].RestHere();
            book = all[0];
            Assert.AreSame(book.Prop, counter.StockOf(good.Prop).Prop);
            before = Coins;
            Assert.IsTrue(Town.Wallet.Add(Purse));
            if (!isHost)
            {
                BecomeTheGuest();
            }
        }

        /// <summary>From here on this window goes by the rules of the guest's.</summary>
        private void BecomeTheGuest()
        {
            typeof(NetworkBehaviour).GetProperty(nameof(NetworkBehaviour.IsServer)).SetValue(items, false);
            typeof(SandboxGame).GetProperty(nameof(SandboxGame.DecidesWorld)).SetValue(Town, false);
            // what a guest tells goes to the host, and that is this very window: it would hear itself
            RpcTarget targets = NetworkManager.Singleton.RpcTarget;
            usualTarget = targets.NotMe;
            targets.NotMe = targets.NotServer;
            foreach (SharedItem item in items.Items)
            {
                item.IsMine = false;
            }
            Assert.IsFalse(items.IsServer || Town.DecidesWorld);
        }

        private static Vector3 Street => Town.Level.Starts[1].position + new Vector3(2.5f, 0.05f, 1.5f);

        private bool OtherTells(byte holder, int turn, Vector3 at, bool isPaid, bool isBought = false)
        {
            return items.Receive(new ItemEvent(book.Index, (byte)turn, holder, at, book.Prop.transform.rotation, CoopTime.Clock, isPaid, isBought), Now());
        }

        private bool OtherBuys(int turn) => OtherTells(ItemEvent.Orangutan, turn, book.Prop.transform.position, true, true);

        /// <summary>The other player bought it and left it in the street.</summary>
        private IEnumerator OtherBuysAndLeavesIt()
        {
            int turn = book.Turn + 1;
            OtherBuys(turn);
            yield return new WaitForSeconds(ShownAfter);
            Assert.AreSame(book.Prop, partner.Carried);
            OtherTells(ItemEvent.Nobody, turn, Street, true);
            yield return new WaitForSeconds(ShownAfter);
            Assert.IsNull(partner.Carried);
            Assert.Less((book.Prop.transform.position - Street).magnitude, 0.05f);
        }

        private IEnumerator GoToTheCounter()
        {
            Town.Ape.Teleport(counter.transform.position + Vector3.up * 0.1f);
            yield return WaitFor(() => Town.CounterInReach == counter);
            Town.Ape.PressInteract();
            yield return null;
            yield return null;
            Assert.AreEqual(MenuScreen.Shop, Town.Menus.Screen);
        }

        /// <summary>At the open counter. What was paid is seen at once.</summary>
        private void PressBuy()
        {
            Assert.AreEqual("Buy for " + price, Control("shopConfirm").text);
            Click("shopConfirm");
        }

        private IEnumerator Leave()
        {
            Town.Menus.Resume();
            yield return null;
        }

        private IEnumerator StandBeside(PropItem prop)
        {
            Town.Ape.Teleport(prop.transform.position + new Vector3(0f, 0.1f, -0.8f));
            yield return new WaitForSeconds(0.5f);
        }

        // ------------------------------------------------------------------ paid for or not
        [UnityTest]
        public IEnumerator WhatTheShopHasAgainIsForSaleAndNotForFree([Values(true, false)] bool isHost)
        {
            yield return Open(isHost);
            yield return OtherBuysAndLeavesIt();
            Assert.IsFalse(book.Prop.IsForSale, "it is paid for");
            Assert.IsNull(counter.StockOf(book.Prop.Definition));

            // the host's shop has a new one, or the guest sold it back
            OtherTells(ItemEvent.Nobody, book.Turn + 1, book.Prop.Home, false);
            yield return new WaitForSeconds(ShownAfter);
            Assert.Less((book.Prop.transform.position - book.Prop.Home).magnitude, 0.05f);
            Assert.IsTrue(book.Prop.IsForSale, "this window still takes it for paid");
            yield return StandBeside(book.Prop);
            Assert.AreNotSame(book.Prop, Town.Ape.NearProp, "it can be taken for nothing");

            yield return GoToTheCounter();
            PressBuy();
            Assert.AreSame(book.Prop, Town.Ape.Carried);
            Assert.AreEqual(Purse - price, Coins - before);
            yield return Leave();
        }

        [UnityTest]
        public IEnumerator TheHostTellsWhenTheShopHasANewOne()
        {
            yield return Open(true);
            yield return OtherBuysAndLeavesIt();
            foreach (IOrangutan one in Town.Everyone)
            {
                Assert.Less((one.transform.position - Town.Level.Starts[1].position).magnitude, 8f);
            }
            var away = counter.transform.position + Vector3.back * 3f;
            Assert.Greater((away - Town.Level.Starts[1].position).magnitude, 21f, "somebody is near, and the shop would wait");
            Assert.IsTrue(OtherTells(ItemEvent.Nobody, book.Turn + 1, away, true));
            yield return new WaitForSeconds(ShownAfter);
            Assert.Less((book.Prop.transform.position - away).magnitude, 0.05f);
            byte turn = book.Turn;
            Assert.IsFalse(book.Prop.IsForSale);
            Time.timeScale = Hurry;
            yield return WaitFor(() => book.Prop.IsForSale);
            Time.timeScale = 1f;
            yield return WaitFor(() => book.Turn != turn && !book.IsActive);
            ItemEvent told = Sent(CoopItems.Report(book));
            Assert.IsFalse(told.IsHandled);

            // and what the guest's window makes of it, where it still lies in the street
            BecomeTheGuest();
            book.Prop.ShowHandled(true);
            book.Prop.SettleAt(away, book.Prop.transform.rotation);
            book.RestHere();
            book.Turn = turn;
            items.Receive(told, Now());
            yield return new WaitForSeconds(ShownAfter);
            Assert.IsTrue(book.Prop.IsForSale);
            Assert.AreSame(book.Prop, counter.StockOf(book.Prop.Definition).Prop);
        }

        /// <summary>Put down exactly where it belongs, so nothing moves when the shop calls it new.</summary>
        [UnityTest]
        public IEnumerator ItIsToldEvenWhenNothingMoved()
        {
            yield return Open(true);
            OtherTells(ItemEvent.Nobody, book.Turn + 1, book.Prop.Home, true);
            yield return new WaitForSeconds(ShownAfter);
            Assert.IsFalse(book.Prop.IsForSale);
            byte turn = book.Turn;
            book.Prop.SendHome();
            yield return WaitFor(() => book.Turn != turn && !book.IsActive, 3f);
            Assert.IsFalse(CoopItems.Report(book).IsHandled);
        }

        [UnityTest]
        public IEnumerator WhoComesLateMayTakeWhatIsPaidForAndCannotBuyIt([Values(true, false)] bool boughtByHost)
        {
            yield return Open(true);
            if (boughtByHost)
            {
                yield return GoToTheCounter();
                PressBuy();
                yield return Leave();
                Town.Ape.Teleport(Street + Vector3.back);
                yield return new WaitForSeconds(0.5f);
                Assert.AreSame(book.Prop, Town.Ape.Carried);
                Town.Ape.PressInteract();
                Assert.IsNull(Town.Ape.Carried);
                yield return WaitFor(() => book.Holder == ItemEvent.Nobody && !book.IsActive);
            }
            else
            {
                yield return OtherBuysAndLeavesIt();
            }
            ItemEvent told = Sent(CoopItems.Report(book));
            int coins = Coins;

            // the fresh town of somebody who comes in now
            BecomeTheGuest();
            book.Prop.SendHome();
            yield return new WaitForSeconds(0.3f);
            book.RestHere();
            book.Turn = 0;
            Assert.IsTrue(book.Prop.IsForSale);
            items.Adopt(told, Now());
            yield return new WaitForSeconds(ShownAfter);
            Assert.Less((book.Prop.transform.position - told.Position).magnitude, 0.05f);
            Assert.IsFalse(book.Prop.IsForSale);
            Assert.IsNull(counter.StockOf(book.Prop.Definition), "it can be bought from any distance");
            yield return StandBeside(book.Prop);        // in the air, just after it was put there, nothing is in reach
            Assert.AreEqual(Interaction.PickUp, Town.Ape.Interaction);
            Assert.AreSame(book.Prop, Town.Ape.NearProp);
            Town.Ape.PressInteract();
            Assert.AreSame(book.Prop, Town.Ape.Carried);
            Assert.AreEqual(coins, Coins);
        }

        [UnityTest]
        public IEnumerator WhoComesLateKnowsThatWhatStandsInTheShopIsPaidFor()
        {
            yield return Open(false);
            Transform at = book.Prop.transform;
            items.Adopt(new ItemEvent(book.Index, 9, ItemEvent.Nobody, at.position, at.rotation, CoopTime.Clock, true), Now());
            Assert.IsFalse(book.HasPending, "it lies where it should");
            Assert.IsFalse(book.Prop.IsForSale);
            Assert.IsTrue(book.RestHandled);
        }

        // ------------------------------------------------------------------ both buy the last one
        [UnityTest]
        public IEnumerator BothBuyTheLastOneAndOnlyTheHostPays([Values(true, false)] bool isHost)
        {
            yield return Open(isHost);
            yield return GoToTheCounter();
            int turn = book.Turn + 1;
            PressBuy();
            Assert.AreSame(book.Prop, Town.Ape.Carried);
            Assert.AreEqual(Purse - price, Coins - before);
            Assert.AreEqual(turn, book.Turn);
            if (isHost)
            {
                Assert.IsFalse(OtherBuys(turn), "sold twice");
                yield return new WaitForSeconds(ShownAfter);
                Assert.AreSame(book.Prop, Town.Ape.Carried);
                Assert.IsNull(partner.Carried);
                Assert.AreEqual(Purse - price, Coins - before);
                yield return Leave();
                yield break;
            }
            OtherTells(ItemEvent.Orangutan, turn, book.Prop.Home, true);
            Assert.IsNull(Town.Ape.Carried);
            items.Answer(book.Index, (byte)turn, false);
            Assert.AreEqual(Purse, Coins - before, "paid for nothing");
            StringAssert.Contains("keep your coins", Town.Menus.Shop.Status);
            Assert.AreEqual("Sold out", Control("shopConfirm").text);
            items.Answer(book.Index, (byte)turn, false);
            yield return new WaitForSeconds(ShownAfter);
            Assert.AreEqual(Purse, Coins - before, "paid back twice");
            Assert.AreSame(book.Prop, partner.Carried);
            yield return Leave();
        }

        /// <summary>The same with the guest a moment earlier.</summary>
        [UnityTest]
        public IEnumerator BothBuyTheLastOneAndOnlyTheGuestPays([Values(true, false)] bool isHost)
        {
            yield return Open(isHost);
            yield return GoToTheCounter();
            int turn = book.Turn + 1;
            if (isHost)
            {
                Assert.IsTrue(OtherBuys(turn));
                PressBuy();         // not shown in the hand of the guest yet
                Assert.IsNull(Town.Ape.Carried);
                Assert.AreEqual(Purse, Coins - before, "paid for nothing");
                StringAssert.Contains("keep your coins", Town.Menus.Shop.Status);
                yield return new WaitForSeconds(ShownAfter);
                Assert.AreSame(book.Prop, partner.Carried);
                Assert.IsNull(Town.Ape.Carried);
                Assert.AreEqual(Purse, Coins - before);
                yield return Leave();
                yield break;
            }
            PressBuy();
            items.Answer(book.Index, (byte)turn, true);
            items.Answer(book.Index, (byte)turn, false);
            yield return new WaitForSeconds(ShownAfter);
            Assert.AreSame(book.Prop, Town.Ape.Carried);
            Assert.AreEqual(Purse - price, Coins - before);
            yield return Leave();
        }

        [UnityTest]
        public IEnumerator TheAnswerMayComeBeforeTheThingIsTaken()
        {
            yield return Open(false);
            yield return GoToTheCounter();
            PressBuy();
            byte turn = book.Turn;
            items.Answer(book.Index, turn, false);
            Assert.IsNull(Town.Ape.Carried, "it keeps what it did not pay for");
            Assert.AreEqual(Purse, Coins - before);
            OtherTells(ItemEvent.Orangutan, turn, book.Prop.Home, true);
            yield return new WaitForSeconds(ShownAfter);
            Assert.AreSame(book.Prop, partner.Carried);
            Assert.AreEqual(Purse, Coins - before);
            yield return Leave();
        }

        /// <summary>Bought and put down by the host before the guest's purchase arrives, which has the higher number.</summary>
        [UnityTest]
        public IEnumerator WhatTheHostBoughtIsNotSoldAgainWhenItLiesOnTheFloor()
        {
            yield return Open(true);
            yield return GoToTheCounter();
            PressBuy();
            yield return Leave();
            Town.Ape.Forget(book.Prop);
            yield return null;
            Assert.AreEqual(ItemEvent.Nobody, book.Holder);
            Assert.IsFalse(OtherBuys(book.Turn + 1));
            Assert.IsTrue(book.IsMine);
            Assert.AreEqual(Purse - price, Coins - before);
        }

        [UnityTest]
        public IEnumerator SoldAgainBeforeTheAnswerItBringsNothing()
        {
            yield return Open(false);
            yield return GoToTheCounter();
            PressBuy();
            byte turn = book.Turn;
            Town.Menus.Shop.Turn();
            StringAssert.StartsWith("Sell for ", Control("shopConfirm").text);
            Click("shopConfirm");
            Assert.IsNull(Town.Ape.Carried);
            Assert.Greater(Coins - before, Purse - price);
            items.Answer(book.Index, turn, false);
            Assert.AreEqual(Purse, Coins - before);
            yield return Leave();
        }

        // ------------------------------------------------------------------ the connection drops before the answer
        public enum Meanwhile { InTheHand, OnTheFloor, TakenAway }

        [UnityTest]
        public IEnumerator WithoutAnAnswerTheGuestHasTheThingOrTheCoins([Values] Meanwhile state)
        {
            yield return Open(false);
            yield return GoToTheCounter();
            PressBuy();
            yield return Leave();
            byte turn = book.Turn;
            if (state == Meanwhile.OnTheFloor)
            {
                Town.Ape.Forget(book.Prop);
                yield return WaitFor(() => !book.IsActive);
                Assert.IsFalse(book.IsMine);
            }
            if (state == Meanwhile.TakenAway)
            {
                OtherTells(ItemEvent.Orangutan, turn, book.Prop.Home, true);
                yield return new WaitForSeconds(ShownAfter);
                Assert.AreSame(book.Prop, partner.Carried);
                Assert.AreEqual(Purse - price, Coins - before, "not answered yet");
            }
            items.OnNetworkDespawn();       // what a lost connection comes to
            Assert.AreEqual(state == Meanwhile.TakenAway ? Purse : Purse - price, Coins - before);
            Assert.IsFalse(book.Prop.IsForSale);
            Assert.AreEqual(state == Meanwhile.InTheHand, Town.Ape.Carried == book.Prop);
            items.Answer(book.Index, turn, false);
            Assert.AreEqual(state == Meanwhile.TakenAway ? Purse : Purse - price, Coins - before, "an answer after the end");
        }

        // ------------------------------------------------------------------ the message
        private static ItemEvent Sent(ItemEvent report)
        {
            using var writer = new FastBufferWriter(64, Allocator.Temp);
            writer.WriteNetworkSerializable(report);
            Assert.AreEqual(16, writer.Length);
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadNetworkSerializable(out ItemEvent received);
            Assert.AreEqual(report.IsHandled, received.IsHandled);
            Assert.AreEqual(report.IsBought, received.IsBought);
            Assert.AreEqual(report.Turn, received.Turn);
            Assert.AreEqual(report.Holder, received.Holder);
            return received;
        }

        [Test]
        public void WhetherItIsPaidForSurvivesTheWay([Values] bool isPaid, [Values] bool isBought)
        {
            ItemEvent received = Sent(new ItemEvent(3, 4, ItemEvent.Orangutan, Vector3.one, Quaternion.identity, 5, isPaid, isBought));
            Assert.AreEqual(isPaid, received.IsHandled);
            Assert.AreEqual(isBought, received.IsBought);
        }
    }
}
