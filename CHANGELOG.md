# Changelog

## [0.1.3]

- Renamed the sample initializer to `SharedTickBootstrap` for use with any tick consumer. Keep the existing script GUID when updating an imported sample and update code references to the new class name.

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
