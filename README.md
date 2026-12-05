# MWM Tick Scheduler

Install `package.json` through **Window > Package Manager > Install package from disk**. Game assemblies with assembly definitions reference `Mwm.Tick` for `ITickable` and `TickScheduler`, and `Mwm.Tick.Unity` for `GameTick` and `FixedTickDriver`. The C# namespace is `Mwm.Tick`.

## Use the game-wide scheduler

Unity starts one game-wide driver before the first scene's `Awake` and keeps it across scene loads. Implement `ITickable` on the consumer and register from `OnEnable`.

```csharp
private const int RefreshIntervalMilliseconds = 100;

private void OnEnable() => GameTick.Register(this, intervalMilliseconds: RefreshIntervalMilliseconds);
private void OnDisable() => GameTick.Unregister(this);
```

The global driver uses the default adaptive budget. To tune it in game code, call `GameTick.ConfigureFrameBudget` and set `GameTick.MaxIntervalCallbacksPerStep`.

### Upgrade from the bootstrap sample

Remove the imported **Shared View Ticks** scripts and the `GameTickBootstrap` component from scenes or prefabs. Replace `using Mwm.Tick.Samples;` with `using Mwm.Tick;` and update assembly references as above. Move any custom settings from the old bootstrap driver to the global configuration calls.

## Use a scene-local scheduler

Add a `FixedTickDriver` to the scene and pass its `Scheduler` to consumers from the scene bootstrap or prefab factory before activation. Each driver uses Unity's current `Time.fixedDeltaTime` and follows scaled game time. Disabling a driver pauses its scheduler.

For a custom simulation loop, create a `TickScheduler` with the initial fixed step in seconds and call `Advance(stepSeconds)` once per step.

## Set the interval and cap

`GameTick.Register(this)` defaults to `TickPriority.Deferrable`. Even with no requested interval, a deferrable callback can wait until a later rendered frame. Use `GameTick.Register(this, priority: TickPriority.Critical)` for work that must run every fixed step. With a positive interval, critical callbacks run on the fixed step when they become due and skip automatic staggering.

The driver shares one wall-clock budget across all fixed steps in a rendered frame. It reduces that budget toward its configured minimum as smoothed frame time rises above the target. The defaults are 50 FPS and a budget between 0.25 ms and 2 ms. The oldest due deferrable work receives at least one attempt per rendered frame that has a fixed step. Callbacks already running finish, so a single expensive callback can overrun the budget. Overload can increase latency. The scheduler coalesces missed repetitions and gives the callback its actual elapsed game time.

Direct calls to `TickScheduler.Register(tickable)` retain every-step critical behavior. Direct calls with a positive interval default to deferrable. A custom simulation loop can pass a budget check to `Advance`.

- Use a critical registration with an interval of `0` for work that must run on every fixed step.
- Use `Register(tickable, intervalMilliseconds: 100)` to spread callbacks of the same interval across their first period. At Unity's 20 ms fixed step, ten registrations at 100 ms made together land two per fixed step. The first callback can run before the full period. Set `stagger: false` to wait the full interval before the first callback.
- Positive intervals are evaluated at fixed-step boundaries, so they run at most once per fixed step. At a 20 ms step, an un-staggered 50 ms interval generally alternates 60 ms and 40 ms gaps to maintain its average cadence.
- Set the initial **Max Interval Callbacks Per Step** in the Inspector. To adjust it at runtime, set `driver.MaxIntervalCallbacksPerStep` in code. The cap limits deferrable positive-interval callbacks per fixed step. Zero removes this count limit. Deferrable registrations still use the frame budget.
- Check `HasIntervalBacklog` after a step to see whether due interval callbacks are still waiting. `LastStepIntervalCallbackAttempts` counts callbacks that started during the step, including those that threw. The cap measures attempts.

Call `Unregister` when a consumer disables or is destroyed. An inactive consumer is removed when its next tick becomes eligible. A duplicate registration leaves the timing intact. To change an existing interval, unregister and register again. A callback can unregister pending work immediately. Work registered from inside a callback first becomes eligible on a later step.

## Adopt in a Unity project

Add the package and switch consumers to `GameTick.Register` and `GameTick.Unregister`. Use `Mwm.Tick.ITickable` with the existing `IsActive` and `Tick(float)` signatures. Migrate scene or prefab references before removing the original manager script. Assign critical priority to timing-sensitive callers.

The package declares Unity 6000.0 as its minimum. Version 0.3.0 passed 13 Edit Mode and three Play Mode tests on Windows in Unity 6000.4.11f1, including automatic startup and scene unload. Frame-rate gains in a consuming game and player targets remain unmeasured.

## Adoption guide

Use explicit critical priority for every-step simulation and stagger periodic view refreshes. Use the interval backlog and callback counts to diagnose slow catch-up.

See the [package skill](.agents/skills/mwm-tick/SKILL.md) for implementation, migration, and verification guidance.
