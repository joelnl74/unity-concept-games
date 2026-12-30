using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>Walks over what the Inspector shows of an object, and finds the C# field behind each line of it.</summary>
    internal static class SerializedFields
    {
        private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        /// <summary>Every visible value, lists and nested settings included. The same property object is reused, so do not keep it.</summary>
        public static IEnumerable<SerializedProperty> All(SerializedObject target)
        {
            SerializedProperty property = target.GetIterator();
            bool isEntered = true;
            while (property.NextVisible(isEntered))
            {
                isEntered = property.propertyType == SerializedPropertyType.Generic;
                if (property.propertyPath != "m_Script")
                {
                    yield return property;
                }
            }
        }

        /// <summary>The field, or for something in a list the field that holds the list. Null for values that Unity keeps itself.</summary>
        public static FieldInfo FieldOf(Type type, string propertyPath)
        {
            FieldInfo field = null;
            foreach (string part in propertyPath.Replace(".Array.data[", "[").Split('.'))
            {
                int bracket = part.IndexOf('[');
                field = Declaration(type, bracket < 0 ? part : part.Substring(0, bracket));
                if (field == null)
                {
                    return null;
                }
                type = bracket < 0 ? field.FieldType : ElementOf(field.FieldType);
            }
            return field;
        }

        /// <summary>
        /// A slot that points at something that is gone: a deleted object or asset. The Inspector shows "Missing" there, and
        /// not "None".
        /// </summary>
        public static bool IsBroken(SerializedProperty property)
        {
            return property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null && property.objectReferenceEntityIdValue != EntityId.None;
        }

        /// <summary>The name in the Inspector, with the way to it when it is inside something else: Grab > Sound, or Shore[2].</summary>
        public static string Label(string propertyPath)
        {
            string label = "";
            foreach (string part in propertyPath.Replace(".Array.data[", ".[").Split('.'))
            {
                bool isElement = part.StartsWith("[");
                label += isElement ? part : (label == "" ? "" : " > ") + ObjectNames.NicifyVariableName(part);
            }
            return label;
        }

        private static FieldInfo Declaration(Type type, string name)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                FieldInfo field = t.GetField(name, Declared);
                if (field != null)
                {
                    return field;
                }
            }
            return null;
        }

        private static Type ElementOf(Type list)
        {
            return list.IsArray ? list.GetElementType() : list.IsGenericType ? list.GetGenericArguments()[0] : list;
        }
    }
}
