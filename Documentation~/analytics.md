[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Analytics

The game says what happened; which backend hears it is decided in one line.

| | |
|---|---|
| Assemblies | PocketKit.Analytics, .DI, .Firebase |
| Needs | VContainer for the glue; Firebase SDK for the adapter |
| Source | Runtime/Analytics |

## Use

Tells a backend what happened. Nothing here waits or throws into the game.

```csharp
// In the app's LifetimeScope (PocketKit.Analytics.DI):
builder.RegisterAnalytics(_ => new LogAnalyticsSender());        // or NullAnalyticsSender, FirebaseAnalyticsSender

_analytics.Log(new AnalyticsEvent("level_end").With("level", 12).With("won", true));
_analytics.SetProperty("build", "dev");
_analytics.SetUserId(randomId);                                  // never a name or an address
_analytics.ResetUser();                                          // the player asked to be forgotten
```

- **Waiting:** events told before the sender is ready are kept in order (at most 200); a sender that cannot start makes
  the service silent.
- **`AnalyticsLimits.Problem`** tells what Google Analytics would silently drop or cut. Run your events through it in tests.
- Event names stay in the game.

## Firebase

`PocketKit.Analytics.Firebase` and `PocketKit.RemoteConfig.Firebase` are empty without the `FIREBASE_SDK` scripting define,
so PocketKit compiles without the SDK. Install the SDK and its config files in the project, then add the define. Firebase
may be started only once per app, so neither adapter starts it: the game hands in an `Action<Action<bool>>` that answers
on the main thread whether Firebase runs on this device.
