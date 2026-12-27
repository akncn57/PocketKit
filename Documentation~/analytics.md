[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Analytics

The game says what happened; which backend hears it is decided in one line.

![Events wait in order until the backend is ready](images/how-analytics.gif)

| | |
|---|---|
| Assemblies | PocketKit.Analytics, .DI, .Firebase |
| Needs | VContainer for the glue; Firebase SDK for the adapter |
| Source | Runtime/Analytics |

## What it is for

You want to know where players give up. But if the game calls Firebase directly, the backend is spread over the whole code, tests
send real events, and an event logged before Firebase is ready is lost. Here the game talks to `IAnalytics`, and one line
decides who listens.

## How it works

1. The game logs an **event**: a name and a few values.
2. The `AnalyticsService` hands it to the **sender**, such as Firebase, or the console while you develop.
3. If the sender is still starting, events wait in order and are handed over when it is ready.
4. An error in the sender becomes a warning in the log. It never reaches the game.

## Step by step

**1. Choose a sender**

```csharp
// With VContainer (PocketKit.Analytics.DI), in the app's scope:
builder.RegisterAnalytics(_ => new LogAnalyticsSender());

// Without it:
IAnalytics analytics = new AnalyticsService(new LogAnalyticsSender());
```

| Sender | Use it for |
|---|---|
| `LogAnalyticsSender` | the editor and development builds; writes to the console |
| `NullAnalyticsSender` | a build without a backend |
| `FirebaseAnalyticsSender` | the store build; see [Firebase](#firebase) |

**2. Keep the event names in one place**

```csharp
public static class GameEvents
{
    public static AnalyticsEvent LevelEnd(int level, bool won, float seconds) =>
        new AnalyticsEvent("level_end").With("level", level).With("won", won).With("seconds", seconds);
}
```

**3. Log**

```csharp
_analytics.Log(GameEvents.LevelEnd(level: 12, won: true, seconds: 48.5f));
// [Analytics] level_end (level=12, won=1, seconds=48.5)
```

**4. Say what is true of the player.** It goes with every later event:

```csharp
_analytics.SetProperty("build", "dev");
_analytics.SetUserId(randomId);      // a random id, never a name or an address
_analytics.ResetUser();              // the player asked to be forgotten
```

**5. Test your events.** Google Analytics drops what is too long or has a reserved name without telling you:

```csharp
[Test]
public void LevelEndIsAccepted() =>
    Assert.IsNull(AnalyticsLimits.Problem(GameEvents.LevelEnd(12, true, 48.5f)));
```

## Another backend

Write a class with `IAnalyticsSender` and register it instead. The game code does not change. `Start` must answer once, on the main
thread: `true` when it can send, `false` when it never will.

## Common mistakes

| What you see | Why |
|---|---|
| Nothing is logged at all | The sender answered `false` in `Start`, so the service is silent. `NullAnalyticsSender` always does. |
| `Event name '…' belongs to the SDK` | Firebase uses that name itself, such as `session_start`. Choose another. |
| The first events of a launch are missing | The service is made when it is first asked for. Ask for it early, in the app's first scene. |

## Details

- **Waiting:** events told before the sender is ready are kept in order (at most 200); a sender that cannot start makes
  the service silent.
- **`AnalyticsLimits.Problem`** tells what Google Analytics would silently drop or cut. Run your events through it in tests.
- Event names stay in the game.

## Firebase

`PocketKit.Analytics.Firebase` and `PocketKit.RemoteConfig.Firebase` are empty without the `FIREBASE_SDK` scripting define,
so PocketKit compiles without the SDK. Install the SDK and its config files in the project, then add the define. Firebase
may be started only once per app, so neither adapter starts it: the game hands in an `Action<Action<bool>>` that answers
on the main thread whether Firebase runs on this device.
