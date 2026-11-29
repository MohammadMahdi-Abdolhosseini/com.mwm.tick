---
name: mwm-tick
description: Use when using com.mwm.tick for Unity fixed-step scheduling or replacing the legacy TickManager.
---

# MWM tick

## Implementations

Register an `ITickable` with `GameTick` on enable and unregister on disable. Use `FixedTickDriver.Scheduler` for scene ownership and pass `TickPriority.Critical` where each fixed step matters.

## Best practices

`GameTick.Register(this)` defaults to deferrable. Review physics and movement callers and preserve their priority explicitly during migration. Check the installed version before relying on scheduler defaults.

## Verify the integration

Run Edit Mode and Play Mode scheduler suites and exercise overload, pause and scene unload.

## Use cases

Register physics work as critical when each fixed step matters. Assign deferrable callbacks to periodic visual refresh.

For complete setup and dependency details, read README.md and package.json from the installed package or its matching Git tag. Check the project manifest and lockfile for the revision actually in use.
