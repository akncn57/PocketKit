[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# EventBus

Systems tell each other what happened without knowing each other: the score reacts to `UnitDiedEvent`, the unit never hears of the score.

![One event reaches three listeners, one of which fails](images/how-eventbus.gif)

| | |
|---|---|
| Assemblies | PocketKit.Events |
| Needs | none |
| Source | Runtime/EventBus |

## Use

```csharp
public readonly struct UnitDiedEvent : IGameEvent
{
    public readonly int UnitId;
    public UnitDiedEvent(int unitId) => UnitId = unitId;
}

_subscription = _eventBus.Subscribe<UnitDiedEvent>(e => Debug.Log(e.UnitId));
_eventBus.Publish(new UnitDiedEvent(42));
_subscription.Dispose(); // unsubscribe
```

- Events are structs, so publishing does not allocate.
- Handlers may subscribe or unsubscribe while an event is being published.
- A throwing handler never stops the others. `new EventBus(Debug.LogException)` logs it;
  `new EventBus()` rethrows it after every handler ran (useful in tests).

## With VContainer

```csharp
builder.RegisterEventBus();   // IEventBus; throwing handlers are logged with Debug.LogException
```
