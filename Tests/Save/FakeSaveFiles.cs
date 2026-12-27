using System;
using System.Collections.Generic;
using PocketKit.Save;

namespace PocketKit.Tests
{
    /// <summary>Files in memory. Can stop working at any step, the way an app that is closed does.</summary>
    internal sealed class FakeSaveFiles : ISaveFiles
    {
        public Dictionary<string, byte[]> Files { get; } = new Dictionary<string, byte[]>();

        /// <summary>Changes to the files that still work; negative: all.</summary>
        public int StepsLeft { get; set; } = -1;

        public bool TryRead(string file, out byte[] bytes) => Files.TryGetValue(file, out bytes);

        public void Write(string file, byte[] bytes)
        {
            if (StepsLeft == 0)
            {
                // Closed in the middle: half of the file is there.
                var half = new byte[bytes.Length / 2];
                Array.Copy(bytes, half, half.Length);
                Files[file] = half;
            }

            Step();
            Files[file] = bytes;
        }

        public void Move(string from, string to)
        {
            Step();

            if (Files.ContainsKey(to))
                throw new InvalidOperationException($"{to} is there already.");

            Files.Add(to, Files[from]);
            Files.Remove(from);
        }

        public void Delete(string file)
        {
            Step();
            Files.Remove(file);
        }

        private void Step()
        {
            if (StepsLeft == 0)
                throw new InvalidOperationException("closed");

            StepsLeft--;
        }
    }
}
