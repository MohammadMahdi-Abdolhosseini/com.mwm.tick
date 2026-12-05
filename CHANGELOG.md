# Changelog

## [0.4.2] - 2026-12-05

- Update the README and package adoption skill.

## [0.4.1] - 2026-11-29

- Add the package adoption skill and update the integration guidance.

## [0.4.0]

- Generalized package adoption guidance for use across Unity projects.

## [0.3.0]

- Added built-in `Mwm.Tick.GameTick` with one persistent Unity driver initialized before scene code. Removed the bootstrap sample from new installations.
- Added programmatic configuration for the global driver's frame budget and interval cap. Existing sample users can switch to the runtime API and remove the imported bootstrap.

## [0.2.0]

- Added `TickPriority.Deferrable` and `TickPriority.Critical`. The `GameTick` sample defaults to deferrable work.
- The Unity driver now shares an adaptive CPU-time budget across fixed steps in a rendered frame. Set critical priority for work that must run on its due fixed step.

## [0.1.3]

- Renamed the static sample entry point to `GameTick` and the initializer to `GameTickBootstrap`. Update an imported sample in place to preserve its script GUIDs, then update code references.

## [0.1.2]

- Changed the Unity Package Manager display name to **MWM Tick Scheduler**.
- Renamed `MaxScheduledCallbacksPerStep` to `MaxIntervalCallbacksPerStep` on the scheduler and driver. Existing Inspector values migrate automatically.
- Renamed `LastStepScheduledCallbacks` to `LastStepIntervalCallbackAttempts` and `HasOverdueWork` to `HasIntervalBacklog`. Update code that uses the previous names. Dispatch behavior is unchanged.

## [0.1.1]

- Added the Shared View Ticks sample with a game-owned `ViewTickBootstrap` and static `ViewTicks` registration for views.

## [0.1.0]

- Added an instance scheduler and a Unity FixedUpdate driver.
- Added every-step callbacks, millisecond intervals with optional staggering, and a configurable per-step cap for scheduled callbacks.
- Added visibility into registered callbacks, scheduled callbacks attempted last step, and overdue work.
