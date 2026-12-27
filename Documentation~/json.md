[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Json

A small strict reader and writer for level files and saves, where a typo in a file should be an error with a line number and not a silent default.

![A duplicate key is reported with its line and column](images/how-json.gif)

| | |
|---|---|
| Assemblies | PocketKit.Json |
| Needs | none |
| Source | Runtime/Json |

## What it is for

Unity's `JsonUtility` is fast, but a missing field quietly becomes 0. In a level file that means a level that loads, looks
almost right and is wrong. This reader stops at the mistake and says where it is.

Use it for **files people write by hand or with tools**: levels, settings, saves. For big lists read every frame it is the
wrong tool.

## How it works

1. `JsonValue.Parse` reads the text and gives back a tree of values.
2. A mistake in the text throws `JsonException` with the line and the column.
3. You walk the tree with `["key"]` and `[index]`, and say what you expect: `AsInt`, `AsString`, `AsBool`.
4. Asking for the wrong kind, or for a key that is not there, throws too. `TryGet` is for keys that may be missing.

## Step by step

**1. A level file**

```json
{
  "id": "level_12",
  "hearts": 3,
  "colors": ["red", "blue"]
}
```

**2. Turn it into your own type**

```csharp
using PocketKit.Json;

public sealed class Level
{
    public string Id;
    public int Hearts;
    public int Seed;
    public readonly List<string> Colors = new List<string>();

    public static Level Read(string text)
    {
        var json = JsonValue.Parse(text);
        var level = new Level
        {
            Id = json["id"].AsString,                                // must be there
            Hearts = json["hearts"].AsInt,
            Seed = json.TryGet("seed", out var seed) ? seed.AsInt : 0,   // may be missing
        };

        foreach (var color in json["colors"].Items)
            level.Colors.Add(color.AsString);

        return level;
    }
}
```

**3. Say which file is wrong**

```csharp
try
{
    return Level.Read(file.text);
}
catch (JsonException exception)
{
    Debug.LogError($"{file.name}: {exception.Message}");   // level_12: Duplicate key "hearts" (line 4, column 3)
    return null;
}
```

**4. Write one**

```csharp
var json = JsonValue.NewObject()
    .Set("id", JsonValue.FromString(level.Id))
    .Set("hearts", JsonValue.FromNumber(level.Hearts));

string text = json.ToJson(indented: true);
```

## Common mistakes

| What you see | Why |
|---|---|
| `KeyNotFoundException` | The key is not in the file. Use `TryGet` if that is allowed. |
| `InvalidOperationException` | The value is of another kind, such as `"3"` in quotes read with `AsInt`. |
| `JsonException` at a comma | The last item of a list or an object has a comma after it. Strict JSON does not allow it. |

## Details

- **Strict:** no comments, trailing commas, single quotes or NaN. A key twice in one object is an error,
  so the second one never wins silently. Nesting deeper than `JsonValue.MaxParseDepth` (128) is rejected.
- **Order:** objects keep their keys in insertion order; `Set` on an existing key keeps its place.
- **Numbers** are doubles (integers exact up to 2^53) and always use the invariant culture, so "0.8" reads
  the same on a Turkish device. `AsInt` / `AsLong` throw for fractions or values out of range.
- **Writing** gives the same text for the same value: indented output uses two spaces and `\n` line ends and keeps arrays
  of plain values on one line (`"pos": [0, 8]`); whole numbers are written without a fraction (`1`, not `1.0`).
- **Accessors** of the wrong kind throw `InvalidOperationException`; a missing key throws `KeyNotFoundException`.
- Parsing allocates: use it when loading, not per frame. Map the tree to your own types in your own assembly.
