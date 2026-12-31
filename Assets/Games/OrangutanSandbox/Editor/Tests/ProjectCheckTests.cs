using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OrangutanSandbox.EditorTools.Tests
{
    /// <summary>
    /// "Check The Scene" on the real scene, prefabs and configs, and on mistakes made in copies of them. The mistakes only
    /// exist in memory: nothing here is ever saved.
    /// </summary>
    public class ProjectCheckTests
    {
        private const string CartPath = SandboxLevelTools.Root + "Prefabs/GolfCart.prefab";
        private const string TemporaryPrefab = "Assets/ProjectCheckTests_temporary.prefab";

        private readonly List<Object> copies = new List<Object>();

        [SetUp]
        public void EmptyScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [TearDown]
        public void CleanUp()
        {
            foreach (Object copy in copies)
            {
                Object.DestroyImmediate(copy);
            }
            copies.Clear();
            AssetDatabase.DeleteAsset(TemporaryPrefab);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);     // drops every change to the opened scene
        }

        // ------------------------------------------------------------------ the real thing
        [Test]
        public void TheSceneThePrefabsAndTheConfigsHaveNoErrors()
        {
            EditorSceneManager.OpenScene(ProjectCheck.ScenePath);
            List<Finding> found = ProjectCheck.CheckAll();
            foreach (Finding finding in found)
            {
                Debug.Log("[Check] " + finding);
            }
            AssertNoErrors(found);
        }

        [Test]
        public void EveryConfigHasAnAssetAndAllItsNumbersMakeSense()
        {
            List<Finding> found = new List<Finding>();
            ConfigChecks.CheckAll(found);
            Assert.IsEmpty(found, Text(found));
            Assert.Greater(ConfigChecks.Kinds().Count(), 8);
        }

        /// <summary>A renamed field would silently switch its rule off.</summary>
        [Test]
        public void EveryRuleStillHasItsFields()
        {
            List<string> gone = new List<string>();
            foreach ((Type type, string low, string high) in ValueChecks.Orders)
            {
                gone.AddRange(new[] { low, high }.Where(n => SerializedFields.FieldOf(type, n) == null).Select(n => type.Name + "." + n));
            }
            gone.AddRange(ValueChecks.Counts.Where(c => SerializedFields.FieldOf(c.type, c.list) == null).Select(c => c.type.Name + "." + c.list));
            Assert.IsEmpty(gone, "Update the lists at the top of ValueChecks.cs: " + string.Join(", ", gone));
        }

        /// <summary>
        /// A fresh project imports the models in any order. A model that takes its material from inside another model gets none
        /// when that one comes later, so remaps point to material files.
        /// </summary>
        [Test]
        public void NoModelTakesItsMaterialsFromAnotherModel()
        {
            List<string> wrong = new List<string>();
            int remaps = 0;
            foreach (string path in AssetDatabase.FindAssets("t:Model", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Distinct())
            {
                if (!(AssetImporter.GetAtPath(path) is ModelImporter model))
                {
                    continue;
                }
                foreach (KeyValuePair<AssetImporter.SourceAssetIdentifier, Object> remap in model.GetExternalObjectMap())
                {
                    remaps++;
                    string target = remap.Value == null ? "" : AssetDatabase.GetAssetPath(remap.Value);
                    if (target == "" || AssetImporter.GetAtPath(target) is ModelImporter)
                    {
                        wrong.Add(path + ": " + remap.Key.name + " -> " + (target == "" ? "nothing" : target));
                    }
                }
            }
            Assert.Greater(remaps, 0);
            Assert.IsEmpty(wrong, "Make a material file and remap to that:\n" + string.Join("\n", wrong));
        }

        [Test]
        public void LookingChangesNothing()
        {
            EditorSceneManager.OpenScene(ProjectCheck.ScenePath);
            string[] files = Directory.GetFiles("Assets", "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal).ToArray();
            Object[] assets = ProjectCheck.PrefabPaths().Select(p => (Object)AssetDatabase.LoadAssetAtPath<GameObject>(p)).Concat(ConfigChecks.Load()).ToArray();
            string[] dirtyBefore = Dirty(assets);
            string filesBefore = Hash(files), sceneBefore = SceneInMemory();
            int undoBefore = Undo.GetCurrentGroup();

            ProjectCheck.CheckAll();
            Assert.IsFalse(EditorSceneManager.GetActiveScene().isDirty, "The scene has unsaved changes now");
            Assert.AreEqual(sceneBefore, SceneInMemory(), "Something in the open scene changed");
            CollectionAssert.AreEqual(dirtyBefore, Dirty(assets), "A prefab or config has unsaved changes now");
            Assert.AreEqual(undoBefore, Undo.GetCurrentGroup());

            AssetDatabase.SaveAssets();     // whatever it might have touched would be written now
            CollectionAssert.AreEqual(files, Directory.GetFiles("Assets", "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal).ToArray(), "Files were made or removed");
            Assert.AreEqual(filesBefore, Hash(files), "A file changed");
        }

        // ------------------------------------------------------------------ mistakes, and putting them right again
        [Test]
        public void AnEmptySlotInTheSceneFailsUntilItIsFilledAgain()
        {
            EditorSceneManager.OpenScene(ProjectCheck.ScenePath);
            SandboxLevel level = Object.FindAnyObjectByType<SandboxLevel>();
            Object parking = Swap(level, "parking", null);
            Finding found = OnlyError(ProjectCheck.CheckOpenScenes());
            Assert.AreEqual(ProjectCheck.ScenePath, found.Asset);
            Assert.AreEqual("Game/World", found.ObjectPath);
            Assert.AreEqual("SandboxLevel", found.Component);
            Assert.AreEqual("Parking", found.Field);
            StringAssert.Contains("empty", found.Problem);
            StringAssert.Contains("Inspector", found.Fix);
            Assert.AreSame(level, found.Where);
            Swap(level, "parking", parking);
            AssertNoErrors(ProjectCheck.CheckOpenScenes());
        }

        [Test]
        public void AnEmptySlotInAPrefabFailsUntilItIsFilledAgain()
        {
            GameObject cart = PrefabUtility.LoadPrefabContents(CartPath);
            try
            {
                Object seat = Swap(cart.GetComponent<GolfCart>(), "seat", null);
                Finding found = OnlyError(OfPrefab(cart));
                Assert.AreEqual(CartPath, found.Asset);
                Assert.AreEqual("GolfCart", found.ObjectPath);
                Assert.AreEqual("GolfCart", found.Component);
                Assert.AreEqual("Seat", found.Field);
                Swap(cart.GetComponent<GolfCart>(), "seat", seat);
                AssertNoErrors(OfPrefab(cart));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(cart);
            }
        }

        [Test]
        public void TheSameWheelTwiceOrOneTooFewFails()
        {
            GameObject cart = PrefabUtility.LoadPrefabContents(CartPath);
            try
            {
                SerializedObject values = new SerializedObject(cart.GetComponent<GolfCart>());
                SerializedProperty wheels = values.FindProperty("wheels");
                Object last = wheels.GetArrayElementAtIndex(3).objectReferenceValue;
                wheels.GetArrayElementAtIndex(3).objectReferenceValue = wheels.GetArrayElementAtIndex(0).objectReferenceValue;
                values.ApplyModifiedPropertiesWithoutUndo();
                StringAssert.Contains("more than once", OnlyError(OfPrefab(cart)).Problem);
                wheels.arraySize = 3;
                values.ApplyModifiedPropertiesWithoutUndo();
                StringAssert.Contains("3 entries", OnlyError(OfPrefab(cart)).Problem);
                wheels.arraySize = 4;
                wheels.GetArrayElementAtIndex(3).objectReferenceValue = last;
                values.ApplyModifiedPropertiesWithoutUndo();
                AssertNoErrors(OfPrefab(cart));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(cart);
            }
        }

        [Test]
        public void ADuplicateHoldInTheSceneFailsUntilItGetsANameOfItsOwn()
        {
            EditorSceneManager.OpenScene(ProjectCheck.ScenePath);
            Grip hold = GameObject.Find("Game/World/Grips/lamp_0").GetComponent<Grip>();
            Grip copy = Object.Instantiate(hold, hold.transform.parent);
            copy.name = hold.name;
            List<Finding> errors = Errors(ProjectCheck.CheckOpenScenes());
            Assert.AreEqual(2, errors.Count, Text(errors));
            foreach (Grip one in new[] { hold, copy })
            {
                Finding found = errors.Single(e => e.Where == one);
                Assert.AreEqual(ProjectCheck.ScenePath, found.Asset);
                Assert.AreEqual("Game/World/Grips/lamp_0[" + one.transform.GetSiblingIndex() + "]", found.ObjectPath);
                Assert.AreEqual("Contact Id", found.Field);
            }
            copy.name = "lamp_0b";
            AssertNoErrors(ProjectCheck.CheckOpenScenes());
        }

        [Test]
        public void ADuplicatePlacementFailsUntilItGetsAnIdOfItsOwn()
        {
            EditorSceneManager.OpenScene(ProjectCheck.ScenePath);
            Transform block = GameObject.Find("Game/World/CafeBlock").transform;
            ContactSupport original = Support(new GameObject("Original"), block, "test_original"), copy = Support(new GameObject("Copy"), block, "test_original");
            Finding found = OnlyError(ProjectCheck.CheckOpenScenes());
            Assert.AreEqual("Game/World/CafeBlock/Original", found.ObjectPath);     // in the order of their paths, the second one is the copy
            Assert.AreEqual("Placement Id", found.Field);
            StringAssert.Contains("\"test_original\" is also used by Game/World/CafeBlock/Copy", found.Problem);
            SetId(copy, "");
            StringAssert.Contains("empty", OnlyError(ProjectCheck.CheckOpenScenes()).Problem);
            SetId(copy, "test_copy");
            AssertNoErrors(ProjectCheck.CheckOpenScenes());
            Assert.IsNotNull(original);
        }

        [Test]
        public void ScriptsPrefabsAndThingsThatAreGoneAreFound()
        {
            GameObject holder = new GameObject("Holder");
            Grip hold = Child("Hold", holder).AddComponent<Grip>();
            GameObject start = Child("Start", hold.gameObject), end = Child("End", hold.gameObject);
            end.transform.localPosition = Vector3.right * 3f;
            SerializedObject values = new SerializedObject(hold);
            values.FindProperty("spanMarkers").arraySize = 2;
            values.FindProperty("spanMarkers").GetArrayElementAtIndex(0).objectReferenceValue = start.transform;
            values.FindProperty("spanMarkers").GetArrayElementAtIndex(1).objectReferenceValue = end.transform;
            values.ApplyModifiedPropertiesWithoutUndo();
            AssertNoErrors(ProjectCheck.CheckOpenScenes());

            Object.DestroyImmediate(end);
            Finding broken = Errors(ProjectCheck.CheckOpenScenes()).Single(e => e.Field == "Span Markers[1]");
            StringAssert.Contains("no longer exists", broken.Problem);
            Assert.AreEqual("Holder/Hold", broken.ObjectPath);
            Object.DestroyImmediate(hold.gameObject);

            GameObject lost = Child("Lost", holder);
            SerializedObject script = new SerializedObject(lost.AddComponent<ContactSupport>());
            script.FindProperty("m_Script").objectReferenceValue = null;
            script.ApplyModifiedPropertiesWithoutUndo();
            Finding noScript = Errors(ProjectCheck.CheckOpenScenes()).Single(e => e.Problem.Contains("lost their script"));
            Assert.AreEqual("Holder/Lost", noScript.ObjectPath);
            Object.DestroyImmediate(lost);

            GameObject piece = new GameObject("Piece");
            Child("Part", piece);
            PrefabUtility.SaveAsPrefabAssetAndConnect(piece, TemporaryPrefab, InteractionMode.AutomatedAction);
            piece.transform.SetParent(holder.transform);
            AssertNoErrors(ProjectCheck.CheckOpenScenes());
            AssetDatabase.DeleteAsset(TemporaryPrefab);
            Finding noPrefab = OnlyError(ProjectCheck.CheckOpenScenes());
            StringAssert.Contains("prefab it was placed from is gone", noPrefab.Problem);
            Assert.AreEqual("Holder/Piece", noPrefab.ObjectPath.Split('[')[0].Split(' ')[0]);
        }

        [Test]
        public void MissingMeshesAndMaterialsAreFound()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            AssertNoErrors(ProjectCheck.CheckOpenScenes());
            Mesh mesh = cube.GetComponent<MeshFilter>().sharedMesh;
            cube.GetComponent<MeshFilter>().sharedMesh = null;
            Assert.AreEqual("MeshFilter", OnlyError(ProjectCheck.CheckOpenScenes()).Component);
            cube.GetComponent<MeshFilter>().sharedMesh = mesh;
            Material material = cube.GetComponent<MeshRenderer>().sharedMaterial;
            foreach (Material[] none in new[] { new Material[0], new Material[] { material, null } })
            {
                cube.GetComponent<MeshRenderer>().sharedMaterials = none;
                Finding found = OnlyError(ProjectCheck.CheckOpenScenes());
                Assert.AreEqual("MeshRenderer", found.Component);
                Assert.AreEqual("Materials[" + (none.Length == 0 ? 0 : 1) + "]", found.Field);
            }
            cube.GetComponent<MeshRenderer>().sharedMaterials = new[] { material };
            AssertNoErrors(ProjectCheck.CheckOpenScenes());
        }

        [TestCase("RunSpeed", float.NaN, "finite")]
        [TestCase("RunSpeed", float.PositiveInfinity, "finite")]
        [TestCase("Gravity", 0f, "at least 1")]
        [TestCase("MaxStretch", 0.9f, "0 to 0.4")]
        [TestCase("ReachSpeed", 30f, "more than Reach Speed Timed, 22")]
        [TestCase("ReachSpeedBackswing", 9.5f, "more than Reach Speed, 9")]
        public void ImpossibleNumbersInAConfigAreFound(string field, float value, string says)
        {
            OrangutanTuning copy = Copy<OrangutanTuning>("OrangutanTuning");
            AssertNoErrors(OfConfig(copy));
            SetNumber(copy, field, value);
            Finding found = OnlyError(OfConfig(copy));
            Assert.AreEqual(ConfigChecks.Folder + "/OrangutanTuning.asset", found.Asset);
            Assert.AreEqual("OrangutanTuning", found.Component);
            Assert.AreEqual(ObjectNames.NicifyVariableName(field), found.Field);
            StringAssert.Contains(says, found.Problem);
        }

        [Test]
        public void ARangeThatIsBackToFrontIsFound()
        {
            ChaseCameraConfig copy = Copy<ChaseCameraConfig>("ChaseCameraConfig");
            copy.SpeedWidenRange = new Vector2(12f, 4f);
            Finding found = OnlyError(OfConfig(copy));
            Assert.AreEqual("Speed Widen Range > X", found.Field);
        }

        [Test]
        public void ASoundThatDoesNotExistIsFound()
        {
            FeedbackConfig copy = Copy<FeedbackConfig>("FeedbackConfig");
            AssertNoErrors(OfConfig(copy));
            copy.Release.Sound = "relaese";
            Finding found = OnlyError(OfConfig(copy));
            Assert.AreEqual("Release > Sound", found.Field);
            StringAssert.Contains("\"relaese\"", found.Problem);
        }

        [Test]
        public void OnlyMarkedSlotsMayStayEmpty()
        {
            SlotFixture fixture = ScriptableObject.CreateInstance<SlotFixture>();
            copies.Add(fixture);
            List<Finding> found = new List<Finding>();
            ReferenceChecks.Check(fixture, found, "nowhere");
            Assert.AreEqual("Needed", OnlyError(found).Field);
        }

        [Test]
        public void OldUnitySystemsAreListed()
        {
            GameObject canvas = new GameObject("Old hud", typeof(Canvas));
            Child("Sign", canvas).AddComponent<TextMesh>();
            Child("Clip", canvas).AddComponent<Animation>();
            List<Finding> found = ProjectCheck.CheckOpenScenes().Where(f => f.Problem.Contains("old Unity system")).ToList();
            CollectionAssert.AreEquivalent(new[] { "Canvas", "TextMesh", "Animation" }, found.Select(f => f.Component), Text(found));
            Assert.IsTrue(found.All(f => f.Severity == OldSystemChecks.Severity));

            Material material = new Material(Shader.Find("Standard"));
            copies.Add(material);
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.GetComponent<MeshRenderer>().sharedMaterial = material;
            StringAssert.Contains("\"Standard\"", ProjectCheck.CheckOpenScenes().Single(f => f.Where == cube.GetComponent<MeshRenderer>()).Problem);
            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.IsFalse(ProjectCheck.CheckOpenScenes().Any(f => f.Where == cube.GetComponent<MeshRenderer>()));

            found.Clear();
            OldSystemChecks.CheckCode("using UnityEngine.UI;\n// Input.GetKey is mentioned here\nif (Input.GetKey(KeyCode.A))\nvoid OnGUI()\n", null, "Assets/Old.cs", found);
            CollectionAssert.AreEqual(new[] { "line 3", "line 1", "line 4" }, found.Select(f => f.Field), Text(found));
            found.Clear();
            OldSystemChecks.CheckCode("using UnityEngine.InputSystem;\nusing UnityEngine.UIElements;\nape.ExternalInput = true;\nMoveInput.normalized;\n", null, "Assets/New.cs", found);
            Assert.IsEmpty(found, Text(found));
        }

        // ------------------------------------------------------------------ helpers
        private static List<Finding> OfPrefab(GameObject root)
        {
            List<Finding> found = new List<Finding>();
            ProjectCheck.CheckPrefab(root, CartPath, new HashSet<Material>(), found);
            return found;
        }

        private static List<Finding> OfConfig(ScriptableObject copy)
        {
            List<Finding> found = new List<Finding>();
            ConfigChecks.Check(copy, AssetDatabase.LoadAssetAtPath<SoundLibrary>(ConfigChecks.Folder + "/SoundLibrary.asset"), found, ConfigChecks.Folder + "/" + copy.name + ".asset");
            return found;
        }

        private T Copy<T>(string name) where T : ScriptableObject
        {
            T copy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<T>(ConfigChecks.Folder + "/" + name + ".asset"));
            copy.name = name;
            copies.Add(copy);
            return copy;
        }

        private static void SetNumber(Object target, string field, float value)
        {
            SerializedObject values = new SerializedObject(target);
            values.FindProperty(field).floatValue = value;
            values.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Puts something else in a slot and gives back what was there.</summary>
        private static Object Swap(Component component, string field, Object value)
        {
            SerializedObject values = new SerializedObject(component);
            SerializedProperty slot = values.FindProperty(field);
            Object before = slot.objectReferenceValue;
            slot.objectReferenceValue = value;
            values.ApplyModifiedPropertiesWithoutUndo();
            return before;
        }

        private static GameObject Child(string name, GameObject parent)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            return child;
        }

        private static ContactSupport Support(GameObject item, Transform parent, string id)
        {
            item.transform.SetParent(parent, false);
            ContactSupport support = item.AddComponent<ContactSupport>();
            SetId(support, id);
            return support;
        }

        private static void SetId(ContactSupport support, string id)
        {
            SerializedObject values = new SerializedObject(support);
            values.FindProperty("placementId").stringValue = id;
            values.ApplyModifiedPropertiesWithoutUndo();
        }

        private static List<Finding> Errors(List<Finding> found)
        {
            return found.Where(f => f.Severity == FindingSeverity.Error).ToList();
        }

        private static Finding OnlyError(List<Finding> found)
        {
            List<Finding> errors = Errors(found);
            Assert.AreEqual(1, errors.Count, "Expected one error, but got:\n" + Text(errors));
            return errors[0];
        }

        private static void AssertNoErrors(List<Finding> found)
        {
            List<Finding> errors = Errors(found);
            Assert.IsEmpty(errors, Text(errors));
        }

        private static string Text(List<Finding> found)
        {
            return string.Join("\n", found);
        }

        private static string[] Dirty(Object[] assets)
        {
            return assets.SelectMany(a => a is GameObject root ? root.GetComponentsInChildren<Component>(true).Cast<Object>().Append(root) : new[] { a })
                .Where(o => o != null && EditorUtility.IsDirty(o)).Select(o => o.name + " " + o.GetType().Name).ToArray();
        }

        private static string SceneInMemory()
        {
            return Hash(string.Join("\n", Object.FindObjectsByType<Component>(FindObjectsInactive.Include).Select(c => EditorJsonUtility.ToJson(c)).OrderBy(json => json, System.StringComparer.Ordinal)));
        }

        private static string Hash(string[] files)
        {
            using (SHA256 sha = SHA256.Create())
            {
                return Hash(string.Join("\n", files.Select(f => f + BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(f))))));
            }
        }

        private static string Hash(string text)
        {
            using (SHA256 sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(text)));
            }
        }

        // The first screen borrows boats and wood from the model of the town. They turned pink when that model was made anew.
        [Test]
        public void EverySceneOfTheBuildHasAllItsParts()
        {
            string[] others = EditorBuildSettings.scenes.Where(s => s.enabled && s.path != ProjectCheck.ScenePath && s.path.Contains("Orangutan")).Select(s => s.path).ToArray();
            CollectionAssert.IsNotEmpty(others);
            List<Finding> found = new List<Finding>();
            List<string> slots = new List<string>();
            foreach (string path in others)
            {
                foreach (GameObject root in EditorSceneManager.OpenScene(path).GetRootGameObjects())
                {
                    ReferenceChecks.Check(root, found);
                    slots.AddRange(root.GetComponentsInChildren<MeshFilter>(true)
                        .Where(m => m.sharedMesh != null && m.TryGetComponent(out MeshRenderer seen) && seen.sharedMaterials.Length != m.sharedMesh.subMeshCount)
                        .Select(m => path + ": " + m.name + " has " + m.GetComponent<MeshRenderer>().sharedMaterials.Length + " materials for " + m.sharedMesh.subMeshCount + " parts"));
                }
            }
            AssertNoErrors(found);
            CollectionAssert.IsEmpty(slots);
        }
    }
}
