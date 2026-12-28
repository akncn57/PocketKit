[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Architecture

## One assembly per module

```
Runtime/
  EventBus  Simulation  Json  Save  TrustedTime   plain C#, no UnityEngine
  Popup  Buttons  RecyclingList  SafeArea
  RedDots  Herald  Audio  Localization
  Notifications  Analytics  RemoteConfig          Unity
  <Module>/DI                                     VContainer registration, nothing else
  <Module>/Firebase                               adapter, empty without the SDK
  TrustedTime/Unity                               web request, counter and PlayerPrefs for the plain clock
  Notifications/Mobile                            the phones, left out without Unity's package
Editor/Localization                               the translation window
Editor/Notifications                              an Android build step
Tests/                                            EditMode tests
DotNetTests~/                                     runs the plain C# modules' tests without Unity
```

Dependencies point one way: glue and adapters know their module, the module never knows them. Modules do not know each
other either, so taking one never drags in the rest.

## The rules behind the code

- **Plain C# where Unity is not needed.** `noEngineReferences` is on for EventBus, Simulation, Json, Save and
  TrustedTime, so the compiler keeps them that way and their tests run in milliseconds.
- **The game owns the numbers.** Tick rate, voices, cooldowns and fallbacks come in as parameters or assets.
- **The outside world sits behind a small interface.** `ISoundOutput`, `IAnalyticsSender`, `IRemoteConfigSource`,
  `IHeraldStage`, `IHeraldMemory`, `IPopupFactory`, `IServerTime`, `INotificationPhone`: the rules are tested with fakes, and a backend is swapped in one line.
- **One broken part does not stop the rest.** A throwing event handler, a popup act that hangs, a broken translation or a
  console that is offline is logged, and the game goes on.
- **No hidden `Update()`.** Modules move on events or when you tick them, so the cost of a frame is where you can see it.

## Optional libraries

Each asmdef that uses a library sets a define when the library's package is installed (`versionDefines`) and compiles only
with it (`defineConstraints`): `POCKETKIT_VCONTAINER`, `POCKETKIT_UNITASK`, `POCKETKIT_LITMOTION`,
`POCKETKIT_MOBILE_NOTIFICATIONS`. The Firebase adapters
wait for `FIREBASE_SDK`, which you add yourself.
