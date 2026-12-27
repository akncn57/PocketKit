namespace PocketKit.Save
{
    /// <summary>Keeps texts (usually JSON) on the device under a name, such as "player" or "settings".</summary>
    public interface ISaveStore
    {
        /// <summary>Saves the text. The save before it stays as the backup.</summary>
        /// <returns>
        /// False when the device refused, for example because its storage is full. The last good save is still there.
        /// </returns>
        bool Write(string name, string text);

        /// <summary>
        /// The last good save, brought up to the version of this build. When the newest one is damaged this is the
        /// backup.
        /// </summary>
        /// <returns>False when there is no save, or none that can be read.</returns>
        bool TryRead(string name, out string text);

        /// <summary>Removes the save together with its backup.</summary>
        void Delete(string name);
    }
}
