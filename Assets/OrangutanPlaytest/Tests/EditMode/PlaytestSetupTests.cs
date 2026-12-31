using System.IO;
using System.Linq;
using NUnit.Framework;
using Orangutan.Playtest.Editor;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.SceneManagement;
using Unity.Netcode;
using UnityEngine;

namespace Orangutan.Playtest.Tests
{
    // The saved assets a slip in the Inspector could break. Nothing here repairs them.
    public sealed class PlaytestSetupTests
    {
        private const string BootScene = "Assets/OrangutanPlaytest/OrangutanPlaytest.unity";
        private const string GameScene = "Assets/Games/OrangutanSandbox/OrangutanSandbox.unity";

        [Test]
        public void TheSharedBuildListStillStartsWithTheHub()
        {
            var scenes = EditorBuildSettings.globalScenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Assert.AreEqual("Assets/Hub/Hub.unity", scenes[0]);
            CollectionAssert.Contains(scenes, GameScene);
        }

        [Test]
        public void ThePlaytestProfileHasItsOwnTwoScenes()
        {
            string path = PlaytestBuild.ProfilePath(BuildTarget.StandaloneWindows64);
            var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(path);
            Assert.IsNotNull(profile, path);
            Assert.IsTrue(profile.overrideGlobalScenes, path);
            CollectionAssert.AreEqual(new[] { BootScene, GameScene }, profile.scenes.Where(s => s.enabled).Select(s => s.path));
        }

        // Windows keeps settings and unlocked things under these two names: with others every player would start again from nothing.
        [Test]
        public void SavedProgressIsFoundUnderTheSameNames()
        {
            string profile = File.ReadAllText(PlaytestBuild.ProfilePath(BuildTarget.StandaloneWindows64));
            StringAssert.Contains("companyName: DefaultCompany", profile);
            StringAssert.Contains("productName: Orangutan", profile);
        }

        [Test]
        public void TheGameHasAnIcon()
        {
            string icon = AssetDatabase.AssetPathToGUID("Assets/OrangutanPlaytest/UI/GameIcon.png");
            Assert.IsNotEmpty(icon);
            StringAssert.Contains(icon, File.ReadAllText(PlaytestBuild.ProfilePath(BuildTarget.StandaloneWindows64)));
        }

        [Test]
        public void TheRoomIsWiredInTheScene()
        {
            var scene = EditorSceneManager.OpenPreviewScene(BootScene);
            try
            {
                var roots = scene.GetRootGameObjects();
                var panel = roots.Select(r => r.GetComponentInChildren<PlaytestPanel>(true)).Single(p => p != null);
                Assert.IsTrue(panel.HasBindings, "PlaytestPanel has an empty field");
                Assert.IsTrue(!panel.RelayRequested || panel.CloudBlockReason == null, "Relay is on, but not for the project this one is linked to");
                Assert.AreEqual(GameScene, panel.GetComponent<SoloEntry>().OfflineScenePath);
                Assert.AreEqual(1, roots.Sum(r => r.GetComponentsInChildren<NetworkManager>(true).Length));
                Assert.AreEqual(1, roots.Sum(r => r.GetComponentsInChildren<Camera>(true).Length));
                Assert.AreEqual(1, roots.Sum(r => r.GetComponentsInChildren<AudioListener>(true).Length));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void TheCloudRoutingMenuCheckPasses()
        {
            CheckCloudRouting.Check();
        }

        [Test]
        public void EverySavedCloudConfigIsSafeToBuild()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:PlaytestCloudConfig"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var config = AssetDatabase.LoadAssetAtPath<PlaytestCloudConfig>(path);
                if (config.EnablePrivateRelay)
                {
                    Assert.IsNull(config.BlockReason(CloudProjectSettings.projectId), path);
                }
            }
        }
    }
}
