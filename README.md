# MWM Tick

Install `package.json` through **Window > Package Manager > Install package from disk**. Game assemblies using the scheduler reference `Mwm.Tick`. Assemblies that use the Unity driver also reference `Mwm.Tick.Unity`.

## Drive from Unity FixedUpdate

Add a `FixedTickDriver` to the GameObject that owns the scheduler. Assign that driver to each consumer or pass its `Scheduler` from your scene or game bootstrap. The driver uses Unity's current `Time.fixedDeltaTime` and follows scaled game time. Disabling the driver pauses its scheduler.

```csharp
using Mwm.Tick;
using UnityEngine;

public sealed class StatusDisplay : MonoBehaviour, ITickable
{
    [SerializeField] private FixedTickDriver _driver;
    [SerializeField, Min(0)] private float _intervalMilliseconds = 100f;

    public bool IsActive => isActiveAndEnabled;

    private void OnEnable() => _driver.Scheduler.Register(this, _intervalMilliseconds);

    private void OnDisable() => _driver.Scheduler.Unregister(this);

    public void Tick(float deltaTime)
    {
        // Refresh the display using the elapsed game time in seconds.
    }
}
```

For a game with its own simulation loop, create a `TickScheduler` with the initial fixed step in seconds, pass it to consumers, and call `Advance(stepSeconds)` once per simulation step. The core has no Unity dependencies.

## Set the interval and cap

- Use `Register(tickable)` or an interval of `0` for work that runs on every fixed step and bypasses the scheduled callback cap. Use this for timing-sensitive work.
- Use `Register(tickable, intervalMilliseconds: 100)` to spread callbacks of the same interval across their first period. At Unity's 20 ms fixed step, ten registrations at 100 ms made together land two per fixed step. The first callback can run before the full period. Set `stagger: false` to wait the full interval before the first callback.
- Positive intervals are evaluated at fixed-step boundaries, so they run at most once per fixed step. At a 20 ms step, an un-staggered 50 ms interval generally alternates 60 ms and 40 ms gaps to maintain its average cadence.
- Set the initial **Max Scheduled Callbacks Per Step** in the Inspector. To adjust it at runtime, set `driver.MaxScheduledCallbacksPerStep` in code. Zero is unlimited. The cap limits how many positive-interval callbacks can start during one fixed step. Excess due work carries forward in deadline order. Missed repetitions are skipped if the delay reaches a full interval. `Tick(deltaTime)` receives actual elapsed simulation seconds since the previous invocation or registration.
- Use `HasOverdueWork` after a step to detect backlog and `LastStepScheduledCallbacks` to inspect how much scheduled work ran. A cap counts callback attempts and does not measure CPU time.

Call `Unregister` when a consumer disables or is destroyed. An inactive consumer is removed when its next tick becomes eligible. A duplicate registration leaves the timing intact. To change an existing interval, unregister and register again. A callback can unregister pending work immediately. Work registered from inside a callback first becomes eligible on a later step.

## Adopt from Deckfleet or Porrang

Add the package and a `FixedTickDriver` at the scope currently owning the old manager. Replace `TickManager.Instance` calls with the chosen driver's scheduler and switch consumers to `Mwm.Tick.ITickable`. The methods `IsActive` and `Tick(float)` use the same signatures. Migrate scene or prefab references to the new driver before removing the original manager script. Start timing-sensitive callers with `Register(this)` and assign millisecond intervals where a lower update frequency is acceptable.

The package declares Unity 6000.0 as its minimum. On Windows, the package passed 10 Edit Mode tests and one Play Mode test in Unity 6000.4.11f1. The runtime also compiled against Unity 6000.0.25f1 assemblies. Player targets remain unverified.
