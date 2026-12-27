using System;
using System.Globalization;
using System.Text;

namespace PocketKit.Save
{
    /// <summary>
    /// A save as it is on the disk: one line with the version and a checksum, then the text as it was given.
    /// <c>pocketkit-save 3 1c291ca3</c>
    /// </summary>
    internal static class SaveEnvelope
    {
        private const string Mark = "pocketkit-save";

        // Longer than any real first line; a damaged file is not searched to its end.
        private const int MaxHeaderLength = 64;

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        public static byte[] Pack(int version, string text)
        {
            var body = Utf8.GetBytes(text);
            var header = Utf8.GetBytes(Header(version, body, 0));
            var bytes = new byte[header.Length + body.Length];
            Buffer.BlockCopy(header, 0, bytes, 0, header.Length);
            Buffer.BlockCopy(body, 0, bytes, header.Length, body.Length);
            return bytes;
        }

        /// <returns>False when the bytes are not a whole save: cut short, changed, or something else.</returns>
        public static bool TryUnpack(byte[] bytes, out int version, out string text)
        {
            version = 0;
            text = null;
            var end = Array.IndexOf(bytes, (byte)'\n', 0, Math.Min(bytes.Length, MaxHeaderLength));

            if (end < 0)
                return false;

            var header = Utf8.GetString(bytes, 0, end + 1);
            var parts = header.Split(' ');

            if (parts.Length != 3 || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out version))
                return false;

            // The checksum covers the version too, so the whole line has to be the one this text would get.
            if (header != Header(version, bytes, end + 1))
                return false;

            text = Utf8.GetString(bytes, end + 1, bytes.Length - end - 1);
            return true;
        }

        private static string Header(int version, byte[] bytes, int start)
        {
            var number = version.ToString(CultureInfo.InvariantCulture);
            var checksum = Crc32(Crc32(0u, Utf8.GetBytes(number), 0), bytes, start);
            return $"{Mark} {number} {checksum.ToString("x8", CultureInfo.InvariantCulture)}\n";
        }

        private static uint Crc32(uint seed, byte[] bytes, int start)
        {
            var crc = ~seed;

            for (var i = start; i < bytes.Length; i++)
            {
                crc ^= bytes[i];

                for (var bit = 0; bit < 8; bit++)
                    crc = (crc & 1u) != 0u ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }

            return ~crc;
        }
    }
}
