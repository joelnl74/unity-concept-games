using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Orangutan.Playtest.Tests
{
    public sealed class PlaytestCloudConfigTests
    {
        private const string Project = "3f2b8c1e-5a7d-4c11-9b0e-2d6a7f8e9c01";
        private PlaytestCloudConfig config;

        [SetUp]
        public void Create()
        {
            config = ScriptableObject.CreateInstance<PlaytestCloudConfig>();
        }

        [TearDown]
        public void Remove()
        {
            Object.DestroyImmediate(config);
        }

        [Test]
        public void ANewConfigKeepsRelayOff()
        {
            Assert.IsFalse(config.EnablePrivateRelay);
            StringAssert.Contains("off", config.BlockReason(Project));
        }

        [Test]
        public void RelayOffBlocksEvenAMatchingProject()
        {
            Fill(false, Project, "playtest");
            Assert.IsNotNull(config.BlockReason(Project));
        }

        [Test]
        public void TheExactProjectAndATestEnvironmentPass()
        {
            Fill(true, Project, "orangutan-playtest");
            Assert.IsNull(config.BlockReason(Project.ToUpperInvariant()));
            Assert.AreEqual("os_orangutan-playtest", config.TestProfile);
            Assert.LessOrEqual(config.TestProfile.Length, 30, "Unity Authentication refuses longer profile names");
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("not-a-guid")]
        [TestCase("00000000-0000-0000-0000-000000000000")]
        [TestCase("aaaaaaaa-5a7d-4c11-9b0e-2d6a7f8e9c01")]
        public void AnotherProjectIsBlocked(string linked)
        {
            Fill(true, Project, "playtest");
            StringAssert.Contains("mismatch", config.BlockReason(linked));
        }

        [Test]
        public void AnEmptyExpectedProjectNeverMatchesAnUnlinkedOne()
        {
            Fill(true, "", "playtest");
            Assert.IsNotNull(config.BlockReason(""));
        }

        [TestCase("")]
        [TestCase("production")]
        [TestCase("Production")]
        [TestCase("live")]
        [TestCase("release-2")]
        [TestCase("default")]
        [TestCase("play test")]
        [TestCase("qa:1")]
        [TestCase("playtest\n")]
        [TestCase("abcdefghijklmnopqrstuvwxyz12")]
        public void ProductionLikeOrOddNamesAreBlocked(string environment)
        {
            Fill(true, Project, environment);
            StringAssert.Contains("test environment", config.BlockReason(Project));
        }

        private void Fill(bool relay, string project, string environment)
        {
            var saved = new SerializedObject(config);
            saved.FindProperty("enablePrivateRelay").boolValue = relay;
            saved.FindProperty("expectedProjectId").stringValue = project;
            saved.FindProperty("environmentName").stringValue = environment;
            saved.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
