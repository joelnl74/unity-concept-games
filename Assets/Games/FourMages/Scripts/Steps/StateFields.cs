using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Unity.Scripting.LifecycleManagement;

namespace ConceptGames.FourMages
{
    /// <summary>Which fields of a type belong to the state of a fight, and which objects both sides have already.</summary>
    internal static class StateFields
    {
        private const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        // Facts about types. They stay true from one Play Mode to the next.
        [NoAutoStaticsCleanup]
        private static readonly Dictionary<Type, FieldInfo[]> Known = new Dictionary<Type, FieldInfo[]>();

        /// <summary>Links to code and to assets are the same on every computer and are left alone.</summary>
        public static bool IsLeftAlone(Type type)
        {
            return typeof(Delegate).IsAssignableFrom(type) || typeof(UnityEngine.Object).IsAssignableFrom(type);
        }

        public static FieldInfo[] Of(Type type)
        {
            if (Known.TryGetValue(type, out FieldInfo[] known))
            {
                return known;
            }
            var fields = new List<FieldInfo>();
            for (Type each = type; each != null && each != typeof(object) && each != typeof(ValueType); each = each.BaseType)
            {
                foreach (FieldInfo field in each.GetFields(Own))
                {
                    if (!IsLeftAlone(field.FieldType))
                    {
                        fields.Add(field);
                    }
                }
            }
            // The order of reflection is not promised, and both sides have to agree
            fields.Sort((left, right) => string.CompareOrdinal(NameOf(left), NameOf(right)));
            return Known[type] = fields.ToArray();
        }

        /// <summary>Every object that can be reached from here, in an order that is the same on both sides.</summary>
        public static List<object> Reach(object from)
        {
            var found = new List<object>();
            Collect(from, found, new HashSet<object>(Same.Object));
            return found;
        }

        private static string NameOf(FieldInfo field) => field.DeclaringType.FullName + "." + field.Name;

        private static void Collect(object value, List<object> found, HashSet<object> seen)
        {
            if (value == null || value is string)
            {
                return;
            }
            Type type = value.GetType();
            if (type.IsPrimitive || type.IsEnum || IsLeftAlone(type) || (!type.IsValueType && !seen.Add(value)))
            {
                return;
            }
            if (!type.IsValueType)
            {
                found.Add(value);
            }
            if (value is Array array)
            {
                for (int i = 0; i < array.Length && !type.GetElementType().IsPrimitive; i++)
                {
                    Collect(array.GetValue(i), found, seen);
                }
                return;
            }
            foreach (FieldInfo field in Of(type))
            {
                Collect(field.GetValue(value), found, seen);
            }
        }

        /// <summary>Two objects are the same only when they are one object.</summary>
        internal sealed class Same : IEqualityComparer<object>
        {
            [NoAutoStaticsCleanup]
            public static readonly Same Object = new Same();

            bool IEqualityComparer<object>.Equals(object left, object right) => ReferenceEquals(left, right);

            int IEqualityComparer<object>.GetHashCode(object value) => RuntimeHelpers.GetHashCode(value);
        }
    }
}
