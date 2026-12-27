[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Localization

Texts by key, plural rules per language and an editor window that finds what is missing before a player does.

![The same keys in three languages, with the source language as the fallback](images/how-localization.gif)

| | |
|---|---|
| Assemblies | PocketKit.Localization, .Labels, .DI, .Editor |
| Needs | TextMeshPro for labels and the window; VContainer for the glue |
| Source | Runtime/Localization, Editor/Localization |

## What it is for

Texts written in code or in prefabs have to be found one by one when the second language comes. Here the game only knows
**keys** like `menu.play`, and each language has a file with the texts. It also handles what a plain table cannot: "1 enemy" but
"2 enemies", and 1,500 in English but 1.500 in Turkish.

## How it works

1. A `LanguageCatalog` asset lists the languages. Each has one JSON file; the first is the source language.
2. At the start the game takes the player's saved language, or the phone's, or the closest one it has.
3. Code asks for a key and gets the text in that language.
4. If the translation is missing, the source language's text is shown. If that is missing too, the key itself is, so you can
   see what is wrong.

## Step by step

**1. Create the files.** Open `Window → PocketKit → Localization`, press **Create** and pick a folder. **+ Language**
and **+ Key** add the rest.

**2. Write the texts**

| Key | en | tr |
|---|---|---|
| `menu.play` | Play | Oyna |
| `quest.kill` | Kill {0:N0} {0:enemy\|enemies} | {0:N0} düşman yen |

`{0}` is the number you give. `{0:N0}` writes it with the language's separators, and `{0:enemy|enemies}` picks the word that goes
with it. Turkish keeps the noun as it is after a number, so it needs no second form.

**3. Start it**

```csharp
// With VContainer (PocketKit.Localization.DI), in the app's scope. Null or empty: the phone's language.
builder.RegisterLocalization(_languageCatalog, _ => PlayerPrefs.GetString("language"));

// Without it:
var localization = new LocalizationService(_languageCatalog, DeviceLanguage.Code);
LocalizedText.Use(localization);
LocalizedLabels.Use(localization);
```

**4. Texts that never change** (a button's name, a title): add **Localized Label** next to the TextMeshPro text and choose the key.
No code needed, and it follows a language change by itself.

**5. Texts that code writes**

```csharp
[SerializeField] private LocalizationKey _questKey;   // the Inspector shows a searchable list

private void OnEnable()
{
    _localization.Changed += Write;
    Write();
}

private void OnDisable() => _localization.Changed -= Write;

private void Write() => _label.text = _localization.Format(_questKey, _kills);   // Kill 1,500 enemies
```

**6. Let the player choose**

```csharp
_localization.SetLanguage("tr");
PlayerPrefs.SetString("language", _localization.Language);
```

## Common mistakes

| What you see | Why |
|---|---|
| The key is on the screen, like `menu.play` | No text in the source language either. The window lists it as missing. |
| Some texts stay in the old language | They are written by code that does not listen to `Changed`. |
| A letter shows as an empty box | The font lacks it. The window checks the letters your texts need. |
| `{0}` is on the screen | The text was read with `Get`. Use `Format` for texts with a number in them. |

## Details

- **Setup:** `Window → PocketKit → Localization → Create` makes a `LanguageCatalog` and its files (`en.json`, `_keys.json`)
  in the folder you pick. The first language is the source language. `_keys.json` (notes, limits) stays out of the build.
- **Keys** look like `menu.play`; the part before the first dot is the group.
- **Plurals and numbers:** `{0:one|many}` picks the form by the language's CLDR rule (`PluralRules`), `{0:N0}` uses its
  separators. Forms are written in CLDR's order: Arabic takes six (`zero|one|two|few|many|other`), Latvian `zero|one|other`,
  Slovenian `one|two|few|other`. `Upper` follows the language too (Turkish `i` becomes `İ`).
- **`LocalizedLabel`** keeps a fixed TMP text in the player's language. Texts that code writes must be read again on `Changed`.
- **`LocalizedText`** is the static door for code no container builds. A `LocalizationKey` turns into its text by itself
  when read as a string. In the editor it answers with the source language. Tests that call `Use` must call `Use(null)` after.
- **Window:** finds missing, broken, stale and too long texts and letters the font lacks; renames keys in assets, prefabs
  and scenes; imports and exports CSV. Nothing is written until Save.
- The serialized field `_localizationKey` must keep its name: the window finds the assets that use a key by it.
