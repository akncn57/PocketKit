using System;
using System.Globalization;
using System.Text;

namespace PocketKit.Json
{
    /// <summary>
    /// Strict JSON parser (RFC 8259): no comments, no trailing commas, no single quotes, no NaN.
    /// Duplicate keys in one object are an error, since the second one would silently win otherwise.
    /// </summary>
    internal sealed class JsonParser
    {
        private const int MaxDepth = JsonValue.MaxParseDepth;
        private const char ByteOrderMark = '﻿';

        private readonly string _text;
        private readonly StringBuilder _builder = new StringBuilder();
        private int _position;

        private JsonParser(string text)
        {
            _text = text;
        }

        public static JsonValue Parse(string text)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));

            var parser = new JsonParser(text);
            if (text.Length > 0 && text[0] == ByteOrderMark)
                parser._position = 1;

            parser.SkipWhitespace();
            var value = parser.ParseValue(0);
            parser.SkipWhitespace();

            if (parser._position < text.Length)
                throw parser.Error("Unexpected text after the JSON value");

            return value;
        }

        private JsonValue ParseValue(int depth)
        {
            if (_position >= _text.Length)
                throw Error("Unexpected end of text, expected a value");

            var c = _text[_position];
            switch (c)
            {
                case '{': return ParseObject(depth + 1);
                case '[': return ParseArray(depth + 1);
                case '"': return JsonValue.FromString(ParseString());
                case 't': ExpectWord("true"); return JsonValue.FromBool(true);
                case 'f': ExpectWord("false"); return JsonValue.FromBool(false);
                case 'n': ExpectWord("null"); return JsonValue.Null;
                default:
                    if (c == '-' || IsDigit(c))
                        return ParseNumber();

                    throw Error($"Unexpected character '{Printable(c)}', expected a value");
            }
        }

        private JsonValue ParseObject(int depth)
        {
            CheckDepth(depth);
            _position++; // '{'

            var result = JsonValue.NewObject();
            SkipWhitespace();
            if (TryConsume('}'))
                return result;

            while (true)
            {
                SkipWhitespace();
                if (Peek() != '"')
                    throw Error("Expected a key in double quotes");

                var keyStart = _position;
                var key = ParseString();

                SkipWhitespace();
                if (!TryConsume(':'))
                    throw Error("Expected ':' after the key");

                SkipWhitespace();
                var value = ParseValue(depth);
                if (!result.TryAddMember(key, value))
                    throw ErrorAt(keyStart, $"Duplicate key \"{key}\"");

                SkipWhitespace();
                if (TryConsume(','))
                    continue;
                if (TryConsume('}'))
                    return result;

                throw Error("Expected ',' or '}' in the object");
            }
        }

        private JsonValue ParseArray(int depth)
        {
            CheckDepth(depth);
            _position++; // '['

            var result = JsonValue.NewArray();
            SkipWhitespace();
            if (TryConsume(']'))
                return result;

            while (true)
            {
                SkipWhitespace();
                result.Add(ParseValue(depth));

                SkipWhitespace();
                if (TryConsume(','))
                    continue;
                if (TryConsume(']'))
                    return result;

                throw Error("Expected ',' or ']' in the array");
            }
        }

        private string ParseString()
        {
            _position++; // opening quote
            var start = _position;

            // Fast path: no escapes, so the string is a plain slice of the text.
            while (_position < _text.Length)
            {
                var c = _text[_position];
                if (c == '"')
                {
                    var slice = _text.Substring(start, _position - start);
                    _position++;
                    return slice;
                }

                if (c == '\\')
                    break;
                if (c < ' ')
                    throw Error("Control characters must be escaped inside strings");

                _position++;
            }

            _builder.Clear();
            _builder.Append(_text, start, _position - start);

            while (_position < _text.Length)
            {
                var c = _text[_position];
                if (c == '"')
                {
                    _position++;
                    return _builder.ToString();
                }

                if (c < ' ')
                    throw Error("Control characters must be escaped inside strings");

                if (c != '\\')
                {
                    _builder.Append(c);
                    _position++;
                    continue;
                }

                _position++; // backslash
                if (_position >= _text.Length)
                    break;

                var escape = _text[_position];
                switch (escape)
                {
                    case '"': _builder.Append('"'); break;
                    case '\\': _builder.Append('\\'); break;
                    case '/': _builder.Append('/'); break;
                    case 'b': _builder.Append('\b'); break;
                    case 'f': _builder.Append('\f'); break;
                    case 'n': _builder.Append('\n'); break;
                    case 'r': _builder.Append('\r'); break;
                    case 't': _builder.Append('\t'); break;
                    case 'u':
                        _builder.Append(ParseUnicodeEscape());
                        continue; // ParseUnicodeEscape moved past the digits
                    default:
                        throw Error($"Unknown escape '\\{Printable(escape)}'");
                }

                _position++;
            }

            throw Error("Unterminated string");
        }

        /// <summary>Reads the four hex digits after "\u". Surrogate pairs arrive as two escapes and join by themselves.</summary>
        private char ParseUnicodeEscape()
        {
            _position++; // 'u'
            if (_position + 4 > _text.Length)
                throw Error("Expected four hex digits after \\u");

            var code = 0;
            for (var i = 0; i < 4; i++)
            {
                var digit = HexValue(_text[_position]);
                if (digit < 0)
                    throw Error("Expected four hex digits after \\u");

                code = code * 16 + digit;
                _position++;
            }

            return (char)code;
        }

        private JsonValue ParseNumber()
        {
            var start = _position;

            TryConsume('-');

            if (TryConsume('0'))
            {
                if (_position < _text.Length && IsDigit(_text[_position]))
                    throw Error("Numbers cannot have leading zeros");
            }
            else
            {
                ConsumeDigits("Expected a digit");
            }

            if (TryConsume('.'))
                ConsumeDigits("Expected a digit after the decimal point");

            if (TryConsume('e') || TryConsume('E'))
            {
                if (!TryConsume('+'))
                    TryConsume('-');

                ConsumeDigits("Expected a digit in the exponent");
            }

            var token = _text.Substring(start, _position - start);
            double value;
            try
            {
                // Invariant culture: "0.8" must read the same on a Turkish or German device.
                value = double.Parse(token, NumberStyles.Float, CultureInfo.InvariantCulture);
            }
            catch (OverflowException)
            {
                throw ErrorAt(start, "Number is out of range");
            }

            if (double.IsInfinity(value))
                throw ErrorAt(start, "Number is out of range");

            return JsonValue.FromNumber(value);
        }

        private void ConsumeDigits(string errorIfNone)
        {
            if (_position >= _text.Length || !IsDigit(_text[_position]))
                throw Error(errorIfNone);

            while (_position < _text.Length && IsDigit(_text[_position]))
                _position++;
        }

        private void ExpectWord(string word)
        {
            if (string.CompareOrdinal(_text, _position, word, 0, word.Length) != 0)
                throw Error($"Expected '{word}'");

            _position += word.Length;
        }

        private void SkipWhitespace()
        {
            while (_position < _text.Length)
            {
                var c = _text[_position];
                if (c != ' ' && c != '\t' && c != '\n' && c != '\r')
                    return;

                _position++;
            }
        }

        private bool TryConsume(char c)
        {
            if (_position < _text.Length && _text[_position] == c)
            {
                _position++;
                return true;
            }

            return false;
        }

        private char Peek() => _position < _text.Length ? _text[_position] : '\0';

        private void CheckDepth(int depth)
        {
            if (depth > MaxDepth)
                throw Error($"Nesting is deeper than {MaxDepth} levels");
        }

        private JsonException Error(string reason) => ErrorAt(_position, reason);

        private JsonException ErrorAt(int position, string reason)
        {
            var line = 1;
            var column = 1;
            var end = Math.Min(position, _text.Length);
            for (var i = 0; i < end; i++)
            {
                if (_text[i] == '\n')
                {
                    line++;
                    column = 1;
                }
                else
                {
                    column++;
                }
            }

            return new JsonException(reason, line, column);
        }

        private static bool IsDigit(char c) => c >= '0' && c <= '9';

        private static int HexValue(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return -1;
        }

        private static string Printable(char c) => c < ' ' ? $"\\u{(int)c:X4}" : c.ToString();
    }
}
