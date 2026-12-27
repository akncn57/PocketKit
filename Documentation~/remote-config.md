[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# RemoteConfig

Tune a live game from a console, without the console ever being able to break it.

![A console value is kept between the limits set in the game](images/how-remoteconfig.gif)

| | |
|---|---|
| Assemblies | PocketKit.RemoteConfig, .DI, .Firebase |
| Needs | VContainer for the glue; Firebase SDK for the adapter |
| Source | Runtime/RemoteConfig |

## What it is for

The game is out, and level 12 is too hard. A new build takes days to reach everyone; a number in a console takes minutes. The
danger is a typo there, like 99 hearts instead of 9, or a phone without a connection. So the game always brings its **own
value** and its **limits**, and the console can only move between them.

## How it works

1. `Open` takes the values of the last launch at once and asks the server for new ones.
2. The loading screen waits a moment for the answer.
3. `Freeze` ends the waiting. From then on nothing changes until the next launch, so a price never moves in front of the player.
4. The game reads its values. Whatever is missing or unreadable is the game's own value.

| The console says | `GetInt("hearts", fallback: 3, min: 1, max: 10)` gives |
|---|---|
| `5` | 5 |
| `99` | 10, the limit |
| nothing, or `abc` | 3, the game's own |

## Step by step

**1. Choose the source**

```csharp
// With VContainer (PocketKit.RemoteConfig.DI), in the app's scope. At most one question to the server per hour:
builder.RegisterRemoteConfig(_ => new NullRemoteConfigSource(), TimeSpan.FromHours(1));

// Without it:
var service = new RemoteConfigService(new NullRemoteConfigSource(), TimeSpan.FromHours(1));
```

`NullRemoteConfigSource` means no console: every value is the game's own. For Firebase see [below](#firebase).

**2. Wait on the loading screen, but not forever**

```csharp
private IEnumerator Load()
{
    _service.Open();

    for (var waited = 0f; !_service.IsSettled && waited < 3f; waited += Time.unscaledDeltaTime)
        yield return null;

    _service.Freeze();
    // now open the menu
}
```

**3. Read the values**

```csharp
int hearts = _config.GetInt("hearts", fallback: 3, min: 1, max: 10);
float speed = _config.GetFloat("train_speed", fallback: 2.5f, min: 1f, max: 5f);
bool hasEvent = _config.GetBool("winter_event", fallback: false);
```

`_config` is `IRemoteConfig`, which can only read. Only the loading screen needs `RemoteConfigService`.

**4. Try a value on your phone**, from a debug panel, without touching the console:

```csharp
_service.Override("hearts", "7");
_service.ClearOverrides();
```

## Another backend

Write a class with `IRemoteConfigSource` and register it instead. Every answer must come once, on the main thread.

## Common mistakes

| What you see | Why |
|---|---|
| A new value does not arrive | The last answer is younger than the hour given above, or it came after `Freeze`. It is used in the next launch. |
| The value is not the one in the console | It is over a limit. Widen `min` and `max` in the code if you mean it. |
| Every value is the game's own | `Open` was not called, or the source is `NullRemoteConfigSource`. `State` says `Default` then. |

## Details

- **Limits** apply to the console's value only, never to the fallback. An empty or unreadable value is the fallback.
- **State:** `Default`, `Cached` (an earlier launch's values) or `Fresh`. A late answer is kept for the next launch.
- **`Override`** sets a value on this device until the app closes, for debug panels.

## Firebase

`PocketKit.Analytics.Firebase` and `PocketKit.RemoteConfig.Firebase` are empty without the `FIREBASE_SDK` scripting define,
so PocketKit compiles without the SDK. Install the SDK and its config files in the project, then add the define. Firebase
may be started only once per app, so neither adapter starts it: the game hands in an `Action<Action<bool>>` that answers
on the main thread whether Firebase runs on this device.
