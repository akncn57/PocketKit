# Changelog

## [0.4.0] - 2026-12-28

New

- TrustedTime module: the time from a server, so timers cannot be skipped with the phone's clock. Works offline and says so, notices
  a clock that was set back, and has one turn of the day for daily things.
- SafeArea module: one component keeps a canvas clear of the notch, without `Update`.
- Notifications module: local notifications for iOS and Android with quiet hours, a daily limit, and the tap that opened the game. Needs
  Unity's Mobile Notifications package for real phones.
- RedDots module: dots on buttons from a tree of paths, with counts.

Changed

- The package now lists Unity's built-in web request module as a dependency; TrustedTime uses it.

## [0.3.0] - 2026-12-28

New

- Save module: saves are replaced only when the new one is complete, keep a backup and can be upgraded from old versions.
  By @wazzapsenk.
- Buttons module: makes buttons in code with a text, a look, a press animation and a cooldown against double taps.
  By @wazzapsenk.
- Every module page now explains its module step by step, with an animation and the common mistakes.

Fixed

- `PopupSystem`: a listener of `Opened` or `Closed` that throws is logged and no longer leaves the blocker on the screen.
- `PopupSystem`: an open popup the game destroys itself takes its blocker with it and uncovers the popup under it.
- A popup covered while its open animation runs stays hidden.
- Plural rules for Arabic, Hebrew, Hindi, Icelandic, Latvian, Lithuanian, Romanian and Slovenian, and for Danish
  fractions. The Localization window now asks for all forms of these languages, and its preview shows each of them.

The fixes are by @metinkrhsn.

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
