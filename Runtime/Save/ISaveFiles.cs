namespace PocketKit.Save
{
    /// <summary>Where the saves are kept. Every call may throw; <see cref="SaveStore"/> handles it.</summary>
    public interface ISaveFiles
    {
        /// <returns>False when there is no such file.</returns>
        bool TryRead(string file, out byte[] bytes);

        /// <summary>Writes the whole file, over an old one, and returns only when it is on the disk.</summary>
        void Write(string file, byte[] bytes);

        /// <summary>Renames in one step. There is no file called <paramref name="to"/> at this point.</summary>
        void Move(string from, string to);

        /// <summary>Does nothing when there is no such file.</summary>
        void Delete(string file);
    }
}
