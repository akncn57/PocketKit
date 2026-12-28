[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# RedDots

The red dot on a button that says "something is waiting here", and on every button that leads there.

![A lit path lights the button above it, which counts everything under it](images/how-reddots.gif)

| | |
|---|---|
| Assemblies | PocketKit.RedDots, PocketKit.RedDots.DI |
| Needs | VContainer for the glue |
| Source | Runtime/RedDots |

## What it is for

A reward waits in a tab of a popup behind a menu button. All three need a dot, and all three must lose it when the reward is
taken. Without a shared place, the menu button has to know every feature behind it. Here the feature lights one path, and the
buttons watch paths.

## How it works

Paths are a tree, written with dots. When `shop.gift` is lit, so is `shop`:

```
shop              2   the menu button
  shop.gift       1   the gift tab
  shop.offers     1   the offers tab
```

A button hears only when the count of its own path changes. Nothing runs per frame.

## Step by step

**1. Register the board** (PocketKit.RedDots.DI)

```csharp
builder.RegisterRedDots();      // the app's scope, so dots stay across scenes
builder.BindRedDots();          // each scene's scope: connects the RedDot components in it
```

**2. Light a path from the feature that knows**

```csharp
_gift = _board.AddFlag("shop.gift");

_gift.IsLit = true;             // or a number: _gift.Count = 3;
_gift.IsLit = false;            // taken
```

**3. Add `RedDot` to the button.** Set **Path** to `shop` and drag the dot's image into **Dot**.

For a number on the dot, listen to `CountChanged`:

```csharp
_dot.CountChanged += count => _label.text = count.ToString();
```

## Common mistakes

| What you see | Why |
|---|---|
| A dot in a list row or a popup stays dark | It was made after the scope was built. Call `dot.Bind(board, "shop.gift")` when you make it. |
| The dot comes back in the next scene | The flag is still lit. Dispose what `Add` gave you, or call `Remove`, when the feature goes. |
| `ArgumentException` about an empty part | A path must not begin or end with a dot or have two in a row. |
| `shop` does not light for `shops.gift` | Whole parts count, not letters. |

## Details

- **`Count(path)`** sums everything on the path and under it; `""` counts all. `IsLit` is a count above 0.
- **`Watch(path, onCount)`** calls at once and then on each change. Dispose the result to stop.
- **`IRedDotSource`** is for a feature that wants to keep its own count; `RedDotFlag` is the ready-made one.
- **A watcher that throws** is logged, and the others still hear.
- **The app icon's number** on iOS is something else; this module only knows your buttons.
- Without VContainer: `new RedDotBoard()`, and `dot.Bind(board)` for each dot.
