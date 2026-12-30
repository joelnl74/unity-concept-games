using NUnit.Framework;

namespace Orangutan.Playtest.Tests
{
    public sealed class PlaytestInviteTests
    {
        private const string Build = "abcdef123456";
        private const string Room = "playtest";

        [Test]
        public void WhatCopyInviteWritesCanBeRead()
        {
            string text = PlaytestInvite.Format(Build, Room, "Ab3-_9");
            Assert.AreEqual(InviteProblem.None, PlaytestInvite.Read("  " + text + "\r\n", Build, Room, out string code));
            Assert.AreEqual("Ab3-_9", code);
        }

        [TestCase("K7M2QX")]
        [TestCase(" k7m 2qx\n")]
        [TestCase("K7M-2QX")]
        public void TheCodeAloneIsEnough(string text)
        {
            Assert.AreEqual(InviteProblem.None, PlaytestInvite.Read(text, Build, Room, out string code));
            Assert.AreEqual("K7M2QX", code);
        }

        [Test]
        public void ACodeIsShownInTwoHalvesAndReadBack()
        {
            Assert.AreEqual("K7M 2QX", PlaytestInvite.Show("K7M2QX"));
            Assert.AreEqual("LONGER99", PlaytestInvite.Show("LONGER99"));
        }

        [TestCase(null)]
        [TestCase("K7M2Q")]
        [TestCase("https://example.com/K7M2QX")]
        [TestCase("K7M2Q!")]
        [TestCase("")]
        [TestCase("Ab3")]
        [TestCase("abcdef123456:playtest")]
        [TestCase("abcdef123456:playtest:")]
        [TestCase("abcdef123456:playtest:two words")]
        [TestCase("abcdef123456:playtest:a:b")]
        [TestCase("abcdef123456:playtest:https://x")]
        public void HalfAnInviteIsRefused(string text)
        {
            Assert.AreEqual(InviteProblem.Incomplete, PlaytestInvite.Read(text, Build, Room, out string code));
            Assert.IsNull(code);
        }

        [Test]
        public void TooLongACodeIsRefused()
        {
            string text = PlaytestInvite.Format(Build, Room, new string('a', 65));
            Assert.AreEqual(InviteProblem.Incomplete, PlaytestInvite.Read(text, Build, Room, out _));
        }

        [Test]
        public void AnotherBuildIsNamedBeforeAnotherEnvironment()
        {
            Assert.AreEqual(InviteProblem.OtherBuild, PlaytestInvite.Read("local:other:abc", Build, Room, out _));
            Assert.AreEqual(InviteProblem.OtherEnvironment, PlaytestInvite.Read("ABCDEF123456:Playtest:abc", Build, Room, out string code));
            Assert.IsNull(code);
        }
    }
}
