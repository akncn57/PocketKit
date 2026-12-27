[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Popup

A stack of popups with animations, a dark blocker that covers the notch strips too, and the Android back button.

![The popup stack and its sorting orders](images/how-popup.gif)

| | |
|---|---|
| Assemblies | PocketKit.Popup, PocketKit.Popup.DI |
| Needs | LitMotion, uGUI; VContainer for the glue |
| Source | Runtime/Popup |

## What it is for

One popup is easy. The trouble starts with the second: a settings window opens over a pause window, taps fall through to the
game, two dark layers pile up, and the back button closes the wrong thing. `PopupSystem` takes care of that, and each popup
only knows its own content.

## How it works

1. Each popup is a **prefab** with its own script, and a **PopupData** asset that says how it opens and closes.
2. `Open` puts it on top of the stack, with a dark blocker behind it that catches taps.
3. If another popup was open, it hides and waits.
4. `Close` plays the close animation, destroys the popup and shows the one that waited, exactly as it was left.

## Step by step

**1. Put a `PopupSystem` in the scene.** Add the component to an object that fills your UI canvas. Popups appear under it.

**2. Write the popup**

```csharp
using System;
using PocketKit.Popup;
using UnityEngine;
using UnityEngine.UI;

public sealed class PausePopup : PopupBase
{
    [SerializeField] private Button _resume;

    public event Action Resumed;

    protected override void Awake()
    {
        base.Awake();   // the animations need it
        _resume.onClick.AddListener(() =>
        {
            Resumed?.Invoke();
            PopupSystem.Close(this);
        });
    }

    // Tapping outside, or Android's back button, presses Resume:
    protected override void OnBlockerTapped() => PressIfUsable(_resume);
}
```

**3. Make the prefab.** On its root: `CanvasGroup`, `Canvas`, `GraphicRaycaster` and `PausePopup`. A popup with an X button puts
it in the **Close Button** field and needs no code to close.

**4. Make the data.** `Create → Popup → Popup Data`. Set the prefab, turn on **Is Modal** and choose the animations. Scale
with 0.3 seconds is a good start.

**5. Open it**

```csharp
[SerializeField] private PopupSystem _popups;
[SerializeField] private PopupData _pauseData;

public void Pause()
{
    _clock.SetPaused(true);
    var popup = _popups.Open<PausePopup>(_pauseData);
    popup.Resumed += () => _clock.SetPaused(false);
}
```

**With VContainer**, register the system, and popups get `[Inject]`:

```csharp
builder.RegisterPopupSystem();   // PocketKit.Popup.DI; finds PopupSystem in the scope's scene
```

## Common mistakes

| What you see | Why |
|---|---|
| `Popup prefab '…' has no PausePopup on its root` | The script is on a child. It belongs on the prefab's root. |
| The popup opens but its buttons do not react | It has a `Canvas` of its own without a `GraphicRaycaster`. |
| A tap outside does nothing | **Is Modal** or **Close On Blocker Tap** is off, or the popup has no usable close button. |
| Android's back button does nothing | Nothing calls `HandleBack`. See [below](#android-back-button). |
| Text looks blurry or has no outline | The popup's canvas misses the TextMeshPro shader channels. See the details. |

## Details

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
