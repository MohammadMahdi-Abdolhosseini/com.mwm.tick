# com.mwm.tick

## Use in a game

Reference `Mwm.Tick` for `ITickable` and `Mwm.Tick.Unity` for `GameTick`. Register on enable, unregister on disable, and pass `TickPriority.Critical` for fixed-step work that cannot defer. Use `FixedTickDriver.Scheduler` for an explicitly scene-owned schedule. See [README.md](README.md) and [package.json](package.json) for installation and dependencies.

## Current game implementations

Deck-Fleet and Cobal both ship a legacy singleton `TickManager` with `Register(ITickable)` and a `FixedUpdate` loop. Their motion and timed pool return components depend on that lifecycle.

Source review of the Deck-Fleet checkout (Unity 6000.4.11f1) and the Cobal checkout (Unity 6000.0.25f1). Neither game lists this package in its UPM manifest or lockfile. Runtime behavior in those projects was not exercised.

## Functional gaps and adoption work

A direct swap to `GameTick.Register(this)` can defer previously every-step work. `GameTick` defaults to `Deferrable`, while direct `TickScheduler.Register(this)` defaults to every-step critical behavior. Audit physics/motion timing and paused-time expectations at each call site.

## Verify changes

Run the Tick Edit Mode and Play Mode suites and compare callback timing during low frame rate, pause and scene unload.
