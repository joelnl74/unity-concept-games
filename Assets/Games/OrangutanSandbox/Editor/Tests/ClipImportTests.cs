using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.EditorTools.Tests
{
    /// <summary>Clips from Blender: imported as SandboxClipImport says, and a clip on another skeleton does not go in without a word.</summary>
    public sealed class ClipImportTests
    {
        private const string Wrong = SandboxClipImport.Folder + "Orangutan@Wrong.fbx";
        private readonly List<string> errors = new List<string>();

        [TearDown]
        public void Clean()
        {
            Application.logMessageReceived -= Listen;
            LogAssert.ignoreFailingMessages = false;
            AssetDatabase.DeleteAsset(Wrong);
        }

        private void Listen(string text, string stack, LogType type)
        {
            if (type == LogType.Error)
            {
                errors.Add(text);
            }
        }

        [Test]
        public void EveryClipMovesTheBonesOfTheRig()
        {
            var rig = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxClipImport.Rig);
            AnimationClip[] clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { SandboxClipImport.Folder.TrimEnd('/') })
                .SelectMany(guid => AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid))).OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview")).Distinct().ToArray();
            Assert.GreaterOrEqual(clips.Length, 3);
            foreach (AnimationClip clip in clips)
            {
                EditorCurveBinding[] curves = AnimationUtility.GetCurveBindings(clip);
                Assert.IsNotEmpty(curves, clip.name);
                Assert.IsEmpty(curves.Where(c => c.path.Length > 0 && rig.transform.Find(c.path) == null).Select(c => clip.name + ": " + c.path).Distinct());
                Assert.IsFalse(clip.legacy, clip.name);
                Assert.IsFalse(clip.hasRootCurves || clip.hasMotionCurves, clip.name + " moves the player");
            }
        }

        [Test]
        public void AClipOnAnotherSkeletonSaysSo()
        {
            LogAssert.ignoreFailingMessages = true;     // the importer has its own words for it too
            Application.logMessageReceived += Listen;
            Assert.IsTrue(AssetDatabase.CopyAsset(Other, Wrong));
            AssetDatabase.ImportAsset(Wrong, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            Assert.IsTrue(errors.Any(e => e.Contains("has no bone")), string.Join("\n", errors));
        }

        private const string Other = "Assets/Games/OrangutanSandbox/Art/Models/Props/BeerCan.fbx";
    }
}
