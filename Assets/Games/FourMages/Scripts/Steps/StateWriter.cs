using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace ConceptGames.FourMages
{
    /// <summary>The writing half of <see cref="BattleState"/>. <see cref="StateReader"/> takes the same steps in the same order.</summary>
    internal sealed class StateWriter
    {
        public const int Nothing = -1;
        public const int New = -2;

        private readonly BinaryWriter writer;
        private readonly Dictionary<object, int> numbers = new Dictionary<object, int>(StateFields.Same.Object);

        public StateWriter(BinaryWriter writer, object shared)
        {
            this.writer = writer;
            foreach (object each in StateFields.Reach(shared))
            {
                numbers.Add(each, numbers.Count);
            }
        }

        public void Write(Type type, object value)
        {
            if (type.IsEnum)
            {
                writer.Write(Convert.ToInt32(value));
            }
            else if (type.IsPrimitive)
            {
                WritePrimitive(value);
            }
            else if (type.IsValueType)
            {
                WriteStruct(type, value);
            }
            else if (!StateFields.IsLeftAlone(type))
            {
                WriteObject(type, value);
            }
        }

        private void WritePrimitive(object value)
        {
            switch (value)
            {
                case bool flag:
                    writer.Write(flag);
                    break;
                case int number:
                    writer.Write(number);
                    break;
                case float number:
                    writer.Write(number);
                    break;
                case double number:
                    writer.Write(number);
                    break;
                case byte number:
                    writer.Write(number);
                    break;
                case char letter:
                    writer.Write((ushort)letter);
                    break;
                case long number:
                    writer.Write(number);
                    break;
                case uint number:
                    writer.Write(number);
                    break;
                case ulong number:
                    writer.Write(number);
                    break;
                default:
                    throw new NotSupportedException($"The state of a fight cannot hold a {value.GetType()}.");
            }
        }

        private void WriteStruct(Type type, object value)
        {
            if (Nullable.GetUnderlyingType(type) is Type inner)
            {
                writer.Write(value != null);
                if (value != null)
                {
                    Write(inner, value);
                }
                return;
            }
            WriteFields(type, value);
        }

        private void WriteObject(Type type, object value)
        {
            if (value is string text)
            {
                writer.Write(New);
                writer.Write(text);
                return;
            }
            if (value == null || numbers.TryGetValue(value, out int number))
            {
                writer.Write(value == null ? Nothing : numbers[value]);
                return;
            }
            if (value.GetType() != type || value is IDictionary)
            {
                throw new NotSupportedException($"The state of a fight cannot hold a {value.GetType()} as {type}.");
            }
            writer.Write(New);
            numbers.Add(value, numbers.Count);
            switch (value)
            {
                case Array array:
                    WriteArray(type.GetElementType(), array);
                    break;
                case IList list:
                    writer.Write(list.Count);
                    foreach (object each in list)
                    {
                        Write(type.GetGenericArguments()[0], each);
                    }
                    break;
                default:
                    WriteFields(type, value);
                    break;
            }
        }

        private void WriteArray(Type of, Array array)
        {
            writer.Write(array.Length);
            if (of.IsPrimitive)
            {
                var bytes = new byte[Buffer.ByteLength(array)];
                Buffer.BlockCopy(array, 0, bytes, 0, bytes.Length);
                writer.Write(bytes);
                return;
            }
            foreach (object each in array)
            {
                Write(of, each);
            }
        }

        private void WriteFields(Type type, object value)
        {
            foreach (FieldInfo field in StateFields.Of(type))
            {
                Write(field.FieldType, field.GetValue(value));
            }
        }
    }
}
