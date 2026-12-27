using System;
using System.Collections.Generic;

namespace PocketKit.Save
{
    /// <summary>
    /// Saves that survive the app closing at any moment. A new save is written next to the old one and takes its place
    /// only when it is complete; the old one becomes the backup. A checksum tells a damaged save from a good one.
    /// </summary>
    /// <remarks>Not thread safe: use it from one thread.</remarks>
    public sealed class SaveStore : ISaveStore
    {
        private const string Current = ".save";
        private const string Backup = ".backup";
        private const string Incoming = ".new";
        private const string Lost = ".lost";

        private readonly ISaveFiles _files;
        private readonly int _version;
        private readonly Dictionary<int, Func<string, string>> _upgrades = new Dictionary<int, Func<string, string>>();
        private readonly Action<string> _warn;

        /// <param name="version">The format this build writes. Raise it when old saves need changing.</param>
        /// <param name="upgrades">
        /// How to turn a save of the given version into the next one. Needed for every version from 1 to the one before
        /// <paramref name="version"/>.
        /// </param>
        /// <param name="warn">Told about damaged saves and storage errors (e.g. Debug.LogWarning).</param>
        /// <exception cref="ArgumentException">An upgrade is missing.</exception>
        public SaveStore(ISaveFiles files, int version = 1, IReadOnlyDictionary<int, Func<string, string>> upgrades = null,
            Action<string> warn = null)
        {
            _files = files ?? throw new ArgumentNullException(nameof(files));
            _version = version >= 1 ? version : throw new ArgumentOutOfRangeException(nameof(version), "Versions start at 1.");
            _warn = warn;

            // Found out at the start of the game, not when the first player with an old save comes along.
            for (var from = 1; from < version; from++)
            {
                if (upgrades == null || !upgrades.TryGetValue(from, out var upgrade) || upgrade == null)
                    throw new ArgumentException($"There is no upgrade from version {from} to {from + 1}.", nameof(upgrades));

                _upgrades.Add(from, upgrade);
            }
        }

        public bool Write(string name, string text)
        {
            CheckName(name);

            if (text == null)
                throw new ArgumentNullException(nameof(text));

            try
            {
                var hasCurrent = IsWhole(name + Current) || FinishLastWrite(name);
                _files.Write(name + Incoming, SaveEnvelope.Pack(_version, text));

                // From here on the new save is complete; TryRead finds it even if the app closes between the lines.
                if (hasCurrent)
                {
                    _files.Delete(name + Backup);
                    _files.Move(name + Current, name + Backup);
                }
                else
                {
                    // Damaged: it must not push out a good backup.
                    _files.Delete(name + Current);
                }

                _files.Move(name + Incoming, name + Current);
                return true;
            }
            catch (Exception exception)
            {
                Warn(name, $"could not be written: {exception.Message}");
                return false;
            }
        }

        public bool TryRead(string name, out string text)
        {
            CheckName(name);

            // A complete incoming save without a good current one means the app closed while the two changed places.
            if (TryReadFile(name, Current, out text, out var unread) ||
                TryReadFile(name, Incoming, out text, out var unreadIncoming) ||
                TryReadFile(name, Backup, out text, out var unreadBackup))
                return true;

            // The game starts over and will save on top. A copy stays, so an update can still bring the player back.
            KeepLost(name, unread ?? unreadIncoming ?? unreadBackup);
            return false;
        }

        public void Delete(string name)
        {
            CheckName(name);

            // The backup before the save: stopped halfway, the player has the newest save and not an old one.
            foreach (var ending in new[] { Lost, Backup, Incoming, Current })
            {
                try
                {
                    _files.Delete(name + ending);
                }
                catch (Exception exception)
                {
                    Warn(name, $"could not be deleted: {exception.Message}");
                }
            }
        }

        // The app closed before the last save took its place. It is the newest one, so it goes there now.
        private bool FinishLastWrite(string name)
        {
            if (!IsWhole(name + Incoming))
                return false;

            _files.Delete(name + Current);
            _files.Move(name + Incoming, name + Current);
            return true;
        }

        private bool IsWhole(string file) =>
            _files.TryRead(file, out var bytes) && SaveEnvelope.TryUnpack(bytes, out _, out _);

        /// <param name="unread">What is in the file when it is there but of no use.</param>
        private bool TryReadFile(string name, string ending, out string text, out byte[] unread)
        {
            text = null;
            unread = null;

            try
            {
                if (!_files.TryRead(name + ending, out var bytes))
                    return false;

                unread = bytes;

                if (!SaveEnvelope.TryUnpack(bytes, out var version, out var saved))
                {
                    // Expected for an incoming save: the app closed while it was written.
                    if (ending != Incoming)
                        Warn(name, $"is damaged ({name}{ending}).");

                    return false;
                }

                if (version < 1 || version > _version)
                {
                    Warn(name, $"is of version {version}, this build knows up to {_version} ({name}{ending}).");
                    return false;
                }

                for (; version < _version; version++)
                    saved = _upgrades[version](saved) ?? throw new InvalidOperationException($"The upgrade from version {version} gave null.");

                text = saved;
                return true;
            }
            catch (Exception exception)
            {
                Warn(name, $"could not be read: {exception.Message} ({name}{ending})");
                return false;
            }
        }

        private void KeepLost(string name, byte[] bytes)
        {
            if (bytes == null)
                return;

            try
            {
                _files.Write(name + Lost, bytes);
            }
            catch (Exception exception)
            {
                Warn(name, $"could not be set aside: {exception.Message}");
            }
        }

        private void Warn(string name, string problem) => _warn?.Invoke($"[Save] '{name}' {problem}");

        // The name becomes a file name on every platform, so only what is safe on all of them.
        private static void CheckName(string name)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("A save needs a name.", nameof(name));

            foreach (var letter in name)
            {
                var isSafe = letter >= 'a' && letter <= 'z' || letter >= 'A' && letter <= 'Z' ||
                    letter >= '0' && letter <= '9' || letter == '_' || letter == '-';

                if (!isSafe)
                    throw new ArgumentException($"'{name}' is not a save name: use a-z, 0-9, _ and - only.", nameof(name));
            }
        }
    }
}
