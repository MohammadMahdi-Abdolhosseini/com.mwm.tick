---
name: mwm-tick
description: Use when scheduling Unity fixed-step simulation, periodic view refreshes, or replacing a legacy tick manager.
---

# MWM Tick Scheduler

## How to use

Reference `Mwm.Tick` for the scheduler contracts and `Mwm.Tick.Unity` for Unity drivers. Implement `ITickable` and register with `GameTick` in `OnEnable`. Unregister in `OnDisable`. The global driver starts before the first scene's `Awake`. Use `FixedTickDriver.Scheduler` for scene-owned work or advance a standalone `TickScheduler` from a custom fixed-step loop.

## Implementation

- Use `TickPriority.Critical` with interval zero for work that must run at every fixed step. `GameTick.Register` defaults to deferrable work. Direct scheduler registration without an interval defaults to critical work.
- Use positive, staggered intervals for periodic view or status refreshes. Use `stagger: false` when the first callback must wait a full interval.
- Tune the budget with `GameTick.ConfigureFrameBudget` and the callback count with `MaxIntervalCallbacksPerStep`. Read backlog and callback attempts when evaluating overload.

## Best practices

Use the elapsed value supplied to `Tick` because deferred repetitions can coalesce. Keep callbacks bounded because an active callback can overrun the frame budget. Unregister and register again to change an interval. Keep gameplay order dependencies explicit when migrating a legacy manager.

## Verify

Test timely critical callbacks, delayed deferrable callbacks, and disable or scene unload. Profile representative workloads before changing budget defaults.

For exact dependencies and supported versions, check the installed package's README and package.json and match them to the project's manifest and lockfile.
