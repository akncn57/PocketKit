[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Save

Saves that survive the app closing at any moment, with a backup and a way to bring old saves up to date.

![A save cut off halfway leaves the last complete save in place](images/how-save.gif)

| | |
|---|---|
| Assemblies | PocketKit.Save, PocketKit.Save.DI |
| Needs | VContainer for the glue |
| Source | Runtime/Save |

## What it is for

A phone may close your game in the middle of a save: the battery dies, or the player swipes the app away. With a plain
`File.WriteAllText` half a file is left, and the player's progress is gone. Here the old save stays until the new one is
complete.

It keeps **texts under a name**, such as `player` and `settings`. What is in the text is up to you: [Json](json.md),
`JsonUtility` or anything else.

## How it works

1. The new save is written to a file of its own, next to the old one.
2. When it is complete, the old save becomes the backup and the new one takes its place.
3. Each save carries a checksum. When the newest one is damaged, the backup is read instead.
4. Each save carries its version. An old one goes through your upgrades, one version at a time.

## Step by step

**1. Make the store**

```csharp
// With VContainer (PocketKit.Save.DI), in the app's scope:
builder.RegisterSaves();

// Without it:
var files = new FolderSaveFiles(Path.Combine(Application.persistentDataPath, "saves"));
var saves = new SaveStore(files, warn: Debug.LogWarning);
```

**2. Save and load**

```csharp
_saves.Write("player", JsonUtility.ToJson(_player));

_player = _saves.TryRead("player", out var text)
    ? JsonUtility.FromJson<Player>(text)
    : new Player();                                 // the first launch
```

Good moments to save are after a level, after a purchase and in `OnApplicationPause(true)`.

**3. When the format changes,** raise the version and say how to get there from the one before:

```csharp
builder.RegisterSaves(version: 3, upgrades: new Dictionary<int, Func<string, string>>
{
    [1] = text => text.Replace("\"gold\"", "\"coins\""),    // 1 to 2
    [2] = AddHearts,                                          // 2 to 3
});
```

Keep the old upgrades: a player may come back after a year. A missing one throws when the store is made, so you see it at
once and not in a player's report.

## Common mistakes

| What you see | Why |
|---|---|
| `ArgumentException` about a name | A name becomes a file name: only `a-z`, `A-Z`, `0-9`, `_` and `-`. |
| `ArgumentException` about an upgrade | `version` was raised without an upgrade for every version before it. |
| The game stutters when it saves | It saves too often. `Write` waits for the disk, so save at the end of something and not every frame. |

## Details

- **`Write` gives false** when the device refused, for example because its storage is full. The last good save is still there.
- **`TryRead` gives false** when there is no save, or none that can be read. In the second case the file is copied to
  `name.lost` before the game writes over it, so an update can still bring the player back.
- **A save of a newer build** (the player went back to an older version) is not read, but it is kept as the backup.
- **Upgrades** change the text that is read, not the file. The file follows with the next `Write`.
- **Not a lock:** the checksum finds damage, not cheating. The text can be read and changed by a player who knows how.
- **Versions** are for the whole store: all its names share one number.
- Use the store from one thread. `ISaveFiles` is where the files go; give your own to keep them somewhere else.
