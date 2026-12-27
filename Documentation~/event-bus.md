[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# EventBus

Systems tell each other what happened without knowing each other: the score reacts to `UnitDiedEvent`, the unit never hears of the score.

![One event reaches three listeners, one of which fails](images/how-eventbus.gif)

| | |
|---|---|
| Assemblies | PocketKit.Events |
| Needs | none |
| Source | Runtime/EventBus |

## What it is for

When an enemy dies, the score goes up, a sound plays and a quest moves on. Without a bus the enemy has to know the score, the
sound and the quest. With a bus the enemy says "I died" once, and whoever cares listens. You can add or remove a listener
without touching the enemy.

Use it when **one thing happens and several systems react**. For one system asking another for something, a normal method
call is clearer.

## How it works

1. An event is a small struct that says what happened, in the past tense: `UnitDiedEvent`.
2. A system calls `Subscribe` with the method to run, and keeps the subscription it gets back.
3. Another system calls `Publish`. Every subscriber runs right away, in the order they subscribed.
4. Disposing the subscription stops it.

## Step by step

**1. Describe the event**

```csharp
using PocketKit.Events;

public readonly struct UnitDiedEvent : IGameEvent
{
    public readonly int UnitId;
    public readonly int Reward;

    public UnitDiedEvent(int unitId, int reward)
    {
        UnitId = unitId;
        Reward = reward;
    }
}
```

**2. Make one bus for the game**

```csharp
builder.RegisterEventBus();                      // with VContainer (PocketKit.DI)
var events = new EventBus(Debug.LogException);   // without it: create it once and pass it to who needs it
```

**3. Listen**

```csharp
public sealed class Score : IDisposable
{
    private readonly IDisposable _subscription;

    public int Total { get; private set; }

    public Score(IEventBus events) => _subscription = events.Subscribe<UnitDiedEvent>(OnUnitDied);

    public void Dispose() => _subscription.Dispose();   // stop listening

    private void OnUnitDied(UnitDiedEvent died) => Total += died.Reward;
}
```

**4. Tell**

```csharp
_events.Publish(new UnitDiedEvent(unitId: 42, reward: 10));
```

## Common mistakes

| What you see | Why |
|---|---|
| A handler runs twice | It subscribed twice, often because an object was opened again without disposing its first subscription. |
| `MissingReferenceException` in a handler | The object was destroyed but still listens. Dispose the subscription in `OnDestroy`. |
| Nobody hears the event | It was published before anyone subscribed. Events are not kept for later. |

## Details

- Events are structs, so publishing does not allocate.
- Handlers may subscribe or unsubscribe while an event is being published.
- A throwing handler never stops the others. `new EventBus(Debug.LogException)` logs it;
  `new EventBus()` rethrows it after every handler ran (useful in tests).
- `RegisterEventBus()` logs throwing handlers with `Debug.LogException`.
