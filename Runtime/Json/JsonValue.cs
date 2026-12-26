using System;
using System.Collections.Generic;

namespace PocketKit.Json
{
    /// <summary>
    /// One JSON value: null, bool, number, string, array or object. Objects keep their keys in insertion order,
    /// so reading a file and writing it back gives the same order.
    /// </summary>
    /// <remarks>
    /// Meant for loading and saving data (levels, settings), not for per-frame work: parsing allocates.
    /// Numbers are doubles; integers are exact up to 2^53.
    /// </remarks>
    public sealed class JsonValue
    {
        /// <summary>Deeper nesting is rejected by <see cref="Parse"/>, so a broken file cannot overflow the stack.</summary>
        public const int MaxParseDepth = 128;

        /// <summary>The JSON null. Shared; it cannot be changed.</summary>
        public static readonly JsonValue Null = new JsonValue(JsonKind.Null);

        private static readonly JsonValue True = new JsonValue(JsonKind.Bool) { _bool = true };
        private static readonly JsonValue False = new JsonValue(JsonKind.Bool) { _bool = false };

        private bool _bool;
        private double _number;
        private string _string;
        private List<JsonValue> _items;
        private List<KeyValuePair<string, JsonValue>> _members;
        private Dictionary<string, int> _memberIndex;

        private JsonValue(JsonKind kind)
        {
            Kind = kind;
        }

        public JsonKind Kind { get; }

        public bool IsNull => Kind == JsonKind.Null;

        // ---------------------------------------------------------------- creating

        public static JsonValue FromBool(bool value) => value ? True : False;

        /// <exception cref="ArgumentException">NaN or infinity; JSON has no way to write them.</exception>
        public static JsonValue FromNumber(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentException("JSON numbers cannot be NaN or infinity.", nameof(value));

            return new JsonValue(JsonKind.Number) { _number = value };
        }

        /// <summary>A null string gives <see cref="Null"/>.</summary>
        public static JsonValue FromString(string value) =>
            value == null ? Null : new JsonValue(JsonKind.String) { _string = value };

        public static JsonValue NewArray() =>
            new JsonValue(JsonKind.Array) { _items = new List<JsonValue>() };

        public static JsonValue NewObject() =>
            new JsonValue(JsonKind.Object)
            {
                _members = new List<KeyValuePair<string, JsonValue>>(),
                _memberIndex = new Dictionary<string, int>(StringComparer.Ordinal)
            };

        /// <summary>Parses a complete JSON text. A leading byte order mark is skipped.</summary>
        /// <exception cref="JsonException">The text is not valid JSON.</exception>
        public static JsonValue Parse(string json) => JsonParser.Parse(json);

        /// <summary>
        /// Writes this value as JSON. Indented output uses two spaces and "\n", and keeps arrays of plain values
        /// (numbers, strings, bools, nulls) on one line, e.g. <c>"pos": [0, 8]</c>.
        /// </summary>
        public string ToJson(bool indented = false) => JsonWriter.Write(this, indented);

        public override string ToString() => ToJson();

        // ---------------------------------------------------------------- reading

        /// <exception cref="InvalidOperationException">Not a bool.</exception>
        public bool AsBool
        {
            get
            {
                Expect(JsonKind.Bool);
                return _bool;
            }
        }

        /// <exception cref="InvalidOperationException">Not a number.</exception>
        public double AsDouble
        {
            get
            {
                Expect(JsonKind.Number);
                return _number;
            }
        }

        /// <exception cref="InvalidOperationException">Not a whole number that fits in an int.</exception>
        public int AsInt
        {
            get
            {
                Expect(JsonKind.Number);
                if (!IsWhole(_number) || _number < int.MinValue || _number > int.MaxValue)
                    throw new InvalidOperationException($"Expected a whole number that fits in an int but found {_number}.");

                return (int)_number;
            }
        }

        /// <exception cref="InvalidOperationException">Not a whole number that fits in a long.</exception>
        public long AsLong
        {
            get
            {
                Expect(JsonKind.Number);
                // (double)long.MaxValue rounds up to 2^63, which no longer fits, hence "<" on that side.
                if (!IsWhole(_number) || _number < long.MinValue || _number >= long.MaxValue)
                    throw new InvalidOperationException($"Expected a whole number that fits in a long but found {_number}.");

                return (long)_number;
            }
        }

