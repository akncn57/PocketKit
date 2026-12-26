using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using PocketKit.Json;
using NUnit.Framework;

namespace PocketKit.Tests
{
    public class JsonWriteTests
    {
        [Test]
        public void ToJson_Compact()
        {
            var value = JsonValue.NewObject()
                .Set("id", JsonValue.FromString("T1"))
                .Set("pos", JsonValue.NewArray().Add(JsonValue.FromNumber(0)).Add(JsonValue.FromNumber(8)))
                .Set("on", JsonValue.FromBool(true))
                .Set("none", JsonValue.Null);

            Assert.AreEqual("{\"id\":\"T1\",\"pos\":[0,8],\"on\":true,\"none\":null}", value.ToJson());
        }

        [Test]
        public void ToJson_Indented_KeepsPlainArraysOnOneLine()
        {
            var value = JsonValue.NewObject()
                .Set("pos", JsonValue.NewArray().Add(JsonValue.FromNumber(0)).Add(JsonValue.FromNumber(8)))
                .Set("list", JsonValue.NewArray()
                    .Add(JsonValue.NewObject().Set("a", JsonValue.FromNumber(1)))
                    .Add(JsonValue.NewObject()))
                .Set("empty", JsonValue.NewArray());

            const string expected =
                "{\n" +
                "  \"pos\": [0, 8],\n" +
                "  \"list\": [\n" +
                "    {\n" +
                "      \"a\": 1\n" +
                "    },\n" +
                "    {}\n" +
                "  ],\n" +
                "  \"empty\": []\n" +
                "}";

            Assert.AreEqual(expected, value.ToJson(indented: true));
        }

        [TestCase(0.0, "0")]
        [TestCase(3.0, "3")]
        [TestCase(-42.0, "-42")]
        [TestCase(0.8, "0.8")]
        [TestCase(2.5, "2.5")]
        [TestCase(-0.125, "-0.125")]
        public void ToJson_Numbers(double number, string expected)
        {
            Assert.AreEqual(expected, JsonValue.FromNumber(number).ToJson());
        }

        [Test]
        public void ToJson_Number_IgnoresDeviceCulture()
        {
            var previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
                Assert.AreEqual("0.8", JsonValue.FromNumber(0.8).ToJson());
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [TestCase(0.1)]
        [TestCase(1.0 / 3.0)]
        [TestCase(123456789.123456789)]
        [TestCase(1e20)]
        [TestCase(-5e-7)]
        [TestCase(double.MaxValue)]
        public void ToJson_Number_ReadsBackExactly(double number)
        {
            var text = JsonValue.FromNumber(number).ToJson();

            Assert.AreEqual(number, JsonValue.Parse(text).AsDouble);
        }

        [Test]
        public void ToJson_String_EscapesWhatJsonRequires()
        {
            var text = JsonValue.FromString("q\" b\\ n\n t\t c\u0001 ğ").ToJson();

            Assert.AreEqual("\"q\\\" b\\\\ n\\n t\\t c\\u0001 ğ\"", text);
        }

        [Test]
        public void RoundTrip_ParseThenWrite_GivesSameText()
        {
            const string json =
                "{\n" +
                "  \"id\": 42,\n" +
                "  \"speed\": 1.25,\n" +
                "  \"name\": \"Kırmızı \\\"hat\\\"\",\n" +
                "  \"outputs\": [\"S2\", \"ST_RED\"],\n" +
                "  \"nodes\": [\n" +
                "    {\n" +
                "      \"pos\": [-1, 0],\n" +
                "      \"flag\": false\n" +
                "    }\n" +
                "  ],\n" +
                "  \"extra\": null\n" +
                "}";

            Assert.AreEqual(json, JsonValue.Parse(json).ToJson(indented: true));
        }

        [Test]
        public void Set_ExistingKey_ReplacesInPlace()
        {
            var value = JsonValue.NewObject()
                .Set("a", JsonValue.FromNumber(1))
                .Set("b", JsonValue.FromNumber(2))
                .Set("a", JsonValue.FromNumber(3));

            Assert.AreEqual("{\"a\":3,\"b\":2}", value.ToJson());
        }

        [Test]
        public void SetAndAdd_Null_StoreJsonNull()
        {
            var value = JsonValue.NewObject()
                .Set("a", null)
                .Set("b", JsonValue.NewArray().Add(null))
                .Set("c", JsonValue.FromString(null));

            Assert.AreEqual("{\"a\":null,\"b\":[null],\"c\":null}", value.ToJson());
        }

        [Test]
        public void FromNumber_NaNOrInfinity_Throws()
        {
            Assert.Throws<ArgumentException>(() => JsonValue.FromNumber(double.NaN));
            Assert.Throws<ArgumentException>(() => JsonValue.FromNumber(double.PositiveInfinity));
        }

        [Test]
        public void AsInt_WholeNumber()
        {
            Assert.AreEqual(918273, JsonValue.Parse("918273").AsInt);
            Assert.AreEqual(100, JsonValue.Parse("1e2").AsInt);
        }

        [TestCase("0.5")]
        [TestCase("3000000000")]
        public void AsInt_NotAnIntNumber_Throws(string json)
        {
            Assert.Throws<InvalidOperationException>(() => _ = JsonValue.Parse(json).AsInt);
        }

        [Test]
        public void AsLong_LargeWholeNumber()
        {
            Assert.AreEqual(3000000000L, JsonValue.Parse("3000000000").AsLong);
        }

        [Test]
        public void Accessors_WrongKind_Throw()
        {
            var number = JsonValue.FromNumber(1);

            Assert.Throws<InvalidOperationException>(() => _ = number.AsString);
            Assert.Throws<InvalidOperationException>(() => _ = number.AsBool);
            Assert.Throws<InvalidOperationException>(() => _ = number.Items);
            Assert.Throws<InvalidOperationException>(() => number.TryGet("a", out _));
            Assert.Throws<InvalidOperationException>(() => number.Add(JsonValue.Null));
            Assert.Throws<InvalidOperationException>(() => JsonValue.Null.Set("a", JsonValue.Null));
        }

        [Test]
        public void Indexer_MissingKey_Throws()
        {
            var value = JsonValue.Parse("{\"a\": 1}");

            Assert.Throws<KeyNotFoundException>(() => _ = value["b"]);
            Assert.IsFalse(value.TryGet("b", out _));
            Assert.IsTrue(value.ContainsKey("a"));
        }
    }
}
