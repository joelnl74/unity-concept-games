using System;
using System.IO;
using UnityEngine;

namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// A command in a few bytes. Directions and places are rounded, so the host plays its own commands rounded as
    /// well: everybody has to work with exactly the same numbers. A new field of MageCommand has to be added here;
    /// a test fails until it is.
    /// </summary>
    public static class CommandCodec
    {
        private const float MoveSteps = 127f;
        /// <summary>Two centimetres fine, and far enough for a floor of a kilometre.</summary>
        private const float PlacesPerMetre = 64f;

        [Flags]
        private enum Parts : ushort
        {
            None = 0,
            CastForward = 1,
            CastAround = 2,
            Dodge = 4,
            PointOut = 8,
            Rune = 16,
            TeamUp = 32
        }

        public static void Write(BinaryWriter writer, in MageCommand command)
        {
            Parts parts = (command.CastForward ? Parts.CastForward : 0) | (command.CastAround ? Parts.CastAround : 0) |
                (command.Dodge ? Parts.Dodge : 0) | (command.PointOut ? Parts.PointOut : 0) |
                (command.Rune.HasValue ? Parts.Rune : 0) | (command.TeamUp ? Parts.TeamUp : 0);
            writer.Write((ushort)parts);
            writer.Write((sbyte)Mathf.RoundToInt(Mathf.Clamp(command.Move.x, -1f, 1f) * MoveSteps));
            writer.Write((sbyte)Mathf.RoundToInt(Mathf.Clamp(command.Move.y, -1f, 1f) * MoveSteps));
            writer.Write(ToShort(command.AimPoint.x));
            writer.Write(ToShort(command.AimPoint.y));
            if (command.Rune.HasValue)
            {
                writer.Write((byte)command.Rune.Value);
            }
        }

        public static MageCommand Read(BinaryReader reader)
        {
            var parts = (Parts)reader.ReadUInt16();
            return new MageCommand
            {
                CastForward = (parts & Parts.CastForward) != 0,
                CastAround = (parts & Parts.CastAround) != 0,
                Dodge = (parts & Parts.Dodge) != 0,
                PointOut = (parts & Parts.PointOut) != 0,
                TeamUp = (parts & Parts.TeamUp) != 0,
                Move = new Vector2(reader.ReadSByte() / MoveSteps, reader.ReadSByte() / MoveSteps),
                AimPoint = new Vector2(reader.ReadInt16() / PlacesPerMetre, reader.ReadInt16() / PlacesPerMetre),
                Rune = (parts & Parts.Rune) != 0 ? (Element)(reader.ReadByte() & 3) : (Element?)null
            };
        }

        /// <summary>True when something was pressed, which may never get lost. Walking and aiming follow anew every step.</summary>
        public static bool HasPress(in MageCommand command)
        {
            return command.CastForward || command.CastAround || command.Dodge || command.PointOut || command.TeamUp ||
                command.Rune.HasValue;
        }

        private static short ToShort(float metres)
        {
            return (short)Mathf.Clamp(Mathf.RoundToInt(metres * PlacesPerMetre), short.MinValue, short.MaxValue);
        }
    }
}
