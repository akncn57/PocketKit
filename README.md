<p align="center">
  <img src="Documentation~/images/banner.png" alt="PocketKit: building blocks for mobile games" width="100%">
</p>

<p align="center">
  <a href="#install"><img src="https://img.shields.io/badge/Unity-6000.0%2B-17233F?logo=unity" alt="Unity 6000.0 or newer"></a>
  <img src="https://img.shields.io/badge/platform-iOS%20%7C%20Android-4FC3A1" alt="iOS and Android">
  <a href="CHANGELOG.md"><img src="https://img.shields.io/badge/version-0.4.0-6C8CFF" alt="Version 0.4.0"></a>
  <a href="LICENSE.md"><img src="https://img.shields.io/badge/license-MIT-FFC24B" alt="MIT license"></a>
</p>

<p align="center">
  <b><a href="Documentation~/getting-started.md">Getting started</a></b> ·
  <b><a href="Documentation~/index.md">Guide</a></b> ·
  <b><a href="Documentation~/architecture.md">Architecture</a></b> ·
  <b><a href="Documentation~/mobile.md">iOS & Android</a></b> ·
  <b><a href="CHANGELOG.md">Changelog</a></b>
</p>

The parts every mobile game needs and nobody wants to write twice: popups, long lists, a deterministic game loop,
safe saves, time that cannot be cheated with the phone's clock, buttons, red dots, notifications, translations, sound,
analytics and remote config. Sixteen small Unity modules; take one or take them all.

<table align="center">
  <tr>
    <td align="center"><img src="Documentation~/images/demo-list.gif" width="250" alt="Scrolling a list of 1,000 players with 8 or 9 cells"></td>
    <td align="center"><img src="Documentation~/images/demo-popup.gif" width="250" alt="A second popup opens over the first and closes again"></td>
    <td align="center"><img src="Documentation~/images/demo-language.gif" width="250" alt="Switching between four languages"></td>
  </tr>
  <tr>
    <td align="center">1,000 rows, 9 cells</td>
    <td align="center">Stacked popups</td>
    <td align="center">Four languages, live</td>
  </tr>
</table>

<p align="center"><i>The demo that comes with the package, running in Unity.</i></p>

## Modules

Click a module for its page: what it is for, examples and the details.

**Gameplay**

| Module | What you get |
|---|---|
| [**EventBus**](Documentation~/event-bus.md) | Systems react to each other without references. Struct events, no allocation per publish. |
| [**Simulation**](Documentation~/simulation.md) | Fixed-tick loop: the same input gives the same result on every phone. Pause and game speed built in. |
| [**Json**](Documentation~/json.md) | Strict reader and writer for levels and saves. Every error names its line and column. |
| [**Save**](Documentation~/save.md) | Saves that survive the app closing halfway, with a backup and upgrades for old ones. |
| [**TrustedTime**](Documentation~/trusted-time.md) | Timers the player cannot skip by changing the phone's clock, and one turn of the day. |

**Interface and sound**

| Module | What you get |
|---|---|
| [**Popup**](Documentation~/popup.md) | Popup stack with animations, a blocker that covers the notch, and Android's back button. |
| [**Buttons**](Documentation~/buttons.md) | A button in one line of code: text, look, press animation, click. No double taps. |
| [**RecyclingList**](Documentation~/recycling-list.md) | Lists and grids of hundreds of items for the cost of the rows on screen. |
| [**SafeArea**](Documentation~/safe-area.md) | One component keeps the whole canvas clear of the notch. No `Update`. |
| [**RedDots**](Documentation~/red-dots.md) | Light `shop.gift`, and the button for `shop` lights too. With counts. |
| [**Herald**](Documentation~/herald.md) | Daily reward, offer, "rate us": one queue decides what opens by itself, and when. |
| [**Localization**](Documentation~/localization.md) | Texts by key, plural rules per language, and an editor window that finds what is missing. |
| [**Audio**](Documentation~/audio.md) | Sound cues tuned in assets, a fixed number of voices, crossfading music. |

**Live game**

