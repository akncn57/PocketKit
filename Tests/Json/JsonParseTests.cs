using System.Globalization;
using System.Threading;
using PocketKit.Json;
using NUnit.Framework;

namespace PocketKit.Tests
{
    public class JsonParseTests
    {
        [Test]
        public void Parse_Literals()
        {
            Assert.IsTrue(JsonValue.Parse("null").IsNull);
            Assert.IsTrue(JsonValue.Parse("true").AsBool);
            Assert.IsFalse(JsonValue.Parse("false").AsBool);
        }

        [TestCase("0", 0.0)]
        [TestCase("-7", -7.0)]
        [TestCase("0.8", 0.8)]
        [TestCase("-12.5", -12.5)]
        [TestCase("1e3", 1000.0)]
        [TestCase("2.5E-1", 0.25)]
        [TestCase("1E+2", 100.0)]
        public void Parse_Numbers(string json, double expected)
        {
            Assert.AreEqual(expected, JsonValue.Parse(json).AsDouble);
        }

        [Test]
        public void Parse_Number_IgnoresDeviceCulture()
        {
            var previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                // Turkish writes 0,8, so a culture-sensitive parse would misread "0.8".
                Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
                Assert.AreEqual(0.8, JsonValue.Parse("0.8").AsDouble);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Test]
        public void Parse_String_WithEscapes()
        {
            var value = JsonValue.Parse("\"a\\\"b\\\\c\\/d\\n\\t\\r\\b\\f\"");

            Assert.AreEqual("a\"b\\c/d\n\t\r\b\f", value.AsString);
        }

        [Test]
        public void Parse_String_WithUnicodeEscapes()
        {
            Assert.AreEqual("ğ", JsonValue.Parse("\"\\u011f\"").AsString);
            Assert.AreEqual("\U0001F682", JsonValue.Parse("\"\\uD83D\\uDE82\"").AsString); // surrogate pair
        }

        [Test]
        public void Parse_String_KeepsNonAsciiAsIs()
        {
            Assert.AreEqual("Kırmızı", JsonValue.Parse("\"Kırmızı\"").AsString);
        }

        [Test]
        public void Parse_ObjectAndArray_Nested()
        {
            var value = JsonValue.Parse(" { \"id\" : \"T1\", \"pos\": [0, 8], \"next\": { \"a\": null } } ");

            Assert.AreEqual(JsonKind.Object, value.Kind);
            Assert.AreEqual("T1", value["id"].AsString);
            Assert.AreEqual(2, value["pos"].Count);
            Assert.AreEqual(8, value["pos"][1].AsInt);
            Assert.IsTrue(value["next"]["a"].IsNull);
        }

        [Test]
        public void Parse_EmptyContainers()
        {
            Assert.AreEqual(0, JsonValue.Parse("[]").Count);
            Assert.AreEqual(0, JsonValue.Parse("{ }").Count);
        }

        [Test]
        public void Parse_Object_KeepsKeyOrder()
        {
            var value = JsonValue.Parse("{\"z\":1,\"a\":2,\"m\":3}");

            Assert.AreEqual("z", value.Members[0].Key);
            Assert.AreEqual("a", value.Members[1].Key);
            Assert.AreEqual("m", value.Members[2].Key);
        }

        [Test]
        public void Parse_SkipsByteOrderMark()
        {
            Assert.AreEqual(1, JsonValue.Parse("\uFEFF[1]").Count);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("[1, 2,]")]
        [TestCase("{\"a\": 1,}")]
        [TestCase("[1 2]")]
        [TestCase("{\"a\" 1}")]
        [TestCase("{a: 1}")]
        [TestCase("{'a': 1}")]
        [TestCase("\"unterminated")]
        [TestCase("\"bad \\x escape\"")]
        [TestCase("\"\\u12\"")]
        [TestCase("01")]
        [TestCase("-")]
        [TestCase("1.")]
        [TestCase(".5")]
        [TestCase("1e")]
        [TestCase("+1")]
        [TestCase("NaN")]
        [TestCase("tru")]
        [TestCase("nul")]
        [TestCase("[1] 2")]
        [TestCase("// comment\n1")]
        [TestCase("1e400")]
        public void Parse_InvalidJson_Throws(string json)
        {
            Assert.Throws<JsonException>(() => JsonValue.Parse(json));
        }

        [Test]
        public void Parse_RawControlCharacterInString_Throws()
        {
            Assert.Throws<JsonException>(() => JsonValue.Parse("\"a\nb\""));
        }

        [Test]
        public void Parse_DuplicateKey_Throws()
        {
            var exception = Assert.Throws<JsonException>(() => JsonValue.Parse("{\"a\": 1, \"a\": 2}"));

            StringAssert.Contains("Duplicate key \"a\"", exception.Message);
        }

        [Test]
        public void Parse_TooDeep_Throws()
        {
            var json = new string('[', JsonValue.MaxParseDepth + 1) + new string(']', JsonValue.MaxParseDepth + 1);

            Assert.Throws<JsonException>(() => JsonValue.Parse(json));
        }

        [Test]
        public void Parse_MaxDepth_IsAllowed()
        {
            var json = new string('[', JsonValue.MaxParseDepth) + new string(']', JsonValue.MaxParseDepth);

            Assert.DoesNotThrow(() => JsonValue.Parse(json));
        }

        [Test]
        public void Parse_Error_ReportsLineAndColumn()
        {
            var exception = Assert.Throws<JsonException>(() => JsonValue.Parse("{\n  \"a\": 1,\n  \"b\": x\n}"));

            Assert.AreEqual(3, exception.Line);
            Assert.AreEqual(8, exception.Column);
        }
    }
}
