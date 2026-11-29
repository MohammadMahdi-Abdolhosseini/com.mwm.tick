using System;
using UnityEngine;
using UnityEngine.Scripting;

[assembly: AlwaysLinkAssembly]

namespace Mwm.Tick
{
    public static class GameTick
    {
        private static FixedTickDriver _driver;

        private static FixedTickDriver Driver => _driver != null
            ? _driver
            : throw new InvalidOperationException("GameTick is available after Unity starts the runtime driver.");

        public static int MaxIntervalCallbacksPerStep
        {
            get => Driver.MaxIntervalCallbacksPerStep;
            set => Driver.MaxIntervalCallbacksPerStep = value;
        }

        public static void ConfigureFrameBudget(float targetFramesPerSecond,
            float maximumMilliseconds, float minimumMilliseconds) =>
            Driver.ConfigureFrameBudget(targetFramesPerSecond, maximumMilliseconds, minimumMilliseconds);

        public static bool Register(ITickable tickable, double intervalMilliseconds = 0, bool stagger = true,
            TickPriority priority = TickPriority.Deferrable)
            => Driver.Scheduler.Register(tickable, intervalMilliseconds, priority, stagger);

        public static bool Unregister(ITickable tickable) =>
            _driver != null && _driver.Scheduler.Unregister(tickable);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void StartDriver()
        {
            if (_driver != null)
                return;

            var owner = new GameObject(nameof(GameTick));
            _driver = owner.AddComponent<FixedTickDriver>();
            UnityEngine.Object.DontDestroyOnLoad(owner);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => _driver = null;
    }
}
