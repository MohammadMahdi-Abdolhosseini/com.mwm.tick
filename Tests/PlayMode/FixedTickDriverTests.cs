using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mwm.Tick.Tests
{
    public sealed class FixedTickDriverTests
    {
        [UnityTest]
        public IEnumerator FixedUpdateUsesTheRuntimeSchedulerCap()
        {
            var owner = new GameObject(nameof(FixedTickDriverTests));
            try
            {
                var driver = owner.AddComponent<FixedTickDriver>();
                var first = new Tickable();
                var second = new Tickable();
                float stepSeconds = Time.fixedDeltaTime;
                driver.Scheduler.Register(first, stepSeconds * 500d);
                driver.Scheduler.Register(second, stepSeconds * 500d);
                driver.Scheduler.MaxScheduledCallbacksPerStep = 1;

                for (int i = 0; i < 5 && second.CallCount == 0; i++)
                    yield return new WaitForFixedUpdate();

                Assert.GreaterOrEqual(first.CallCount, 1);
                Assert.GreaterOrEqual(second.CallCount, 1);
                Assert.AreEqual(stepSeconds, first.FirstDelta, 1e-6f);
                Assert.AreEqual(2 * stepSeconds, second.FirstDelta, 1e-6f);
                Assert.AreEqual(stepSeconds, second.FirstFixedTime - first.FirstFixedTime, 1e-6);
            }
            finally
            {
                Object.Destroy(owner);
            }
        }

        private sealed class Tickable : ITickable
        {
            public bool IsActive => true;
            public int CallCount { get; private set; }
            public float FirstDelta { get; private set; }
            public double FirstFixedTime { get; private set; }

            public void Tick(float deltaTime)
            {
                if (CallCount++ == 0)
                {
                    FirstDelta = deltaTime;
                    FirstFixedTime = Time.fixedTimeAsDouble;
                }
            }
        }
    }
}
