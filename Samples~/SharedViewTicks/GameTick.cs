using System;
using Mwm.Tick;
using UnityEngine;

namespace Mwm.Tick.Samples
{
    public static class GameTick
    {
        private static TickScheduler _scheduler;

        public static bool Register(ITickable tickable, double intervalMilliseconds = 0, bool stagger = true,
            TickPriority priority = TickPriority.Deferrable)
        {
            var scheduler = _scheduler ?? throw new InvalidOperationException(
                "Game ticks are unavailable. Add GameTickBootstrap to the startup scene and initialize it before enabling tick consumers.");
            return scheduler.Register(tickable, intervalMilliseconds, priority, stagger);
        }

        public static bool Unregister(ITickable view) => _scheduler?.Unregister(view) ?? false;

        internal static bool TryBind(TickScheduler scheduler)
        {
            if (_scheduler != null)
                return false;

            _scheduler = scheduler;
            return true;
        }

        internal static void Unbind(TickScheduler scheduler)
        {
            if (ReferenceEquals(_scheduler, scheduler))
                _scheduler = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => _scheduler = null;
    }
}
