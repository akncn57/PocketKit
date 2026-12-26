[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Localization

Texts by key, plural rules per language and an editor window that finds what is missing before a player does.

| | |
|---|---|
| Assemblies | PocketKit.Localization, .Labels, .DI, .Editor |
| Needs | TextMeshPro for labels and the window; VContainer for the glue |
| Source | Runtime/Localization, Editor/Localization |

## Use

The game's texts by key, one JSON file per language. A missing or broken translation never stops the game: the source
language's text is shown, and the key itself when that is missing too.

```csharp
// In the app's LifetimeScope (PocketKit.Localization.DI):
builder.RegisterLocalization(_languageCatalog, _ => savedLanguageCode);   // null or empty: the phone's language

[SerializeField] private LocalizationKey _title;                // the Inspector shows a searchable list of keys

_label.text = _localization.Get(_title);
_label.text = _localization.Format(_killsKey, kills);           // "Kill {0} {0:enemy|enemies}"
_localization.SetLanguage("tr");                                // raises Changed
```

- **Setup:** `Window → PocketKit → Localization → Create` makes a `LanguageCatalog` and its files (`en.json`, `_keys.json`)
  in the folder you pick. The first language is the source language. `_keys.json` (notes, limits) stays out of the build.
- **Keys** look like `menu.play`; the part before the first dot is the group.
- **Plurals and numbers:** `{0:one|many}` picks the form by the language's CLDR rule (`PluralRules`), `{0:N0}` uses its
  separators. `Upper` follows the language too (Turkish `i` becomes `İ`).
- **`LocalizedLabel`** keeps a fixed TMP text in the player's language. Texts that code writes must be read again on `Changed`.
- **`LocalizedText`** is the static door for code no container builds. A `LocalizationKey` turns into its text by itself
  when read as a string. In the editor it answers with the source language. Tests that call `Use` must call `Use(null)` after.
- **Window:** finds missing, broken, stale and too long texts and letters the font lacks; renames keys in assets, prefabs
  and scenes; imports and exports CSV. Nothing is written until Save.
- The serialized field `_localizationKey` must keep its name: the window finds the assets that use a key by it.
