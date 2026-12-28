using System;

namespace PocketKit.RedDots
{
    /// <summary>Dot separated paths: "shop" holds "shop.reward" but not "shops".</summary>
    public static class RedDotPath
    {
        public const char Separator = '.';

        /// <summary>True when <paramref name="path"/> is <paramref name="parent"/> or sits under it. "" holds everything.</summary>
        public static bool IsUnder(string path, string parent)
        {
            if (parent.Length == 0)
                return true;

            if (!path.StartsWith(parent, StringComparison.Ordinal))
                return false;

            return path.Length == parent.Length || path[parent.Length] == Separator;
        }

        /// <summary>Throws on a path that could not match anything as meant: empty, or with an empty part.</summary>
        public static string Check(string path)
        {
            if (string.IsNullOrEmpty(path))
                throw new ArgumentException("A red dot source needs a path.", nameof(path));

            if (path[0] == Separator || path[path.Length - 1] == Separator || path.Contains(".."))
                throw new ArgumentException($"'{path}' has an empty part.", nameof(path));

            return path;
        }
    }
}
