using System;
using System.IO;

namespace Shredsquatch.Core
{
    /// <summary>
    /// A tape as bytes, for saving: a header, then how much each mark's step differs from the one before
    /// it, a byte for most of them. Two hours are some 15 KB. Whatever was not written by this (cut short,
    /// damaged, from a later version) is no tape.
    /// </summary>
    public static class GhostCodec
    {
        public const int Version = 1;

        // version, mode, marks, milliseconds, decimetres, checksum
        private const int Header = 1 + 1 + 4 + 8 + 4 + 4;
        private const int ChecksumAt = Header - 4;

        public static byte[] Encode(GhostTape tape)
        {
            using (var stream = new MemoryStream(Header + tape.Count + 64))
            {
                stream.WriteByte(Version);
                stream.WriteByte((byte)tape.Mode);
                Write(stream, (uint)tape.Count, 4);
                Write(stream, (ulong)Math.Round(tape.Seconds * 1000.0), 8);
                Write(stream, (ulong)Math.Round(tape.Metres * 10.0), 4);
                Write(stream, 0, 4);

                long step = 0;
                for (int i = 1; i < tape.Count; i++)
                {
                    long now = tape.Mark(i) - (long)tape.Mark(i - 1);
                    WriteSigned(stream, now - step);
                    step = now;
                }

                byte[] data = stream.ToArray();
                uint sum = Checksum(data);
                for (int i = 0; i < 4; i++) data[ChecksumAt + i] = (byte)(sum >> (8 * i));
                return data;
            }
        }

        /// <summary>False, with no tape, for anything Encode did not write.</summary>
        public static bool TryDecode(byte[] data, out GhostTape tape)
        {
            tape = null;
            if (data == null || data.Length < Header || data[0] != Version) return false;
            if (Read(data, ChecksumAt, 4) != Checksum(data)) return false;

            int count = (int)Read(data, 2, 4);
            long milliseconds = (long)Read(data, 6, 8);
            int decimetres = (int)Read(data, 14, 4);
            if (count < 1 || count > GhostRecorder.MaxMarks || count - 1 > data.Length - Header) return false;

            var marks = new int[count];
            int at = Header;
            long step = 0, mark = 0;
            for (int i = 1; i < count; i++)
            {
                if (!TryReadSigned(data, ref at, out long change)) return false;
                step += change;
                mark += step;
                if (mark < 0 || mark > int.MaxValue) return false;
                marks[i] = (int)mark;
            }
            if (at != data.Length || !GhostTape.IsSound(marks, count, milliseconds, decimetres)) return false;

            tape = new GhostTape((GameMode)data[1], marks, count, milliseconds, decimetres);
            return true;
        }

        private static void Write(Stream stream, ulong value, int bytes)
        {
            for (int i = 0; i < bytes; i++) stream.WriteByte((byte)(value >> (8 * i)));
        }

        private static ulong Read(byte[] data, int at, int bytes)
        {
            ulong value = 0;
            for (int i = 0; i < bytes; i++) value |= (ulong)data[at + i] << (8 * i);
            return value;
        }

        // Small numbers of either sign in few bytes: seven bits each, the sign in the lowest
        private static void WriteSigned(Stream stream, long value)
        {
            ulong rest = (ulong)((value << 1) ^ (value >> 63));
            while (rest >= 0x80)
            {
                stream.WriteByte((byte)(rest | 0x80));
                rest >>= 7;
            }
            stream.WriteByte((byte)rest);
        }

        private static bool TryReadSigned(byte[] data, ref int at, out long value)
        {
            ulong bits = 0;
            for (int shift = 0; shift < 42; shift += 7)
            {
                if (at >= data.Length) break;
                byte b = data[at++];
                bits |= (ulong)(b & 0x7F) << shift;
                if ((b & 0x80) == 0)
                {
                    value = (long)(bits >> 1) ^ -(long)(bits & 1);
                    return true;
                }
            }
            value = 0;
            return false;
        }

        // FNV-1a over everything but the checksum itself
        private static uint Checksum(byte[] data)
        {
            uint sum = 2166136261;
            for (int i = 0; i < data.Length; i++)
            {
                if (i >= ChecksumAt && i < Header) continue;
                sum = unchecked((sum ^ data[i]) * 16777619);
            }
            return sum;
        }
    }
}
