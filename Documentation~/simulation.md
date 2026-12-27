[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Simulation

Gameplay that gives the same result on every phone, whatever its frame rate: replays, solvers and tests run the same code as the game.

![30 and 120 FPS reach the same tick with the same result](images/how-simulation.gif)

| | |
|---|---|
| Assemblies | PocketKit.Simulation (VContainer glue: PocketKit.DI) |
| Needs | none; VContainer for the glue |
| Source | Runtime/Simulation, Runtime/DI |

## What it is for

In a normal `Update`, a fast phone runs the game code 120 times a second and a slow one 30 times, each with a different
`deltaTime`. Small differences add up, and the same play ends differently. Here gameplay runs in **ticks** of a fixed length,
so the same input gives the same result on every phone.

Use it for gameplay that must repeat exactly: puzzles, replays, a solver that checks levels, tests. A menu does not need it.

## How it works

1. `GameClock` collects the real time that passed and answers how many whole ticks are due: 0, 1 or a few.
2. `SimulationRunner` runs every system once per tick, in the order of their `Order`.
3. What is left over is less than a tick. The view reads it as `Alpha` and draws between the last two states, so movement
   stays smooth.

At 60 ticks a second, a phone with 30 FPS runs two ticks per frame, and one with 120 FPS runs a tick every other frame.

## Step by step

**1. Write a system**

```csharp
using PocketKit.Simulation;

public static class SystemOrder
{
    public const int Input = 0;
    public const int Movement = 100;   // leave gaps for new systems
    public const int Scoring = 200;
}

public sealed class BallSystem : ISimulationSystem
{
    private readonly float _step;

    public BallSystem(GameClock clock) => _step = (float)clock.TickDuration;

    public float Previous { get; private set; }
    public float Position { get; private set; }

    public int Order => SystemOrder.Movement;

    public void Tick(long tick)
    {
        Previous = Position;
        Position += 3f * _step;   // 3 units per second, never Time.deltaTime
    }
}
```

**2. Run it every frame**

```csharp
// With VContainer (PocketKit.DI). The numbers come from your tuning data:
builder.RegisterSimulation(tickRate: 60, maxTicksPerFrame: 5);
builder.RegisterSimulationSystem<BallSystem>();

// Without it:
var clock = new GameClock(tickRate: 60, maxTicksPerFrame: 5);
var runner = new SimulationRunner(clock);
runner.Add(new BallSystem(clock));
runner.Step(Time.unscaledDeltaTime);   // in Update
```

**3. Draw it**

```csharp
var x = Mathf.Lerp(_ball.Previous, _ball.Position, _clock.Alpha);
transform.position = new Vector3(x, 0f, 0f);
```

**4. Pause or speed it up**

```csharp
_clock.SetPaused(true);      // gameplay stops, the UI goes on
_clock.SetTimeScale(2f);     // twice as many ticks, each one the same length
```

**5. Test it without a scene**

```csharp
for (var i = 0; i < 600; i++)
    runner.RunTick();        // ten seconds of gameplay, at once
```

## Common mistakes

| What you see | Why |
|---|---|
| The result still differs between phones | A system reads `Time.deltaTime`, `UnityEngine.Random` or the position of a `Transform`. Use `TickDuration`, a seeded random and your own state. |
| Movement stutters | The view shows `Position` alone. Draw between `Previous` and `Position` with `Alpha`. |
| Gameplay slows down on a weak phone | A frame needed more than `maxTicksPerFrame` ticks, and the rest was dropped on purpose. |

## Details

- **Pause / game speed** live in `GameClock` instead of `Time.timeScale`, so UI keeps running while paused.
- **Long hitches** are capped at `maxTicksPerFrame`; the excess time is dropped.
- **`GameClock.Alpha`** (0–1) tells views how far they are into the next tick, for interpolation.
- **`SimulationRunner.RunTick()`** runs one tick without the clock: tests, replays, headless solvers.

`Order` is a plain int; each game defines its own constants.
If your simulation is a single pure class (no PocketKit reference), wrap it in one `ISimulationSystem` adapter.

`RegisterSimulation` also registers `SimulationTicker`, which steps the runner every frame on unscaled time. Without VContainer, call
`runner.Step(Time.unscaledDeltaTime)` yourself.
