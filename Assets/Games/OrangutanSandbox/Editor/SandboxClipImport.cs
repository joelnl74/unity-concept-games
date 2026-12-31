using System.IO;
using UnityEditor;
using UnityEngine;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>
    /// Clips for the orangutan from Blender (Art/OrangutanSandbox/osb_rig.py): one file per clip with nothing but the skeleton, named
    /// Orangutan@Name.fbx, and OrangutanRig.fbx with the skeleton at rest, whose avatar all of them share. The whole file is the clip, so
    /// another one of any length can take its place. What ConceptModelImport says about the static models does not apply here.
    /// </summary>
    public sealed class SandboxClipImport : AssetPostprocessor
    {
        public const string Folder = "Assets/Games/OrangutanSandbox/Art/Animation/", Rig = Folder + "OrangutanRig.fbx";
        /// <summary>Degrees that a bone may be off after keys were left out: 0.5 mm at the end of the long arms, and joints add up.</summary>
        private const float TurnError = 0.02f;
        /// <summary>The same for places and sizes, in percent.</summary>
        private const float OtherError = 0.02f;

        public override int GetPostprocessOrder() => 1200;     // after ConceptModelImport
        public override uint GetVersion() => 2;

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder))
            {
                return;
            }
            var model = (ModelImporter)assetImporter;
            model.isReadable = false;
            model.materialImportMode = ModelImporterMaterialImportMode.None;
            model.importVisibility = false;
            model.importConstraints = false;
            model.preserveHierarchy = true;         // the top of the skeleton carries the turn from z up to y up
            model.optimizeGameObjects = false;
            model.animationType = ModelImporterAnimationType.Generic;
            model.motionNodeName = "";              // it never moves the player
            if (assetPath == Rig)
            {
                model.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                model.importAnimation = false;
                return;
            }
            context.DependsOnArtifact(Rig);
            model.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            model.sourceAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(Rig);
            model.importAnimation = true;
            model.importAnimatedCustomProperties = false;
            model.resampleCurves = true;            // Blender writes Euler angles; as quaternions they have no poles
            model.animationCompression = ModelImporterAnimationCompression.Optimal;
            model.animationRotationError = TurnError;
            model.animationPositionError = OtherError;
            model.animationScaleError = OtherError;
        }

        /// <summary>A clip on a skeleton with other names or another order moves nothing, and nothing would say so.</summary>
        private void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(Folder) || assetPath == Rig)
            {
                return;
            }
            GameObject rig = AssetDatabase.LoadAssetAtPath<GameObject>(Rig);
            if (rig == null)
            {
                return;
            }
            foreach (Transform bone in rig.GetComponentsInChildren<Transform>(true))
            {
                string path = AnimationUtility.CalculateTransformPath(bone, rig.transform);
                if (path.Length > 0 && root.transform.Find(path) == null)
                {
                    context.LogImportError(assetPath + " has no bone " + path + ". It has to be on the skeleton of " + Rig + ".");
                    return;
                }
            }
        }

        private void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Folder) || assetPath == Rig)
            {
                return;
            }
            var model = (ModelImporter)assetImporter;
            string file = Path.GetFileNameWithoutExtension(assetPath);
            ModelImporterClipAnimation[] takes = model.defaultClipAnimations;
            if (takes.Length != 1)
            {
                context.LogImportWarning(file + " has " + takes.Length + " takes instead of one clip.");
                return;
            }
            ModelImporterClipAnimation[] before = model.clipAnimations;
            ModelImporterClipAnimation clip = takes[0];
            clip.name = file.Substring(file.IndexOf('@') + 1);
            clip.loopTime = before.Length == 1 && before[0].loopTime;       // the only thing that is set by hand
            clip.loopPose = false;
            model.clipAnimations = takes;
        }

        /// <summary>A quaternion and its negative are the same turn, but halfway between them is a wild one. Only seen above 60 frames a second.</summary>
        private void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (assetPath.StartsWith(Folder))
            {
                clip.EnsureQuaternionContinuity();
            }
        }
    }
}
