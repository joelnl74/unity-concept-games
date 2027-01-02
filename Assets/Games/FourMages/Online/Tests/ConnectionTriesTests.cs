using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using Unity.Services.Lobbies;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace ConceptGames.FourMages.Online.Tests
{
    public sealed class ConnectionTriesTests
    {
        private const int Most = 3;

        private readonly List<int> announced = new List<int>();
        private int connects;

        [SetUp]
        public void Forget()
        {
            announced.Clear();
            connects = 0;
        }

        [Test]
        public void Run_ServiceAskedToSlowDown_ComesInAtTheSecondTry()
        {
            Exception busy = new LobbyServiceException(LobbyExceptionReason.RateLimited, "Too Many Requests");
            Run(busy, null);
            Assert.AreEqual(2, connects);
            CollectionAssert.AreEqual(new[] { 2 }, announced);
        }

        [Test]
        public void Run_HostDidNotAnswerInsideTheSession_ComesInAtTheSecondTry()
        {
            Run(InSession(OnlineFault.NoAnswer), null);
            Assert.AreEqual(2, connects);
        }

        [Test]
        public void Run_HostNeverAnswers_StopsAfterTheLastTry()
        {
            Exception silence = new OnlineException(OnlineFault.NoAnswer);
            Assert.AreSame(silence, Assert.Throws<OnlineException>(() => Run(silence, silence, silence, silence)));
            Assert.AreEqual(Most, connects);
            CollectionAssert.AreEqual(new[] { 2, 3 }, announced);
        }

        [TestCase(OnlineFault.Full)]
        [TestCase(OnlineFault.OtherVersion)]
        [TestCase(OnlineFault.WrongCode)]
        [TestCase(OnlineFault.NotSetUp)]
        [TestCase(OnlineFault.NoInternet)]
        public void Run_WaitingCannotHelp_RefusesAtOnce(OnlineFault fault)
        {
            Assert.Throws<SessionException>(() => Run(InSession(fault), null));
            Assert.AreEqual(1, connects);
            CollectionAssert.IsEmpty(announced);
        }

        [Test]
        public void Run_CodeOfNoParty_RefusesAtOnce()
        {
            Assert.Throws<SessionException>(() => Run(new SessionException("not found", SessionError.SessionNotFound, null), null));
            Assert.AreEqual(1, connects);
        }

        [Test]
        public void Run_PlayerWentAway_DoesNotGoOn()
        {
            Assert.Throws<OperationCanceledException>(() => Run(new OperationCanceledException(), null));
            Assert.AreEqual(1, connects);
        }

        [Test]
        public void ConnectingText_SecondTry_SaysThatItTriesAgain()
        {
            LobbyTexts texts = ScriptableObject.CreateInstance<LobbyTexts>();
            Assert.AreEqual(texts.Connecting, LobbyViewModelMapper.ConnectingText(1, Most, texts));
            StringAssert.Contains("2 of 3", LobbyViewModelMapper.ConnectingText(2, Most, texts));
            UnityEngine.Object.DestroyImmediate(texts);
        }

        /// <summary>The way the services pass on what went wrong while connecting to the host.</summary>
        private static Exception InSession(OnlineFault fault)
        {
            return new SessionException("Joining network failed.", SessionError.NetworkSetupFailed, new OnlineException(fault));
        }

        /// <param name="outcomes">How each try ends, in order. Null gets in.</param>
        private void Run(params Exception[] outcomes)
        {
            var tries = new ConnectionTries(Most, error => OnlineFaults.Of(error, false));
            tries.RunAsync(() => Ended(outcomes[connects++]), number =>
            {
                announced.Add(number);
                return Task.CompletedTask;
            }).GetAwaiter().GetResult();
        }

        private static Task Ended(Exception error) => error == null ? Task.CompletedTask : Task.FromException(error);
    }
}
