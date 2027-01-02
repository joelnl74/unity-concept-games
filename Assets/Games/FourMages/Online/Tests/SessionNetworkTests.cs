using System.Threading.Tasks;
using NUnit.Framework;

namespace ConceptGames.FourMages.Online.Tests
{
    public sealed class SessionNetworkTests
    {
        private int starts;
        private int stops;
        private SessionNetwork network;

        [SetUp]
        public void Open()
        {
            starts = 0;
            stops = 0;
            network = new SessionNetwork((_, _) => Count(ref starts), () => Count(ref stops));
        }

        [Test]
        public void Start_ServicesStartAgainByThemselves_StaysAtOne()
        {
            Assert.IsTrue(network.StartAsync(null).IsCompletedSuccessfully);
            Assert.IsTrue(network.StartAsync(null).IsFaulted);
            Assert.AreEqual(1, starts);
        }

        [Test]
        public void Stop_LatestSession_Stops()
        {
            network.StartAsync(null);
            network.StopAsync();
            Assert.AreEqual(1, stops);
        }

        [Test]
        public void Replace_OldSession_LeavesTheNewConnectionAlone()
        {
            network.Replace();
            Assert.IsTrue(network.StartAsync(null).IsFaulted);
            Assert.IsTrue(network.StopAsync().IsCompletedSuccessfully);
            Assert.AreEqual(0, starts);
            Assert.AreEqual(0, stops);
        }

        [Test]
        public void StopStarter_SessionNotStartedYet_RefusesItsLateStart()
        {
            var starter = new SessionStarter(null, 1, 0);
            SessionNetwork late = starter.ForNewSession();

            Assert.IsTrue(starter.StopAsync().IsCompletedSuccessfully);

            Task start = late.StartAsync(null);
            Assert.IsInstanceOf<OnlineException>(start.Exception?.InnerException);
        }

        private static Task Count(ref int count)
        {
            count++;
            return Task.CompletedTask;
        }
    }
}
