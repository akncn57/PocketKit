using System;
using System.IO;

namespace PocketKit.Save
{
    /// <summary>Saves as files in one folder. In a game that is a folder in Application.persistentDataPath.</summary>
    public sealed class FolderSaveFiles : ISaveFiles
    {
        private readonly string _folder;

        public FolderSaveFiles(string folder)
        {
            if (string.IsNullOrEmpty(folder))
                throw new ArgumentException("The saves need a folder.", nameof(folder));

            _folder = folder;
        }

        public bool TryRead(string file, out byte[] bytes)
        {
            var path = PathOf(file);
            bytes = File.Exists(path) ? File.ReadAllBytes(path) : null;
            return bytes != null;
        }

        public void Write(string file, byte[] bytes)
        {
            Directory.CreateDirectory(_folder);

            using (var stream = new FileStream(PathOf(file), FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);

                // Past the system's own cache too: a phone that loses power now still has the bytes.
                stream.Flush(true);
            }
        }

        public void Move(string from, string to) => File.Move(PathOf(from), PathOf(to));

        public void Delete(string file)
        {
            var path = PathOf(file);

            if (File.Exists(path))
                File.Delete(path);
        }

        private string PathOf(string file) => Path.Combine(_folder, file);
    }
}
