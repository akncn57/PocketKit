using System.Collections.Generic;
using TMPro;
using UnityEngine.TextCore.LowLevel;

namespace PocketKit.Localization.Editor
{
    /// <summary>Every letter a TMP font can draw, with its fallback fonts.</summary>
    public sealed class LocalizationGlyphs
    {
        private readonly HashSet<char> _letters = new HashSet<char>();

        public LocalizationGlyphs(TMP_FontAsset font) => Add(font, new HashSet<TMP_FontAsset>());

        public bool Has(char letter) => _letters.Contains(letter);

        private void Add(TMP_FontAsset font, HashSet<TMP_FontAsset> seen)
        {
            if (font == null || !seen.Add(font))
                return;

            foreach (var letter in font.characterTable)
            {
                if (letter.unicode <= char.MaxValue)
                    _letters.Add((char)letter.unicode);
            }

            // A dynamic font draws a letter when it is first needed, so its table does not tell. Its file does; asking
            // the font asset itself would draw into the atlas and change the asset.
            if (font.atlasPopulationMode != AtlasPopulationMode.Static && font.sourceFontFile != null &&
                FontEngine.InitializeFontEngine() == FontEngineError.Success &&
                FontEngine.LoadFontFace(font.sourceFontFile) == FontEngineError.Success)
            {
                for (var letter = 0x20; letter <= char.MaxValue; letter++)
                {
                    if (FontEngine.TryGetGlyphIndex((uint)letter, out var glyph) && glyph != 0)
                        _letters.Add((char)letter);
                }

                FontEngine.UnloadFontFace();
            }

            foreach (var fallback in font.fallbackFontAssetTable ?? new List<TMP_FontAsset>())
                Add(fallback, seen);
        }
    }
}
