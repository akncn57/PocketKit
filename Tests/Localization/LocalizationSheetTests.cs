using System.Linq;
using PocketKit.Localization;
using PocketKit.Localization.Editor;
using NUnit.Framework;

namespace PocketKit.Tests
{
    public sealed class LocalizationSheetTests
    {
        private LocalizationSheet _sheet;

        [SetUp]
        public void SetUp()
        {
            _sheet = New();
            _sheet.AddKey("menu.play", "Main button", 8);
            _sheet.SetText("en", "menu.play", "PLAY");
            _sheet.SetText("tr", "menu.play", "OYNA");
        }

        [TestCase("menu.play_2", true)]
        [TestCase("menu.play.title", true)]
        [TestCase("menu", false)]
        [TestCase("Menu.play", false)]
        [TestCase("menu.", false)]
        [TestCase("menu play.a", false)]
        [TestCase("", false)]
        public void IsKey_WantsAGroupAndSmallLetters(string key, bool expected) =>
            Assert.That(LocalizationSheet.IsKey(key), Is.EqualTo(expected));

        [Test]
        public void ChangedSourceText_MakesTranslationsStale()
        {
            Assert.That(_sheet.IsStale("tr", "menu.play"), Is.False);

            _sheet.SetText("en", "menu.play", "START");
            Assert.That(_sheet.IsStale("tr", "menu.play"), Is.True);
            Assert.That(_sheet.IsStale("en", "menu.play"), Is.False);

            _sheet.MarkCurrent("tr", "menu.play");
            Assert.That(_sheet.IsStale("tr", "menu.play"), Is.False);
        }

        [Test]
        public void SourceTextPutBack_IsNotStale()
        {
            _sheet.SetText("en", "menu.play", "PLAY NOW");
            _sheet.SetText("en", "menu.play", "PLAY");

            Assert.That(_sheet.IsStale("tr", "menu.play"), Is.False);
        }

        [Test]
        public void RenameKey_TakesTheTextsAndTheNoteAlong()
        {
            Assert.That(_sheet.RenameKey("menu.play", "menu.start"), Is.True);

            Assert.That(_sheet.Has("menu.play"), Is.False);
            Assert.That(_sheet.Text("tr", "menu.start"), Is.EqualTo("OYNA"));
            Assert.That(_sheet.Info("menu.start").Max, Is.EqualTo(8));
            Assert.That(_sheet.IsStale("tr", "menu.start"), Is.False);
        }

        [Test]
        public void TheSourceLanguage_CannotBeRemoved()
        {
            Assert.That(_sheet.RemoveLanguage("en"), Is.False);
            Assert.That(_sheet.RemoveLanguage("tr"), Is.True);
        }

        [Test]
        public void Json_ComesBackTheSame()
        {
            _sheet.AddKey("menu.odd");
            _sheet.SetText("en", "menu.odd", "a \"b\" \\ c\nd\t <b>{0}</b>");
            _sheet.SetText("tr", "menu.odd", "ığüşöç 日本語");
            _sheet.SetText("en", "menu.play", "START");
            _sheet.Font = "abc";

            var copy = Copy(_sheet);

            Assert.That(copy.Text("en", "menu.odd"), Is.EqualTo(_sheet.Text("en", "menu.odd")));
            Assert.That(copy.Text("tr", "menu.odd"), Is.EqualTo("ığüşöç 日本語"));
            Assert.That(copy.IsStale("tr", "menu.play"), Is.True);
            Assert.That(copy.Info("menu.play").Note, Is.EqualTo("Main button"));
            Assert.That(copy.Info("menu.play").Max, Is.EqualTo(8));
            Assert.That(copy.Font, Is.EqualTo("abc"));
            Assert.That(LocalizationJson.WriteLanguage(copy, "tr"), Is.EqualTo(LocalizationJson.WriteLanguage(_sheet, "tr")));
        }

        [Test]
        public void TheGame_ReadsWhatTheEditorWrites()
        {
            var texts = TranslationFile.Parse(LocalizationJson.WriteLanguage(_sheet, "tr"), "tr").ToTexts();

            Assert.That(texts["menu.play"], Is.EqualTo("OYNA"));
        }

        [Test]
        public void ALineWrittenByHand_IsCurrent_AndBringsItsKey()
        {
            const string english = "{ \"entries\": [ { \"key\": \"menu.quit\", \"text\": \"QUIT\" } ] }";
            const string turkish = "{ \"entries\": [ { \"key\": \"menu.quit\", \"text\": \"ÇIK\" } ] }";
            var sheet = LocalizationJson.Read(New().Languages, null, code => code == "en" ? english : code == "tr" ? turkish : null);

            Assert.That(sheet.Keys, Is.EqualTo(new[] { "menu.quit" }));
            Assert.That(sheet.IsStale("tr", "menu.quit"), Is.False);
        }

        [Test]
        public void EmptyFiles_AreReadAsNothing() =>
            Assert.That(LocalizationJson.Read(New().Languages, LocalizationJson.WriteKeys(New()), code => LocalizationJson.WriteLanguage(New(), code)).Keys, Is.Empty);

