[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Simulation

Gameplay that gives the same result on every phone, whatever its frame rate: replays, solvers and tests run the same code as the game.

![30 and 120 FPS reach the same tick with the same result](images/how-simulation.gif)

| | |
|---|---|
| Assemblies | PocketKit.Simulation (VContainer glue: PocketKit.DI) |
| Needs | none; VContainer for the glue |
| Source | Runtime/Simulation, Runtime/DI |

## Use

Fixed-step, deterministic loop. `GameClock` turns real frame time into whole ticks; the simulation
never sees the frame delta, so the same commands on the same ticks always give the same result.

- **Pause / game speed** live in `GameClock` instead of `Time.timeScale`, so UI keeps running while paused.
- **Long hitches** are capped at `maxTicksPerFrame`; the excess time is dropped.
- **`GameClock.Alpha`** (0–1) tells views how far they are into the next tick, for interpolation.
- **`SimulationRunner.RunTick()`** runs one tick without the clock: tests, replays, headless solvers.

```csharp
public static class SystemOrder
{
    public const int Input = 0;
    public const int Movement = 100;
    public const int Scoring = 200;    // leave gaps for new systems
}

public sealed class MovementSystem : ISimulationSystem
{
    public int Order => SystemOrder.Movement;

    public void Tick(long tick)
    {
        // One fixed step. Length: GameClock.TickDuration.
    }
}
```

`Order` is a plain int; each game defines its own constants.
If your simulation is a single pure class (no PocketKit reference), wrap it in one `ISimulationSystem` adapter.

## With VContainer

```csharp
builder.RegisterSimulation(tickRate: 60, maxTicksPerFrame: 5);   // values from your tuning data, not literals
builder.RegisterSimulationSystem<MovementSystem>();
builder.RegisterSimulationSystem<ScoringSystem>();
```

This also registers `SimulationTicker`, which steps the runner every frame on unscaled time. Without VContainer, call
`runner.Step(Time.unscaledDeltaTime)` yourself.
