using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>
    /// Missing scripts, missing prefabs, and slots that are empty or point at something that is gone. Slots of this game's own
    /// components have to be filled unless they carry [OptionalReference]; of Unity's components only what is needed to see
    /// or touch something. Nothing is ever changed here.
    /// </summary>
    public static class ReferenceChecks
    {
        private const string BrokenShader = "Hidden/InternalErrorShader";

        /// <summary>Goes through an object and everything below it, switched off or not.</summary>
        public static void Check(GameObject root, List<Finding> found, string asset = null)
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                CheckObject(item.gameObject, found, asset);
            }
        }

        private static void CheckObject(GameObject item, List<Finding> found, string asset)
        {
            Transform parent = item.transform.parent;
            if (PrefabUtility.IsPrefabAssetMissing(item) && (parent == null || !PrefabUtility.IsPrefabAssetMissing(parent.gameObject)))
            {
                found.Add(Finding.On(item, FindingSeverity.Error, "the prefab it was placed from is gone.", "bring the prefab and its .meta file back from version control, or delete this object and place another prefab.", asset));
            }
            int lost = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item);
            if (lost > 0)
            {
                found.Add(Finding.On(item, FindingSeverity.Error, lost + " component(s) lost their script.", "bring the script and its .meta file back, or remove the component in the Inspector.", asset));
            }
            foreach (Component component in item.GetComponents<Component>())
            {
                if (component == null)
                {
                    continue;       // counted above
                }
                using (SerializedObject values = new SerializedObject(component))
                {
                    foreach ((string field, string problem, string fix) in Slots(values, component.GetType()))
                    {
                        found.Add(Finding.On(component, FindingSeverity.Error, field, problem, fix, asset));
                    }
                    CheckPicture(component, values, found, asset);
                }
            }
        }

        /// <summary>The same for a config.</summary>
        public static void Check(ScriptableObject config, List<Finding> found, string asset = null)
        {
            using (SerializedObject values = new SerializedObject(config))
            {
                foreach ((string field, string problem, string fix) in Slots(values, config.GetType()))
                {
                    found.Add(Finding.On(config, config.GetType().Name, FindingSeverity.Error, field, problem, fix, asset));
                }
            }
        }

        /// <summary>Whether this is one of this game's own types. Unity's components may well have empty slots.</summary>
        public static bool IsOwn(Type type)
        {
            return type.Namespace == nameof(OrangutanSandbox);
        }

        private static IEnumerable<(string field, string problem, string fix)> Slots(SerializedObject values, Type type)
        {
            bool isOwn = IsOwn(type);
            foreach (SerializedProperty property in SerializedFields.All(values))
            {
                if (isOwn && property.isArray && property.propertyType == SerializedPropertyType.Generic && RepeatedIn(property) is string twice)
                {
                    yield return (SerializedFields.Label(property.propertyPath), "\"" + twice + "\" is in it more than once.", "give every entry an object of its own.");
                }
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue != null)
                {
                    continue;
                }
                string field = SerializedFields.Label(property.propertyPath);
                if (SerializedFields.IsBroken(property))
                {
                    yield return (field, "it points at something that no longer exists.", "assign it again, or bring the deleted object or asset back.");
                }
                else if (isOwn && !IsOptional(type, property.propertyPath))
                {
                    yield return (field, "it is empty.", "assign it in the Inspector. If it may really stay empty, mark the field [OptionalReference] and say why.");
                }
            }
        }

        /// <summary>Whether the field, or the list this is an entry of, is marked as one that may be empty.</summary>
        public static bool IsOptional(Type type, string propertyPath)
        {
            FieldInfo field = SerializedFields.FieldOf(type, propertyPath);
            return field != null && field.IsDefined(typeof(OptionalReferenceAttribute), true);
        }

        // Two hands or four wheels that are one and the same object would move as one.
        private static string RepeatedIn(SerializedProperty list)
        {
            HashSet<Object> seen = new HashSet<Object>();
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                if (entry.propertyType != SerializedPropertyType.ObjectReference)
                {
                    return null;
                }
                Object value = entry.objectReferenceValue;
                if (value != null && !seen.Add(value))
                {
                    return value.name;
                }
            }
            return null;
        }

        // ------------------------------------------------------------------ meshes and materials
        private static void CheckPicture(Component component, SerializedObject values, List<Finding> found, string asset)
        {
            if (component is MeshFilter || component is SkinnedMeshRenderer || component is MeshCollider)
            {
                SerializedProperty mesh = values.FindProperty("m_Mesh");
                // a broken one is already in the list of slots
                if (mesh.objectReferenceValue == null && !SerializedFields.IsBroken(mesh) && !IsFilledInCode(component))
                {
                    found.Add(Finding.On(component, FindingSeverity.Error, "Mesh", "there is no mesh, so there is nothing to see or touch.", "assign the mesh, or remove the component.", asset));
                }
            }
            // a VFX graph brings its own materials and its renderer has no list of them
            if (component is Renderer renderer && !(renderer is UnityEngine.VFX.VFXRenderer))
            {
                CheckMaterials(renderer, values.FindProperty("m_Materials"), found, asset);
            }
        }

        private static void CheckMaterials(Renderer renderer, SerializedProperty slots, List<Finding> found, string asset)
        {
            int needed = Mathf.Max(1, slots.arraySize);
            if (renderer is ParticleSystemRenderer particles)
            {
                // the second slot is for trails
                needed = particles.renderMode == ParticleSystemRenderMode.None ? 0 : renderer.GetComponent<ParticleSystem>().trails.enabled ? 2 : 1;
            }
            for (int i = 0; i < needed; i++)
            {
                string field = "Materials[" + i + "]";
                SerializedProperty slot = i < slots.arraySize ? slots.GetArrayElementAtIndex(i) : null;
                if (slot != null && SerializedFields.IsBroken(slot))
                {
                    continue;
                }
                Material material = slot == null ? null : slot.objectReferenceValue as Material;
                if (material == null)
                {
                    found.Add(Finding.On(renderer, FindingSeverity.Error, field, "there is no material, so it is drawn pink or not at all.", "assign a material.", asset));
                }
                else if (material.shader == null || material.shader.name == BrokenShader)
                {
                    found.Add(Finding.On(renderer, FindingSeverity.Error, field, "the shader of \"" + material.name + "\" is gone or does not compile.", "choose a shader that is in the project on that material.", asset));
                }
            }
        }

        /// <summary>One of this game's components above it has this very filter in a slot, as the target ring does: then it makes the mesh when the game starts.</summary>
        private static bool IsFilledInCode(Component component)
        {
            if (!(component is MeshFilter))
            {
                return false;
            }
            foreach (MonoBehaviour owner in component.GetComponentsInParent<MonoBehaviour>(true))
            {
                if (owner == null || !IsOwn(owner.GetType()))
                {
                    continue;
                }
                using (SerializedObject values = new SerializedObject(owner))
                {
                    foreach (SerializedProperty property in SerializedFields.All(values))
                    {
                        if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == component)
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }
    }
}
