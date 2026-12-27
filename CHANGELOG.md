# Changelog

## [0.2.0] - 2026-12-27

- Animated drawings of how the modules work.
- Demo sample: a list of 1,000 rows, stacked popups and four languages on one screen.
- `PopupData.Create` builds popup data in code.
- `PopupSystem` without a container spawns popups under itself.

## [0.1.0] - 2026-12-26

First public version.

- Modules: EventBus, Simulation, Json, Popup, RecyclingList, Herald, Localization, Audio, Analytics, RemoteConfig.
- Modules whose library is not installed are left out instead of failing to compile.
- `PopupSystem.HandleBack` for Android's back button.
- Music and loops start again after the audio device changes.
