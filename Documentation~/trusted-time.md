[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# TrustedTime

The time from a server for everything that runs on while the game is closed, so changing the phone's clock gains nothing.

![The phone's clock is set forward and the oven's timer does not move](images/how-trustedtime.gif)

| | |
|---|---|
| Assemblies | PocketKit.TrustedTime, PocketKit.TrustedTime.Unity, PocketKit.TrustedTime.DI |
| Needs | VContainer for the glue |
| Source | Runtime/TrustedTime |

## What it is for

An oven that takes two hours, a daily reward, a wait of eight hours: with `DateTime.UtcNow` the player moves the phone's clock
forward and has it all at once. Here the time comes from a server as soon as there is one, and the game can tell when it
does not.

## How it works

1. Until the server answers, the clock shows the device's time and `IsVerified` is false. The game never waits.
2. The answer replaces it, and `Verified` is raised. From there on a counter goes on that the player cannot change.
3. When the game comes back from the background, the answer is dropped and the server is asked again.
4. The last time seen on the device is saved. If the device is behind it later, `IsTurnedBack` says so.

The server is any HTTPS address: every answer carries the date in its headers, and only those are read.

## Step by step

**1. Register it in the app's scope** (PocketKit.TrustedTime.DI)

```csharp
builder.RegisterTrustedTime("https://your-server.com/", timeoutSeconds: 5);
```

**2. Measure what passed**

```csharp
_save.OvenStartedAt = _clock.Now;                                   // when it starts

var isDone = _clock.ElapsedSince(_save.OvenStartedAt) >= _oven.Seconds;
```

**3. Decide what an unverified time is worth.** The module only tells; the rule is yours:

```csharp
_clock.Verified += Refresh;                                         // work it out again with the server's time

if (!_clock.IsVerified)
    away = Math.Min(away, _settings.MaxSecondsOffline);             // for example
```

**4. Things that start over every day**

```csharp
var today = DailyClock.DayOf(_clock.Now, resetHourUtc: 5);

if (_save.QuestDay != today)
    StartNewQuests(today);

_timer.text = Format(DailyClock.SecondsUntilReset(_clock.Now, resetHourUtc: 5));
```

Without VContainer:

```csharp
_clock = new TrustedClock(new WebServerTime(url), new SystemDeviceTime(), new UnityElapsedCounter(),
    new PlayerPrefsTrustedTimeMemory(), Debug.LogException);
TrustedTimeApp.Create(_clock);      // hears the pause and the return
_clock.Verify();
```

## Common mistakes

| What you see | Why |
|---|---|
| Honest players lose their offline reward | It was worked out at the start, before the answer. Work it out again on `Verified`. |
| It never becomes verified on one network | The address is blocked there. Choose one that your players can reach everywhere. |
| `ArgumentException` about the address | Only `https` addresses are taken: without it anybody on the network could answer. |
| It stays unverified after the internet is back | It asks at the start and on each return. Call `Verify()` when you know the internet is back. |

## Details

- **`Now` may jump** when `IsVerified` changes, also back. `ElapsedSince` never gives less than 0.
- **`IsTurnedBack`** compares the device with itself, not with the server, so a phone that is some minutes off is fine.
  Differences up to 60 seconds are ignored; phones correct their clocks. It is always false while the time is verified,
  and an answer from the server clears it.
- **A clock moved forward without internet** cannot be told from time that really passed. `IsVerified` is false then,
  which is why the game should limit what unverified time is worth.
- **Sleep:** the clock does not rely on `realtimeSinceStartup` while the phone sleeps. Unity's manual says it counts sleep on
  mobile, but there were bug reports of phones where it fell behind. So each return asks the server again.
- **Accuracy:** about a second or two, the header has whole seconds. Good for timers, not for races.
- **Not a lock:** a player who changes the save file or the game itself is not stopped. For that the server has to decide.
- **Memory:** PlayerPrefs, key `pocketkit.trusted-time`. Register your own `ITrustedTimeMemory` to use the game's save system, or
  an `IServerTime` to ask your own backend.
- **Tests:** `IServerTime`, `IDeviceTime` and `IElapsedCounter` are small enough to fake. The rules are plain C#.
