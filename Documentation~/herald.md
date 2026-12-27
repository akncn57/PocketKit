[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Herald

A mobile game's menu wants to open five things at once: the daily reward, an offer, "rate us". Herald opens them one at a time, in one order, within limits set in one asset.

![Screens open one at a time in the order of the lineup](images/how-herald.gif)

| | |
|---|---|
| Assemblies | PocketKit.Herald, PocketKit.Herald.DI |
| Needs | UniTask; VContainer for the glue |
| Source | Runtime/Herald |

## Use

Everything that opens by itself when the player reaches the menu (daily reward, season pass reward,
offers, "rate us") goes through one queue: the ready ones open one at a time, in the lineup's order,
and only while the screen is free. Herald never knows the screens; each feature writes its own act.

```csharp
public sealed class DailyRewardAct : IHeraldAct
{
    public string Id => "daily.reward";                     // matches the lineup entry

    public UniTask<bool> IsReadyAsync(CancellationToken token) => UniTask.FromResult(_rewards.CanClaim);

    public async UniTask ShowAsync(CancellationToken token)
    {
        await _popup.ShowAsync(token);                       // ends when the screen closes
    }
}

public sealed class MenuStage : IHeraldStage                  // the game says when the screen is free
{
    public bool IsFree => !_menu.AnyPanelOpen && !_menu.Leaving;
    public event Action BecameFree;
}
```

```csharp
// In the menu LifetimeScope (PocketKit.Herald.DI):
builder.Register<MenuStage>(Lifetime.Singleton).As<IHeraldStage>();
builder.Register<DailyRewardAct>(Lifetime.Singleton).As<IHeraldAct>();
builder.RegisterHerald(lineup);                              // begins a visit when the scope starts
```

- **Lineup** (`Create → Herald → Lineup`): the order is the list order. Each entry has an id, a kind
  (`Reward`, `Promo`), on/off, and for promos a cooldown in hours and a show limit (0 = no limit).
  Global: promos per visit (1), first visit with promos (2; the first launch has none), how long an act
  may take to answer (3 s), the gap between two acts (0.3 s). `HeraldLineup.Create` builds one in code.
- **Each turn starts over:** the first allowed and ready act opens. Acts that were not ready are asked
  again every turn, since one reward may make the next one ready.
- **Once per visit:** an act that was shown does not open again in the same visit.
- **Reward** opens on every visit it is ready and is never written to memory; the act knows what was claimed.
- **Promo** is counted the moment it opens, so it counts even if the app is closed on top of it.
- **Failures:** an act that answers too late is skipped for that visit; a throwing check is logged and
  skipped; a throwing screen is logged and the queue goes on. An act that cancels its own check is skipped
  for the visit, one that cancels its own screen counts as closed; only disposing the queue stops it.
  A throwing `Showing` listener is logged and does not stop the queue or the other listeners.
- **Memory:** visit count and promo history. `PlayerPrefsHeraldMemory` (default, key `herald`, JSON);
  register your own `IHeraldMemory` to use the game's save system. `IHeraldClock` is optional too.
- Without VContainer, build `new HeraldQueue(lineup, acts, stage, memory, clock)` yourself, call
  `BeginVisit()` when the player arrives and `Dispose()` when the menu goes.
