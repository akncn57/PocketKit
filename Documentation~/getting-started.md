[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Getting started

## 1. Install

PocketKit needs Unity 6 (6000.0) or newer. Unity does not let a package bring in git dependencies of its own, so the
libraries go into your project's `Packages/manifest.json` next to it:

```json
{
  "dependencies": {
    "com.akncn57.pocketkit": "https://github.com/akncn57/PocketKit.git#v0.4.0",
    "jp.hadashikick.vcontainer": "https://github.com/hadashiA/VContainer.git?path=VContainer/Assets/VContainer#1.19.0",
    "com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#2.5.11",
    "com.annulusgames.lit-motion": "https://github.com/annulusgames/LitMotion.git?path=src/LitMotion/Assets/LitMotion#v2.0.2"
  }
}
```

The part after `#` is the version. To update PocketKit, change it to a newer one from the
[changelog](../CHANGELOG.md).

**Every library is optional.** A module whose library is missing is left out of the build instead of breaking it:

| Without | You lose |
|---|---|
| VContainer | the `.DI` assemblies; you create the objects yourself |
| UniTask | Herald |
| LitMotion | Popup, Buttons |
| Unity's Mobile Notifications (`com.unity.mobile.notifications`, 2.4 or newer) | Notifications on real phones; the rest of the module stays |

The libraries are found by package name, so they have to be installed as packages. A copy under `Assets/` is not seen.

## 2. Reference the assemblies

Add the assemblies you use to your own `.asmdef`, for example `PocketKit.Events` and `PocketKit.Popup`. Code without an
asmdef sees all of them.

## 3. Register what you use

```csharp
using PocketKit.Audio.DI;
using PocketKit.DI;
using PocketKit.Popup.DI;
using VContainer;
using VContainer.Unity;

public sealed class GameScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterEventBus();
        builder.RegisterSimulation(tickRate: 60, maxTicksPerFrame: 5);
        builder.RegisterPopupSystem();      // finds the PopupSystem in this scope's hierarchy
        builder.RegisterAudio();            // better in an app-wide scope, so music plays on across scenes
    }
}
```

Two things need a call from you: `SoundPlayer.Tick(Time.unscaledDeltaTime)` every frame, and `RemoteConfigService.Open()`
early in the app's start.

Without VContainer the same objects are plain constructors: `new EventBus(Debug.LogException)`,
`new SimulationRunner(new GameClock(60, 5))`, `new SoundPlayer(new UnitySoundOutput())`.

## 4. Try the demo (optional)

In the Package Manager, select PocketKit, open **Samples** and import **Demo**. Open its scene in a portrait Game view and
press Play. It needs LitMotion.

<table align="center">
  <tr>
    <td align="center"><img src="images/demo-list.gif" width="250" alt="Scrolling a list of 1,000 players with 8 or 9 cells"></td>
    <td align="center"><img src="images/demo-popup.gif" width="250" alt="A second popup opens over the first and closes again"></td>
    <td align="center"><img src="images/demo-language.gif" width="250" alt="Switching between four languages"></td>
  </tr>
  <tr>
    <td align="center">1,000 rows, 9 cells</td>
    <td align="center">Stacked popups</td>
    <td align="center">Four languages, live</td>
  </tr>
</table>

<p align="center"><i>The demo that comes with the package, running in Unity.</i></p>

## 5. Run the tests (optional)

Add the package to `testables` in `manifest.json`, then open **Window → General → Test Runner → EditMode**. The tests need
all three libraries.

```json
"testables": ["com.akncn57.pocketkit"]
```
