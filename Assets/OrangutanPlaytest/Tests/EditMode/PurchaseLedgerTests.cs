using NUnit.Framework;
using OrangutanSandbox.Coop;

namespace Orangutan.Playtest.Tests
{
    /// <summary>What the guest paid and the host has not confirmed: coins come back exactly once, or not at all.</summary>
    public sealed class PurchaseLedgerTests
    {
        private const int Book = 7, Bread = 8, Price = 20;

        private PurchaseLedger open;

        [SetUp]
        public void Buy()
        {
            open = new PurchaseLedger();
            open.Add(Book, 5, Price);
        }

        [Test]
        public void WhatWasSoldStaysPaid()
        {
            Assert.AreEqual(0, open.Settle(Book, 5, true));
            Assert.AreEqual(0, open.Settle(Book, 5, false), "answered already");
            open.Lose(Book);
            Assert.AreEqual(0, open.Close());
        }

        [Test]
        public void WhatWasNotSoldIsPaidBackOnce()
        {
            open.Lose(Book);
            Assert.AreEqual(Price, open.Settle(Book, 5, false));
            Assert.AreEqual(0, open.Settle(Book, 5, false));
            Assert.AreEqual(0, open.Close());
        }

        [Test]
        public void OnlyTheAnswerToThisPurchaseCounts()
        {
            open.Add(Bread, 5, 10);
            open.Add(Book, 6, Price);
            Assert.AreEqual(0, open.Settle(Book, 4, false));
            Assert.AreEqual(10, open.Settle(Bread, 5, false));
            Assert.AreEqual(Price, open.Settle(Book, 6, false));
            Assert.AreEqual(1, open.Count);
        }

        [Test]
        public void WithoutAnAnswerOnlyWhatWasTakenAwayIsPaidBack()
        {
            open.Add(Bread, 5, 10);
            open.Lose(Bread);
            Assert.AreEqual(10, open.Close(), "the book is still in this town");
            Assert.AreEqual(0, open.Close());
            Assert.AreEqual(0, open.Settle(Book, 5, false), "an answer after the end");
        }

        [Test]
        public void WhatTheShopPaidForItAlreadyIsNotPaidTwice()
        {
            open.Sold(Book, 8);
            open.Sold(Bread, 4);
            Assert.AreEqual(Price - 8, open.Settle(Book, 5, false));

            open.Add(Book, 6, 5);
            open.Sold(Book, 8);
            Assert.AreEqual(0, open.Settle(Book, 6, false), "never less than nothing");
        }
    }
}
