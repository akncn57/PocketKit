# PocketKit

[![Tests](https://github.com/akncn57/PocketKit/actions/workflows/tests.yml/badge.svg)](https://github.com/akncn57/PocketKit/actions/workflows/tests.yml)
![Unity 6](https://img.shields.io/badge/Unity-6000.0%2B-black)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE.md)

The parts every mobile game needs and nobody wants to write twice: popups, recycling lists, a deterministic game loop,
localization, audio, analytics and remote config. Small Unity modules for **iOS and Android** that work on their own or
together.

## Modules

| Module | What it does | Needs |
|---|---|---|
| [EventBus](Documentation~/event-bus.md) | Typed events between systems, no allocation per publish | nothing |
| [Simulation](Documentation~/simulation.md) | Fixed-tick, deterministic loop with pause and game speed | nothing |
| [Json](Documentation~/json.md) | Strict JSON with line and column in every error | nothing |
| [Popup](Documentation~/popup.md) | Popup stack with animations, blocker and back button | uGUI, LitMotion |
| [RecyclingList](Documentation~/recycling-list.md) | Long scroll lists and grids that reuse their cells | uGUI |
| [Herald](Documentation~/herald.md) | One queue for screens that open by themselves | UniTask |
| [Localization](Documentation~/localization.md) | Texts by key, plural rules, translation window | TextMeshPro |
| [Audio](Documentation~/audio.md) | Sound cues, limited voices, crossfading music | nothing |
| [Analytics](Documentation~/analytics.md) | Events and player properties for any backend | optional Firebase |
| [RemoteConfig](Documentation~/remote-config.md) | Console values with limits and fallbacks | optional Firebase |

[VContainer](https://github.com/hadashiA/VContainer) registration is included for most modules and optional everywhere.

## Install

**Window → Package Manager → + → Install package from git URL**

```
https://github.com/akncn57/PocketKit.git#v0.1.0
```

This gives you every module that needs no extra library. For Popup
([LitMotion](https://github.com/annulusgames/LitMotion)), Herald ([UniTask](https://github.com/Cysharp/UniTask)) and the
VContainer registration, add those packages too: [Getting started](Documentation~/getting-started.md) has the lines to copy.

## A taste

```csharp
public readonly struct LevelWonEvent : IGameEvent
{
    public readonly int Stars;
    public LevelWonEvent(int stars) => Stars = stars;
}

public sealed class WinFlow : IDisposable
{
    private readonly IDisposable _subscription;

    public WinFlow(IEventBus events, PopupSystem popups, ISoundPlayer sounds, WinAssets assets)
    {
        _subscription = events.Subscribe<LevelWonEvent>(won =>
        {
            sounds.Play(assets.WinCue);
            popups.Open<WinPopup>(assets.WinPopup).Show(won.Stars);
        });
    }

    public void Dispose() => _subscription.Dispose();
}
```

`WinFlow`, `WinAssets` and `WinPopup` are the game's; the rest is PocketKit.

## Guide

- [Getting started](Documentation~/getting-started.md): install, reference, register
- [All modules](Documentation~/index.md): how each one is used, with examples
- [Architecture](Documentation~/architecture.md): how the package is built and why
- [Mobile notes](Documentation~/mobile.md): iOS and Android, and what has been tried on a device

## License

[MIT](LICENSE.md)
