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
            AnimationClip[] clips = Clips();
            Assert.GreaterOrEqual(clips.Length, 5);
            foreach (AnimationClip clip in clips)
            {
                EditorCurveBinding[] curves = AnimationUtility.GetCurveBindings(clip);
                Assert.IsNotEmpty(curves, clip.name);
                Assert.IsEmpty(curves.Where(c => c.path.Length > 0 && rig.transform.Find(c.path) == null).Select(c => clip.name + ": " + c.path).Distinct());
                Assert.IsFalse(clip.legacy, clip.name);
                Assert.IsFalse(clip.hasRootCurves || clip.hasMotionCurves, clip.name + " moves the player");
            }
        }

        /// <summary>Between two pictures of the clip a bone is between the two turns, also when the game runs faster than the clip.</summary>
        [Test]
        public void NoBoneSwingsAwayBetweenTwoPictures()
        {
            GameObject body = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Games/OrangutanSandbox/Prefabs/Characters/OrangutanClipRig.prefab"));
            try
            {
                ClipRig rig = body.GetComponentInChildren<ClipRig>();
                rig.Prepare(Clips());
                var wrong = new List<string>();
                foreach (AnimationClip clip in Clips())
                {
                    float most = 0f, way = 0f;
                    string mostAt = "";
                    for (int frame = 0; frame < Mathf.RoundToInt(clip.length * clip.frameRate); frame++)
                    {
                        Quaternion[] before = Turns(rig, clip, frame), middle = Turns(rig, clip, frame + 0.5f), after = Turns(rig, clip, frame + 1f);
                        for (int i = 0; i < before.Length; i++)
                        {
                            float off = Quaternion.Angle(middle[i], Quaternion.Slerp(before[i], after[i], 0.5f));
                            way += Quaternion.Angle(before[i], after[i]);
                            if (off > most)
                            {
                                most = off;
                                mostAt = clip.name + ": " + "bone " + i + " after picture " + frame + ", " + off.ToString("0.0") + " degrees off, " + Quaternion.Angle(before[i], after[i]).ToString("0.0") + " between the two";
                            }
                        }
                    }
                    Debug.Log("[Clip] " + mostAt);
                    Assert.Greater(way, 90f, clip.name + " moves nothing");
                    if (most > 1f)
                    {
                        wrong.Add(mostAt);
                    }
                }
                Assert.IsEmpty(wrong, string.Join("\n", wrong));
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        private static Quaternion[] Turns(ClipRig rig, AnimationClip clip, float frame)
        {
            var pose = new ClipPose();
            rig.Sample(clip, frame / clip.frameRate, pose);
            return pose.Turns.ToArray();
        }

        private static AnimationClip[] Clips()
        {
            return AssetDatabase.FindAssets("t:AnimationClip", new[] { SandboxClipImport.Folder.TrimEnd('/') })
                .SelectMany(guid => AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid))).OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview")).Distinct().ToArray();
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
