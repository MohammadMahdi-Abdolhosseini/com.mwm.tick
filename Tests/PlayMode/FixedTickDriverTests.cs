using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mwm.Tick.Tests
{
    public sealed class FixedTickDriverTests
    {
        [UnityTest]
        public IEnumerator GameTickStartsWithoutSceneSetupAndSurvivesSceneUnload()
        {
            var owner = GameObject.Find(nameof(GameTick));
            Assert.IsNotNull(owner);
            var tickable = new Tickable();
            var scene = SceneManager.CreateScene(nameof(GameTickStartsWithoutSceneSetupAndSurvivesSceneUnload));
            try
            {
                Assert.IsTrue(GameTick.Register(tickable));
                Assert.IsFalse(GameTick.Register(tickable));
                for (int step = 0; step < 5 && tickable.CallCount == 0; step++)
                    yield return new WaitForFixedUpdate();
                Assert.Greater(tickable.CallCount, 0);

                SceneManager.MoveGameObjectToScene(new GameObject("Scene test marker"), scene);
                yield return SceneManager.UnloadSceneAsync(scene);
                Assert.AreSame(owner, GameObject.Find(nameof(GameTick)));
                Assert.IsTrue(GameTick.Unregister(tickable));
            }
            finally
            {
                GameTick.Unregister(tickable);
                if (scene.isLoaded)
                    SceneManager.UnloadSceneAsync(scene);
            }
        }

        [UnityTest]
        public IEnumerator MultipleFixedStepsShareTheSameRenderedFrameBudget()
        {
            var owner = new GameObject(nameof(MultipleFixedStepsShareTheSameRenderedFrameBudget));
            try
            {
                var driver = owner.AddComponent<FixedTickDriver>();
                var budget = typeof(FixedTickDriver).GetField("_maximumBudgetMilliseconds",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                budget.SetValue(driver, 0f);
                var first = new Tickable();
                var second = new Tickable();
                var critical = new Tickable();
                driver.Scheduler.Register(first, 0, TickPriority.Deferrable);
                driver.Scheduler.Register(second, 0, TickPriority.Deferrable);
                driver.Scheduler.Register(critical, 0, TickPriority.Critical);

                owner.SendMessage("FixedUpdate");
                owner.SendMessage("FixedUpdate");
                Assert.AreEqual(1, first.CallCount + second.CallCount);
                Assert.AreEqual(2, critical.CallCount);

                for (int step = 0; step < 5 && second.CallCount == 0; step++)
                    yield return new WaitForFixedUpdate();

                Assert.AreEqual(1, second.CallCount);
                Assert.GreaterOrEqual(second.FirstDelta, 3 * Time.fixedDeltaTime - 1e-6f);
            }
            finally
            {
                Object.Destroy(owner);
            }
        }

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
                driver.Scheduler.MaxIntervalCallbacksPerStep = 1;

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
