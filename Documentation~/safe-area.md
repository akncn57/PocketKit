[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# SafeArea

One component that keeps your interface clear of the notch, the rounded corners and the home indicator.

![The buttons move out from under the notch, and fit again when the screen turns](images/how-safearea.gif)

| | |
|---|---|
| Assemblies | PocketKit.SafeArea |
| Needs | |
| Source | Runtime/SafeArea |

## What it is for

A button under the notch cannot be pressed. Most safe area scripts sit on every panel and check the screen in each `Update`.
This one sits once on the canvas, fits all its areas, and works only when the screen changes.

## Step by step

**1. Make the areas.** In your canvas, put everything that must stay clear under a rectangle called "Safe Area". Backgrounds
stay outside of it, so they still fill the screen:

```
Canvas                  SafeAreaFitter
  Background
  Static                (a nested canvas)
    Safe Area
  Dynamic               (a nested canvas)
    Safe Area
```

**2. Add `SafeAreaFitter`** to the root canvas and drag both Safe Area rectangles into **Areas**. That is all.

## Common mistakes

| What you see | Why |
|---|---|
| The area is moved twice or too small | Its parent does not cover the whole screen. Every parent up to the canvas has to be stretched. |
| Nothing changes when the screen does | The component must be on the **root** canvas; only that one is resized with the screen. |
| The notch side is wrong after turning a landscape phone around | The screen kept its size, so nothing told the component. Call `Refit()`. |

## Details

- **When it fits:** when enabled, and when the root canvas changes size. There is no `Update`, and nothing is allocated.
- **`Refit()`** fits again at once. Only games that allow both landscape sides need it.
- **`SafeAreaFitter.Fit(rect, safeArea, width, height)`** does the same for one rectangle, for interfaces made in code.
- Popups have their own rule: see [Popup](popup.md) for the blocker that covers the notch.