        [Test]
        public void Csv_ComesBackTheSame()
        {
            _sheet.SetText("en", "menu.play", "a, \"b\"\nc; d");
            var copy = New();

            var result = LocalizationCsv.Read(copy, LocalizationCsv.Write(_sheet));

            Assert.That(result.Keys, Is.EqualTo(1));
            Assert.That(result.Skipped, Is.Empty);
            Assert.That(copy.Text("en", "menu.play"), Is.EqualTo("a, \"b\"\nc; d"));
            Assert.That(copy.Text("tr", "menu.play"), Is.EqualTo("OYNA"));
            Assert.That(copy.Info("menu.play").Max, Is.EqualTo(8));
        }

        [Test]
        public void Csv_FromExcel_WithSemicolons_LeavesEmptyCellsAlone()
        {
            var result = LocalizationCsv.Read(_sheet, "﻿key;en;tr;xx\r\nmenu.play;;BAŞLA;?\r\nBad Key;a;b;c\r\n");

            Assert.That(_sheet.Text("en", "menu.play"), Is.EqualTo("PLAY"));
            Assert.That(_sheet.Text("tr", "menu.play"), Is.EqualTo("BAŞLA"));
            Assert.That(result.Skipped, Is.EqualTo(new[] { "xx", "Bad Key" }));
        }

        [Test]
        public void Check_NamesTheWorstFault()
        {
            _sheet.AddKey("run.kills", max: 12);
            _sheet.SetText("en", "run.kills", "{0} {0:enemy|enemies}");
            var check = new LocalizationCheck(_sheet, letter => letter != 'ẞ');

            Assert.That(State(check, "ru", "Убей {0}"), Is.EqualTo(LocalizationState.Fine));
            Assert.That(State(check, "ru", string.Empty), Is.EqualTo(LocalizationState.Missing));
            Assert.That(State(check, "ru", "Убей"), Is.EqualTo(LocalizationState.Broken));
            Assert.That(State(check, "ru", "Убей {0} {1}"), Is.EqualTo(LocalizationState.Broken));
            Assert.That(State(check, "ru", "{0} {0"), Is.EqualTo(LocalizationState.Broken));
            Assert.That(State(check, "ru", "{0:враг|врагов}"), Is.EqualTo(LocalizationState.Broken), "Russian needs three forms");
            Assert.That(State(check, "ru", "{0:враг|врага|врагов}"), Is.EqualTo(LocalizationState.Fine));
            Assert.That(State(check, "ru", "{0} ẞ"), Is.EqualTo(LocalizationState.NoGlyph));
            Assert.That(State(check, "ru", "{0} абвгдежзийклмн"), Is.EqualTo(LocalizationState.TooLong));
        }

        [TestCase("ar", "{0:a|b|c|d|e|f}", LocalizationState.Fine)]
        [TestCase("ar", "{0:a|b}", LocalizationState.Broken)]
        [TestCase("sl", "{0:a|b|c|d}", LocalizationState.Fine)]
        [TestCase("ro", "{0:a|b|c}", LocalizationState.Fine)]
        public void Check_AsksForTheLanguagesOwnForms(string code, string text, LocalizationState expected)
        {
            var sheet = new LocalizationSheet(new[] { new LanguageInfo("en", "English"), new LanguageInfo(code, code) });
            sheet.AddKey("game.coins");
            sheet.SetText("en", "game.coins", "{0:coin|coins}");
            sheet.SetText(code, "game.coins", text);

            Assert.That(new LocalizationCheck(sheet).State(code, "game.coins", out _), Is.EqualTo(expected));
        }

        [TestCase("en", new[] { 1, 2, 5 })]
        [TestCase("ru", new[] { 1, 2, 5 })]
        [TestCase("ar", new[] { 0, 1, 2, 5, 11, 100 })]
        [TestCase("ro", new[] { 1, 2, 5, 20 })]
        public void Examples_ShowEveryForm(string code, int[] expected) =>
            Assert.That(LocalizationCheck.Examples(code), Is.EqualTo(expected));

        [Test]
        public void Check_LeavesALoneBraceInPlainTextAlone()
        {
            _sheet.SetText("en", "menu.play", ":{");

            Assert.That(new LocalizationCheck(_sheet).State("en", "menu.play", out _), Is.EqualTo(LocalizationState.Fine));
        }

        [TestCase("<b>PLAY</b>", 4)]
        [TestCase("Kill {0:N0} {0:enemy|enemies}", 14)]
        [TestCase("", 0)]
        public void Length_CountsWhatThePlayerSees(string text, int length) =>
            Assert.That(LocalizationCheck.Length(text), Is.EqualTo(length));

        private LocalizationState State(LocalizationCheck check, string code, string text)
        {
            _sheet.SetText(code, "run.kills", text);
            return check.State(code, "run.kills", out _);
        }

        private static LocalizationSheet New() => new LocalizationSheet(new[]
        {
            new LanguageInfo("en", "English"), new LanguageInfo("tr", "Türkçe"), new LanguageInfo("ru", "Русский"),
        });

        private static LocalizationSheet Copy(LocalizationSheet sheet) => LocalizationJson.Read(
            sheet.Languages.ToList(), LocalizationJson.WriteKeys(sheet), code => LocalizationJson.WriteLanguage(sheet, code));
    }
}
