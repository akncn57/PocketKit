using System;

namespace PocketKit.Json
{
    /// <summary>Thrown when a text is not valid JSON. Line and column are 1-based.</summary>
    public sealed class JsonException : Exception
    {
        public JsonException(string reason, int line, int column)
            : base($"{reason} (line {line}, column {column})")
        {
            Reason = reason;
            Line = line;
            Column = column;
        }

        /// <summary>The message without the position.</summary>
        public string Reason { get; }

        public int Line { get; }
        public int Column { get; }
    }
}
