<p align="center">
  <img src="Documentation~/images/banner.png" alt="PocketKit: building blocks for mobile games" width="100%">
</p>

<p align="center">
  <a href="#install"><img src="https://img.shields.io/badge/Unity-6000.0%2B-17233F?logo=unity" alt="Unity 6000.0 or newer"></a>
  <img src="https://img.shields.io/badge/platform-iOS%20%7C%20Android-4FC3A1" alt="iOS and Android">
  <a href="CHANGELOG.md"><img src="https://img.shields.io/badge/version-0.1.0-6C8CFF" alt="Version 0.1.0"></a>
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
translations, sound, analytics and remote config. Ten small Unity modules; take one or take them all.

## Modules

Click a module for its page: what it is for, examples and the details.

**Gameplay**

| Module | What you get |
|---|---|
| [**EventBus**](Documentation~/event-bus.md) | Systems react to each other without references. Struct events, no allocation per publish. |
| [**Simulation**](Documentation~/simulation.md) | Fixed-tick loop: the same input gives the same result on every phone. Pause and game speed built in. |
| [**Json**](Documentation~/json.md) | Strict reader and writer for levels and saves. Every error names its line and column. |

**Interface and sound**

| Module | What you get |
|---|---|
| [**Popup**](Documentation~/popup.md) | Popup stack with animations, a blocker that covers the notch, and Android's back button. |
| [**RecyclingList**](Documentation~/recycling-list.md) | Lists and grids of hundreds of items for the cost of the rows on screen. |
| [**Herald**](Documentation~/herald.md) | Daily reward, offer, "rate us": one queue decides what opens by itself, and when. |
| [**Localization**](Documentation~/localization.md) | Texts by key, plural rules per language, and an editor window that finds what is missing. |
| [**Audio**](Documentation~/audio.md) | Sound cues tuned in assets, a fixed number of voices, crossfading music. |

**Live game**

| Module | What you get |
|---|---|
| [**Analytics**](Documentation~/analytics.md) | Log events once, choose the backend in one line. Firebase adapter included. |
| [**RemoteConfig**](Documentation~/remote-config.md) | Change values from a console, with limits and fallbacks. Firebase adapter included. |

## Why PocketKit

- **Take only what you need.** Each module is its own assembly, and modules do not depend on each other.
- **No forced libraries.** VContainer, UniTask and LitMotion are optional. Without one, its modules are left out instead of
  breaking your build.
- **Tested.** Over 300 tests, and the rules run against fakes instead of real audio, servers or clocks.
- **Hard to break.** A handler that throws, a missing translation or an offline console is logged, and the game goes on.

## Install

In Unity, open **Window → Package Manager → + → Install package from git URL** and paste:

```
https://github.com/akncn57/PocketKit.git#v0.1.0
```

Some modules need one more package:

| To use | Add |
|---|---|
| Popup | [LitMotion](https://github.com/annulusgames/LitMotion) |
| Herald | [UniTask](https://github.com/Cysharp/UniTask) |
| The ready-made dependency injection setup | [VContainer](https://github.com/hadashiA/VContainer) |

The exact lines to copy are in [Getting started](Documentation~/getting-started.md).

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

Version 0.1: used in a game in development. [iOS & Android](Documentation~/mobile.md) says what has been tried on a device
and what has not.

## License

[MIT](LICENSE.md). Use it in your own games, commercial ones too.
