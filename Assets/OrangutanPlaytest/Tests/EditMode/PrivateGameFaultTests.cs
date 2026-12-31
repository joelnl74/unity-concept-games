using System;
using NUnit.Framework;
using OrangutanSandbox.Coop;
using Unity.Netcode;
using Unity.Services.Core;
using Unity.Services.Multiplayer;

namespace Orangutan.Playtest.Tests
{
    public sealed class PrivateGameFaultTests
    {
        private static SessionException Session(SessionError error, string text = "", Exception cause = null) => new SessionException(text, error, cause);

        [TestCase(SessionError.SessionNotFound, "session not found", PrivateGameProblem.WrongCode)]
        [TestCase(SessionError.Unknown, "invalid join code", PrivateGameProblem.WrongCode)]
        [TestCase(SessionError.Unknown, "session is full", PrivateGameProblem.Full)]
        [TestCase(SessionError.RateLimitExceeded, "Rate limit has been exceeded", PrivateGameProblem.TooManyTries)]
        [TestCase(SessionError.Unknown, "", PrivateGameProblem.Unknown)]
        [TestCase(SessionError.NetworkSetupFailed, "Joining network failed.", PrivateGameProblem.Unknown)]
        public void WhatTheServiceAnswersIsUnderstood(SessionError error, string text, PrivateGameProblem problem)
        {
            Assert.AreEqual(problem, PrivateGameFault.Of(Session(error, text), false));
        }

        [Test]
        public void NoInternetIsNamed()
        {
            Assert.AreEqual(PrivateGameProblem.NoInternet, PrivateGameFault.Of(new RequestFailedException(CommonErrorCodes.TransportError, ""), false));
            Assert.AreEqual(PrivateGameProblem.NoInternet, PrivateGameFault.Of(new RequestFailedException(CommonErrorCodes.Timeout, ""), false));
            Assert.AreEqual(PrivateGameProblem.NoInternet, PrivateGameFault.Of(Session(SessionError.Unknown), true), "the computer itself says so");
        }

        [Test]
        public void TheLogNamesTheReasonButNeverTheTextOfTheService()
        {
            var error = Session(SessionError.SessionTypeAlreadyExists, "SECRET1", new RequestFailedException(CommonErrorCodes.Timeout, "SECRET2"));
            string name = PrivateGameFault.NameOf(error);
            StringAssert.Contains(nameof(SessionError.SessionTypeAlreadyExists), name);
            StringAssert.Contains(CommonErrorCodes.Timeout.ToString(), name);
            StringAssert.DoesNotContain("SECRET", name);
        }

        [Test]
        public void WhyTheHostRefusedComesThroughWhatTheServiceWrapsAroundIt()
        {
            var refused = Session(SessionError.NetworkSetupFailed, "Joining network failed.", new PrivateGameException(PrivateGameProblem.Full));
            Assert.AreEqual(PrivateGameProblem.Full, PrivateGameFault.Of(refused, false));
            Assert.AreEqual(PrivateGameProblem.Full, PrivateGameFault.Of(refused, true));
        }

        [Test]
        public void TheDoorIsShutForAReason()
        {
            const NetworkTransport.DisconnectEvents Shut = NetworkTransport.DisconnectEvents.ClosedByRemote;
            Assert.AreEqual(PrivateGameProblem.Full, SessionLink.WhyNot(CoopSession.FullMessage, Shut));
            Assert.AreEqual(PrivateGameProblem.OtherVersion, SessionLink.WhyNot(CoopSession.OtherVersionMessage, Shut));
            Assert.AreEqual(PrivateGameProblem.OtherVersion, SessionLink.WhyNot(null, Shut), "Netcode found other settings and says nothing");
            Assert.AreEqual(PrivateGameProblem.NoAnswer, SessionLink.WhyNot(null, NetworkTransport.DisconnectEvents.MaxConnectionAttempts));
        }

        [Test]
        public void EveryProblemHasItsOwnWords()
        {
            var texts = new System.Collections.Generic.HashSet<string>();
            foreach (PrivateGameProblem problem in Enum.GetValues(typeof(PrivateGameProblem)))
            {
                Assert.IsTrue(texts.Add(PrivateGameFault.TextOf(problem)), problem + " says the same as another one");
            }
            foreach (var problem in new[] { InviteProblem.Incomplete, InviteProblem.OtherEnvironment })
            {
                Assert.IsTrue(texts.Add(PrivateGameFault.TextOf(problem)), problem.ToString());
            }
            Assert.AreEqual(PrivateGameFault.TextOf(PrivateGameProblem.OtherVersion), PrivateGameFault.TextOf(InviteProblem.OtherBuild));
        }
    }
}
