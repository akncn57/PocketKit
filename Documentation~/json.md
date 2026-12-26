[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Json

A small strict reader and writer for level files and saves, where a typo in a file should be an error with a line number and not a silent default.

| | |
|---|---|
| Assemblies | PocketKit.Json |
| Needs | none |
| Source | Runtime/Json |

## Use

Strict JSON (RFC 8259) for loading and saving data such as levels and settings. No engine, no packages.

```csharp
var level = JsonValue.Parse(text);                      // throws JsonException with line and column
int capacity = level["tunnels"][0]["capacity"].AsInt;
if (level.TryGet("seed", out var seed)) { /* ... */ }

var tunnel = JsonValue.NewObject()
    .Set("id", JsonValue.FromString("T1"))
    .Set("pos", JsonValue.NewArray().Add(JsonValue.FromNumber(0)).Add(JsonValue.FromNumber(8)));
string json = tunnel.ToJson(indented: true);
```

- **Strict:** no comments, trailing commas, single quotes or NaN. A key twice in one object is an error,
  so the second one never wins silently. Nesting deeper than `JsonValue.MaxParseDepth` (128) is rejected.
- **Order:** objects keep their keys in insertion order; `Set` on an existing key keeps its place.
- **Numbers** are doubles (integers exact up to 2^53) and always use the invariant culture, so "0.8" reads
  the same on a Turkish device. `AsInt` / `AsLong` throw for fractions or values out of range.
- **Writing** gives the same text for the same value: indented output uses two spaces and `\n` line ends and keeps arrays
  of plain values on one line (`"pos": [0, 8]`); whole numbers are written without a fraction (`1`, not `1.0`).
- **Accessors** of the wrong kind throw `InvalidOperationException`; a missing key throws `KeyNotFoundException`.
- Parsing allocates: use it when loading, not per frame. Map the tree to your own types in your own assembly.
