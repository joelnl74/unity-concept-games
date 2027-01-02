using NUnit.Framework;

namespace ConceptGames.FourMages.Tests
{
    public sealed class PlayerSlotsTests
    {
        [Test]
        public void TryJoin_TwoIdsThatWantTheSameSlot_GetDifferentOnes()
        {
            var slots = new PlayerSlots();
            Assert.IsTrue(slots.TryJoin(1, out int first));
            Assert.IsTrue(slots.TryJoin(5, out int second));
            Assert.AreEqual(1, first);
            Assert.AreNotEqual(first, second);
        }

        [Test]
        public void TryJoin_SameIdAgain_KeepsItsSlot()
        {
            var slots = new PlayerSlots();
            slots.TryJoin(1, out _);
            slots.TryJoin(5, out int before);
            slots.Leave(1);
            slots.TryJoin(5, out int after);
            Assert.AreEqual(before, after);
        }

        [Test]
        public void TryJoin_FifthPlayer_IsRefused()
        {
            var slots = new PlayerSlots();
            for (ulong id = 0; id < 4; id++)
            {
                Assert.IsTrue(slots.TryJoin(id, out _));
            }
            Assert.IsFalse(slots.TryJoin(9, out _));
        }
    }
}
