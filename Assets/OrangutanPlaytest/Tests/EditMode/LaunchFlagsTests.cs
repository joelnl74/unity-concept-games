using NUnit.Framework;

namespace Orangutan.Playtest.Tests
{
    public sealed class LaunchFlagsTests
    {
        [Test]
        public void NothingCountsWithoutLocal()
        {
            var flags = LaunchFlags.Read(new[] { "game", "-osPort", "7801", "-osHostA", "-osWave", "-osQuitAfter", "5", "-osShot", "a.png" });
            Assert.IsFalse(flags.LocalTools);
            Assert.IsNull(flags.Port);
            Assert.IsEmpty(flags.Steps);
            Assert.AreEqual(0f, flags.QuitAfterSeconds);
        }

        [Test]
        public void PortAndStepsAreRead()
        {
            var flags = LaunchFlags.Read(new[] { "game", "-osLocal", "-osPort", "7801", "-osJoinB", "-osWave", "-osSteps", "leave,quit", "-osQuitAfter", "2.5" });
            Assert.AreEqual(7801, flags.Port);
            Assert.IsNull(flags.PortProblem);
            CollectionAssert.AreEqual(new[] { "join", "paired", "wave", "leave", "quit" }, flags.Steps);
            Assert.AreEqual(2.5f, flags.QuitAfterSeconds);
        }

        [TestCase("home1", "home1")]
        [TestCase("../player", "")]
        [TestCase("a/b", "")]
        public void SavesAreOnlyFoundAgainByAPlainName(string given, string expected)
        {
            Assert.AreEqual(expected, LaunchFlags.Read(new[] { "game", "-osLocal", "-osSaves", given }).Saves);
        }

        [TestCase("80")]
        [TestCase("70000")]
        [TestCase("abc")]
        [TestCase("-5")]
        public void AWrongPortIsReported(string port)
        {
            var flags = LaunchFlags.Read(new[] { "game", "-osLocal", "-osPort", port });
            Assert.IsNull(flags.Port);
            StringAssert.Contains("-osPort", flags.PortProblem);
        }

        [Test]
        public void OnlyALocalRunIsSilent()
        {
            Assert.IsTrue(LaunchFlags.Read(new[] { "game", "-osLocal" }).IsSilent);
            Assert.IsFalse(LaunchFlags.Read(new[] { "game", "-osLocal", "-osSound" }).IsSilent);
            Assert.IsFalse(LaunchFlags.Read(new[] { "game" }).IsSilent, "somebody who just starts the game hears it");
        }

        [Test]
        public void TwoWindowsCanBeTwoPlayersOnline()
        {
            Assert.AreEqual("a", LaunchFlags.Read(new[] { "game", "-osLocal", "-osProfile", "a" }).Profile);
            Assert.AreEqual("", LaunchFlags.Read(new[] { "game", "-osProfile", "a" }).Profile, "only for the two-window test");
            Assert.AreEqual("", LaunchFlags.Read(new[] { "game", "-osLocal", "-osProfile", "somebody" }).Profile, "Unity allows 30 characters in all");
        }

        [Test]
        public void AMissingPortIsReported()
        {
            StringAssert.Contains("-osPort", LaunchFlags.Read(new[] { "game", "-osLocal", "-osPort" }).PortProblem);
        }
    }
}
