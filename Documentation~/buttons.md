[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Buttons

A button in one line of code: its text, its look, its press animation and what it does.

![A button built line by line, where a double tap counts once](images/how-buttons.gif)

| | |
|---|---|
| Assemblies | PocketKit.Buttons, PocketKit.Buttons.DI |
| Needs | LitMotion, TextMeshPro (VContainer for the glue) |
| Source | Runtime/Buttons |

## What it is for

Every button in a game needs the same things: a text, a small press animation, a click sound, and no second purchase when
the player taps twice. Here you say them once, when the button is made.

Use it for **buttons that depend on data**: the answers of a dialog, the languages in the settings, the offers of a shop.

## How it works

1. `Create(parent)` starts a button, and each call after it is one choice.
2. `Build()` makes it, from your prefab or as a plain box.
3. A tap plays the animation and calls your `OnClick`. A second tap within the cooldown is not a click.

## Step by step

**1. Make the factory**

```csharp
// With VContainer (PocketKit.Buttons.DI):
builder.RegisterButtons(_buttonPrefab);

// Without it:
var buttons = new ButtonFactory(_buttonPrefab);
```

The prefab is a normal uGUI button with a TextMeshPro text in it. Without a prefab you get a plain box, which is enough for
a prototype.

**2. Make a button**

```csharp
var play = _buttons.Create(_menu)
    .Text("Play")
    .Animation(ButtonAnimation.Bounce)
    .OnClick(StartGame)
    .Build();
```

What you do not choose stays as the prefab has it. There is also `TextColor`, `FontSize`, `Size`, `Color`, `Sprite`, `Icon`,
`Cooldown` and `Prefab`, for a button that looks different from the rest.

**3. Change it later**

```csharp
play.SetText("Continue");
play.Interactable = false;
```

**4. One click sound for all of them**

```csharp
_buttons.Clicked += _ => _sounds.Play(_clickCue);
```

## Animations

| | While it is held | After |
|---|---|---|
| `Scale` | shrinks | goes straight back |
| `Bounce` | shrinks | swings back past its size |
| `Punch` | stays still | shakes when it is clicked |
| `None` | stays still | stays still |

## Common mistakes

| What you see | Why |
|---|---|
| Nothing happens on a tap | The scene has no `EventSystem`, or the canvas has no `GraphicRaycaster`. |
| A double tap still counts twice | The listener is on the `onClick` of Unity's `Button`. Use `OnClick` or `PocketButton.Clicked`. |
| "has no icon to change" | The prefab has no picture for it. Put a `PocketButton` on the prefab and set its **Icon**. |
| The corners are not round | A plain box has no sprite. Give it one with `Sprite`, or use a prefab. |

## Details

- **Your own buttons:** put `PocketButton` on any button in a scene or a prefab to get the animation and the cooldown there.
- **Cooldown** is 0.2 seconds unless chosen, in real time, so it also works while the game is paused. 0 counts every tap.
- **Listeners:** the factory's `Clicked` comes first, then each `OnClick` in order. One that throws is logged, and the others
  still run.
- **Pause:** animations run on unscaled time.
- **Turned off while held:** the button comes back in its full size.
- **Building twice** makes two buttons with the same choices.
