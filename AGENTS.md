# com.mwm.tick

## Use in a game

Reference `Mwm.Tick` for `ITickable` and `Mwm.Tick.Unity` for `GameTick`. Register on enable, unregister on disable, and pass `TickPriority.Critical` for fixed-step work that cannot defer. Use `FixedTickDriver.Scheduler` for an explicitly scene-owned schedule. See [README.md](README.md) and [package.json](package.json) for installation and dependencies.

## Functional gaps and adoption work

A direct swap to `GameTick.Register(this)` can defer previously every-step work. `GameTick` defaults to `Deferrable`, while direct `TickScheduler.Register(this)` defaults to every-step critical behavior. Audit physics/motion timing and paused-time expectations at each call site.

## Verify changes

Run the Tick Edit Mode and Play Mode suites and compare callback timing during low frame rate, pause and scene unload.
