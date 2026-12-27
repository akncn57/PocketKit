[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Popup

A stack of popups with animations, a dark blocker that covers the notch strips too, and the Android back button.

![The popup stack and its sorting orders](images/how-popup.gif)

| | |
|---|---|
| Assemblies | PocketKit.Popup, PocketKit.Popup.DI |
| Needs | LitMotion, uGUI; VContainer for the glue |
| Source | Runtime/Popup |

## Use

Stack-based popups for uGUI. The newest popup is on top; the one under it hides until the top one closes.
Popup knows no game code: each popup is a prefab with its own `PopupBase` subclass and a `PopupData` asset.

```csharp
public sealed class PausePopup : PopupBase
{
    [SerializeField] private Button _resume;

    protected override void OnBlockerTapped() => PressIfUsable(_resume);   // the way out is Resume, not X
}

var pause = _popups.Open<PausePopup>(_pauseData);
_popups.Close(pause);
```

```csharp
// In a LifetimeScope (PocketKit.Popup.DI). Popups spawn through the scope, so they get [Inject]:
builder.RegisterPopupSystem();                  // finds PopupSystem in the scope's hierarchy; or pass the instance
```

- **PopupData** (`Create → Popup → Popup Data`): prefab, open and close animation (type, duration, LitMotion
  `Ease`, magnitude), modal or not, close on blocker tap. Types: `None`, `Fade`, `Scale`, `Punch`, four slides.
  Magnitude is the slide offset in pixels (default 300) or the punch strength (default 0.2). Punch ignores the ease.
- **In code:** `PopupData.Create(prefab, open, close)` builds the data without an asset.
- **Motions** run on unscaled time (`MotionScheduler.UpdateIgnoreTimeScale`), so popups move while the game is paused.
  A close starts from wherever the open animation was. `None` finishes at once.
- **Stack:** a covered popup is hidden through its `CanvasGroup`, not `SetActive`, so it comes back exactly as
  left (scroll position, typed text). Closing a popup that is not on top uncovers nothing.
- **Blocker:** each modal gets its own full-screen dark image, sized to the root canvas (notch strips included),
  not the safe-area container. A covered popup's blocker is hidden too, so only one dark layer is on screen.
  The blocker goes the moment closing starts, so the background is usable during the close animation.
- **Sorting:** blockers and popups with their own `Canvas` get override sorting orders: first blocker
  `_baseSortingOrder` (100), its popup +1, the next blocker +2, its popup +3. Graphics on different canvases
  cannot be ordered by hierarchy, so without this taps go to whichever ranks higher.
- **Closing:** the player may close a popup only while its close button is shown, active and interactable.
  No button, or a hidden or greyed-out one, means the popup ends on its own terms (a reward, a tutorial step).
  `OnCloseButtonClicked` is the place for per-popup cleanup; call base to close.
- **Blocker tap** (`CloseOnBlockerTap`) calls `OnBlockerTapped`, which presses the close button by default.
- **Events:** `Opened` / `Closed` on `PopupSystem` for sounds and analytics; `HasModalOpen` to block non-UI input.
- **Errors:** `Open` throws if the data has no prefab or the prefab has no matching `PopupBase` on its root.
- **Without VContainer** popups spawn with plain `Instantiate`; `SetFactory(IPopupFactory)` swaps that.
- The shared popup look (own `Canvas` + `GraphicRaycaster`, `CanvasGroup`, panel, title, close button) belongs in a
  base prefab in the game; each popup is a variant that adds its subclass. TextMeshPro on popup canvases needs
  TexCoord1, Normal and Tangent in the canvas' additional shader channels.
- Popups are spawned and destroyed, not pooled.

## Android back button

Unity reports Android's back button as the Escape key. `HandleBack` gives it to the popup on top:

```csharp
// In your input code (Input System):
if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !_popups.HandleBack())
    ShowQuitQuestion();   // nothing was open
```

- It closes the popup only if the player could close it anyway, like a tap on the dark overlay; override `OnBackPressed`
  for a popup with its own way out.
- It returns true while any popup is open, even one that refuses to close, so the game behind does not act on the press.
