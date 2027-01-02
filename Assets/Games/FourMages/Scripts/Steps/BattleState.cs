using System;
using System.IO;
using System.IO.Compression;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Writes a whole fight into bytes and puts it back into another fight with the same settings. It walks over
    /// the fields by itself, so a new field or a new kind of character comes along without work here.
    /// </summary>
    public static class BattleState
    {
        /// <param name="shared">What both computers have already and nobody changes. Only references to it are written.</param>
        public static byte[] Save(object shared, int stepCount, params object[] parts)
        {
            using var bytes = new MemoryStream();
            using (var packed = new DeflateStream(bytes, CompressionLevel.Fastest, true))
            using (var writer = new BinaryWriter(packed))
            {
                writer.Write(stepCount);
                var walk = new StateWriter(writer, shared);
                foreach (object part in parts)
                {
                    walk.Write(part.GetType(), part);
                }
            }
            return bytes.ToArray();
        }

        /// <summary>Changes the parts in place, so whoever holds one of them keeps the right one. Returns the step count.</summary>
        public static int Load(byte[] state, object shared, params object[] parts)
        {
            using var packed = new DeflateStream(new MemoryStream(state), CompressionMode.Decompress);
            using var whole = new MemoryStream();
            packed.CopyTo(whole);
            whole.Position = 0;
            using var reader = new BinaryReader(whole);
            int stepCount = reader.ReadInt32();
            var walk = new StateReader(reader, shared);
            foreach (object part in parts)
            {
                walk.Read(part.GetType(), part);
            }
            return stepCount;
        }
    }
}
