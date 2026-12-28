[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Notifications

Local notifications for a closed game: each feature says what it would send, one asset decides what goes out.

![Three wishes go through the rules, and two reach the plan](images/how-notifications.gif)

| | |
|---|---|
| Assemblies | PocketKit.Notifications, PocketKit.Notifications.Mobile, PocketKit.Notifications.DI, PocketKit.Notifications.Editor |
| Needs | Unity's Mobile Notifications (`com.unity.mobile.notifications` 2.4 or newer) for real phones; VContainer for the glue |
| Source | Runtime/Notifications, Editor/Notifications |

## What it is for

The daily reward, an event that ends and a finished oven all want to call the player back. If each one schedules for itself, the
player gets five in a day, one at 3 AM, and turns them all off. Here the features only make wishes, and the limits live in
one place.

## How it works

1. The player leaves the game. Every **source** is asked what it would send, from the state it is in now.
2. The **planner** drops what is too soon or too much, and moves what falls in the quiet hours to the morning.
3. The phone gets the plan.
4. The player comes back, and everything still planned is taken back. A tapped notification tells the game what it was.

## Step by step

**1. Install** `com.unity.mobile.notifications` from the Package Manager. In **Project Settings → Mobile Notifications**, add a small
icon for Android, and turn on **Reschedule on Device Restart** so the plan survives a restart of the phone.

**2. Make the rules:** `Create → Notifications → Rules`. The defaults: at 19:00, quiet from 22 to 10, one a day, not within 4 hours of
leaving, 6 days of ordinary ones and nothing after 30.

**3. Write a source for each feature**

```csharp
public sealed class DailyRewardNotifications : INotificationSource
{
    public void Collect(NotificationTimes times, List<NotificationNote> notes)
    {
        notes.Add(new NotificationNote("daily.reward", times.OnDay(1), "Your reward is here", "Come and get it!")
        {
            Data = "rewards",       // comes back when it is tapped
        });
    }
}
```

**4. Register it** (PocketKit.Notifications.DI)

```csharp
// The app's scope:
builder.RegisterNotifications(_rules, () => MobileNotificationPhone.Create(_rules));

// Every scene the player can leave from:
builder.Register<DailyRewardNotifications>(Lifetime.Singleton).As<INotificationSource>();
builder.UseNotificationSources();
```

**5. Ask for the permission** at a good moment, for example after the first reward. Without it nothing goes out:

```csharp
if (_notifications.Permission == NotificationPermission.NotAsked)
    _notifications.AskPermission(isGranted => { });
else if (_notifications.Permission == NotificationPermission.Blocked)
    _notifications.OpenSettings();              // the phone asks no more
```

**6. Open the right screen**

```csharp
_notifications.Opened += OpenTapped;            // while the game runs
OpenTapped();                                   // and once at the start

void OpenTapped()
{
    var opened = _notifications.TakeOpened();   // null when there is none

    if (opened != null)
        Open(opened.Data);
}
```

## Something that is done in two hours

The rules are made for "come back tomorrow": nothing within 4 hours, one a day. A note for something short the player waits for
steps over both:

```csharp
notes.Add(new NotificationNote("oven.done", times.ToLocal(_oven.DoneAtUtc), "The oven is done", "Your bread is ready.")
{
    MinAway = TimeSpan.Zero,        // in place of the 4 hours
    IgnoresDailyLimit = true,       // on top of the day's one, which still goes out
});
```

The quiet hours still hold: an oven done at 2 AM tells the player at 10. If several may be done in one night, send one note for
all of them, or they arrive together in the morning.

## Common mistakes

| What you see | Why |
|---|---|
| Nothing arrives | No permission, `Enabled` is false, or the scene has no `UseNotificationSources()`. |
| A note is missing from the plan | It is within `MinAway`, another one took the day, or it is after `Ordinary Days`. Look at `Plan()`. |
| `MobileNotificationPhone` does not exist | Unity's package is missing or older than 2.4, so the Mobile assembly is left out. |
| Android shows a white square | The small icon is missing: set its id in the rules. |
| It is some minutes late on Android | On purpose. Exact times need a permission that Google Play keeps for alarm clocks and calendars. |

## Details

- **Times** are the player's local time. `times.OnDay(1)` is tomorrow at the rules' hour, `LastBefore` and `FirstAfter` find the
  best evening around a UTC moment, `ToLocal` turns UTC into local.
- **`Priority`** decides who gets the day. **`OnceKey`** is for news told only once. **`Until`** drops a note the quiet hours would
  push past its end. **`IsRecall`** marks the ones that call back a player who has been away for long.
- **After a restart of the phone** Android forgets the plan, and Unity's package puts it back. That needs a permission the manifest of
  another SDK may remove. The Editor assembly adds it to the app's own manifest during the build, only when the package asks for it.
- **In the editor** `EditorNotificationPhone` stands in and keeps what would be scheduled. `SendTest` sends one note soon after
  you leave, for a debug panel on a real phone.
- **iOS** asks for the permission only once and keeps at most 64 planned notifications per app.
- **Memory:** PlayerPrefs, key `pocketkit.notifications`. Register your own `INotificationMemory` to use the game's save system.