| Module | What you get |
|---|---|
| [**Notifications**](Documentation~/notifications.md) | Local notifications with quiet hours and a daily limit, for iOS and Android. |
| [**Analytics**](Documentation~/analytics.md) | Log events once, choose the backend in one line. Firebase adapter included. |
| [**RemoteConfig**](Documentation~/remote-config.md) | Change values from a console, with limits and fallbacks. Firebase adapter included. |

## How it works

**RecyclingList** gives the row that leaves the screen to the next item.
[Read more](Documentation~/recycling-list.md)

<p align="center"><img src="Documentation~/images/how-recycling.gif" width="720" alt="A row that scrolls off the top moves to the bottom and shows the next player"></p>

**Popup** keeps a stack, so the popup underneath comes back exactly as it was. [Read more](Documentation~/popup.md)

<p align="center"><img src="Documentation~/images/how-popup.gif" width="720" alt="The layers PopupSystem keeps while two popups open and close"></p>

[EventBus](Documentation~/event-bus.md), [Simulation](Documentation~/simulation.md) and
[Herald](Documentation~/herald.md) have their own drawings.

## Why PocketKit

- **Take only what you need.** Each module is its own assembly, and modules do not depend on each other.
- **No forced libraries.** VContainer, UniTask and LitMotion are optional. Without one, its modules are left out instead of
  breaking your build.
- **Tested.** Nearly 500 tests, and the rules run against fakes instead of real audio, servers or clocks.
- **Hard to break.** A handler that throws, a missing translation or an offline console is logged, and the game goes on.

## Install

Add these lines inside `"dependencies"` in your project's `Packages/manifest.json`:

```json
"com.akncn57.pocketkit": "https://github.com/akncn57/PocketKit.git#v0.4.0",
"jp.hadashikick.vcontainer": "https://github.com/hadashiA/VContainer.git?path=VContainer/Assets/VContainer#1.19.0",
"com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#2.5.11",
"com.annulusgames.lit-motion": "https://github.com/annulusgames/LitMotion.git?path=src/LitMotion/Assets/LitMotion#v2.0.2",
```

Only the first line is needed. The others are for these parts, and what you leave out is skipped without errors:

| Library | Needed for |
|---|---|
| [LitMotion](https://github.com/annulusgames/LitMotion) | Popup, Buttons and the demo |
| [UniTask](https://github.com/Cysharp/UniTask) | Herald |
| [VContainer](https://github.com/hadashiA/VContainer) | The ready-made dependency injection setup |
| `com.unity.mobile.notifications` 2.4+, from the Package Manager | Notifications on real phones |

Just want PocketKit? In Unity, open **Window → Package Manager → + → Install package from git URL** and paste
`https://github.com/akncn57/PocketKit.git#v0.4.0`. More in [Getting started](Documentation~/getting-started.md).

**Try the demo:** in the Package Manager, select PocketKit, open **Samples** and import **Demo**. It needs LitMotion.

## Quick look

**Tell the game something happened**

```csharp
public readonly struct LevelWonEvent : IGameEvent
{
    public readonly int Stars;
    public LevelWonEvent(int stars) => Stars = stars;
}

_subscription = _events.Subscribe<LevelWonEvent>(won => ShowStars(won.Stars));
_events.Publish(new LevelWonEvent(3));
```

**Open a popup and handle the back button**

```csharp
var pause = _popups.Open<PausePopup>(_pauseData);

if (backPressed && !_popups.HandleBack())
    ShowQuitQuestion();                     // no popup was open
```

**Play sound and music**

```csharp
_sounds.Play(_coinCue);
_sounds.Music.Play(_menuTrack);             // crossfades from the last track
```

**Read a value from the console, safely**

```csharp
int hearts = _config.GetInt("hearts", fallback: 3, min: 1, max: 10);
```

## Status

Version 0.4, in active development. Ideas and bug reports are welcome in
[Issues](https://github.com/akncn57/PocketKit/issues).

## License

[MIT](LICENSE.md). Use it in your own games, commercial ones too.