        /// <exception cref="InvalidOperationException">Not a string.</exception>
        public string AsString
        {
            get
            {
                Expect(JsonKind.String);
                return _string;
            }
        }

        /// <summary>Number of items in an array or members in an object.</summary>
        /// <exception cref="InvalidOperationException">Neither an array nor an object.</exception>
        public int Count
        {
            get
            {
                if (Kind == JsonKind.Array)
                    return _items.Count;
                if (Kind == JsonKind.Object)
                    return _members.Count;

                throw new InvalidOperationException($"Expected an array or an object but found {Kind}.");
            }
        }

        /// <exception cref="InvalidOperationException">Not an array.</exception>
        public IReadOnlyList<JsonValue> Items
        {
            get
            {
                Expect(JsonKind.Array);
                return _items;
            }
        }

        /// <summary>The object's members in insertion order.</summary>
        /// <exception cref="InvalidOperationException">Not an object.</exception>
        public IReadOnlyList<KeyValuePair<string, JsonValue>> Members
        {
            get
            {
                Expect(JsonKind.Object);
                return _members;
            }
        }

        /// <exception cref="InvalidOperationException">Not an array.</exception>
        public JsonValue this[int index] => Items[index];

        /// <exception cref="InvalidOperationException">Not an object.</exception>
        /// <exception cref="KeyNotFoundException">No member with that key.</exception>
        public JsonValue this[string key]
        {
            get
            {
                if (TryGet(key, out var value))
                    return value;

                throw new KeyNotFoundException($"The object has no member \"{key}\".");
            }
        }

        /// <exception cref="InvalidOperationException">Not an object.</exception>
        public bool TryGet(string key, out JsonValue value)
        {
            Expect(JsonKind.Object);
            if (key != null && _memberIndex.TryGetValue(key, out var index))
            {
                value = _members[index].Value;
                return true;
            }

            value = null;
            return false;
        }

        /// <exception cref="InvalidOperationException">Not an object.</exception>
        public bool ContainsKey(string key) => TryGet(key, out _);

        // ---------------------------------------------------------------- changing

        /// <summary>Appends an item to an array. A null item is stored as <see cref="Null"/>.</summary>
        /// <returns>This array, so calls can be chained.</returns>
        /// <exception cref="InvalidOperationException">Not an array.</exception>
        public JsonValue Add(JsonValue item)
        {
            Expect(JsonKind.Array);
            _items.Add(item ?? Null);
            return this;
        }

        /// <summary>
        /// Sets a member of an object. A new key goes to the end; an existing key keeps its place.
        /// A null value is stored as <see cref="Null"/>.
        /// </summary>
        /// <returns>This object, so calls can be chained.</returns>
        /// <exception cref="InvalidOperationException">Not an object.</exception>
        public JsonValue Set(string key, JsonValue value)
        {
            Expect(JsonKind.Object);
            if (key == null)
                throw new ArgumentNullException(nameof(key));

            var member = new KeyValuePair<string, JsonValue>(key, value ?? Null);
            if (_memberIndex.TryGetValue(key, out var index))
            {
                _members[index] = member;
            }
            else
            {
                _memberIndex.Add(key, _members.Count);
                _members.Add(member);
            }

            return this;
        }

        /// <summary>Adds a member while parsing; a key that is already there is reported, not replaced.</summary>
        internal bool TryAddMember(string key, JsonValue value)
        {
            if (_memberIndex.ContainsKey(key))
                return false;

            _memberIndex.Add(key, _members.Count);
            _members.Add(new KeyValuePair<string, JsonValue>(key, value));
            return true;
        }

        // ---------------------------------------------------------------- helpers

        internal static bool IsWhole(double value) => Math.Floor(value) == value;

        private void Expect(JsonKind kind)
        {
            if (Kind != kind)
                throw new InvalidOperationException($"Expected {Article(kind)} but found {Article(Kind)}.");
        }

        private static string Article(JsonKind kind)
        {
            switch (kind)
            {
                case JsonKind.Null: return "null";
                case JsonKind.Array: return "an array";
                case JsonKind.Object: return "an object";
                default: return "a " + kind.ToString().ToLowerInvariant();
            }
        }
    }
}
