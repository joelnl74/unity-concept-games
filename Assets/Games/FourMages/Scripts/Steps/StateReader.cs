using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;

namespace ConceptGames.FourMages
{
    /// <summary>The reading half of <see cref="BattleState"/>. Uses the objects that are there, and makes one only where there is none.</summary>
    internal sealed class StateReader
    {
        private readonly BinaryReader reader;
        private readonly List<object> objects;
        private readonly HashSet<object> used = new HashSet<object>(StateFields.Same.Object);

        public StateReader(BinaryReader reader, object shared)
        {
            this.reader = reader;
            objects = StateFields.Reach(shared);
            used.UnionWith(objects);
        }

        /// <param name="current">What is in this place now.</param>
        /// <returns>What has to be in this place.</returns>
        public object Read(Type type, object current)
        {
            if (type.IsEnum)
            {
                return Enum.ToObject(type, reader.ReadInt32());
            }
            if (type.IsPrimitive)
            {
                return ReadPrimitive(type);
            }
            if (type.IsValueType)
            {
                return ReadStruct(type, current);
            }
            return StateFields.IsLeftAlone(type) ? current : ReadObject(type, current);
        }

        private object ReadPrimitive(Type type)
        {
            return Type.GetTypeCode(type) switch
            {
                TypeCode.Boolean => reader.ReadBoolean(),
                TypeCode.Int32 => reader.ReadInt32(),
                TypeCode.Single => reader.ReadSingle(),
                TypeCode.Double => reader.ReadDouble(),
                TypeCode.Byte => reader.ReadByte(),
                TypeCode.Char => (char)reader.ReadUInt16(),
                TypeCode.Int64 => reader.ReadInt64(),
                TypeCode.UInt32 => reader.ReadUInt32(),
                TypeCode.UInt64 => (object)reader.ReadUInt64(),
                _ => throw new NotSupportedException($"The state of a fight cannot hold a {type}.")
            };
        }

        private object ReadStruct(Type type, object current)
        {
            if (Nullable.GetUnderlyingType(type) is Type inner)
            {
                return reader.ReadBoolean() ? Read(inner, current) : null;
            }
            object filled = current ?? Activator.CreateInstance(type);
            ReadFields(type, filled);
            return filled;
        }

        private object ReadObject(Type type, object current)
        {
            int number = reader.ReadInt32();
            if (number == StateWriter.Nothing)
            {
                return null;
            }
            if (number != StateWriter.New)
            {
                return objects[number];
            }
            if (type == typeof(string))
            {
                return reader.ReadString();
            }
            if (type.IsArray)
            {
                return ReadArray(type.GetElementType(), current as Array);
            }
            bool isList = typeof(IList).IsAssignableFrom(type);
            object filled = current != null && !used.Contains(current) ? current
                : isList ? Activator.CreateInstance(type) : FormatterServices.GetUninitializedObject(type);
            Remember(filled);
            if (isList)
            {
                var list = (IList)filled;
                list.Clear();
                for (int left = reader.ReadInt32(); left > 0; left--)
                {
                    list.Add(Read(type.GetGenericArguments()[0], null));
                }
                return list;
            }
            ReadFields(type, filled);
            return filled;
        }

        private Array ReadArray(Type of, Array current)
        {
            int length = reader.ReadInt32();
            Array filled = current != null && current.Length == length && !used.Contains(current)
                ? current : Array.CreateInstance(of, length);
            Remember(filled);
            if (of.IsPrimitive)
            {
                int size = Buffer.ByteLength(filled);
                Buffer.BlockCopy(reader.ReadBytes(size), 0, filled, 0, size);
                return filled;
            }
            for (int i = 0; i < length; i++)
            {
                filled.SetValue(Read(of, filled.GetValue(i)), i);
            }
            return filled;
        }

        private void Remember(object filled)
        {
            objects.Add(filled);
            used.Add(filled);
        }

        private void ReadFields(Type type, object filled)
        {
            foreach (FieldInfo field in StateFields.Of(type))
            {
                field.SetValue(filled, Read(field.FieldType, field.GetValue(filled)));
            }
        }
    }
}
