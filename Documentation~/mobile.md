[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Mobile notes

PocketKit is made for iOS and Android games. It has no native plugins and no code of its own per platform.

## What has been tried

- **Android:** EventBus, Simulation, Json and Popup ran on a device inside a game (IL2CPP, ARM64).
- **iOS, and the other modules on a device:** not tried yet. Nothing in the code is known to stand in the way. If you find
  something, please open an issue.

## Good to know

- **Code stripping:** classes the kit registers in VContainer keep their constructors under high managed stripping. Your
  own classes are up to you: mark their constructors `[Inject]`.
- **Back button:** see [Popup](popup.md#android-back-button).
- **Audio device changes:** see [Audio](audio.md#headphones-and-bluetooth).
- **Notch and home indicator:** a popup's dark blocker covers the whole screen even when the popups sit in a safe area.
- **Pause:** gameplay stops through `GameClock`, not `Time.timeScale`, so menus keep moving.
- **Firebase:** each platform needs its own config file (`google-services.json`, `GoogleService-Info.plist`). Never commit
  them to a public repository.
