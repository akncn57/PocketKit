using System.Globalization;
using System.Text;

namespace PocketKit.Json
{
    /// <summary>
    /// Turns a <see cref="JsonValue"/> into text. The output depends only on the value, never on the device's culture,
    /// so the same data always gives the same file (clean diffs, stable hashes).
    /// </summary>
    internal static class JsonWriter
    {
        private const string Indent = "  ";

        /// <summary>Whole numbers below this are written without a fraction or exponent ("3", not "3E+00").</summary>
        private const double PlainIntegerLimit = 1e15;

        public static string Write(JsonValue value, bool indented)
        {
            var builder = new StringBuilder();
            WriteValue(builder, value, indented, 0);
            return builder.ToString();
        }

        private static void WriteValue(StringBuilder builder, JsonValue value, bool indented, int depth)
        {
            switch (value.Kind)
            {
                case JsonKind.Null:
                    builder.Append("null");
                    break;
                case JsonKind.Bool:
                    builder.Append(value.AsBool ? "true" : "false");
                    break;
                case JsonKind.Number:
                    WriteNumber(builder, value.AsDouble);
                    break;
                case JsonKind.String:
                    WriteString(builder, value.AsString);
                    break;
                case JsonKind.Array:
                    WriteArray(builder, value, indented, depth);
                    break;
                case JsonKind.Object:
                    WriteObject(builder, value, indented, depth);
                    break;
            }
        }

        private static void WriteArray(StringBuilder builder, JsonValue array, bool indented, int depth)
        {
            var items = array.Items;
            if (items.Count == 0)
            {
                builder.Append("[]");
                return;
            }

            // Short lists of plain values read better on one line: "pos": [0, 8].
            var multiline = indented && ContainsContainer(array);

            builder.Append('[');
            for (var i = 0; i < items.Count; i++)
            {
                if (i > 0)
                    builder.Append(indented && !multiline ? ", " : ",");

                if (multiline)
                    NewLine(builder, depth + 1);

                WriteValue(builder, items[i], indented, depth + 1);
            }

            if (multiline)
                NewLine(builder, depth);

            builder.Append(']');
        }

        private static void WriteObject(StringBuilder builder, JsonValue obj, bool indented, int depth)
        {
            var members = obj.Members;
            if (members.Count == 0)
            {
                builder.Append("{}");
                return;
            }

            builder.Append('{');
            for (var i = 0; i < members.Count; i++)
            {
                if (i > 0)
                    builder.Append(',');

                if (indented)
                    NewLine(builder, depth + 1);

                WriteString(builder, members[i].Key);
                builder.Append(indented ? ": " : ":");
                WriteValue(builder, members[i].Value, indented, depth + 1);
            }

            if (indented)
                NewLine(builder, depth);

            builder.Append('}');
        }

        private static void WriteNumber(StringBuilder builder, double number)
        {
            if (JsonValue.IsWhole(number) && number > -PlainIntegerLimit && number < PlainIntegerLimit)
            {
                builder.Append(((long)number).ToString(CultureInfo.InvariantCulture));
                return;
            }

            // "R" gives the shortest text that reads back as the same double. Older runtimes (Mono) get it wrong
            // for a few values, so check and fall back to "G17", which always reads back exactly.
            var text = number.ToString("R", CultureInfo.InvariantCulture);
            if (double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture) != number)
                text = number.ToString("G17", CultureInfo.InvariantCulture);

            builder.Append(text);
        }

        private static void WriteString(StringBuilder builder, string text)
        {
            builder.Append('"');
            foreach (var c in text)
            {
                switch (c)
                {
                    case '"': builder.Append("\\\""); break;
                    case '\\': builder.Append("\\\\"); break;
                    case '\b': builder.Append("\\b"); break;
                    case '\f': builder.Append("\\f"); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    default:
                        if (c < ' ')
                        {
                            builder.Append("\\u");
                            builder.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(c);
                        }

                        break;
                }
            }

            builder.Append('"');
        }

        private static bool ContainsContainer(JsonValue array)
        {
            foreach (var item in array.Items)
            {
                if (item.Kind == JsonKind.Array || item.Kind == JsonKind.Object)
                    return true;
            }

            return false;
        }

        private static void NewLine(StringBuilder builder, int depth)
        {
            builder.Append('\n');
            for (var i = 0; i < depth; i++)
                builder.Append(Indent);
        }
    }
}
