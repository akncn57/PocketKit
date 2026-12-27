[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Herald

A mobile game's menu wants to open five things at once: the daily reward, an offer, "rate us". Herald opens them one at a time, in one order, within limits set in one asset.

![Screens open one at a time in the order of the lineup](images/how-herald.gif)

| | |
|---|---|
| Assemblies | PocketKit.Herald, PocketKit.Herald.DI |
| Needs | UniTask; VContainer for the glue |
| Source | Runtime/Herald |

## What it is for

The player opens the menu, and the daily reward, an offer and "rate us" all want to appear. Without a queue they open on top of
each other, or each feature checks all the others. Here each feature only answers two questions, "do you have something to
show?" and "show it", and the order and the limits live in one asset.

## How it works

1. The player reaches the menu, and a **visit** begins.
2. Herald goes through the **lineup** from the top and opens the first act that is allowed and ready.
3. It waits until the player closes that screen, then starts from the top again.
4. When nothing is left, it stops. Each act opens at most once per visit.

There are two kinds of act. A **Reward** is the player's own, so it always opens. A **Promo** is something you want to show, so
it has limits: how many per visit, how often, how many times in all.

## Step by step

**1. Write an act for each screen.** `ShowAsync` must end when the screen is closed:

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using PocketKit.Herald;
using PocketKit.Popup;

public sealed class DailyRewardAct : IHeraldAct
{
    private readonly PopupSystem _popups;
    private readonly PopupData _data;
    private readonly DailyRewards _rewards;   // your own class

    public DailyRewardAct(PopupSystem popups, PopupData data, DailyRewards rewards)
    {
        _popups = popups;
        _data = data;
        _rewards = rewards;
    }

    public string Id => "daily.reward";       // the same as in the lineup

    public UniTask<bool> IsReadyAsync(CancellationToken token) => UniTask.FromResult(_rewards.CanClaim);

    public async UniTask ShowAsync(CancellationToken token)
    {
        var popup = _popups.Open(_data);
        var closed = new UniTaskCompletionSource();

        void OnClosed(PopupBase other)
        {
            if (other == popup)
                closed.TrySetResult();
        }

        _popups.Closed += OnClosed;

        try
        {
            await closed.Task.AttachExternalCancellation(token);
        }
        finally
        {
            _popups.Closed -= OnClosed;
        }
    }
}
```

**2. Say when the screen is free**

```csharp
public sealed class MenuStage : IHeraldStage, IDisposable
{
    private readonly PopupSystem _popups;

    public MenuStage(PopupSystem popups)
    {
        _popups = popups;
        _popups.Closed += OnClosed;
    }

    public bool IsFree => _popups.OpenCount == 0;
    public event Action BecameFree;

    public void Dispose() => _popups.Closed -= OnClosed;

    private void OnClosed(PopupBase popup)
    {
        if (IsFree)
            BecameFree?.Invoke();
    }
}
```

**3. Make the lineup.** `Create → Herald → Lineup`, then add the entries in the order they should open:

| Id | Kind | Cooldown | Max shows |
|---|---|---|---|
| `daily.reward` | Reward | | |
| `starter.offer` | Promo | 24 hours | 5 |
| `rate.us` | Promo | 72 hours | 3 |

**4. Register it in the menu's scope** (PocketKit.Herald.DI)

```csharp
builder.Register<MenuStage>(Lifetime.Singleton).As<IHeraldStage>();
builder.Register<DailyRewardAct>(Lifetime.Singleton).As<IHeraldAct>().WithParameter(_dailyRewardData);
builder.RegisterHerald(_lineup);   // a visit begins when the scope starts
```

## Common mistakes

| What you see | Why |
|---|---|
| A promo never opens on the first launch | On purpose: promos start on the second visit. Change **First Promo Visit** in the lineup. |
| Only one promo opens | **Max Promos Per Visit** is 1 by default. |
| The next screen opens on top of the first | `ShowAsync` ended too early. It must wait until the screen is closed. |
| Nothing opens | `IsFree` is false, or it turned true without `BecameFree` being raised. |
| A warning says an act is not in the lineup | The act's `Id` and the lineup's entry are not written the same. |

## Details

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
