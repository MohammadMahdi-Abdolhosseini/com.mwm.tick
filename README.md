# MWM Tick Scheduler

Install `package.json` through **Window > Package Manager > Install package from disk**. Game assemblies using the scheduler reference `Mwm.Tick`. Assemblies that use the Unity driver also reference `Mwm.Tick.Unity`.

## Share one scheduler across views

Import **Shared View Ticks** from the package's **Samples** tab. Add `SharedTickBootstrap` to an active root GameObject in your startup scene and configure the accompanying `FixedTickDriver`. The bootstrap owns the shared scheduler across scene loads. Load it before enabling any consuming views.

```csharp
private const int RefreshIntervalMilliseconds = 100;

private void OnEnable() => ViewTicks.Register(this, intervalMilliseconds: RefreshIntervalMilliseconds);
private void OnDisable() => ViewTicks.Unregister(this);
```

The [Shared View Ticks sample](Samples~/SharedViewTicks/README.md) shows a complete `ITickable` view and its assembly references.

## Use a scene-local scheduler

Add a `FixedTickDriver` to the scene and pass its `Scheduler` to consumers from the scene bootstrap or prefab factory before activation. Each driver uses Unity's current `Time.fixedDeltaTime` and follows scaled game time. Disabling a driver pauses its scheduler.

For a custom simulation loop, create a `TickScheduler` with the initial fixed step in seconds and call `Advance(stepSeconds)` once per step.

## Set the interval and cap

- Use `Register(tickable)` or an interval of `0` for work that runs on every fixed step and bypasses the scheduled callback cap. Use this for timing-sensitive work.
- Use `Register(tickable, intervalMilliseconds: 100)` to spread callbacks of the same interval across their first period. At Unity's 20 ms fixed step, ten registrations at 100 ms made together land two per fixed step. The first callback can run before the full period. Set `stagger: false` to wait the full interval before the first callback.
- Positive intervals are evaluated at fixed-step boundaries, so they run at most once per fixed step. At a 20 ms step, an un-staggered 50 ms interval generally alternates 60 ms and 40 ms gaps to maintain its average cadence.
- Set the initial **Max Interval Callbacks Per Step** in the Inspector. To adjust it at runtime, set `driver.MaxIntervalCallbacksPerStep` in code. Zero is unlimited. The cap limits how many positive-interval callbacks can start during one fixed step. Excess due work carries forward in deadline order. Missed repetitions are skipped if the delay reaches a full interval. `Tick(deltaTime)` receives actual elapsed simulation seconds since the previous invocation or registration.
- Check `HasIntervalBacklog` after a step to see whether due interval callbacks are still waiting. `LastStepIntervalCallbackAttempts` counts callbacks that started during the step, including those that threw. The cap measures attempts.

Call `Unregister` when a consumer disables or is destroyed. An inactive consumer is removed when its next tick becomes eligible. A duplicate registration leaves the timing intact. To change an existing interval, unregister and register again. A callback can unregister pending work immediately. Work registered from inside a callback first becomes eligible on a later step.

## Adopt from Deckfleet or Porrang

Add the package and set up the shared view bootstrap. Switch views from `TickManager.Instance.Register` and `TickManager.Instance.Unregister` to `ViewTicks.Register` and `ViewTicks.Unregister`. Use `Mwm.Tick.ITickable` with the existing `IsActive` and `Tick(float)` signatures. Migrate scene or prefab references before removing the original manager script. Start timing-sensitive callers with `Register(this)` and assign millisecond intervals where a lower update frequency is acceptable.

The package declares Unity 6000.0 as its minimum. On Windows, the package passed 11 Edit Mode tests and one Play Mode test in Unity 6000.4.11f1, including loading a prefab with the previous cap field. A separate Play Mode test verified registration, duplicate bootstrap handling, and teardown with the sample copied into a consuming project. The runtime and sample also compiled against Unity 6000.0.25f1 assemblies. Player targets remain unverified.
