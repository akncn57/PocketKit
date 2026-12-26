[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# RemoteConfig

Tune a live game from a console, without the console ever being able to break it.

| | |
|---|---|
| Assemblies | PocketKit.RemoteConfig, .DI, .Firebase |
| Needs | VContainer for the glue; Firebase SDK for the adapter |
| Source | Runtime/RemoteConfig |

## Use

Values that can be changed from a console without an update. The caller always brings its own value as the fallback, so
there is no second list of defaults.

```csharp
// In the app's LifetimeScope (PocketKit.RemoteConfig.DI):
builder.RegisterRemoteConfig(_ => new NullRemoteConfigSource(), TimeSpan.FromHours(1));   // or FirebaseRemoteConfigSource

_service.Open();                                 // RemoteConfigService, as early as possible
// ...wait on the loading screen until _service.IsSettled, or your own time limit...
_service.Freeze();                               // nothing changes until the next launch

int hearts = _config.GetInt("hearts", fallback: 3, min: 1, max: 10);
```

- **Limits** apply to the console's value only, never to the fallback. An empty or unreadable value is the fallback.
- **State:** `Default`, `Cached` (an earlier launch's values) or `Fresh`. A late answer is kept for the next launch.
- **`Override`** sets a value on this device until the app closes, for debug panels.

## Firebase

`PocketKit.Analytics.Firebase` and `PocketKit.RemoteConfig.Firebase` are empty without the `FIREBASE_SDK` scripting define,
so PocketKit compiles without the SDK. Install the SDK and its config files in the project, then add the define. Firebase
may be started only once per app, so neither adapter starts it: the game hands in an `Action<Action<bool>>` that answers
on the main thread whether Firebase runs on this device.
